namespace Game.Ecs.Route.Components
{
    using System;
    using Leopotam.EcsProto.QoL;

    /// <summary>
    /// Юнит идёт по маршруту. Хранит, к какой точке он идёт и на сколько метров левее или правее оси.
    /// Сдвиг у каждого свой, поэтому толпа идёт колонной по всей ширине дороги, а не гуськом.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct RouteFollowerComponent
    {
        public ProtoPackedEntity Route;
        public int Index;
        public float Offset;
    }
}