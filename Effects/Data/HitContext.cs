namespace UniGame.Ecs.Proto.Effects.Data
{
    using System.Collections.Generic;
    using Game.Code.Configuration.Runtime.Effects.Abstract;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// Контекст удара. Его делят все эффекты, созданные одним ударом по одной цели.
    /// Инструкции удара пишут в него, урон удара читает из него. Поэтому множитель не ищут по кадру.
    /// Живёт, пока на него ссылается хоть один эффект.
    /// </summary>
    public sealed class HitContext
    {
        // Множитель урона атаки этого удара. Инструкции удара его умножают
        public float Multiplier = 1f;

        // Насколько больше урона цель получает именно от этого удара, доля.
        // Складывается с прибавками самой цели, а не умножается на них
        public float DamageTakenBonus;

        // Удар критический. Урон атаки уйдёт с признаком крита, по нему крит и показывают.
        // Если у источника есть множитель крита, урон вырастет ещё и на него
        public bool Critical;

        // Сколько раз удар ещё может перескочить на соседа
        public int ChainLeft;

        // Ноль у удара способности. Вторичный удар (перескок) глубже на один
        public int Depth;

        // Повтор удара. Правила повтора его не считают, иначе повтор рождал бы новый повтор
        public bool Repeat;

        // Инструкции атаки, список шага способности. Вторичный удар повторяет их
        public List<IEffectConfiguration> Effects;

        // Сущность, которой принадлежит список Effects. Список лежит в её компоненте и после её смерти
        // достанется другой сущности. Умерла, значит, повторять удар нельзя
        public ProtoPackedEntity EffectsOwner;

        // Список Effects взят у сущности EffectsOwner. Список из ассета владельца не имеет
        public bool HasEffectsOwner;

        // Кого цепь уже била. Список общий на всю цепь, создаётся при первом перескоке
        public List<ProtoPackedEntity> Targets;
    }
}