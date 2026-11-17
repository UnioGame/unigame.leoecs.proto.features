namespace UniGame.Ecs.Proto.Characteristics.Armor.Aspects
{
    using System;
    using Base.Aspects;
    using Base.Components;
    using Components;
    using Leopotam.EcsProto;

    /// <summary>
    /// Пулы плоской брони: характеристика и текущее значение.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public class ArmorAspect : GameCharacteristicAspect<ArmorComponent>
    {
        // characteristic marker
        public ProtoPool<CharacteristicComponent<ArmorComponent>> Characteristic;
        // current armor value
        public ProtoPool<ArmorComponent> Armor;
    }
}
