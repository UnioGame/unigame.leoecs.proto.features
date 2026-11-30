namespace UniGame.Ecs.Proto.GameAi.MoveToTarget.Systems
{
    using System;
    using Game.Modules.leoecs.proto.features.Ai.Ai.Variants.MoveToTarget.Aspects;
    using Ability.Aspects;
    using Components;
    using Data;
    using Game.Code.GameLayers.Relationship;
    using Game.Ecs.Core.Death.Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Selection;
    using TargetSelection;
    using UniGame.Ecs.Proto.GameLayers.Layer.Components;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

    /// <summary>
    /// Ищет врагов нужных категорий в поле зрения агента и добавляет лучшую цель в список целей движения.
    /// Ближние цели важнее дальних. Занятую цель (TargetCrowdedComponent) берёт, только если свободных нет.
    /// Новую цель юнит берёт, только если она ближе прежней больше чем на HoldDistance. Иначе идёт к прежней,
    /// даже если та стала занятой. Без этого в толпе цель меняется каждый кадр, и юнит теряет место у врага.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class SelectCategoryTargetSystem : IProtoRunSystem
    {
        private AbilityAspect _abilityTools;
        private ProtoWorld _world;
        private TargetSelectionSystem _targetSelection;
        
        private MoveToTargetAspect _moveToTargetAspect;

        private ProtoItExc _filter= It
            .Chain<MoveByCategoryComponent>()
            .Inc<MoveToTargetPlannerComponent>()
            .Inc<MoveToGoalComponent>()
            .Inc<TransformPositionComponent>()
            .Inc<LayerIdComponent>()
            .Exc<DisabledComponent>()
            .End();
        
        private ProtoEntity[] _selection = new ProtoEntity[TargetSelectionData.MaxTargets];

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var plannerComponent = ref _moveToTargetAspect.ByCategory.Get(entity);

                if (!_abilityTools.TryGetInHandAbility(entity, out var ability))
                    continue;

                ref var transformComponent = ref _moveToTargetAspect.Position.Get(entity);
                ref var layerComponent = ref _moveToTargetAspect.Layer.Get(entity);
           
                var layer = layerComponent.Value;

                var targetEntity = TargetSelectionData.EmptyResult;
                ref var position = ref transformComponent.Position;

                // Близость целей считаем от точки привязки, если она есть. Дошёл ли юнит, считаем от него самого
                var priorityOrigin = _moveToTargetAspect.Anchor.Has(entity)
                    ? _moveToTargetAspect.Anchor.Get(entity).Position
                    : position;
                
                var targetPriority = float.MinValue;
                var maxDistancePriority = plannerComponent.MaxPriorityByDistance;
                var distanceToTarget = float.MaxValue;
                var targetPosition = position;
                var minPriority = plannerComponent.MinFilteredTargetPriority;

                var crowdedEntity = TargetSelectionData.EmptyResult;
                var crowdedPriority = float.MinValue;
                var crowdedDistance = float.MaxValue;
                var crowdedPosition = position;

                var sqrEffectiveDistance = plannerComponent.EffectiveDistance * plannerComponent.EffectiveDistance;

                var held = TargetSelectionData.EmptyResult;
                var hasHeld = plannerComponent.HoldDistance > 0f
                    && _moveToTargetAspect.Hold.Has(entity)
                    && _moveToTargetAspect.Hold.Get(entity).Target.Unpack(_world, out held);
                var heldFound = false;
                var heldPriority = 0f;
                var heldDistance = 0f;
                var heldPosition = position;
                
                foreach (var category in plannerComponent.FilterData)
                {
                    var categoryId = category.CategoryId;
                    var mask = category.Relationship.GetFilterMask(layer);
                    
                    var count = _targetSelection.SelectEntitiesInArea(
                        _selection, 
                        category.SensorDistance , 
                        ref position, 
                        ref mask,
                        ref categoryId);
                    
                    for (var i = 0; i < count; i++)
                    {
                        var selectionEntity = _selection[i];
                        var priority = minPriority + count - i;

                        ref var selectionTransformComponent = ref _moveToTargetAspect.Position.Get(selectionEntity);
                        ref var selectionPosition = ref selectionTransformComponent.Position;
                        
                        var distance = math.distancesq(selectionPosition, position);
                        var originDistance = math.distancesq(selectionPosition, priorityOrigin);
                        
                        var distancePriority = sqrEffectiveDistance <= 0
                            ? 0
                            : math.lerp(maxDistancePriority, 0, originDistance / sqrEffectiveDistance);
                        
                        priority += distancePriority;

                        // Прежнюю цель запоминаем, даже если она занята. В толпе отметка занятости то появляется, то пропадает, из-за неё одной цель не меняем
                        if (hasHeld && selectionEntity.Equals(held))
                        {
                            heldFound = true;
                            heldPriority = priority;
                            heldDistance = distance;
                            heldPosition = selectionPosition;
                        }

                        // Занятую цель держим про запас. Она нужна, только если свободных нет
                        if (IsCrowdedFor(entity, selectionEntity))
                        {
                            if (priority <= crowdedPriority) continue;

                            crowdedDistance = distance;
                            crowdedPriority = priority;
                            crowdedEntity = selectionEntity;
                            crowdedPosition = selectionPosition;
                            continue;
                        }

                        if (priority <= targetPriority) continue;

                        distanceToTarget = distance;
                        targetPriority = priority;
                        targetEntity = selectionEntity;
                        targetPosition = selectionPosition;
                    }
                }

                if (targetEntity.Equals(TargetSelectionData.EmptyResult))
                {
                    distanceToTarget = crowdedDistance;
                    targetPriority = crowdedPriority;
                    targetEntity = crowdedEntity;
                    targetPosition = crowdedPosition;
                }

                // Новая цель ближе прежней меньше чем на HoldDistance. Остаёмся с прежней
                if (heldFound && !targetEntity.Equals(held)
                    && math.sqrt(heldDistance) <= math.sqrt(distanceToTarget) + plannerComponent.HoldDistance)
                {
                    distanceToTarget = heldDistance;
                    targetPriority = heldPriority;
                    targetEntity = held;
                    targetPosition = heldPosition;
                }

                if (targetEntity.Equals(TargetSelectionData.EmptyResult))
                {
                    if (_moveToTargetAspect.Hold.Has(entity))
                        _moveToTargetAspect.Hold.Del(entity);
                    continue;
                }

                ref var hold = ref _moveToTargetAspect.Hold.GetOrAdd(entity);
                hold.Target = targetEntity.PackEntity(_world);

                ref var abilityRadiusComponent = ref _moveToTargetAspect.Radius.Get(ability);
                var radius = abilityRadiusComponent.Value;
                var complete = distanceToTarget < radius * radius; // distanceToTarget is squared
                targetPriority = complete ? -1 : targetPriority;
            
                if(targetPriority < 0) continue;
                
                ref var component = ref _moveToTargetAspect.ToGoal.Get(entity);

                var value = new MoveToGoalData()
                {
                    Complete = complete,
                    Position = targetPosition,
                    Priority = targetPriority,
                    Target = targetEntity.PackEntity(_world)
                };
            
                component.Goals.Add(value);
            }
        }

        private bool IsCrowdedFor(ProtoEntity entity, ProtoEntity target)
        {
            if (!_moveToTargetAspect.Crowded.Has(target))
                return false;

            if (!_moveToTargetAspect.Reserved.Has(entity))
                return true;

            ref var reserved = ref _moveToTargetAspect.Reserved.Get(entity);
            return !reserved.Target.Unpack(_world, out var reservedTarget) || !reservedTarget.Equals(target);
        }
    }
}