namespace UniGame.Ecs.Proto.Characteristics.Base
{
    using System;
    using Leopotam.EcsProto.QoL;


#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;
#endif
    
    /// <summary>
    /// Remove modification of parameter
    /// </summary>
    [Serializable]
#if ENABLE_IL2CPP
    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    public struct RemoveCharacteristicModificationRequest<TCharacteristic>
    {
        public ProtoPackedEntity Source;
        public ProtoPackedEntity Target;
        // Снять только такую модификацию источника. Иначе снимаются все его модификации характеристики
        public bool MatchModification;
        public Modification Modification;
    }
}