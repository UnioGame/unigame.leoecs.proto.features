namespace Game.Ecs.Steering.Tools
{
    using Aspects;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// Через него фичи говорят юниту, куда идти. Предлагать можно каждый кадр и сколько угодно раз.
    /// Юнит выполнит предложение с самым большим приоритетом. Если приоритеты равны, побеждает то,
    /// что пришло первым. Поэтому разным фичам лучше давать разные числа.
    /// source у предложения нужен только для подписи в отладке, логика его не читает.
    /// </summary>
    public static class SteeringTools
    {
        public static void Propose(SteeringAspect aspect, ProtoEntity entity, int priority, string source,
            float3 point, ProtoPackedEntity target = default)
        {
            if (!TryTake(aspect, entity, priority, out var isNew))
                return;

            ref var proposal = ref aspect.Proposal.Get(entity);
            proposal.Point = point;
            proposal.Stop = false;
            proposal.Target = target;
            proposal.Priority = priority;
            proposal.Source = source;
            if (isNew)
                proposal.Count = 1;
        }

        public static void ProposeStop(SteeringAspect aspect, ProtoEntity entity, int priority, string source)
        {
            if (!TryTake(aspect, entity, priority, out var isNew))
                return;

            ref var proposal = ref aspect.Proposal.Get(entity);
            proposal.Point = default;
            proposal.Stop = true;
            proposal.Target = default;
            proposal.Priority = priority;
            proposal.Source = source;
            if (isNew)
                proposal.Count = 1;
        }

        // true, если в прошлом кадре юнит выполнял предложение важнее, чем priority.
        // Так фича узнаёт, что юнитом управляет кто-то другой.
        public static bool IsLedAbove(SteeringAspect aspect, ProtoEntity entity, int priority) =>
            aspect.Steering.Has(entity) && aspect.Steering.Get(entity).Priority > priority;

        private static bool TryTake(SteeringAspect aspect, ProtoEntity entity, int priority, out bool isNew)
        {
            isNew = !aspect.Proposal.Has(entity);
            if (isNew)
            {
                aspect.Proposal.Add(entity);
                return true;
            }

            ref var current = ref aspect.Proposal.Get(entity);
            current.Count++;
            return priority > current.Priority;
        }
    }
}