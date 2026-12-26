namespace UniGame.Ecs.Proto.GameEffects.DamageEffect.Systems
{
    using System;
    using Characteristics.AttackDamage.Aspects;
    using Components;
    using Effects.Aspects;
    using Effects.Components;
    using Gameplay.CriticalAttackChance.Aspects;
    using Gameplay.Damage.Aspects;
    using LeoEcs.Shared.Extensions;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

    /// <summary>
    /// Эффект «урон от атаки» сработал: бьёт цель на величину AttackDamage того, кто наложил эффект.
    /// Учитывает шанс крита.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class ProcessAttackDamageEffectSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EffectAspect _effectAspect;
        private AttackDamageAspect _attackDamageAspect;
        private CriticalAttackChanceAspect _criticalAttackChanceAspect;
        private DamageAspect _damageAspect;
        
        private ProtoIt _filter = It
            .Chain<EffectComponent>()
            .Inc<ApplyEffectSelfRequest>()
            .Inc<AttackDamageEffectComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var effect = ref _effectAspect.Effect.Get(entity);

                if (!effect.Source.Unpack(_world, out var sourceEntity) ||
                    !_attackDamageAspect.AttackDamage.Has(sourceEntity))
                    continue;

                ref var attackDamage = ref _attackDamageAspect.AttackDamage.Get(sourceEntity);

                var damage = attackDamage.Value;
                var critical = _criticalAttackChanceAspect.CriticalAttackMarker.Has(sourceEntity);

                // Множитель, собранный инструкциями удара, идёт раньше крита, брони и щита
                if (_effectAspect.Hit.Has(entity))
                {
                    ref var hit = ref _effectAspect.Hit.Get(entity);
                    damage *= hit.Value.Multiplier;
                    critical |= hit.Value.Critical;
                }

                var requestEntity = _world.NewEntity();
                ref var request = ref _damageAspect.ApplyDamage.Add(requestEntity);

                request.Source = effect.Source;
                request.Effector = _world.PackEntity(entity);
                request.Destination = effect.Destination;
                request.Hit = _effectAspect.Hit.Has(entity) ? _effectAspect.Hit.Get(entity).Value : null;
                request.Value = damage;
                request.IsCritical = critical;
            }
        }
    }
}