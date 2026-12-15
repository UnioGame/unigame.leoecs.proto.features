namespace Game.Ecs.Engagement.Components
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// Юнит в бою. Стоит на месте, смотрит на цель и не уходит, пока цель жива и в пределах дальности.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EngagedComponent
    {
        public ProtoPackedEntity Target;
        public float Reach;
    }
}