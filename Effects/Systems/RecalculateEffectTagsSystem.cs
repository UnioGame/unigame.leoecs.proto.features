namespace UniGame.Ecs.Proto.Effects.Systems
{
    using System;
    using Aspects;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Tags.Aspects;
    using Tags.Components;
    using Tags.Data;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Собирает теги цели заново каждый кадр из её живых эффектов и своих тегов LooseTagsComponent.
    /// Эффект, который уже снимается, теги не даёт. Счётчиков нет, поэтому два одинаковых эффекта
    /// не снимут тег друг у друга, а потерянный не оставит его навсегда.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class RecalculateEffectTagsSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EffectAspect _effectAspect;
        private TagsAspect _tagsAspect;

        private ProtoIt _filter = It
            .Chain<EffectsListComponent>()
            .End();

        private ProtoItExc _looseOnly = It
            .Chain<LooseTagsComponent>()
            .Exc<EffectsListComponent>()
            .End();

        // Теги остались, а источников больше нет
        private ProtoItExc _orphans = It
            .Chain<TagsComponent>()
            .Exc<EffectsListComponent>()
            .Exc<LooseTagsComponent>()
            .End();

        public void Run()
        {
            foreach (var target in _filter)
            {
                ref var list = ref _effectAspect.List.Get(target);
                var tags = _tagsAspect.Loose.Has(target) ? _tagsAspect.Loose.Get(target).Value.value : 0;
                foreach (var packed in list.Effects)
                {
                    if (!packed.Unpack(_world, out var effect) || !_effectAspect.Tags.Has(effect) ||
                        _effectAspect.DestroyEffect.Has(effect))
                        continue;

                    ref var granted = ref _effectAspect.Tags.Get(effect);
                    tags |= granted.Value.value;
                }

                Write(target, tags);
            }

            foreach (var target in _looseOnly)
                Write(target, _tagsAspect.Loose.Get(target).Value.value);

            foreach (var target in _orphans)
                Write(target, 0);
        }

        private void Write(ProtoEntity target, int tags)
        {
            if (tags == 0)
            {
                if (_tagsAspect.Tags.Has(target))
                    _tagsAspect.Tags.Del(target);
                return;
            }

            if (!_tagsAspect.Tags.Has(target))
                _tagsAspect.Tags.Add(target);
            ref var current = ref _tagsAspect.Tags.Get(target);
            current.Value = (TagId)tags;
        }
    }
}