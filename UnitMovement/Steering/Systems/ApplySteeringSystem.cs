namespace Game.Ecs.Steering.Systems
{
    using System;
    using Aspects;
    using Components;
    using Components.Requests;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using Unity.Mathematics;

    /// <summary>
    /// Берёт победившее предложение и отдаёт его движению. Юнит идёт в точку или стоит.
    /// Если у юнита есть граница (SteeringBoundsComponent), точку движения прижимаем к ней.
    /// Какое предложение победило, запоминаем до следующего кадра.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ApplySteeringSystem : IProtoRunSystem
    {
        private SteeringAspect _steeringAspect;

        private ProtoIt _proposals = It
            .Chain<SteeringProposalSelfRequest>()
            .End();

        private ProtoItExc _forgotten = It
            .Chain<SteeringComponent>()
            .Exc<SteeringProposalSelfRequest>()
            .End();

        public void Run()
        {
            foreach (var entity in _forgotten)
                _steeringAspect.Steering.Del(entity);

            foreach (var entity in _proposals)
            {
                ref var proposal = ref _steeringAspect.Proposal.Get(entity);

                if (proposal.Stop)
                {
                    _steeringAspect.MovementStop.GetOrAdd(entity);
                }
                else
                {
                    if (_steeringAspect.Bounds.Has(entity))
                        proposal.Point = ClampToBounds(proposal.Point, ref _steeringAspect.Bounds.Get(entity));

                    ref var movement = ref _steeringAspect.MovementPoint.GetOrAdd(entity);
                    movement.Value = proposal.Point;
                    movement.Target = proposal.Target;
                }

                ref var steering = ref _steeringAspect.Steering.GetOrAdd(entity);
                steering.Source = proposal.Source;
                steering.Priority = proposal.Priority;
                steering.Stop = proposal.Stop;
                steering.Point = proposal.Point;
                steering.Target = proposal.Target;
                steering.Count = proposal.Count;
            }
        }

        private static float3 ClampToBounds(float3 point, ref SteeringBoundsComponent bounds)
        {
            var offset = point - bounds.Center;
            offset.y = 0f;
            var distanceSq = math.lengthsq(offset);
            if (distanceSq <= bounds.Radius * bounds.Radius)
                return point;

            var clamped = bounds.Center + offset * (bounds.Radius / math.sqrt(distanceSq));
            clamped.y = point.y;
            return clamped;
        }
    }
}