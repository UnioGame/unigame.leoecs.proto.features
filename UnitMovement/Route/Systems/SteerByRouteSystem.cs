namespace Game.Ecs.Route.Systems
{
    using System;
    using Aspects;
    using Components;
    using Components.Requests;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Steering.Aspects;
    using Steering.Tools;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

    /// <summary>
    /// Ведёт юнита по маршруту. Предлагает ему идти к следующей точке дороги, со своим сдвигом вбок.
    /// Точка пройдена, когда юнит подошёл к ней или пересёк её линию (биссектрису поворота). Так он
    /// не возвращается к точке, которую обошёл в толкотне. Когда он прошёл последнюю, маршрут снимается,
    /// и юнит идёт туда, куда его ведут остальные.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class SteerByRouteSystem : IProtoRunSystem
    {
        // Подпись для отладки. В логике не используется
        public const string Source = "Route";

        private ProtoWorld _world;
        private RouteAspect _routeAspect;
        private RouteSettings _settings;
        private SteeringAspect _steeringAspect;

        private ProtoIt _filter = It
            .Chain<RouteFollowerComponent>()
            .Inc<SteerByRouteSelfRequest>()
            .Inc<TransformPositionComponent>()
            .End();

        public void Run()
        {
            var sqrReach = _settings.waypointReach * _settings.waypointReach;

            foreach (var entity in _filter)
            {
                ref var follower = ref _routeAspect.Follower.Get(entity);
                if (!follower.Route.Unpack(_world, out var routeEntity) || !_routeAspect.Route.Has(routeEntity))
                {
                    _routeAspect.Follower.Del(entity);
                    continue;
                }

                ref var route = ref _routeAspect.Route.Get(routeEntity);
                ref var position = ref _routeAspect.Position.Get(entity);
                var unit = position.Position;

                var count = route.Points.Length;
                var target = float3.zero;

                while (follower.Index < count)
                {
                    target = route.Points[follower.Index] + route.Side[follower.Index] * follower.Offset;

                    var toUnit = unit - target;
                    toUnit.y = 0f;

                    var passed = math.lengthsq(toUnit) <= sqrReach
                                 || math.dot(toUnit, route.Forward[follower.Index]) >= 0f;
                    if (!passed)
                        break;

                    follower.Index++;
                }

                if (follower.Index >= count)
                {
                    _routeAspect.Follower.Del(entity);
                    continue;
                }

                SteeringTools.Propose(_steeringAspect, entity, _settings.steeringPriority, Source, target);
            }
        }
    }
}