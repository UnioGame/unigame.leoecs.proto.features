namespace Game.Ecs.Steering.Components
{
    using System;
    using Unity.Mathematics;

    /// <summary>
    /// Круг на земле, из которого юнит не уходит. Кто бы куда его ни вёл, точку движения прижимаем
    /// к краю круга. Высоту не учитываем.
    /// Если юнита вытолкнули наружу, он идёт обратно, как только кто-нибудь поведёт его куда угодно.
    /// Команду «стой» не трогаем.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SteeringBoundsComponent
    {
        public float3 Center;
        public float Radius;
    }
}