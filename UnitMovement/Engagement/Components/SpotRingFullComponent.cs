namespace Game.Ecs.Engagement.Components
{
    using System;

    /// <summary>
    /// В кольце цели не осталось места, на которое мог бы встать новый атакующий.
    /// Каждый кадр ставит и снимает MarkFullRingsSystem.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SpotRingFullComponent
    {
    }
}