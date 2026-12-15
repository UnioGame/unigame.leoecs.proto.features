namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Освобождает место у цели и снимает ожидание места. Так бывает, когда атакующий или цель умирают, цель сменилась
    /// или её перестали присылать в запросе боя. Стоит до занятия мест,
    /// пока запросы этого кадра ещё живы.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ReleaseSpotSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;

        private ProtoIt _claims = It
            .Chain<SpotClaimComponent>()
            .End();

        private ProtoIt _waiting = It
            .Chain<WaitingForSpotComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _claims)
            {
                ref var claim = ref _engagementAspect.SpotClaim.Get(entity);
                if (ShouldRelease(entity, claim.Target))
                    _engagementAspect.SpotClaim.Del(entity);
            }

            foreach (var entity in _waiting)
            {
                ref var waiting = ref _engagementAspect.Waiting.Get(entity);
                if (ShouldRelease(entity, waiting.Target))
                    _engagementAspect.Waiting.Del(entity);
            }
        }

        private bool ShouldRelease(ProtoEntity entity, ProtoPackedEntity heldTarget)
        {
            if (_engagementAspect.PrepareToDeath.Has(entity))
                return true;

            if (!heldTarget.Unpack(_world, out var target) || _engagementAspect.PrepareToDeath.Has(target))
                return true;

            // Держим место, пока цель есть среди присланных
            return !_engagementAspect.Engage.Has(entity)
                || !_engagementAspect.Engage.Get(entity).Contains(_world.PackEntity(target));
        }
    }
}