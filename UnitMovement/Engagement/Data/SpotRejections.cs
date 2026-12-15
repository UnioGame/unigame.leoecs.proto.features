namespace Game.Ecs.Engagement.Data
{
    using System;

    /// <summary>
    /// Счётчик, почему атакующим не досталось места. Копится с начала игры, его читают замеры и пробники.
    /// Каждое место каждой цели атакующего без места относится к первой причине по порядку полей.
    /// </summary>
    [Serializable]
    public class SpotRejections
    {
        // Сколько раз раздавали места.
        public long Solves;
        // Пар «атакующий без места и его цель».
        public long Candidates;
        // Место под запретом. Под ним нет NavMesh или там бьётся юнит, которому место не раздают.
        public long Blocked;
        // Место отдали другому в этой раздаче.
        public long Taken;
        // Место с прошлого раза держит другой.
        public long Held;
        // Место слишком близко к уже отданному месту, своего кольца или соседнего.
        public long TooClose;
        // У цели уже стоит столько атакующих, сколько ей можно.
        public long Limited;
        // Место свободно, но атакующему не досталось. Должно быть ноль.
        public long Free;

        public void Reset()
        {
            Solves = Candidates = Blocked = Taken = Held = TooClose = Limited = Free = 0;
        }

        public override string ToString() =>
            $"solves {Solves}, waiting attacker-targets {Candidates}; spots blocked {Blocked}, taken {Taken}, held {Held}, too close {TooClose}, limited {Limited}, free {Free}";
    }
}