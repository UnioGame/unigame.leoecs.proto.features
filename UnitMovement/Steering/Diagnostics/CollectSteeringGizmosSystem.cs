namespace Game.Ecs.Steering.Diagnostics
{
    using System;
    using Aspects;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;

    /// <summary>
    /// Каждый кадр переписывает в SteeringGizmoDrawer, кто куда ведёт юнитов. Нужна только для отладки
    /// в редакторе, фича добавляет её вместе с рисовальщиком.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class CollectSteeringGizmosSystem : IProtoRunSystem
    {
        private readonly SteeringGizmoDrawer _drawer;

        private SteeringAspect _steeringAspect;

        private ProtoIt _units = It
            .Chain<SteeringComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        public CollectSteeringGizmosSystem(SteeringGizmoDrawer drawer)
        {
            _drawer = drawer;
        }

        public void Run()
        {
            if (_drawer == null)
                return;

            var entries = _drawer.Entries;
            entries.Clear();

            foreach (var entity in _units)
            {
                ref var steering = ref _steeringAspect.Steering.Get(entity);
                entries.Add(new SteeringGizmoDrawer.Entry
                {
                    Position = _steeringAspect.Position.Get(entity).Position,
                    Point = steering.Point,
                    Stop = steering.Stop,
                    Source = steering.Source,
                    Priority = steering.Priority,
                    Count = steering.Count,
                });
            }
        }
    }
}