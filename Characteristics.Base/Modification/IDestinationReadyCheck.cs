namespace UniGame.Ecs.Proto.Characteristics
{
    using Leopotam.EcsProto;

    /// <summary>
    /// Модификация, которой нужно что-то на получателе, например его характеристика.
    /// Получатель это владелец или его способность. Пока он не готов, модификатор ждёт следующего кадра.
    /// </summary>
    public interface IDestinationReadyCheck
    {
        bool IsReady(ProtoWorld world, ProtoEntity destination);
    }
}