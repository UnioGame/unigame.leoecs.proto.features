namespace UniGame.Ecs.Proto.Ability.Behaviours
{
    using System;
    using Characteristics.Base.Components.Requests;
    using Characteristics.TargetCount.Components;
    using Game.Code.Configuration.Runtime.Ability.Description;
    using Leopotam.EcsProto;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Число целей одного применения как характеристика способности. Модификации его меняют.
    /// Без этого шага способность бьёт одну цель. Цели подбирает тот, кто применяет способность.
    /// </summary>
    [Serializable]
    public sealed class TargetCountBehaviour : IAbilityBehaviour
    {
        // Столько целей вмещает список целей владельца
        public const int MaxTargets = 12;

        public int value = 1;

        public void Compose(ProtoWorld world, ProtoEntity abilityEntity)
        {
            ref var request = ref world.GetOrAddComponent<CreateCharacteristicRequest<TargetCountComponent>>(abilityEntity);
            request.Value = value;
            request.MinValue = 1;
            request.MaxValue = MaxTargets;
            request.Owner = abilityEntity.PackEntity(world);

            ref var targetCount = ref world.GetOrAddComponent<TargetCountComponent>(abilityEntity);
            targetCount.Value = value;
        }
    }
}