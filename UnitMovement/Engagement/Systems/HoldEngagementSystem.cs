namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Steering.Aspects;
    using Steering.Tools;

    /// <summary>
    /// Пока юнит в бою, он стоит и смотрит на цель. Поэтому предлагаем ему стоять, с самым большим
    /// приоритетом, и разворачиваем к цели.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class HoldEngagementSystem : IProtoRunSystem
    {
        // Подпись для отладки. В логике не используется
        public const string Source = "Engagement.Hold";

        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private EngagementSettings _settings;
        private SteeringAspect _steeringAspect;

        private ProtoIt _filter = It
            .Chain<EngagedComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var engaged = ref _engagementAspect.Engaged.Get(entity);
                if (!engaged.Target.Unpack(_world, out var target) || !_engagementAspect.Position.Has(target))
                    continue;

                SteeringTools.ProposeStop(_steeringAspect, entity, _settings.holdSteeringPriority, Source);

                ref var targetPosition = ref _engagementAspect.Position.Get(target);
                ref var rotate = ref _engagementAspect.RotateToPoint.GetOrAdd(entity);
                rotate.Point = targetPosition.Position;
            }
        }
    }
}