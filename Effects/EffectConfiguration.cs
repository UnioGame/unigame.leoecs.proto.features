namespace UniGame.Ecs.Proto.Effects
{
    using System;
    using Components;
    using Data;
    using Game.Code.Configuration.Runtime.Effects;
    using Game.Code.Configuration.Runtime.Effects.Abstract;
    using Game.Ecs.Time.Service;
    using Leopotam.EcsProto;
    using Tags.Data;

    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;
    using UnityEngine.AddressableAssets;

#if ODIN_INSPECTOR
    using Sirenix.OdinInspector;
#endif
    
    [Serializable]
    public abstract class EffectConfiguration : IEffectConfiguration
    {
        private const string SpawnParentKey = "spawn parent";
        
#if ODIN_INSPECTOR
        [OnValueChanged("CheckViewLiveTime", InvokeOnInitialize = true)]
#endif
        [Min(-1.0f)]
        [SerializeField]
        public float duration;
        
        [Min(-1.0f)]
        [SerializeField]
        public float periodicity = -1.0f;
        
        [Min(0f)]
        [SerializeField]
        public float delay;
        
        [SerializeField]
        public TargetType targetType = TargetType.Target;
        
        public AssetReferenceGameObject view;
        
#if ODIN_INSPECTOR
        [OnValueChanged("CheckViewLiveTime")]
#endif
        public bool trimToDuration;
        
        
        private void CheckViewLiveTime()
        {
            if (!trimToDuration) return;
            viewLifeTime = duration;
        }
        
#if ODIN_INSPECTOR
        [HideIf("trimToDuration")]
#endif
        [Min(-1.0f)]
        [SerializeField]
        public float viewLifeTime;

#if ODIN_INSPECTOR
        [TitleGroup(SpawnParentKey)]
#endif
        public bool spawnAtRoot;
        
#if ODIN_INSPECTOR
        [TitleGroup(SpawnParentKey)]
        [HideIf(nameof(spawnAtRoot))]
#endif
        [SerializeField]
        public ViewInstanceType viewInstanceType = ViewInstanceType.Body;

#if ODIN_INSPECTOR
        [TitleGroup(SpawnParentKey)]
        [ShowIf(nameof(spawnAtRoot))]
#endif
        public EffectRootId effectRoot;
        
        
        [Tooltip("Если true, то визуал эффекта привязывается к источнику. " +
                 "Т.е. то, что создало эффект. Умрёт источник - умрёт и эффект. Если не истекло время жизни.\n" +
                 "Если false, то визуал эффекта привязывается к цели. " +
                 "Т.е. тому, на кого наложили эффект. Умрёт цель - умрёт и эффект. Если не истекло время жизни.")]
        public bool attachToSource;

        [Tooltip("Визуал в мире. Появляется в точке цели при наложении эффекта, но не цепляется к ней, " +
                 "не ходит за ней и не масштабируется по её размеру. Живёт viewLifeTime и принадлежит источнику, " +
                 "поэтому смерть цели его не убирает, даже если эффект мгновенный. Подходит для вспышек и ударов по месту.")]
        public bool viewInWorld;

        // Теги, которые цель носит, пока эффект жив
        [TagIdMask]
        public TagId grantedTags;

        // Что делать, если на цели уже живёт эффект этого конфига
        public EffectStacking stacking;

        // Потолок слоёв у стака Layers. Ноль значит без потолка
        [Min(0)]
        public int maxLayers;

        public TargetType TargetType => targetType;

        public void ComposeEntity(ProtoWorld world, ProtoEntity effectEntity)
        {
            if (ComposeTiming(world, effectEntity))
                ComposeBody(world, effectEntity);
        }

        public bool ComposeTiming(ProtoWorld world, ProtoEntity effectEntity)
        {
            if (delay > 0f && !world.HasComponent<DelayedEffectComponent>(effectEntity))
            {
                ref var delayed = ref world.AddComponent<DelayedEffectComponent>(effectEntity);
                delayed.Delay = delay;
                delayed.LastApplyingTime = GameTime.Time;
                delayed.Configuration = this;
                return false;
            }
            
            ref var durationComponent = ref world.AddComponent<EffectDurationComponent>(effectEntity);
            durationComponent.Duration = world.HasComponent<EffectDurationOverrideComponent>(effectEntity)
                ? world.GetComponent<EffectDurationOverrideComponent>(effectEntity).Duration
                : this.duration;
            durationComponent.CreatingTime = Time.time;

            if (stacking != EffectStacking.None)
                world.AddComponent<EffectStackComponent>(effectEntity).Key = this;

            if (stacking == EffectStacking.Layers)
            {
                ref var layers = ref world.GetOrAddComponent<EffectLayersComponent>(effectEntity);
                layers.Max = maxLayers;
                layers.Count = EffectStackTools.AddLayers(0, layers.Count, maxLayers);
            }

            return true;
        }

        public void ComposeBody(ProtoWorld world, ProtoEntity effectEntity)
        {
            ref var periodicityComponent = ref world.AddComponent<EffectPeriodicityComponent>(effectEntity);
            periodicityComponent.Periodicity = this.periodicity;

            if (!grantedTags.IsEmpty)
                world.AddComponent<EffectTagsComponent>(effectEntity).Value = grantedTags;
            
            var isValidEffectView = view != null && view.RuntimeKeyIsValid();
            if (isValidEffectView)
            {
                ref var effectViewComponent = ref world.AddComponent<EffectViewDataComponent>(effectEntity);
                effectViewComponent.View = view;
                effectViewComponent.LifeTime = viewLifeTime;
                effectViewComponent.ViewInstanceType = viewInstanceType;
                effectViewComponent.AttachToSource = attachToSource;
                effectViewComponent.InWorld = viewInWorld;
                effectViewComponent.UseEffectRoot = spawnAtRoot;
                effectViewComponent.EffectRoot = effectRoot;
            }

            if (spawnAtRoot)
            {
                ref var rootTargetComponent = ref world.AddComponent<EffectRootIdComponent>(effectEntity);
                rootTargetComponent.Value = effectRoot;
            }

            Compose(world, effectEntity);
        }

        protected abstract void Compose(ProtoWorld world, ProtoEntity effectEntity);
    }
}