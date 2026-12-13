namespace UniGame.Ecs.Proto.Characteristics.Health
{
    using System;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniCore.Runtime.ProfilerTools;
    using UniGame.Ecs.Proto.Characteristics;
    using UniGame.Ecs.Proto.Characteristics.Base;
    using UniGame.Ecs.Proto.Characteristics.Base.Components;
    using UniGame.Ecs.Proto.Characteristics.Health.Components;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Модификация предела здоровья. Процент считается от исходного предела, 40 даёт +40%.
    /// Здоровье при этом сохраняет долю предела. Полный остаётся полным, раненый наполовину остаётся раненым наполовину.
    /// Снятие возвращает прежний предел с той же долей. Пока у получателя нет здоровья, модификация ждёт.
    /// </summary>
    [Serializable]
    public sealed class MaxHealthModificationHandler : ModificationHandler, IDestinationReadyCheck
    {
        public bool IsReady(ProtoWorld world, ProtoEntity owner) =>
            world.HasComponent<CharacteristicComponent<HealthComponent>>(owner) &&
            world.HasComponent<CharacteristicLinkComponent<HealthComponent>>(owner);

        // Модификация всегда меняет предел, флаг в ассете ни на что не влияет
        public override Modification Create() =>
            new Modification(value, isPercent, allowedSummation, true);

        public override void AddModification(ProtoWorld world, ProtoEntity sourceEntity, ProtoEntity destinationEntity)
        {
            if (!IsReady(world, destinationEntity))
            {
                GameLog.LogError("[Characteristics] Max health modification lost, the owner has no health");
                return;
            }

            ref var link = ref world.GetComponent<CharacteristicLinkComponent<HealthComponent>>(destinationEntity);
            if (link.Value.Unpack(world, out var characteristic))
                world.GetOrAddComponent<KeepShareOnMaxChangeComponent>(characteristic);

            ref var request = ref world.AddComponent<AddModificationRequest<HealthComponent>>(world.NewEntity());
            request.ModificationSource = world.PackEntity(sourceEntity);
            request.Target = world.PackEntity(destinationEntity);
            request.Modification = Modification;
        }

        public override void RemoveModification(ProtoWorld world, ProtoEntity sourceEntity, ProtoEntity destinationEntity)
        {
            if (!world.HasComponent<CharacteristicComponent<HealthComponent>>(destinationEntity))
                return;

            ref var request = ref world.AddComponent<RemoveCharacteristicModificationRequest<HealthComponent>>(world.NewEntity());
            request.Source = world.PackEntity(sourceEntity);
            request.Target = world.PackEntity(destinationEntity);
            request.MatchModification = true;
            request.Modification = Modification;
        }
    }
}