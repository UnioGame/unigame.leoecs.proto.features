namespace Game.Ecs.Engagement.Components
{
    using System;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// Атакующий занял место номер Index в слое Layer вокруг цели. Offset задаёт место относительно центра цели.
    /// Кольцо не крутится вслед за целью, а ездит вместе с ней.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SpotClaimComponent
    {
        public ProtoPackedEntity Target;
        public int Layer;
        public int Index;
        public float3 Offset;

        // Цель уже шла на место у этого атакующего, когда он занял место у неё. Тогда он стоит и ждёт её.
        // Если бы шли оба, каждый шёл бы к месту, которое едет вместе с другим, и пара уезжала бы далеко.
        public bool WaitsForTarget;
    }
}