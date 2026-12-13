namespace UniGame.Ecs.Proto.Characteristics.TargetCount
{
    using System;
    using Components;
    using Cysharp.Threading.Tasks;
    using Feature;
    using Leopotam.EcsProto;
    using Systems;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;

    /// <summary>
    /// Число целей способности. Характеристику создаёт шаг способности TargetCountBehaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "ECS Proto/Features/Characteristics/Target Count Feature")]
    public sealed class TargetCountFeature : CharacteristicFeature<TargetCountEcsFeature, TargetCountComponent>
    {
    }

    /// <summary>
    /// Системы характеристики числа целей.
    /// </summary>
    [Serializable]
    public sealed class TargetCountEcsFeature : CharacteristicEcsFeature<TargetCountComponent>
    {
        protected override UniTask OnCharacteristicInitializeAsync(IProtoSystems ecsSystems)
        {
            ecsSystems.Add(new UpdateTargetCountSystem());
            return UniTask.CompletedTask;
        }
    }
}