namespace UniGame.Ecs.Proto.GameAi.MoveToTarget.Components
{
    using System;
    using System.Collections.Generic;
    using Game.Code.Configuration.Runtime.Effects.Abstract;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// ИИ решил, что в этом кадре юнит идёт. Здесь записано, куда он идёт и к кому.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct MoveToTargetActionComponent
    {
        /// <summary>
        /// Куда идти.
        /// </summary>
        public float3 Position;

        /// <summary>
        /// К кому юнит идёт: к врагу или к точке интереса. Если он идёт просто в точку, поле пустое.
        /// </summary>
        public ProtoPackedEntity Target;

        /// <summary>
        /// Эффекты, которые висят на юните, пока он идёт.
        /// </summary>
        public List<IEffectConfiguration> Effects;
    }
}
