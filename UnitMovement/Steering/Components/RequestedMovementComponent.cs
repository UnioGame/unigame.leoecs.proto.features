namespace Game.Ecs.Steering.Components
{
    using System;
    using Leopotam.EcsProto.QoL;
    using Unity.Mathematics;

    /// <summary>
    /// Копия запроса движения, который юнит получил напрямую, а не через SteeringTools. Обычно его ставит ИИ.
    /// Steering забирает сам запрос, а копию держит здесь до своего следующего прохода.
    /// Так другие фичи узнают, куда ведёт ИИ, и им не важно, где они стоят в списке фич.
    /// Данные могут отставать на один кадр. Если запроса больше нет, компонент снимается.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct RequestedMovementComponent
    {
        // Куда идти.
        public float3 Point;

        // true, если просили стоять. Тогда Point и Target пустые.
        public bool Stop;

        // К кому юнит идёт. Если он идёт просто в точку, поле пустое.
        public ProtoPackedEntity Target;
    }
}