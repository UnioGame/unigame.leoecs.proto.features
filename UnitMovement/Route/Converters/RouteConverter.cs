namespace Game.Ecs.Route.Converters
{
    using System;
    using Components;
    using Leopotam.EcsProto;
    using Tools;
    using UniGame.LeoEcs.Converter.Runtime;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;
    using UnityEngine;

    /// <summary>
    /// Делает объект маршрутом. Точки это дочерние объекты по порядку. Их ставят на ось дороги в начало,
    /// в каждый поворот и в конец. Юниты идут от точки к точке, каждый со своим сдвигом поперёк дороги.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public class RouteConverter : GameObjectConverter
    {
        // На сколько метров от оси юнит может уйти в сторону. Дорога минус радиус агента, пополам.
        [SerializeField]
        private float laneHalfWidth = 1f;

        protected override void OnApply(GameObject target, ProtoWorld world, ProtoEntity entity)
        {
            var root = target.transform;
            var count = root.childCount;

            ref var route = ref world.AddComponent<RouteComponent>(entity);
            route.LaneHalfWidth = laneHalfWidth;
            route.Points = new float3[count];
            route.Forward = new float3[count];
            route.Side = new float3[count];

            for (var i = 0; i < count; i++)
                route.Points[i] = root.GetChild(i).position;

            RouteTools.BuildFrames(route.Points, route.Forward, route.Side);
        }
    }
}