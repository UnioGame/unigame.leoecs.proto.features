namespace UniGame.Ecs.Proto.Tags.Components
{
    using System;
    using Data;

    /// <summary>
    /// Теги, которые сущности ставит не эффект, а код или конвертер. Пересчёт тегов от эффектов их не затирает,
    /// а складывает с тегами эффектов в TagsComponent. Читать теги надо из TagsComponent.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct LooseTagsComponent
    {
        public TagId Value;
    }
}