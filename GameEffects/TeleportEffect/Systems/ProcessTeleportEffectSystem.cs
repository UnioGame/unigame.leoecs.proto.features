namespace UniGame.Ecs.Proto.GameEffects.TeleportEffect.Systems
{
    using System;
    using Components;
    using Effects.Aspects;
    using Effects.Components;
    using Game.Ecs.Core;
    using Game.Ecs.Core.Components;
    using Leopotam.EcsLite;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

#if ENABLE_IL2CP
	using Unity.IL2CPP.CompilerServices;

	[Il2CppSetOption(Option.NullChecks, false)]
	[Il2CppSetOption(Option.ArrayBoundsChecks, false)]
	[Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class ProcessTeleportEffectSystem : IProtoRunSystem
    {
        private ProtoIt _filter = It
            .Chain<TeleportEffectComponent>()
            .Inc<EffectComponent>()
            .Inc<ApplyEffectSelfRequest>()
            .End();
        
        private ProtoWorld _world;
        
        // Пулы только из аспекта. Голое поле пула ECSDI не заполняет
        private EffectAspect _effectAspect;

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var effect = ref _effectAspect.Effect.Get(entity);
                if (!effect.Source.Unpack(_world, out var sourceEntity)
                    || !_effectAspect.Transform.Has(sourceEntity) || !_effectAspect.Avatar.Has(sourceEntity))
                    continue;

                if (!effect.Destination.Unpack(_world, out var destinationEntity)
                    || !_effectAspect.Transform.Has(destinationEntity) || !_effectAspect.Avatar.Has(destinationEntity))
                    continue;

                ref var sourceTransform = ref _effectAspect.Transform.Get(sourceEntity);
                float3 sourcePosition = sourceTransform.Value.position;

                ref var sourceAvatar = ref _effectAspect.Avatar.Get(sourceEntity);

                ref var destinationTransform = ref _effectAspect.Transform.Get(destinationEntity);
                var destinationPosition = destinationTransform.Value.position;

                ref var destinationAvatar = ref _effectAspect.Avatar.Get(destinationEntity);

                var teleportPosition = EntityHelper
                    .GetPoint(sourcePosition,  destinationPosition, ref destinationAvatar.Bounds);
                
                var point = teleportPosition - sourcePosition;
                var direction = math.normalize(point);
                sourceTransform.Value.position = teleportPosition - direction * sourceAvatar.Bounds.Radius * 4.0f;
            }
        }
    }
}