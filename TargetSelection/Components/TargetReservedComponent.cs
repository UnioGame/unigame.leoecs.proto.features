namespace UniGame.Ecs.Proto.TargetSelection.Components
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// У юнита есть место у этой цели. Для него цель не занята, даже если на ней TargetCrowdedComponent.
    /// Иначе юнит, заняв последнее место, сам бы ушёл к другой цели.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TargetReservedComponent
    {
        public ProtoPackedEntity Target;
    }
}