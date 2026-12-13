namespace UniGame.Ecs.Proto.Characteristics.TargetCount.Components
{
    using System;

    /// <summary>
    /// Сколько целей бьёт одно применение способности. Лежит на сущности способности, значение целое.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TargetCountComponent
    {
        public int Value;
    }
}