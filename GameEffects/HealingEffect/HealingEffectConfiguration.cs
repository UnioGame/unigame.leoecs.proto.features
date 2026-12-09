namespace UniGame.Ecs.Proto.GameEffects.HealingEffect
{
    using System;
    using Components;
    using Effects;
    using Leopotam.EcsProto;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;

    [Serializable]
    public sealed class HealingEffectConfiguration : EffectConfiguration
    {
        [SerializeField]
        [Min(0.0f)]
        public float healingValue;

        // Доля наибольшего здоровья цели, прибавляется к healingValue. 0.1 лечит на 10% от максимума
        [SerializeField]
        [Min(0.0f)]
        public float maxHealthShare;

        protected override void Compose(ProtoWorld world, ProtoEntity effectEntity)
        {
            var healingPool = world.GetPool<HealingEffectComponent>();
            ref var healing = ref healingPool.Add(effectEntity);
            healing.Value = healingValue;
            healing.MaxHealthShare = maxHealthShare;
        }
    }
}