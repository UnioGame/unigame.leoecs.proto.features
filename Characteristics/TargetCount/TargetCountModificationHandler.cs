namespace UniGame.Ecs.Proto.Characteristics.TargetCount
{
    using System;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniCore.Runtime.ProfilerTools;
    using UniGame.Ecs.Proto.Characteristics;
    using UniGame.Ecs.Proto.Characteristics.Base;
    using UniGame.Ecs.Proto.Characteristics.Base.Components;
    using UniGame.Ecs.Proto.Characteristics.TargetCount.Components;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Модификация числа целей способности, 1 даёт ещё одну цель. Получатель это способность.
    /// Число целей есть только у способности с шагом TargetCountBehaviour, у другой модификация теряется.
    /// </summary>
    [Serializable]
    public sealed class TargetCountModificationHandler : ModificationHandler, IDestinationReadyCheck
    {
        // Шаг способности уже поставил число целей, а характеристику ещё не создали, тогда ждём.
        // Без шага ждать нечего, модификация потеряется с ошибкой
        public bool IsReady(ProtoWorld world, ProtoEntity destination) =>
            !world.HasComponent<TargetCountComponent>(destination)
            || world.HasComponent<CharacteristicComponent<TargetCountComponent>>(destination);

        public override void AddModification(ProtoWorld world, ProtoEntity sourceEntity, ProtoEntity destinationEntity)
        {
            if (!world.HasComponent<CharacteristicComponent<TargetCountComponent>>(destinationEntity))
            {
                GameLog.LogError("[Characteristics] Target count modification lost, the ability has no TargetCountBehaviour");
                return;
            }

            ref var request = ref world.AddComponent<AddModificationRequest<TargetCountComponent>>(world.NewEntity());
            request.ModificationSource = world.PackEntity(sourceEntity);
            request.Target = world.PackEntity(destinationEntity);
            request.Modification = Modification;
        }

        public override void RemoveModification(ProtoWorld world, ProtoEntity sourceEntity, ProtoEntity destinationEntity)
        {
            if (!world.HasComponent<CharacteristicComponent<TargetCountComponent>>(destinationEntity))
                return;

            ref var request = ref world.AddComponent<RemoveCharacteristicModificationRequest<TargetCountComponent>>(world.NewEntity());
            request.Source = world.PackEntity(sourceEntity);
            request.Target = world.PackEntity(destinationEntity);
            request.MatchModification = true;
            request.Modification = Modification;
        }
    }
}