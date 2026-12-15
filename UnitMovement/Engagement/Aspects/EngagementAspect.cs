namespace Game.Ecs.Engagement.Aspects
{
    using System;
    using Components;
    using Components.Requests;
    using Core.Components;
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
    public class EngagementAspect : EcsAspect
    {
        public ProtoPool<EngagedComponent> Engaged;
        public ProtoPool<EngagementSavedPriorityComponent> SavedPriority;
        public ProtoPool<SpotRingComponent> SpotRing;
        public ProtoPool<SpotRingFullComponent> SpotRingFull;
        public ProtoPool<SpotClaimComponent> SpotClaim;
        public ProtoPool<WaitingForSpotComponent> Waiting;
        public ProtoPool<SkipWaitingComponent> SkipWaiting;
        public ProtoPool<SeekSpotComponent> Seek;
        public ProtoPool<SeekingSpotComponent> Seeking;
        public ProtoPool<CombatRadiusComponent> CombatRadius;

        public ProtoPool<NavMeshAgentComponent> Agent;
        public ProtoPool<TransformPositionComponent> Position;
        public ProtoPool<PrepareToDeathComponent> PrepareToDeath;

        // Requests
        public ProtoPool<EngageSelfRequest> Engage;
        public ProtoPool<RotateToPointSelfRequest> RotateToPoint;
    }
}