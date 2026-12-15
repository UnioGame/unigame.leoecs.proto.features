namespace Game.Ecs.Engagement.Components
{
    using System;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// Юнит обходит цель, ища место. Point это точка текущего шага на круге ожидания.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SeekingSpotComponent
    {
        public ProtoPackedEntity Target;
        public float3 Point;

        // В какую сторону обходит цель, 1 или -1. Выбирается один раз, иначе юнит качался бы между двумя точками
        public int Direction;

        // Стоит после шага. Иначе идёт к Point
        public bool Paused;
    }
}