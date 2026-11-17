namespace UniGame.Ecs.Proto.Characteristics.Armor.Converters
{
    using System;
    using Base.Components.Requests;
    using Components;
    using Leopotam.EcsProto;
    using UniGame.LeoEcs.Converter.Runtime;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;

    /// <summary>
    /// Даёт сущности плоскую броню: каждый удар по ней ослабляется на это значение.
    /// </summary>
    [Serializable]
    public class ArmorConverter : LeoEcsConverter, ICharacteristicConverter
    {
        public float armor;
        public float maxValue = 1000f;
        public float minValue = 0f;

        public override void Apply(GameObject target, ProtoWorld world, ProtoEntity entity)
        {
            ref var createCharacteristicRequest = ref world.AddComponent<CreateCharacteristicRequest<ArmorComponent>>(entity);
            createCharacteristicRequest.Value = armor;
            createCharacteristicRequest.MaxValue = maxValue;
            createCharacteristicRequest.MinValue = minValue;
            createCharacteristicRequest.Owner = entity.PackEntity(world);

            ref var armorComponent = ref world.AddComponent<ArmorComponent>(entity);
            armorComponent.Value = armor;
        }
    }
}
