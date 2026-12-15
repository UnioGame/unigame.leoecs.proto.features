namespace Game.Ecs.Route.Components
{
    using System;
    using Unity.Mathematics;

    /// <summary>
    /// Точки маршрута по оси дороги и половина ширины полосы, в которой идут юниты.
    /// Для каждой точки заранее посчитано «вперёд» (биссектриса поворота, пересёк её, и точка пройдена).
    /// «Вбок» посчитано такой длины, что сдвиг на 1 держит юнита в метре от оси и на прямой, и на повороте.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct RouteComponent
    {
        public float3[] Points;
        public float3[] Forward;
        public float3[] Side;
        public float LaneHalfWidth;
    }
}