namespace Game.Ecs.Engagement.Components
{
    using System;

    /// <summary>
    /// Радиусы агента в бою и на ходу. С местом у цели и в бою тело меньше, и вокруг цели встаёт больше атакующих.
    /// На ходу тело больше, и юниты держат дистанцию друг от друга. Модели шире боевого тела, поэтому в бою
    /// они чуть заходят друг в друга.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct CombatRadiusComponent
    {
        // Радиус в бою. По нему же места вокруг юнита и место, на которое он встаёт сам
        public float Value;

        // Радиус на ходу, какой был у агента в префабе
        public float Walk;
    }
}