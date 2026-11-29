namespace UniGame.Ecs.Proto.TargetSelection.Components
{
    using System;

    /// <summary>
    /// Цель сейчас не видна. Поиск целей её пропускает, поэтому ИИ не идёт к ней и не бьёт её.
    /// Кто и почему её скрыл (темнота, невидимость, туман), поиск не знает. Отметку ставит и снимает
    /// та фича, которая за это отвечает.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TargetHiddenComponent
    {
    }
}