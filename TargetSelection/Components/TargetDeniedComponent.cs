namespace UniGame.Ecs.Proto.TargetSelection.Components
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// У этой цели нет места для юнита, хотя для других место может быть. Для него цель занята,
    /// как с TargetCrowdedComponent. Например, свободное место у цели есть, но дойти до него можно только сквозь толпу.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TargetDeniedComponent
    {
        public ProtoPackedEntity Target;
    }
}