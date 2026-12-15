namespace Game.Ecs.Steering.Components
{
    using System;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// Какое предложение юнит выполнял в прошлом кадре. Поля те же, что у SteeringProposalSelfRequest.
    /// Если за кадр никто ничего не предложил, компонент снимается.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SteeringComponent
    {
        public string Source;
        public int Priority;
        public bool Stop;
        public float3 Point;
        public ProtoPackedEntity Target;
        public int Count;
    }
}