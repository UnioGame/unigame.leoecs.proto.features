namespace UniGame.Ecs.Proto.Characteristics.TargetCount.Aspects
{
    using System;
    using Base.Aspects;
    using Base.Components;
    using Components;
    using Leopotam.EcsProto;

    /// <summary>
    /// Характеристика числа целей способности.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public sealed class TargetCountAspect : GameCharacteristicAspect<TargetCountComponent>
    {
        public ProtoPool<TargetCountComponent> TargetCount;
        public ProtoPool<CharacteristicComponent<TargetCountComponent>> TargetCountCharacteristic;
    }
}