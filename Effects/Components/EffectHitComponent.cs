namespace UniGame.Ecs.Proto.Effects.Components
{
    using System;
    using Data;

    /// <summary>
    /// Эффект создан ударом. Контекст Value общий у всех эффектов этого удара.
    /// Кладёт тот, кто создал запрос эффекта, вместе с запросом.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EffectHitComponent
    {
        public HitContext Value;
    }
}