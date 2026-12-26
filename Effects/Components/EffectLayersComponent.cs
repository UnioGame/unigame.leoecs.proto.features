namespace UniGame.Ecs.Proto.Effects.Components
{
    using System;

    /// <summary>
    /// Слои эффекта со стаком Layers. На живом эффекте это слои на цели, на запросе эффекта слои одного наложения.
    /// На запросе компонента нет, тогда наложение даёт один слой.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EffectLayersComponent
    {
        public int Count;

        // Потолок из конфига эффекта, ноль значит без потолка
        public int Max;
    }
}