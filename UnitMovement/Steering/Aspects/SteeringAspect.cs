namespace Game.Ecs.Steering.Aspects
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
    public class SteeringAspect : EcsAspect
    {
        public ProtoPool<SteeringComponent> Steering;
        public ProtoPool<RequestedMovementComponent> Requested;
        public ProtoPool<SteeringBoundsComponent> Bounds;
        public ProtoPool<TransformPositionComponent> Position;

        // Requests
        public ProtoPool<SteeringProposalSelfRequest> Proposal;
        public ProtoPool<MovementPointSelfRequest> MovementPoint;
        public ProtoPool<MovementStopSelfRequest> MovementStop;
    }
}