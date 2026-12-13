namespace UniGame.Ecs.Proto.Effects.Feature
{
    using System;
    using UniGame.LeoEcs.Bootstrap.Runtime;

    /// <summary>
    /// Фича, которая работает с запросами эффектов до того, как Effects Feature их соберёт.
    /// Например, раскрывает составные инструкции в простые. Ставится в список requestFeatures,
    /// тогда её системы идут перед созданием эффектов и порядок в ассете групп держать не нужно.
    /// </summary>
    [Serializable]
    public abstract class EffectRequestFeature : BaseLeoEcsFeature
    {
    }
}