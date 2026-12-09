namespace UniGame.Ecs.Proto.Effects.Systems
{
    using System;
    using Aspects;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Визуал без своего времени жизни уходит вместе с эффектом. Щит пробит раньше срока, и его визуал гаснет сразу.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class ProcessEffectViewEffectEndSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EffectAspect _effectAspect;

        private ProtoItExc _filter = It
            .Chain<EffectViewComponent>()
            .Exc<DestroyEffectViewSelfRequest>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var view = ref _effectAspect.View.Get(entity);
                if (!view.UntilEffectEnds)
                    continue;

                if (view.Effect.Unpack(_world, out var effect) && !_effectAspect.DestroyEffect.Has(effect))
                    continue;

                _effectAspect.DestroyView.TryAdd(entity);
            }
        }
    }
}