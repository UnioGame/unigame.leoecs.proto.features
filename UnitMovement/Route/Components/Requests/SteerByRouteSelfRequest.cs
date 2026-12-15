namespace Game.Ecs.Route.Components.Requests
{
    using System;

    /// <summary>
    /// В этом кадре вести юнита по маршруту. Его запрос движения подменяется очередной точкой.
    /// Ставит тот, кто знает, что юнит сейчас идёт к конечной цели маршрута, а не гонится за кем-то.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SteerByRouteSelfRequest
    {
    }
}