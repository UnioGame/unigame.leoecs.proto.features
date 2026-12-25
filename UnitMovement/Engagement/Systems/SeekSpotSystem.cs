namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Steering.Aspects;
    using Steering.Tools;
    using Tools;
    using UniGame.LeoEcs.Bootstrap;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

    /// <summary>
    /// Юнит без места с меткой поиска обходит цель по кругу ожидания. Шаг на seekStep градусов, пауза seekPause,
    /// следующий шаг. Сторону выбирает один раз, туда, где меньше атакующих этой цели. Если точки шага нет
    /// на NavMesh, он разворачивается. Если точку заняла толпа, шаг кончается через двойное время пути.
    /// Место займёт раздача мест, как только оно освободится.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class SeekSpotSystem : IProtoRunSystem
    {
        // Подпись для отладки. В логике не используется
        public const string Source = "Engagement.Seek";

        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private EngagementSettings _settings;
        private SteeringAspect _steeringAspect;
        private TimerAspect _timerAspect;

        private ProtoItExc _seekers = It
            .Chain<WaitingForSpotComponent>()
            .Inc<SeekSpotComponent>()
            .Inc<TransformPositionComponent>()
            .Exc<EngagedComponent>()
            .End();

        // Место нашлось или ждать больше некого
        private ProtoItExc _found = It
            .Chain<SeekingSpotComponent>()
            .Exc<WaitingForSpotComponent>()
            .End();

        private ProtoIt _claims = It
            .Chain<SpotClaimComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        private ProtoIt _waiting = It
            .Chain<WaitingForSpotComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _found)
                _engagementAspect.Seeking.Del(entity);

            foreach (var entity in _seekers)
            {
                ref var waiting = ref _engagementAspect.Waiting.Get(entity);
                if (!waiting.Target.Unpack(_world, out var target) || !_engagementAspect.Position.Has(target))
                    continue;

                var center = _engagementAspect.Position.Get(target).Position;
                var position = _engagementAspect.Position.Get(entity).Position;
                if (!_engagementAspect.Seeking.Has(entity) || !_engagementAspect.Seeking.Get(entity).Target.Equals(waiting.Target))
                    Begin(entity, target, waiting.Target, center, position);

                ref var seeking = ref _engagementAspect.Seeking.Get(entity);
                var timeUp = !_timerAspect.Active.Has(entity) && !_timerAspect.Restart.Has(entity);
                if (seeking.Paused)
                {
                    if (timeUp)
                        Step(entity, ref seeking, target, waiting.Reach, center, position);
                    else
                        Stand(entity, center);
                    continue;
                }

                var arrived = SpotTools.FlatDistanceSq(seeking.Point, position) <= _settings.spotArrival * _settings.spotArrival;
                if (arrived || timeUp)
                {
                    seeking.Paused = true;
                    StartTimer(entity, _settings.seekPause);
                    Stand(entity, center);
                    continue;
                }

                SteeringTools.Propose(_steeringAspect, entity, _settings.spotSteeringPriority, Source, seeking.Point, waiting.Target);
            }
        }

        // Следующая точка обхода и время на дорогу к ней
        private void Step(ProtoEntity entity, ref SeekingSpotComponent seeking, ProtoEntity target, float reach,
            float3 center, float3 position)
        {
            seeking.Paused = false;
            seeking.Point = NextPoint(entity, target, reach, center, position, ref seeking.Direction);

            var agent = _engagementAspect.Agent.Has(entity) ? _engagementAspect.Agent.Get(entity).Value : null;
            var speed = agent != null ? math.max(agent.speed, 0.5f) : 1f;
            var path = math.sqrt(SpotTools.FlatDistanceSq(seeking.Point, position));
            StartTimer(entity, path / speed * 2f);
        }

        private void StartTimer(ProtoEntity entity, float seconds)
        {
            ref var cooldown = ref _timerAspect.Cooldown.GetOrAdd(entity);
            cooldown.Value = seconds;
            _timerAspect.Restart.GetOrAdd(entity);
        }

        private void Begin(ProtoEntity entity, ProtoEntity target, ProtoPackedEntity packedTarget, float3 center, float3 position)
        {
            ref var seeking = ref _engagementAspect.Seeking.GetOrAdd(entity);
            seeking.Target = packedTarget;
            seeking.Direction = FreerSide(entity, target, center, position);
            Step(entity, ref seeking, target, _engagementAspect.Waiting.Get(entity).Reach, center, position);
        }

        private void Stand(ProtoEntity entity, float3 center)
        {
            SteeringTools.ProposeStop(_steeringAspect, entity, _settings.spotSteeringPriority, Source);
            ref var rotate = ref _engagementAspect.RotateToPoint.GetOrAdd(entity);
            rotate.Point = center;
        }

        // Точка следующего шага на круге ожидания. Если её нет на NavMesh, обход идёт в другую сторону.
        // Если её нет с обеих сторон, юнит остаётся там, где стоит
        private float3 NextPoint(ProtoEntity entity, ProtoEntity target, float reach, float3 center, float3 position, ref int direction)
        {
            var away = SpotTools.FlatDirection(center, position);
            var near = SpotTools.WaitNear(_engagementAspect, _settings, entity, target);
            var far = SpotTools.WaitFar(_engagementAspect, _settings, entity, target, reach, near);
            var distance = math.clamp(math.sqrt(SpotTools.FlatDistanceSq(center, position)), near, far);
            var step = math.radians(_settings.seekStep);

            for (var attempt = 0; attempt < 2; attempt++)
            {
                var point = center + SpotTools.RotateFlat(away, step * direction) * distance;
                if (SpotTools.HasNavMesh(point))
                    return point;

                direction = -direction;
            }

            return center + away * distance;
        }

        // Сторона обхода, где меньше атакующих той же цели, на местах и в ожидании. 1 или -1
        private int FreerSide(ProtoEntity entity, ProtoEntity target, float3 center, float3 position)
        {
            var side = SpotTools.RotateFlat(SpotTools.FlatDirection(center, position), math.PI * 0.5f);
            var balance = 0f;

            foreach (var other in _claims)
            {
                if (!other.Equals(entity) && _engagementAspect.SpotClaim.Get(other).Target.Unpack(_world, out var claimed)
                    && claimed.Equals(target))
                    balance += math.sign(math.dot(_engagementAspect.Position.Get(other).Position - center, side));
            }

            foreach (var other in _waiting)
            {
                if (!other.Equals(entity) && _engagementAspect.Waiting.Get(other).Target.Unpack(_world, out var awaited)
                    && awaited.Equals(target))
                    balance += math.sign(math.dot(_engagementAspect.Position.Get(other).Position - center, side));
            }

            return balance > 0f ? -1 : 1;
        }
    }
}