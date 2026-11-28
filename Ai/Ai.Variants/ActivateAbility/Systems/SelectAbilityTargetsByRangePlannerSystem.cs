namespace UniGame.Ecs.Proto.GameAi.ActivateAbility
{
    using System;
    using Ability.Aspects;
    using AI.Components;
    using Components;
    using Game.Code.Ai.ActivateAbility;
    using Game.Code.Ai.ActivateAbility.Aspects;
    using Game.Code.GameLayers.Relationship;
    using Game.Ecs.Core.Components;
    using GameLayers.Layer.Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Selection;
    using TargetSelection;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;
    using UnityEngine;

    /// <summary>
    /// Ищет цель для способности по дистанции: враги в заданном радиусе, но не ближе минимальной дистанции.
    /// Пока у агента идёт другая (не основная) способность, не ищет.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class SelectAbilityTargetsByRangePlannerSystem : IProtoRunSystem
    {
        private AbilityAspect _abilityTools;
        private TargetSelectionSystem _targetSelection;
        
        private AbilityAiActionAspect _targetAspect;
        
        private ProtoWorld _world;
        

        private ProtoEntity[] _selection = new ProtoEntity[TargetSelectionData.MaxTargets];

        private ProtoItExc _filter= It
            .Chain<AiAgentComponent>()
            .Inc<AbilityByRangeComponent>()
            .Inc<TransformPositionComponent>()
            .Inc<LayerIdComponent>()
            .Inc<ActivateAbilityPlannerComponent>()
            .Exc<AbilityAiActionTargetComponent>()
            .Exc<PrepareToDeathComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                var abilityInUse = _abilityTools.GetNonDefaultAbilityInUse(entity);
                if(abilityInUse.Unpack(_world,out var ability)) continue;
                
                ref var rangeComponent = ref _targetAspect.ByRangeAbility.Get(entity);
                var abilityFilters = rangeComponent.FilterData;

                // the kd-tree query takes a plain radius; only the min distance is compared squared
                var radius = rangeComponent.Radius;
                var sqrMinDistance = rangeComponent.MinDistance * rangeComponent.MinDistance;

                for (var index = 0; index < abilityFilters.Length; index++)
                {
                    ref var abilityFilter = ref rangeComponent.FilterData[index];
                    var abilitySlot = abilityFilter.Slot;
                    var abilityEntity = _abilityTools.GetAbilityBySlot(entity, abilitySlot);

                    if(!abilityEntity.Unpack(_world,out var targetAbility)) continue;
                    
                    var abilityTargetEntity = SelectAbilityTarget(
                        entity,
                        ref targetAbility,
                        ref abilityFilter,
                        radius, sqrMinDistance);

                    if (abilityTargetEntity.Equals(TargetSelectionData.EmptyResult))
                    {
                        continue;
                    }

                    var packedTarget = abilityTargetEntity.PackEntity(_world);

                    ref var activeTargetComponent = ref _targetAspect.ActiveTarget.GetOrAddComponent(targetAbility);
                    activeTargetComponent.Value = packedTarget;

                    ref var targetComponent = ref _targetAspect.AiTarget.Add(entity);

                    targetComponent.Ability = targetAbility.PackEntity(_world);
                    targetComponent.AbilityCellId = abilitySlot;
                    targetComponent.AbilityTarget = packedTarget;

                    // Слоты идут по порядку: у этой способности нашлась цель — применяем её, дальше не ищем
                    break;
                }
            }
        }

        private ProtoEntity SelectAbilityTarget(ProtoEntity entity, ref ProtoEntity ability,
            ref AbilityFilter filter, 
            float radius ,
            float minDistance)
        {
            ref var gameLayerComponent = ref _targetAspect.LayerId.Get(entity);
            ref var transformPositionComponent = ref _targetAspect.Position.Get(entity);
            
            ref var filterComponent = ref _targetAspect.Relationship.Get(ability);
            ref var categoryIdComponent = ref _targetAspect.Category.Get(ability);
            var entityPosition = transformPositionComponent.Position;
            
            //create relation mask by gamelayer id
            var gameLayerMask = filterComponent.Value.GetFilterMask(gameLayerComponent.Value);

            var amount = _targetSelection.SelectEntitiesInArea(
                _selection,
                radius,
                ref entityPosition,
                ref gameLayerMask,
                ref categoryIdComponent.Value);

            var target = TargetSelectionData.EmptyResult;
            var maxPriority = float.MinValue;
            var distanceToTarget = float.MaxValue;
            
            for (var j = 0; j < amount; j++)
            {
                var selectionEntity = _selection[j];

                ref var selectionCategoryComponent = ref _targetAspect.Category.Get(selectionEntity);
                ref var positionComponent = ref _targetAspect.Position.Get(selectionEntity);

                ref var position = ref positionComponent.Position;
                var distance = math.distancesq(position, entityPosition);
                
                if(distance < minDistance) continue;
                
                var priority = 0f;
                // Priorities is not serialized when UsePriority is off, so it can be null
                var count = filter.UsePriority && filter.Priorities != null ? filter.Priorities.Length : 0;
                var categories = filter.Priorities;
                
                for (var i = 0; i < count && filter.UsePriority; i++)
                {
                    var categoryValue = categories[i];
                    var category = categoryValue.Category;
                    
                    if ((category & selectionCategoryComponent.Value) == 0)
                        continue;

                    var mult = (count - i);
                    priority += mult;
                }

                if (priority < maxPriority) continue;
                
                if (Mathf.Approximately(priority, maxPriority) && 
                    distance > distanceToTarget - 0.1f)
                    continue;

                maxPriority = priority;
                distanceToTarget = distance;
                target = selectionEntity;
            }
            
            return target.Equals(TargetSelectionData.EmptyResult) ? TargetSelectionData.EmptyResult : target;
        }
    }
}