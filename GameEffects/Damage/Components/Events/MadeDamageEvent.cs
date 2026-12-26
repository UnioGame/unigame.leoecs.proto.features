namespace UniGame.Ecs.Proto.Gameplay.Damage.Components.Events
{
    using System;
    using Effects.Data;
    using LeoEcs.Proto;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// Событие: урон нанесён. Сколько, был ли крит, кто бил и по кому. Удобно для цифр урона, звуков и
    /// статистики.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct MadeDamageEvent : IProtoAutoReset<MadeDamageEvent>
    {
        public float Value;
        public bool IsCritical;

        // Какую часть Value дала прибавка к урону по цели
        public float Bonus;
        
        public ProtoPackedEntity Source;
        public ProtoPackedEntity Destination;

        // Эффект, который нанёс урон. Мгновенный эффект к чтению события уже умер, длительный ещё жив
        public ProtoPackedEntity Effector;

        // Контекст удара, который нанёс урон. Пусто значит, что это не удар, а например тик длительного эффекта
        public HitContext Hit;
        
        public void SetHandlers(IProtoPool<MadeDamageEvent> pool) => pool.SetResetHandler(AutoReset);
        
        public static void AutoReset(ref MadeDamageEvent c)
        {
            c.Value = 0.0f;
            c.IsCritical = false;
            c.Bonus = 0.0f;
            c.Effector = default;
            c.Hit = null;
        }
    }
}