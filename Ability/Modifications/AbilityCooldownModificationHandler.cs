namespace UniGame.Ecs.Proto.Ability.Modifications
{
    using System;
    using Characteristics;
    using Characteristics.Cooldown.Components;
    using Common.Components;
    using Cooldown;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.Ecs.Proto.Tags.Data;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Модификация кулдауна способности. Получатель может быть самой способностью с базой кулдауна,
    /// тогда теги не нужны. Иначе получатель это владелец, и способность ищется у него по тегам.
    /// Способности ещё нет, тогда модификация теряется. Кладите её, когда способность уже собрана.
    /// Модификация живёт на способности и умирает вместе с ней.
    /// </summary>
    [Serializable]
    public sealed class AbilityCooldownModificationHandler : ModificationHandler
    {
        // Теги способности, чей кулдаун меняется
        [TagIdMask]
        public TagId abilityTags;

        public CooldownType cooldownType = CooldownType.Cooldown;

        public sealed override Modification Create()
        {
            var cooldownValue = value;
            if (cooldownType == CooldownType.Speed && !isPercent)
                cooldownValue = 1.0f / cooldownValue;

            var modificationValue = new Modification(cooldownValue, isPercent, allowedSummation,isMaxLimitModification);
            return modificationValue;
        }

        public override void AddModification(ProtoWorld world,ProtoEntity source, ProtoEntity destinationEntity)
        {
            if (!TryGetBaseCooldown(world, destinationEntity, out var abilityEntity))
                return;

            ref var baseCooldown = ref world.GetComponent<BaseCooldownComponent>(abilityEntity);
            baseCooldown.Modifications.AddModification(Modification);

            world.GetOrAddComponent<RecalculateCooldownSelfRequest>(abilityEntity);
        }

        public override void RemoveModification(ProtoWorld world,ProtoEntity source, ProtoEntity destinationEntity)
        {
            if (!TryGetBaseCooldown(world, destinationEntity, out var abilityEntity))
                return;

            ref var baseCooldown = ref world.GetComponent<BaseCooldownComponent>(abilityEntity);
            baseCooldown.Modifications.RemoveModification(Modification);

            world.GetOrAddComponent<RecalculateCooldownSelfRequest>(abilityEntity);
        }

        // Сама способность с базой кулдауна или способность владельца с тегами abilityTags.
        // Пустые теги у владельца не находят ничего
        private bool TryGetBaseCooldown(ProtoWorld world, ProtoEntity destination, out ProtoEntity abilityEntity)
        {
            abilityEntity = destination;
            if (world.HasComponent<BaseCooldownComponent>(destination))
                return true;

            abilityEntity = default;
            if (abilityTags.IsEmpty || !world.HasComponent<AbilityMapComponent>(destination))
                return false;

            ref var abilityMap = ref world.GetComponent<AbilityMapComponent>(destination);
            if (!abilityMap.Abilities.IsCreated)
                return false;

            foreach (var packed in abilityMap.Abilities)
            {
                if (!packed.Unpack(world, out var ability)
                    || !world.HasComponent<AbilityTagsComponent>(ability)
                    || !world.HasComponent<BaseCooldownComponent>(ability))
                    continue;

                ref var tags = ref world.GetComponent<AbilityTagsComponent>(ability);
                if (!tags.Tags.HasAll(abilityTags))
                    continue;

                abilityEntity = ability;
                return true;
            }

            return false;
        }
    }
}