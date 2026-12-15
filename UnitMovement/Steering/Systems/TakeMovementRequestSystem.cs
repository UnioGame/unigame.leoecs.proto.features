namespace Game.Ecs.Steering.Systems
{
    using System;
    using Aspects;
    using Components;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Tools;
    using UniGame.Ecs.Proto.Movement.Components;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

    /// <summary>
    /// ИИ ставит запрос движения сам, а не через SteeringTools. Эта система превращает такой запрос
    /// в обычное предложение и снимает сам запрос. Так до движения дойдёт только победитель.
    /// Копию запроса оставляем на юните в RequestedMovementComponent, чтобы его могли прочитать другие фичи.
    /// Запрос, который Steering поставил в прошлом кадре, сюда не попадёт. Движение к этому моменту
    /// уже выполнило его и удалило.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class TakeMovementRequestSystem : IProtoRunSystem
    {
        // Подпись для отладки. В логике не используется
        public const string Source = "AI";

        private SteeringAspect _steeringAspect;
        private SteeringSettings _settings;

        private ProtoItExc _forgotten = It
            .Chain<RequestedMovementComponent>()
            .Exc<MovementPointSelfRequest>()
            .Exc<MovementStopSelfRequest>()
            .End();

        private ProtoIt _points = It
            .Chain<MovementPointSelfRequest>()
            .End();

        private ProtoIt _stops = It
            .Chain<MovementStopSelfRequest>()
            .End();

        public void Run()
        {
            foreach (var entity in _forgotten)
                _steeringAspect.Requested.Del(entity);

            foreach (var entity in _points)
            {
                ref var request = ref _steeringAspect.MovementPoint.Get(entity);

                ref var requested = ref _steeringAspect.Requested.GetOrAdd(entity);
                requested.Point = request.Value;
                requested.Stop = false;
                requested.Target = request.Target;

                SteeringTools.Propose(_steeringAspect, entity, _settings.requestPriority, Source, request.Value, request.Target);
                _steeringAspect.MovementPoint.Del(entity);
            }

            foreach (var entity in _stops)
            {
                ref var requested = ref _steeringAspect.Requested.GetOrAdd(entity);
                requested.Point = default;
                requested.Stop = true;
                requested.Target = default;

                SteeringTools.ProposeStop(_steeringAspect, entity, _settings.requestPriority, Source);
                _steeringAspect.MovementStop.Del(entity);
            }
        }
    }
}