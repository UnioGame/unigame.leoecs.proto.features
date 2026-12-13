namespace UniGame.Ecs.Proto.Tags.Aspects
{
    using System;
    using Components;
    using Data;
    using LeoEcs.Bootstrap;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;

#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public class TagsAspect : EcsAspect
    {
        public ProtoPool<TagsComponent> Tags;
        public ProtoPool<LooseTagsComponent> Loose;

        // Теги сущности. Нет компонента, тогда пустая маска
        public TagId Get(ProtoEntity entity)
        {
            if (!Tags.Has(entity))
                return default;

            ref var tags = ref Tags.Get(entity);
            return tags.Value;
        }
    }
}