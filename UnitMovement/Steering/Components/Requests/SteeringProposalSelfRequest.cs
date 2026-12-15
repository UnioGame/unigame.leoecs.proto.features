namespace Game.Ecs.Steering.Components.Requests
{
    using System;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// Куда юнит пойдёт в этом кадре. Разные фичи предлагают свой вариант через SteeringTools.
    /// Здесь хранится только самый важный из них, его юнит и выполнит.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct SteeringProposalSelfRequest
    {
        // Куда идти.
        public float3 Point;

        // true, если юнит должен стоять на месте. Тогда Point не используется.
        public bool Stop;

        // К кому юнит идёт. Если он идёт просто в точку, поле пустое.
        public ProtoPackedEntity Target;

        // Насколько это предложение важно. Чем больше число, тем важнее.
        public int Priority;

        // Какая фича это предложила. Только для подписи в отладке, логика это поле не читает.
        public string Source;

        // Сколько всего предложений пришло за этот кадр, считая это. Тоже для отладки.
        public int Count;
    }
}