namespace UniGame.Ecs.Proto.Movement.Systems.Transform
{
    using System;
    using Aspect;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using Unity.Mathematics;
    using UnityEngine;

    /// <summary>
    /// Разворачивает сущность к точке из запроса. Поворот только по горизонтали, вокруг оси Y.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public sealed class RotationToPointSystem : IProtoRunSystem
    {
        private ProtoWorld _world;

        private NavMeshAspect _navigationAspect;
        
        private ProtoIt _filter = It
            .Chain<RotateToPointSelfRequest>()
            .Inc<TransformPositionComponent>()
            .Inc<TransformComponent>()
            .End();
        
        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var transformComponent = ref _navigationAspect.Transform.Get(entity);
                ref var pointRequest = ref _navigationAspect.RotateTo.Get(entity);
                ref var positionComponent = ref _navigationAspect.Position.Get(entity);

                var transform = transformComponent.Value;
                
                if(transform == null) continue;
                
                // turn only around Y; a zero vector (point at the unit itself) would give NaN
                var offset = pointRequest.Point - positionComponent.Position;
                offset.y = 0f;
                if (math.lengthsq(offset) < 1e-6f) continue;

                var look = Quaternion.LookRotation(math.normalize(offset));

                // Поворачиваем с угловой скоростью из настроек движения. Мгновенный разворот на 180°
                // обгоняет тело: модель уже смотрит назад, а агент ещё едет вперёд и тормозит.
                // Нулевая скорость поворота - разворот мгновенный, как раньше.
                var angularSpeed = _navigationAspect.RotationSpeed.Has(entity)
                    ? _navigationAspect.RotationSpeed.Get(entity).Value
                    : 0f;

                transform.rotation = angularSpeed > 0f
                    ? Quaternion.RotateTowards(transform.rotation, look, angularSpeed * UnityEngine.Time.deltaTime)
                    : look;
            }
        }
    }
}