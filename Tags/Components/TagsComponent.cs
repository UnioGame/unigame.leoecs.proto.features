namespace UniGame.Ecs.Proto.Tags.Components
{
    using System;
    using Data;

    /// <summary>
    /// Теги сущности сейчас. Это сумма тегов живых эффектов и своих тегов LooseTagsComponent, её пересчитывает Effects.
    /// Нет компонента, значит, тегов нет. Сюда не пишут, свои теги ставят в LooseTagsComponent.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TagsComponent
    {
        public TagId Value;
    }
}