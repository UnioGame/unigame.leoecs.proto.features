namespace Game.Ecs.Engagement.Components
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// Свободного места у цели нет. Атакующий ждёт снаружи, чуть дальше дальности удара, или обходит цель
    /// с меткой поиска. Каждый кадр он пробует занять место заново.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct WaitingForSpotComponent
    {
        public ProtoPackedEntity Target;
        public float Reach;
    }
}