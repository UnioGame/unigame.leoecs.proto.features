namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components.Requests;
    using Core.Components;
    using Data;
    using Tools;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.Ecs.Proto.Movement.Components;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;
    using UnityEngine;

    /// <summary>
    /// Вход в бой. Когда цель подошла на «дальность минус зазор», юнит встаёт как вкопанный и становится
    /// важнее в обходе. Если у цели кольцо мест, а удар ближний, встаёт, только дойдя до своего места.
    /// Кто ждёт цель, которая сама идёт к нему, встаёт, как только она подошла на удар.
    /// Если юнит уже в бою, запрос просто обновляет цель и дальность.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class EnterEngagementSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private EngagementSettings _settings;

        private ProtoItExc _filter = It
            .Chain<EngageSelfRequest>()
            .Inc<NavMeshAgentComponent>()
            .Inc<TransformPositionComponent>()
            .Exc<PrepareToDeathComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var request = ref _engagementAspect.Engage.Get(entity);
                var packedTarget = ChooseTarget(entity, ref request);
                if (!packedTarget.Unpack(_world, out var target) || target.Equals(entity))
                    continue;

                if (_engagementAspect.Engaged.Has(entity))
                {
                    ref var current = ref _engagementAspect.Engaged.Get(entity);
                    current.Target = packedTarget;
                    current.Reach = request.Reach;
                    continue;
                }

                if (!_engagementAspect.Position.Has(target))
                    continue;

                ref var position = ref _engagementAspect.Position.Get(entity);
                ref var targetPosition = ref _engagementAspect.Position.Get(target);

                if (request.Reach <= _settings.maxMeleeReach && _engagementAspect.SpotRing.Has(target))
                {
                    if (!_engagementAspect.SpotClaim.Has(entity))
                        continue;

                    ref var claim = ref _engagementAspect.SpotClaim.Get(entity);
                    var spot = targetPosition.Position + claim.Offset;
                    var waits = claim.WaitsForTarget && SpotTools.IsComing(_world, _engagementAspect, target, entity);
                    if (!waits
                        && SpotTools.FlatDistanceSq(spot, position.Position) > _settings.spotArrival * _settings.spotArrival)
                        continue;

                    var reachDistance = math.max(0f, request.Reach - _settings.holdMargin);
                    if (waits && math.distancesq(position.Position, targetPosition.Position) > reachDistance * reachDistance)
                        continue;

                    // Дальний слой стоит почти на дальности удара. Встаём не дальше середины между местом и дальностью,
                    // иначе выход из боя сработал бы в том же кадре. Половина запаса уходит на толчею у места,
                    // половина держит в бою, пока цель чуть шевелится
                    var spotDistance = math.length(claim.Offset);
                    var enterDistance = (spotDistance + request.Reach) * 0.5f;
                    if (!waits && spotDistance <= request.Reach
                        && math.distancesq(position.Position, targetPosition.Position) > enterDistance * enterDistance)
                        continue;
                }
                else
                {
                    var enterDistance = math.max(0f, request.Reach - _settings.holdMargin);
                    if (math.distancesq(position.Position, targetPosition.Position) > enterDistance * enterDistance)
                        continue;
                }

                ref var engaged = ref _engagementAspect.Engaged.Add(entity);
                engaged.Target = packedTarget;
                engaged.Reach = request.Reach;

                var agent = _engagementAspect.Agent.Get(entity).Value;
                if (agent == null)
                    continue;

                ref var saved = ref _engagementAspect.SavedPriority.GetOrAdd(entity);
                saved.Value = agent.avoidancePriority;
                agent.avoidancePriority = _settings.engagedAvoidancePriority;

                // Встаём сразу, а не тормозим по инерции. Иначе юнит въезжает в цель и толкает её
                if (agent.isActiveAndEnabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
            }
        }

        // Цель боя это та, у которой распределитель дал место. Места нет, тогда лучшая из присланных
        private ProtoPackedEntity ChooseTarget(ProtoEntity entity, ref EngageSelfRequest request)
        {
            if (request.Reach <= _settings.maxMeleeReach && _engagementAspect.SpotClaim.Has(entity))
            {
                var claimed = _engagementAspect.SpotClaim.Get(entity).Target;
                if (request.Contains(claimed))
                    return claimed;
            }

            return request.First;
        }
    }
}