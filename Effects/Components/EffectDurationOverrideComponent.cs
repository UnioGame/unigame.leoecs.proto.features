namespace UniGame.Ecs.Proto.Effects.Components
{
    using System;

    /// <summary>
    /// Срок этого наложения вместо срока из конфига. Кладёт тот, кто создал запрос эффекта, до сборки эффекта.
    /// Так один конфиг живёт разное время от разных ударов и остаётся одним ключом стака.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EffectDurationOverrideComponent
    {
        public float Duration;
    }
}