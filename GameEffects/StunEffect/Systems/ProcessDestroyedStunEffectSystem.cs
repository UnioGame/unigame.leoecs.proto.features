namespace UniGame.Ecs.Proto.GameEffects.StunEffect.Systems
{
    using System;
    using Aspects;
    using Characteristics.Stun.Aspects;
    using Components;
    using Effects.Aspects;
    using Effects.Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;
    
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ProcessDestroyedStunEffectSystem : IProtoRunSystem
    {
        private ProtoWorld _world;

        private StunAspect _stunAspect;
        private StunEffectAspect _stunEffectAspect;
        private EffectAspect _effectAspect;
        
        private ProtoIt _effectFilter = It 
            .Chain<StunEffectComponent>()
            .Inc<EffectComponent>()
            .Inc<DestroyEffectSelfRequest>()
            .End();

        public void Run()
        {
            foreach (var effectEntity in _effectFilter)
            {
                ref var effectComponent = ref _effectAspect.Effect.Get(effectEntity);
                if (!effectComponent.Destination.Unpack(_world, out var destinationEntity))
                {
                    continue;
                }

                // Другой живой стан держит цель, первый закончившийся не снимает всех
                if (_stunAspect.Stun.Has(destinationEntity) && !HasOtherStun(destinationEntity, effectEntity))
                {
                    _stunAspect.Stun.Del(destinationEntity);
                }
            }
        }

        private bool HasOtherStun(ProtoEntity destination, ProtoEntity ending)
        {
            if (!_effectAspect.List.Has(destination))
                return false;

            ref var list = ref _effectAspect.List.Get(destination);
            foreach (var packed in list.Effects)
            {
                if (packed.Unpack(_world, out var effect) && effect != ending &&
                    _stunEffectAspect.StunEffect.Has(effect) && !_effectAspect.DestroyEffect.Has(effect))
                    return true;
            }

            return false;
        }
    }
}