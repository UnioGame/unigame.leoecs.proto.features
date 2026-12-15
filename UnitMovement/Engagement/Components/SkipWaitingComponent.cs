namespace Game.Ecs.Engagement.Components
{
    using System;

    /// <summary>
    /// Юнит не ждёт места у цели. Свободного места нет, и он идёт дальше по своим делам,
    /// а место займёт, если оно освободится, пока цель рядом.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SkipWaitingComponent
    {
    }
}