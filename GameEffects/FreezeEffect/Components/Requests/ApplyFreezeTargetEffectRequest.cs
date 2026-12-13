namespace UniGame.Ecs.Proto.GameEffects.FreezeEffect.Components.Requests
{
    using System;
    using Leopotam.EcsProto.QoL;

#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct ApplyFreezeTargetEffectRequest
    {
        public ProtoPackedEntity Source;
        public ProtoPackedEntity Destination;
        public float DumpTime;
        // Эффект заморозки. Пока он жив, конец берётся из его срока, продление стаком тоже
        public ProtoPackedEntity Effect;
    }
}