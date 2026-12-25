namespace Game.Ecs.Engagement.Components.Requests
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// «Вот кого ты можешь бить, с такой дальности». Шлёт тот, кто выбирает цель, каждый кадр, пока цели есть.
    /// Целей до Max, лучшая первая, Cost это насколько цель хуже лучшей, в метрах.
    /// Если у целей кольца мест, фича сама решает по цене пути и толпе, у какой встать.
    /// Без колец бьём первую, а сам запрос юнита не останавливает. Издалека юнит идёт к первой цели
    /// и встаёт, только когда дошёл до места или до дальности удара.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EngageSelfRequest
    {
        public const int Max = 5;

        // Дальность удара в метрах, от края тела до края тела цели. Тело это SpotTools.BodyRadius.
        public float Reach;
        public int Count;
        public ProtoPackedEntity Target0;
        public ProtoPackedEntity Target1;
        public ProtoPackedEntity Target2;
        public ProtoPackedEntity Target3;
        public ProtoPackedEntity Target4;
        public float Cost0;
        public float Cost1;
        public float Cost2;
        public float Cost3;
        public float Cost4;

        public ProtoPackedEntity First => Target0;

        public ProtoPackedEntity GetTarget(int index) => index switch
        {
            0 => Target0,
            1 => Target1,
            2 => Target2,
            3 => Target3,
            _ => Target4,
        };

        public float GetCost(int index) => index switch
        {
            0 => Cost0,
            1 => Cost1,
            2 => Cost2,
            3 => Cost3,
            _ => Cost4,
        };

        // Добавляет цель в конец, если есть место и её ещё нет.
        public void Add(ProtoPackedEntity target, float cost)
        {
            if (Count >= Max || Contains(target))
                return;
            switch (Count)
            {
                case 0:
                    Target0 = target;
                    Cost0 = cost;
                    break;
                case 1:
                    Target1 = target;
                    Cost1 = cost;
                    break;
                case 2:
                    Target2 = target;
                    Cost2 = cost;
                    break;
                case 3:
                    Target3 = target;
                    Cost3 = cost;
                    break;
                default:
                    Target4 = target;
                    Cost4 = cost;
                    break;
            }
            Count++;
        }

        public bool Contains(ProtoPackedEntity target)
        {
            for (var i = 0; i < Count; i++)
            {
                if (GetTarget(i).Equals(target))
                    return true;
            }
            return false;
        }
    }
}