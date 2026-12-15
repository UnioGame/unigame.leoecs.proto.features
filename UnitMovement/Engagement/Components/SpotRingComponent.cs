namespace Game.Ecs.Engagement.Components
{
    using System;

    /// <summary>
    /// Места вокруг юнита для атакующих ближнего боя. Места стоят слоями, в каждом по кругу вплотную.
    /// Сколько мест в слое и сколько слоёв, считается из размера тел и дальности удара.
    /// Кто какое место занял, хранят сами атакующие.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SpotRingComponent
    {
        // Сколько атакующих может бить юнита одновременно. Ноль значит, сколько влезет.
        public int MaxAttackers;

        // Радиус тела владельца кольца, метры.
        public float Radius;

        // Сколько слоёв мест сейчас вокруг юнита. Обновляет раздача мест по дальности удара атакующих.
        public int Layers;
    }
}