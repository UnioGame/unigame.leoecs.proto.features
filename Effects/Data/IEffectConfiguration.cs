namespace Game.Code.Configuration.Runtime.Effects.Abstract
{
    using Leopotam.EcsProto;


    public interface IEffectConfiguration
    {
        TargetType TargetType { get; }

        void ComposeEntity(ProtoWorld world, ProtoEntity effectEntity);

        // Первая половина ComposeEntity, срок и ключ стака. false, значит, эффект ждёт задержку.
        // Без своей половины эффект не стакается и собирается целиком во второй
        bool ComposeTiming(ProtoWorld world, ProtoEntity effectEntity) => true;

        // Вторая половина ComposeEntity. Эффект, слитый стаком с живым, её не получает
        void ComposeBody(ProtoWorld world, ProtoEntity effectEntity) => ComposeEntity(world, effectEntity);
    }
}