namespace UniGame.Ecs.Proto.Ability.Common.Components
{
    using System;
    using UniGame.Ecs.Proto.Tags.Data;

    /// <summary>
    /// Теги способности из её конфига. Tags говорят, что это за способность, по ним её находят.
    /// С любым тегом из BlockedBy на владельце способность не начинается.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct AbilityTagsComponent
    {
        public TagId Tags;
        public TagId BlockedBy;
    }
}