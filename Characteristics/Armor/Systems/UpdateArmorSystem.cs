namespace UniGame.Ecs.Proto.Characteristics.Armor.Systems
{
    using System;
    using Aspects;
    using Base.Components;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

    /// <summary>
    /// Характеристика брони изменилась (модификатор, уровень): переносит новое значение в ArmorComponent.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class UpdateArmorSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private ArmorAspect _aspect;

        private ProtoIt _filter = It
            .Chain<CharacteristicChangedComponent<ArmorComponent>>()
            .Inc<CharacteristicComponent<ArmorComponent>>()
            .Inc<ArmorComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var characteristicComponent = ref _aspect.Characteristic.Get(entity);
                ref var armorComponent = ref _aspect.Armor.Get(entity);
                armorComponent.Value = characteristicComponent.Value;
            }
        }
    }
}
