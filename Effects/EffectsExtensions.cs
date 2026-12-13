namespace UniGame.Ecs.Proto.Effects
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using Components;
    using Data;
    using Game.Code.Configuration.Runtime.Effects;
    using Game.Code.Configuration.Runtime.Effects.Abstract;
    using LeoEcs.Shared.Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;

#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    public static class EffectsExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void CreateRequests(
            this List<IEffectConfiguration> effects, 
            ProtoWorld world, 
            ProtoPackedEntity source,
            ProtoPackedEntity destination)
        {
            if(effects == null) return;
            
            foreach (var effect in effects)
                effect.CreateRequest(world,ref source,ref destination);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ProtoEntity CreateRequest(
            this IEffectConfiguration effect,
            ProtoWorld world,
            ref ProtoPackedEntity source,
            ref ProtoPackedEntity destination)
        {
            var effectsEntity = world.NewEntity();
            ref var request = ref world.AddComponent<CreateEffectSelfRequest>(effectsEntity);
            request.Source = source;
            request.Destination = effect.TargetType == TargetType.Self ? source : destination;
            request.Effect = effect;
            return effectsEntity;
        }

        // Запросы эффектов одного удара. Все они получают общий контекст hit, без него это обычные запросы
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void CreateRequests(
            this List<IEffectConfiguration> effects,
            ProtoWorld world,
            ProtoPackedEntity source,
            ProtoPackedEntity destination,
            HitContext hit)
        {
            if (effects == null) return;

            foreach (var effect in effects)
                effect.CreateRequest(world, ref source, ref destination, hit);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ProtoEntity CreateRequest(
            this IEffectConfiguration effect,
            ProtoWorld world,
            ref ProtoPackedEntity source,
            ref ProtoPackedEntity destination,
            HitContext hit)
        {
            var effectsEntity = effect.CreateRequest(world, ref source, ref destination);
            if (hit != null)
                world.AddComponent<EffectHitComponent>(effectsEntity).Value = hit;
            return effectsEntity;
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Transform GetViewInstance(this ProtoEntity entity, ProtoWorld world, int viewInstanceId)
        {
            if (world.HasComponent<ViewInstanceTypeComponent>(entity))
            {
                ref var viewInstanceComponent = ref world.GetComponent<ViewInstanceTypeComponent>(entity);
                var viewInstances = viewInstanceComponent.value;
                if (viewInstances != null)
                {
                    var index = viewInstanceId % viewInstances.Length;
                    return viewInstances[index];
                }
            }

            if (world.HasComponent<TransformComponent>(entity))
            {
                ref var transformComponent = ref world.GetComponent<TransformComponent>(entity);
                return transformComponent.Value;
            }

            return default;
        }
    }
}