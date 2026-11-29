namespace UniGame.Ecs.Proto.TargetSelection.Components
{
    using System;

    /// <summary>
    /// У цели нет места для новых атакующих. ИИ берёт такую цель, только если других нет.
    /// Тому, у кого место у этой цели уже есть (TargetReservedComponent), отметка не мешает.
    /// Ставит и снимает та фича, которая раздаёт места у целей.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TargetCrowdedComponent
    {
    }
}