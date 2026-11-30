namespace UniGame.Ecs.Proto.GameAi.ActivateAbility.Components
{
    using System;

    /// <summary>
    /// ИИ выбирает цель способности как обычно, но не применяет её, пока компонент висит. Так другие
    /// системы держат удар, пока юнит не готов, например ещё не встал на место у цели.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct AbilityActivationHeldComponent
    {

    }
}