namespace UniGame.Ecs.Proto.Characteristics.AttackDamage
{
    using System;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniCore.Runtime.ProfilerTools;
    using UniGame.Ecs.Proto.Characteristics;
    using UniGame.Ecs.Proto.Characteristics.AttackDamage.Components;
    using UniGame.Ecs.Proto.Characteristics.Base;
    using UniGame.Ecs.Proto.Characteristics.Base.Components;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Модификация урона атаки. Процент считается от сотни, 25 даёт +25%.
    /// Пока у получателя нет характеристики атаки, модификация ждёт.
    /// </summary>
    [Serializable]
    public sealed class AttackDamageModificationHandler : ModificationHandler, IDestinationReadyCheck
    {
        public bool IsReady(ProtoWorld world, ProtoEntity owner) =>
            world.HasComponent<CharacteristicComponent<AttackDamageComponent>>(owner);

        public override void AddModification(ProtoWorld world, ProtoEntity sourceEntity, ProtoEntity destinationEntity)
        {
            if (!IsReady(world, destinationEntity))
            {
                GameLog.LogError("[Characteristics] Attack damage modification lost, the owner has no attack damage");
                return;
            }

            ref var request = ref world.AddComponent<AddModificationRequest<AttackDamageComponent>>(world.NewEntity());
            request.ModificationSource = world.PackEntity(sourceEntity);
            request.Target = world.PackEntity(destinationEntity);
            request.Modification = Modification;
        }

        public override void RemoveModification(ProtoWorld world, ProtoEntity sourceEntity, ProtoEntity destinationEntity)
        {
            if (!world.HasComponent<CharacteristicComponent<AttackDamageComponent>>(destinationEntity))
                return;

            ref var request = ref world.AddComponent<RemoveCharacteristicModificationRequest<AttackDamageComponent>>(world.NewEntity());
            request.Source = world.PackEntity(sourceEntity);
            request.Target = world.PackEntity(destinationEntity);
            request.MatchModification = true;
            request.Modification = Modification;
        }
    }
}