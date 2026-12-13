namespace UniGame.Ecs.Proto.Ability.Systems
{
    using System;
    using Aspects;
    using Common.Components;
    using Components;
    using UniGame.Proto.Ownership;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Shared.Extensions;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

    /// <summary>
    /// Отмечает на владельце, какая способность у него сейчас идёт, в каком она слоте и основная ли. ИИ по
    /// этому понимает, что перебивать нельзя.
    /// Идёт значит «используется», пока играет таймлайн. Готовность (Active) не важна, её снимает кулдаун.
    /// Если идут две, отмечается не основная, её и нельзя перебивать.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class UpdateAbilityProcessingStatusSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private AbilityAspect _abilityAspect;
        private AbilityOwnerAspect _abilityOwnerAspect;
        private OwnershipAspect _ownershipAspect;

        private ProtoIt _processingFilter = It
            .Chain<AbilityInProcessingComponent>()
            .End();

        private ProtoIt _abilityInUseFilter = It
            .Chain<AbilityUsingComponent>()
            .Inc<AbilityIdComponent>()
            .Inc<OwnerLinkComponent>()
            .End();

        public void Run()
        {
            // Способность закончилась или умерла, отметка снимается
            foreach (var owner in _processingFilter)
            {
                ref var processing = ref _abilityOwnerAspect.AbilityInProcessing.Get(owner);
                if (!processing.Ability.Unpack(_world, out var ability) || !_abilityAspect.AbilityUsing.Has(ability))
                    _abilityOwnerAspect.AbilityInProcessing.Del(owner);
            }

            foreach (var ability in _abilityInUseFilter)
            {
                ref var ownerLink = ref _ownershipAspect.OwnerLink.Get(ability);
                if (!ownerLink.Value.Unpack(_world, out var owner) || !_abilityOwnerAspect.AbilityMap.Has(owner))
                    continue;

                var isDefault = _abilityAspect.Default.Has(ability);
                if (_abilityOwnerAspect.AbilityInProcessing.Has(owner))
                {
                    ref var current = ref _abilityOwnerAspect.AbilityInProcessing.Get(owner);
                    if (!current.IsDefault && isDefault)
                        continue;
                }

                ref var processing = ref _abilityOwnerAspect.AbilityInProcessing.GetOrAddComponent(owner);
                processing.Ability = _world.PackEntity(ability);
                processing.Slot = _abilityAspect.Slot.Get(ability).SlotType;
                processing.IsDefault = isDefault;
            }
        }
    }
}