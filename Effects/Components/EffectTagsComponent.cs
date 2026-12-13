namespace UniGame.Ecs.Proto.Effects.Components
{
    using System;
    using Tags.Data;

    /// <summary>
    /// Теги, которые цель носит, пока эффект жив. Кладётся из grantedTags конфига эффекта.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EffectTagsComponent
    {
        public TagId Value;
    }
}