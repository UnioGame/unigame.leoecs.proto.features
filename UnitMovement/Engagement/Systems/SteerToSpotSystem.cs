namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components;
    using Components.Requests;
    using Core.Components;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Steering.Aspects;
    using Steering.Tools;
    using Tools;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

    /// <summary>
    /// Ведёт атакующего на его место у цели. Кому места не хватило и кто не ищет его (SeekSpotComponent),
    /// ждёт снаружи мест, лицом к цели.
    /// Стоит, где стоит, если он не ближе края мест и не дальше дальности удара плюс waitDistance.
    /// Иначе идёт по линии от цели к нему. Кто ждёт идущую к нему цель, стоит на месте.
    /// Кто ещё далеко и места не занял, идёт к лучшей цели из запроса с приоритетом approachSteeringPriority.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class SteerToSpotSystem : IProtoRunSystem
    {
        // Подпись для отладки. В логике не используется
        public const string Source = "Engagement.Spot";
        public const string ApproachSource = "Engagement.Approach";

        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private EngagementSettings _settings;
        private SteeringAspect _steeringAspect;

        private ProtoItExc _claims = It
            .Chain<SpotClaimComponent>()
            .Inc<TransformPositionComponent>()
            .Exc<EngagedComponent>()
            .End();

        private ProtoItExc _waiting = It
            .Chain<WaitingForSpotComponent>()
            .Inc<TransformPositionComponent>()
            .Exc<EngagedComponent>()
            .Exc<SeekSpotComponent>()
            .End();

        private ProtoItExc _approaching = It
            .Chain<EngageSelfRequest>()
            .Inc<TransformPositionComponent>()
            .Exc<SpotClaimComponent>()
            .Exc<WaitingForSpotComponent>()
            .Exc<EngagedComponent>()
            .Exc<PrepareToDeathComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _claims)
            {
                ref var claim = ref _engagementAspect.SpotClaim.Get(entity);
                if (!claim.Target.Unpack(_world, out var target) || !_engagementAspect.Position.Has(target))
                    continue;

                if (claim.WaitsForTarget && SpotTools.IsComing(_world, _engagementAspect, target, entity))
                {
                    SteeringTools.ProposeStop(_steeringAspect, entity, _settings.spotSteeringPriority, Source);
                    continue;
                }

                var spot = _engagementAspect.Position.Get(target).Position + claim.Offset;
                SteeringTools.Propose(_steeringAspect, entity, _settings.spotSteeringPriority, Source, spot, claim.Target);
            }

            foreach (var entity in _waiting)
            {
                ref var waiting = ref _engagementAspect.Waiting.Get(entity);
                if (!waiting.Target.Unpack(_world, out var target) || !_engagementAspect.Position.Has(target))
                    continue;

                var targetPosition = _engagementAspect.Position.Get(target).Position;
                var position = _engagementAspect.Position.Get(entity).Position;
                var away = SpotTools.FlatDirection(targetPosition, position);

                // Ждать можно в полосе от края мест у цели до дальности удара плюс waitDistance.
                // В полосе ждущий стоит, где стоит, и смотрит на цель. Ближе отходит к краю мест, дальше подходит.
                var near = SpotTools.WaitNear(_engagementAspect, _settings, entity, target);
                var far = SpotTools.WaitFar(_engagementAspect, _settings, entity, target, waiting.Reach, near);
                var distance = math.sqrt(SpotTools.FlatDistanceSq(targetPosition, position));
                var waitDistance = math.clamp(distance, near, far);
                var waitPoint = targetPosition + away * waitDistance;
                if (SpotTools.FlatDistanceSq(waitPoint, position) <= _settings.spotArrival * _settings.spotArrival)
                {
                    SteeringTools.ProposeStop(_steeringAspect, entity, _settings.spotSteeringPriority, Source);
                    ref var rotate = ref _engagementAspect.RotateToPoint.GetOrAdd(entity);
                    rotate.Point = targetPosition;
                    continue;
                }

                SteeringTools.Propose(_steeringAspect, entity, _settings.spotSteeringPriority, Source, waitPoint, waiting.Target);
            }

            foreach (var entity in _approaching)
            {
                ref var request = ref _engagementAspect.Engage.Get(entity);
                var first = request.First;
                if (!first.Unpack(_world, out var target) || target.Equals(entity) || !_engagementAspect.Position.Has(target))
                    continue;

                var targetPosition = _engagementAspect.Position.Get(target).Position;
                SteeringTools.Propose(_steeringAspect, entity, _settings.approachSteeringPriority, ApproachSource,
                    targetPosition, first);
            }
        }
    }
}