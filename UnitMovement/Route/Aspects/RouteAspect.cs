namespace Game.Ecs.Route.Aspects
{
    using System;
    using Components;
    using Components.Requests;
    using Leopotam.EcsProto;
    using UniGame.Ecs.Proto.Movement.Components;
    using UniGame.LeoEcs.Bootstrap;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;

#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class RouteAspect : EcsAspect
    {
        public ProtoPool<RouteComponent> Route;
        public ProtoPool<RouteFollowerComponent> Follower;

        public ProtoPool<TransformPositionComponent> Position;

        // Requests
        public ProtoPool<FollowRouteSelfRequest> Follow;
        public ProtoPool<SteerByRouteSelfRequest> Steer;
    }
}