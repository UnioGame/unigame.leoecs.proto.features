namespace Game.Ecs.Route.Systems
{
    using System;
    using Aspects;
    using Components;
    using Components.Requests;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Tools;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Ставит юнита на ближайший маршрут. Ищет ближайший к нему участок и ведёт к его концу.
    /// Так встаёт на дорогу и тот, кто вышел у её начала, и тот, кто появился посреди неё.
    /// Сдвиг поперёк дороги юнит получает случайный, в пределах полосы маршрута.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class FollowRouteSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private RouteAspect _routeAspect;

        private ProtoIt _filter = It
            .Chain<FollowRouteSelfRequest>()
            .Inc<TransformComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        private ProtoIt _routes = It
            .Chain<RouteComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var position = ref _routeAspect.Position.Get(entity);

                var bestDistance = float.MaxValue;
                var bestIndex = -1;
                var bestRoute = default(ProtoEntity);

                foreach (var routeEntity in _routes)
                {
                    ref var route = ref _routeAspect.Route.Get(routeEntity);
                    var index = RouteTools.NearestWaypoint(ref route, position.Position, out var distance);
                    if (index < 0 || distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    bestIndex = index;
                    bestRoute = routeEntity;
                }

                if (bestIndex < 0)
                    continue;

                ref var bestRouteData = ref _routeAspect.Route.Get(bestRoute);
                ref var follower = ref _routeAspect.Follower.GetOrAdd(entity);
                follower.Route = _world.PackEntity(bestRoute);
                follower.Index = bestIndex;
                follower.Offset = UnityEngine.Random.Range(-1f, 1f) * bestRouteData.LaneHalfWidth;
                _routeAspect.Follow.Del(entity);
            }
        }
    }
}