namespace Game.Ecs.Engagement.Components
{
    using System;

    /// <summary>
    /// Приоритет обхода, который был у агента до боя. Возвращаем его, когда юнит выходит из боя.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EngagementSavedPriorityComponent
    {
        public int Value;
    }
}