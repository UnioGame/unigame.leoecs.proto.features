namespace UniGame.Ecs.Proto.Effects.Systems
{
    using System;
    using Aspects;
    using Components;
    using Cysharp.Threading.Tasks;
    using UniGame.Proto.Ownership;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.AddressableTools.Runtime;
    using UniGame.Core.Runtime;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;
    using Runtime.ObjectPool.Extensions;
    using UnityEngine;
    using UnityEngine.AddressableAssets;

    /// <summary>
    /// Показывает визуал эффекта при срабатывании: спавнит префаб, подгоняет его под размер цели и задаёт
    /// время показа.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class ShowEffectViewSystem : IProtoInitSystem, IProtoRunSystem
    {
        private ProtoWorld _world;
        
        private EffectAspect _effectAspect;
        private EffectViewAspect _effectViewAspect;
        private OwnershipAspect _ownershipAspect;
        
        private EffectViewResult[] _effectViewResults = new EffectViewResult[EcsEffectsConfiguration.MAX_EFFECTS_COUNT];
        private int _counter = 0;
        private ILifeTime _lifeTime;
        
        private ProtoItExc _filter = It
            .Chain<EffectAppliedSelfEvent>()
            .Inc<EffectComponent>()
            .Inc<EffectViewDataComponent>()
            .Inc<EffectDurationComponent>()
            .Exc<EffectShowCompleteComponent>()
            .End();
        
        public void Init(IProtoSystems systems)
        {
            _world = systems.GetWorld();
            _lifeTime = _world.GetWorldLifeTime();
        }
        
        public void Run()
        {
            foreach (var entity in _filter)
            {
                if(_counter >= EcsEffectsConfiguration.MAX_EFFECTS_COUNT)
                    break;
                
                ref var effect = ref _effectAspect.Effect.Get(entity);
                
                if(!effect.Destination.Unpack(_world, out var destinationEntity) || 
                   !_effectAspect.Avatar.Has(destinationEntity))
                    continue;

                ref var avatarComponent = ref _effectAspect.Avatar.Get(destinationEntity);
                ref var viewDataComponent = ref _effectAspect.ViewData.Get(entity);
                ref var durationComponent = ref _effectAspect.Duration.Get(entity);
                
                var effectViewDuration = viewDataComponent.LifeTime < 0.0f
                    ? durationComponent.Duration
                    : viewDataComponent.LifeTime;
                
                var size = avatarComponent.Bounds.Radius * 2.0f;
                var packedEntity = _world.PackEntity(entity);

                if (viewDataComponent.View == null ||
                    !viewDataComponent.View.RuntimeKeyIsValid())
                    continue;

                // Мгновенный эффект умирает раньше, чем догрузится визуал. Визуалу в мире точку и хозяина
                // запоминаем сейчас, а эффект помечаем показанным, чтобы повторное применение не дало второй
                if (viewDataComponent.InWorld)
                {
                    if (!_effectAspect.Parent.Has(entity) || _effectAspect.Parent.Get(entity).Value == null)
                        continue;

                    _effectAspect.ShowComplete.GetOrAddComponent(entity);
                    CreateEffectView(packedEntity, viewDataComponent.View, effectViewDuration, size,
                            true, _effectAspect.Parent.Get(entity).Value.position, effect.Source)
                        .Forget();
                    continue;
                }

                CreateEffectView(packedEntity, viewDataComponent.View, effectViewDuration, size,
                        false, default, default)
                    .Forget();
            }
            
            for (var i = 0; i < _counter; i++)
            {
                ref var effectViewResult = ref _effectViewResults[i];
                if (effectViewResult.InWorld)
                {
                    SpawnInWorld(ref effectViewResult);
                    continue;
                }

                ref var sourceEntity = ref effectViewResult.Source;
                if(!sourceEntity.Unpack(_world,out var entity)) continue;
                
                _effectAspect.ShowComplete.GetOrAddComponent(entity);
                ref var parentComponent = ref _effectAspect.Parent.Get(entity);
                var parentTransform = parentComponent.Value;
                
                if(effectViewResult.View == null || parentTransform == null) continue;
                
                ref var viewDataComponent = ref _effectAspect.ViewData.Get(entity);
                ref var effect = ref _effectAspect.Effect.Get(entity);
                
                var effectEntity = _world.NewEntity();
                _effectAspect.Parent.Copy(entity,effectEntity);
                var targetPackEntity =  viewDataComponent.AttachToSource 
                    ? effect.Source 
                    : effect.Destination;
                
                targetPackEntity.AddChild(effectEntity, _world);
                
                var size = effectViewResult.Size <= 0 ? 1 : effectViewResult.Size;
                var untilEffectEnds = viewDataComponent.LifeTime < 0.0f;
                // Визуал «пока жив эффект» убирают вместе с эффектом. Срок ему не ставим, стак может эффект продлить
                var deathTime = untilEffectEnds
                    ? float.MaxValue
                    : Time.time + effectViewResult.Duration;
                
                var viewInstance = effectViewResult.View.Spawn(parentTransform);
                viewInstance.transform.localScale = new Vector3(size, size, size);
                viewInstance.transform.localPosition = Vector3.zero;
                viewInstance.SetActive(true);
                
                ref var effectView = ref _effectViewAspect.View.Add(effectEntity);
                effectView.ViewInstance = viewInstance;
                effectView.DeadTime = deathTime;
                effectView.Effect = sourceEntity;
                effectView.UntilEffectEnds = untilEffectEnds;
            }

            _counter = 0;
        }

        // Визуал в мире стоит в запомненной точке, не цепляется к цели и не меряется по ней.
        // Хозяин у него источник эффекта, а если источника уже нет, визуал уберёт только срок жизни
        private void SpawnInWorld(ref EffectViewResult result)
        {
            if (result.View == null)
                return;

            var viewEntity = _world.NewEntity();
            if (result.Owner.Unpack(_world, out _))
                result.Owner.AddChild(viewEntity, _world);

            var untilEffectEnds = result.Duration < 0.0f;
            var viewInstance = result.View.Spawn(result.Position);
            viewInstance.SetActive(true);

            ref var effectView = ref _effectViewAspect.View.Add(viewEntity);
            effectView.ViewInstance = viewInstance;
            effectView.DeadTime = untilEffectEnds ? float.MaxValue : Time.time + result.Duration;
            effectView.Effect = result.Source;
            effectView.UntilEffectEnds = untilEffectEnds;
        }

        private async UniTask CreateEffectView(ProtoPackedEntity source,
            AssetReferenceGameObject view, float duration, float size,
            bool inWorld, Vector3 position, ProtoPackedEntity owner)
        {
            var viewSource = await view.LoadAssetTaskAsync(_lifeTime);
            
            var effectViewResult = new EffectViewResult()
            {
                Source = source,
                Size = size,
                Duration = duration,
                View = viewSource,
                InWorld = inWorld,
                Position = position,
                Owner = owner,
            };
                    
            _effectViewResults[_counter] = effectViewResult;
            _counter++;
        }

    }
    
    [Serializable]
    public struct EffectViewResult
    {
        public ProtoPackedEntity Source;
        public GameObject View;
        public float Duration;
        public float Size;
        public bool InWorld;
        public Vector3 Position;
        public ProtoPackedEntity Owner;
    }
}