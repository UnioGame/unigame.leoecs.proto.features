namespace UniGame.Ecs.Proto.Characteristics.TargetCount.Systems
{
    using System;
    using Aspects;
    using Base.Components;
    using Components;
    using LeoEcs.Bootstrap.Runtime.Attributes;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UnityEngine;

    /// <summary>
    /// Переносит изменённую характеристику в число целей. Дробное значение округляется, целей не меньше одной.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class UpdateTargetCountSystem : IProtoRunSystem
    {
        private TargetCountAspect _aspect;

        private ProtoIt _filter = It
            .Chain<CharacteristicChangedComponent<TargetCountComponent>>()
            .Inc<CharacteristicComponent<TargetCountComponent>>()
            .Inc<TargetCountComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var characteristic = ref _aspect.TargetCountCharacteristic.Get(entity);
                ref var targetCount = ref _aspect.TargetCount.Get(entity);
                targetCount.Value = Mathf.Max(1, Mathf.RoundToInt(characteristic.Value));
            }
        }
    }
}