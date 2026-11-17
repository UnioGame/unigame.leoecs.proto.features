namespace UniGame.Ecs.Proto.Characteristics.Armor
{
    using System;
    using Base;
    using Components;
    using Cysharp.Threading.Tasks;
    using Feature;
    using LeoEcs.Shared.Extensions;
    using Leopotam.EcsProto;
    using Systems;
    using UnityEngine;

    /// <summary>
    /// Характеристика «плоская броня»: каждый удар по сущности ослабляется на её значение
    /// (сам урон срезает DamageArmorFeature в Damage). Как характеристика поддерживает модификаторы.
    /// </summary>
    [CreateAssetMenu(menuName = "ECS Proto/Features/Characteristics/Armor Feature")]
    public class ArmorFeature : CharacteristicFeature<ArmorEcsFeature, ArmorComponent>
    {
    }

    [Serializable]
    public sealed class ArmorEcsFeature : CharacteristicEcsFeature<ArmorComponent>
    {
        protected override UniTask OnCharacteristicInitializeAsync(IProtoSystems ecsSystems)
        {
            // update armor value from the characteristic
            ecsSystems.Add(new UpdateArmorSystem());
            return UniTask.CompletedTask;
        }
    }
}
