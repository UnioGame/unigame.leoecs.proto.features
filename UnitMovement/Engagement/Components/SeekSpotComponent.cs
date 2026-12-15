namespace Game.Ecs.Engagement.Components
{
    using System;

    /// <summary>
    /// Юнит без места не стоит в очереди, а обходит цель. Идёт по кругу ожидания на шаг, стоит, идёт дальше,
    /// пока не освободится место. Метку ставит игра, фича не знает, кому можно ходить вокруг цели.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SeekSpotComponent
    {
    }
}