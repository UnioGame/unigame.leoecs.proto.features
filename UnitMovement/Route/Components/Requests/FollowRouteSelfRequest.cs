namespace Game.Ecs.Route.Components.Requests
{
    using System;

    /// <summary>
    /// Встать на ближайший маршрут с того места, где юнит стоит сейчас. Подходит и тому, кто только
    /// вышел у начала дороги, и тому, кто появился посреди неё.
    /// Запрос лежит, пока юнит не встанет на маршрут. У только что вышедшего юнита объект ещё может грузиться,
    /// позиции у него нет, и ближайшей точкой оказался бы конец дороги. Такого ставим, когда объект появится.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct FollowRouteSelfRequest
    {
    }
}