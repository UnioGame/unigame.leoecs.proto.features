namespace UniGame.Ecs.Proto.Effects
{
    using System;
    using Leopotam.EcsProto;

    /// <summary>
    /// Эффект, который только даёт цели теги (grantedTags) на своё время. Запрет атаки, оглушение, метка.
    /// Что тег значит, решают системы, которые его читают.
    /// </summary>
    [Serializable]
    public class TagEffectConfiguration : EffectConfiguration
    {
        protected override void Compose(ProtoWorld world, ProtoEntity effectEntity)
        {
        }
    }
}