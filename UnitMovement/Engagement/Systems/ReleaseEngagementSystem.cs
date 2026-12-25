namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Tools;
    using UniGame.Ecs.Proto.TargetSelection.Aspects;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

    /// <summary>
    /// Выход из боя, когда цель умерла, пропала, скрылась или её край отошёл дальше дальности. Умирающий юнит тоже выходит.
    /// Скрытую цель (TargetHiddenComponent) тактика уже не выберет, и стоять рядом с ней незачем.
    /// Выходит и тот, у чьей цели кольцо мест, а своего места в нём нет. Ему надо дойти до места.
    /// Агенту возвращается прежний приоритет обхода, а идти дальше юнит будет по обычному запросу движения.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ReleaseEngagementSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private TargetSelectionAspect _targetSelectionAspect;
        private EngagementSettings _settings;

        private ProtoIt _filter = It
            .Chain<EngagedComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var engaged = ref _engagementAspect.Engaged.Get(entity);
                if (!ShouldRelease(entity, ref engaged))
                    continue;

                _engagementAspect.Engaged.Del(entity);

                if (!_engagementAspect.SavedPriority.Has(entity))
                    continue;

                ref var saved = ref _engagementAspect.SavedPriority.Get(entity);
                if (_engagementAspect.Agent.Has(entity))
                {
                    var agent = _engagementAspect.Agent.Get(entity).Value;
                    if (agent != null)
                        agent.avoidancePriority = saved.Value;
                }

                _engagementAspect.SavedPriority.Del(entity);
            }
        }

        private bool ShouldRelease(ProtoEntity entity, ref EngagedComponent engaged)
        {
            if (_engagementAspect.PrepareToDeath.Has(entity))
                return true;

            if (!engaged.Target.Unpack(_world, out var target) || _engagementAspect.PrepareToDeath.Has(target)
                || _targetSelectionAspect.Hidden.Has(target))
                return true;

            if (!_engagementAspect.Position.Has(entity) || !_engagementAspect.Position.Has(target))
                return true;

            var reach = engaged.Reach;
            var bodies = SpotTools.BodyRadius(_engagementAspect, entity) + SpotTools.BodyRadius(_engagementAspect, target);

            // У цели кольцо мест, а своего места у неё нет (цель сменилась прямо в бою). Выходим из боя
            // и идём на место, а не бьём вплотную, втиснувшись между занявшими места
            if (engaged.Reach <= _settings.maxMeleeReach && _engagementAspect.SpotRing.Has(target))
            {
                if (!_engagementAspect.SpotClaim.Has(entity))
                    return true;

                ref var claim = ref _engagementAspect.SpotClaim.Get(entity);
                if (!claim.Target.Unpack(_world, out var claimed) || !claimed.Equals(target))
                    return true;

                // Удар короче зазора у места. Стоящий на своём месте из боя всё равно не выходит.
                // Встаёт он, не дойдя до места на spotArrival, поэтому этот допуск тоже в запасе
                var spotGap = math.length(claim.Offset) - bodies;
                if (spotGap > reach)
                    reach = spotGap + _settings.spotArrival + _settings.holdMargin;
            }

            ref var position = ref _engagementAspect.Position.Get(entity);
            ref var targetPosition = ref _engagementAspect.Position.Get(target);

            // Дальность удара меряется между краями тел
            return math.sqrt(SpotTools.FlatDistanceSq(position.Position, targetPosition.Position)) - bodies > reach;
        }
    }
}