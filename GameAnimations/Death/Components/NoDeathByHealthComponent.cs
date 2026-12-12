namespace UniGame.Ecs.Proto.Core.Death.Components
{
    using System;

    /// <summary>
    /// Здоровье упало до нуля, а сущность не умирает. Death не ставит ей PrepareToDeath.
    /// Что делать с нулём здоровья (нокаут, неуязвимость), решает фича, которая повесила отметку.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct NoDeathByHealthComponent
    {
    }
}