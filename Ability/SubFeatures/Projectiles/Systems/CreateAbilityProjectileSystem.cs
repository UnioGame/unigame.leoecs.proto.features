namespace UniGame.Ecs.Proto.Ability.SubFeatures.Projectiles.Systems
{
    using System;
    using Ability.Aspects;
    using Aspects;
    using Components;
    using Effects;
    using Effects.Aspects;
    using FakeTimeline.Aspects;
    using FakeTimeline.Components.Requests;
    using UniGame.Proto.Ownership;
    using GameResources.Aspects;
    using LeoEcs.Bootstrap;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;
    using UniGame.Core.Runtime;
    using Unity.Mathematics;

    /// <summary>
    /// Шаг способности «снаряд». Спавнит по снаряду на каждую цель применения и запускает его к ней.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class CreateAbilityProjectileSystem : IProtoRunSystem
    {
        private GameResourceAspect _gameSpawnAspect;
        private ProjectileAbilityAspect _projectileAbilityAspect;
        private UnityAspect _unityAspect;
        private TimerAspect _timerAspect;
        private AbilityAspect _abilityAspect;
        private OwnershipAspect _ownershipAspect;
        private EffectAspect _effectAspect;
        private TimelineAspect _timelineAspect;
        
        private ProtoWorld _world;
        
        private ProtoIt _projectileAbilityFilter = It
            .Chain<ProjectileAbilityComponent>()
            .Inc<ExecuteTimelinePlayableRequest>()
            .End();
        
        public void Run()
        {
            foreach (var playableEntity in _projectileAbilityFilter)
            {
                ref var projectileAbilityComponent = ref _projectileAbilityAspect.ProjectileAbility.Get(playableEntity);
                ref var executeComponent = ref _timelineAspect.TimelineExecute.Get(playableEntity);
                if (!executeComponent.TimelineContextEntity.Unpack(_world, out var contextEntity))
                {
                    continue;
                }

                ref var abilityContextComponent = ref _abilityAspect.AbilityContext.Get(contextEntity);
                if (!abilityContextComponent.abilityOwner.Unpack(_world, out var sourceEntity))
                    continue;

                var spawnPositionType = projectileAbilityComponent.spawnPositionType;
                var projectileSpawnTransform = sourceEntity.GetViewInstance(_world, spawnPositionType);
                var projectileSpawnPosition = (float3)projectileSpawnTransform.position;

                // Префаб снаряда держит способность, а не сам снаряд. Иначе каждый снаряд грузил бы префаб заново
                // и отпускал его через duration, а снаряд, умерший раньше загрузки, так и не появился бы
                var resourceLifeTime = abilityContextComponent.abilityEntity.Unpack(_world, out var abilityEntity)
                    ? _ownershipAspect.LifeTime.GetOrAdd(abilityEntity).LifeTime
                    : null;

                var targetCount = abilityContextComponent.TargetCount();
                for (var i = 0; i < targetCount; i++)
                {
                    if (!abilityContextComponent.GetTarget(i).Unpack(_world, out var targetEntity))
                        continue;

                    var targetTransform = targetEntity.GetViewInstance(_world, projectileAbilityComponent.targetPositionType);
                    Launch(ref projectileAbilityComponent, projectileSpawnPosition, targetTransform.position, resourceLifeTime);
                }
            }
        }

        private void Launch(ref ProjectileAbilityComponent projectile, float3 from, float3 to, ILifeTime resourceLifeTime)
        {
            var lifetime = projectile.duration;
            var projectileEntity = _gameSpawnAspect.Spawn(default, projectile.assetGuid, from,
                resourceLifeTime: resourceLifeTime);
            _projectileAbilityAspect.Projectile.Add(projectileEntity);

            ref var cooldownComponent = ref _timerAspect.Cooldown.Add(projectileEntity);
            cooldownComponent.Value = lifetime;
            _timerAspect.Restart.Add(projectileEntity);

            ref var linearMovementComponent = ref _projectileAbilityAspect.LinearMovement.Add(projectileEntity);
            linearMovementComponent.velocity = (to - from) / lifetime;
        }
    }
}