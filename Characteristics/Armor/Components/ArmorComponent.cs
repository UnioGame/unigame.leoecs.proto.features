namespace UniGame.Ecs.Proto.Characteristics.Armor.Components
{
    using System;

    /// <summary>
    /// Плоская броня: на сколько ослабляется каждый удар по сущности (но не меньше 1 урона).
    /// Значение обновляется из характеристики, поэтому его меняют модификаторы.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct ArmorComponent
    {
        public float Value;
    }
}
