namespace UniGame.Ecs.Proto.GameAi.MoveToTarget.Components
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// Враг, к которому юнит шёл в прошлый раз. По нему ИИ понимает, что юнит уже идёт к кому-то,
    /// и не бросает его ради соседа, который оказался чуть ближе.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct MoveTargetHoldComponent
    {
        public ProtoPackedEntity Target;

        /// <summary>
        /// У прежней цели сейчас нет места для этого юнита.
        /// </summary>
        public bool Crowded;

        /// <summary>
        /// Время игры, когда у прежней цели не стало места для юнита.
        /// </summary>
        public float CrowdedSince;
    }
}