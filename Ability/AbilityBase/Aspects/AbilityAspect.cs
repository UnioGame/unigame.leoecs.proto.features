namespace UniGame.Ecs.Proto.Ability.Aspects
{
    using System;
    using System.Runtime.CompilerServices;
    using AbilityInventory.Components;
    using Characteristics.Cooldown.Components;
    using Characteristics.Duration.Components;
    using Characteristics.Radius.Component;
    using Common.Components;
    using Components;
    using Components.Requests;
    using Core.Components;
    using Game.Code.Configuration.Runtime.Ability;
    using Game.Code.Configuration.Runtime.Ability.Description;
    using Game.Ecs.Core.Components;
    using Game.Ecs.Input.Components.Evetns;
    using Game.Ecs.Time.Service;
    using UniGame.Proto.Ability;
    using UniGame.Proto.Ownership;
    using GameLayers.Category.Components;
    using GameLayers.Relationship.Components;
    using LeoEcs.Shared.Extensions;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Tools;
    using UniGame.Ecs.Proto.Tags.Aspects;
    using UniGame.Ecs.Proto.Tags.Data;
    using UniGame.LeoEcs.Shared.Components;
    using LeoEcs.Bootstrap;
    using UniGame.LeoEcs.Timer.Components;
    using Unity.IL2CPP.CompilerServices;
    using UnityEngine.Serialization;

    [Serializable]
    public class AbilityAspect : EcsAspect
    {
        public AbilityOwnerAspect AbilityOwnerAspect;
        
        [FormerlySerializedAs("LifeTimeAspect")]
        public OwnershipAspect ownershipAspect;

        // Теги владельца, с ними сверяются запреты запуска способности
        public TagsAspect TagsAspect;
        
        public ProtoWorld World;
        
        // Components
        //---Generated Begin---
        public ProtoPool<AbilityIdComponent> AbilityIdComponent;
        public ProtoPool<AbilityInHandComponent> AbilityInHandComponent;
        public ProtoPool<AbilityInHandLinkComponent> AbilityInHandLinkComponent;
        public ProtoPool<AbilityInProcessingComponent> AbilityInProcessingComponent;
        public ProtoPool<AbilityMapComponent> AbilityMapComponent;
        public ProtoPool<AbilityMetaComponent> AbilityMetaComponent;
        public ProtoPool<AbilityPauseComponent> AbilityPauseComponent;
        public ProtoPool<AbilitySlotComponent> AbilitySlotComponent;
        public ProtoPool<AbilityUnlockComponent> AbilityUnlockComponent;
        public ProtoPool<DefaultAbilityComponent> DefaultAbilityComponent;
        public ProtoPool<DefaultAbilityTargetSlotComponent> DefaultAbilityTargetSlotComponent;
        public ProtoPool<AbilityContextComponent> AbilityContext;
        
        public ProtoPool<AbilityUnlockComponent> Unlock;
        public ProtoPool<ActiveAbilityComponent> Active;
        public ProtoPool<DefaultAbilityComponent> Default;
        public ProtoPool<AbilitySlotComponent> Slot;
        public ProtoPool<AbilityIdComponent> AbilityId;
        public ProtoPool<NameComponent> Name;
        public ProtoPool<IconComponent> Icon;
        public ProtoPool<CategoryIdComponent> Category;
        public ProtoPool<DurationComponent> Duration;
        public ProtoPool<AnimationDataLinkComponent> AnimationLink;
        public ProtoPool<AbilityInHandLinkComponent> AbilityInHandLink;
        public ProtoPool<RelationshipIdComponent> Relationship;
        public ProtoPool<BaseCooldownComponent> BaseCooldown;
        public ProtoPool<CooldownComponent> Cooldown;
        public ProtoPool<CooldownStateComponent> CooldownState;
        public ProtoPool<RadiusComponent> Radius;
        public ProtoPool<DescriptionComponent> Description;
        public ProtoPool<AbilityInHandComponent> InHand;
        public ProtoPool<AbilityPauseComponent> Pause;
        public ProtoPool<EntityAvatarComponent> Avatar;
        public ProtoPool<AbilityMapComponent> AbilityMap;
        public ProtoPool<AbilityTargetsComponent> Targets;
        public ProtoPool<AbilityTagsComponent> AbilityTags;
        
        
        //step "owner dies" (kamikaze abilities)
        public ProtoPool<SelfDestructPlayableComponent> SelfDestruct;
        
        //is ability in use
        public ProtoPool<AbilityUsingComponent> AbilityUsing;
        
        // Requests
        //---Generated Begin---
        public ProtoPool<AbilityValidationSelfRequest> AbilityValidationSelfRequest;
        public ProtoPool<ActivateAbilityByIdRequest> ActivateAbilityByIdRequest;
        public ProtoPool<ActivateAbilityRequest> ActivateAbilityRequest;
        public ProtoPool<ApplyAbilityBySlotSelfRequest> ApplyAbilityBySlotSelfRequest;
        public ProtoPool<ApplyAbilitySelfRequest> ApplyAbilitySelfRequest;
        public ProtoPool<PauseAbilityRequest> PauseAbilityRequest;
        public ProtoPool<RemovePauseAbilityRequest> RemovePauseAbilityRequest;
        public ProtoPool<SetInHandAbilityBySlotSelfRequest> SetInHandAbilityBySlotSelfRequest;
        public ProtoPool<SetInHandAbilitySelfRequest> SetInHandAbilitySelfRequest;

        
        public ProtoPool<ActivateAbilityRequest> ActivateAbilityOnTarget;
        public ProtoPool<SetInHandAbilityBySlotSelfRequest> SetInHandAbilityBySlot;
        public ProtoPool<ActivateAbilityByIdRequest> ActivateAbilityById;
        //complete ability
        public ProtoPool<CompleteAbilitySelfRequest> CompleteAbility;
        
        public ProtoPool<AbilityValidationSelfRequest> Validate;
        public ProtoPool<RecalculateCooldownSelfRequest> RecalculateCooldown;
        
        //activate ability
        public ProtoPool<ApplyAbilityBySlotSelfRequest> ActivateAbilityBySlot;
        
        //requests
        public ProtoPool<PauseAbilityRequest> PauseAbility;
        public ProtoPool<RemovePauseAbilityRequest> RemovePauseAbility;
        
        // Events
        //---Generated Begin---
        public ProtoPool<AbilityCompleteSelfEvent> AbilityCompleteSelfEvent;

        public ProtoPool<AbilityStartUsingSelfEvent> UsingEvent;
        public ProtoPool<AbilityCompleteSelfEvent> CompleteEvent;
        public ProtoPool<AbilityVelocityEvent> AbilityVelocityEvent;
        public ProtoPool<AbilityCellVelocityEvent> AbilityCellVelocityEvent;
        public ProtoPool<AbilityUnlockEvent> AbilityUnlockEvent;
        
        private ProtoEntity _invalidEntity = (ProtoEntity)(-1);
        private ProtoEntity _invalidAbility = (ProtoEntity)(-1);

        public ProtoIt AbilityFilter = It
            .Chain<AbilityIdComponent>()
            .Inc<ActiveAbilityComponent>()
            .Inc<OwnerLinkComponent>()
            .End();

        public ProtoIt ActiveAbilityFilter = It
            .Chain<ActiveAbilityComponent>()
            .Inc<AbilityIdComponent>()
            .Inc<OwnerLinkComponent>()
            .End();
        
        // Идёт, пока играет таймлайн. Готовность (Active) кулдаун снимает на всё это время
        public ProtoIt AbilityInUseFilter = It
            .Chain<AbilityIdComponent>()
            .Inc<AbilityUsingComponent>()
            .Inc<OwnerLinkComponent>()
            .End();

        public ProtoIt ExistsAbilityFilter = It
            .Chain<AbilityIdComponent>()
            .Inc<OwnerLinkComponent>()
            .Inc<ActiveAbilityComponent>()
            .End();
        
        public void BuildAbility(
            ProtoEntity abilityEntity,
            ref ProtoPackedEntity ownerEntity,
            AbilityConfiguration abilityConfiguration,
            ref AbilityBuildData buildData)
        {
            var packedAbility = World.PackEntity(abilityEntity);
            ref var slotComponent = ref Slot.GetOrAddComponent(abilityEntity);
            ref var abilityIdComponent = ref AbilityId.GetOrAddComponent(abilityEntity);
            ref var cooldownComponent = ref Cooldown.GetOrAddComponent(abilityEntity);
            ref var cooldownStateComponent = ref CooldownState.GetOrAddComponent(abilityEntity);
            ref var durationComponent = ref Duration.GetOrAddComponent(abilityEntity);

            ownerEntity.AddChild(abilityEntity, world);
            
            slotComponent.SlotType = buildData.Slot;
            abilityIdComponent.AbilityId = buildData.AbilityId;

            ref var tagsComponent = ref AbilityTags.GetOrAddComponent(abilityEntity);
            tagsComponent.Tags = abilityConfiguration.abilityTags;
            tagsComponent.BlockedBy = abilityConfiguration.activationBlockedTags;

            foreach (var abilityBehaviour in abilityConfiguration.abilityBehaviours)
                abilityBehaviour.Compose(World, abilityEntity);
        }

        
#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetAbilityById(ref ProtoPackedEntity ownerEntity, AbilityId abilityId,
            out ProtoEntity resultAbility)
        {
            foreach (var abilityEntity in AbilityFilter)
            {
                ref var ownerLinkComponent = ref ownershipAspect.OwnerLink.Get(abilityEntity);
                if (!ownerEntity.Equals(ownerLinkComponent.Value)) continue;

                ref var abilityIdComponent = ref AbilityId.Get(abilityEntity);
                if (abilityId != abilityIdComponent.AbilityId) continue;

                resultAbility = abilityEntity;
                return true;
            }

            resultAbility = _invalidEntity;
            return false;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetExistsAbility(int abilityId, ref ProtoPackedEntity targetEntity)
        {
            foreach (var abilityEntity in ExistsAbilityFilter)
            {
                ref var abilityIdComponent = ref AbilityId.Get(abilityEntity);
                ref var ownerLinkComponent = ref ownershipAspect.OwnerLink.Get(abilityEntity);

                if (abilityIdComponent.AbilityId != abilityId ||
                    !ownerLinkComponent.Value.Equals(targetEntity))
                {
                    continue;
                }

                return (int)abilityEntity;
            }

            return -1;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProtoEntity GetActivatedAbility(ProtoEntity ownerEntity)
        {
            ref var abilityMap = ref AbilityMap.Get(ownerEntity);
            foreach (var abilityMapAbilityEntity in abilityMap.AbilitySlots)
            {
                ref var packedAbility = ref abilityMapAbilityEntity.Value;
                if (!packedAbility.Unpack(World, out var abilityEntity)) continue;
                
                if (!AbilityUsing.Has(abilityEntity)) continue;
                if (CompleteAbility.Has(abilityEntity)) continue;
                return  abilityEntity;
            }

            return default;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ChangeInHandAbility(ProtoEntity entity, ProtoEntity newAbility)
        {
            ref var targetInHandComponent = ref AbilityInHandLink.Get(entity);
            var abilityEntity = targetInHandComponent.AbilityEntity;

            if (abilityEntity.Unpack(World, out var previousAbility))
            {
                if (previousAbility.Equals(newAbility))
                    return;

                InHand.TryRemove(previousAbility);
            }

            if (!InHand.Has(newAbility))
                InHand.Add(newAbility);

            abilityEntity = World.PackEntity(newAbility);
            targetInHandComponent.AbilityEntity = abilityEntity;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        // На владельце есть тег, с которым способность не начинается
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsActivationBlocked(ProtoEntity ownerEntity, ProtoEntity abilityEntity)
        {
            if (!AbilityTags.Has(abilityEntity))
                return false;

            ref var tags = ref AbilityTags.Get(abilityEntity);
            return TagsAspect.Get(ownerEntity).HasAny(tags.BlockedBy);
        }

        // Способность можно начать сейчас. Готова, кулдаун прошёл, теги владельца её не запрещают
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsAbilityReady(ProtoEntity ownerEntity, ProtoEntity abilityEntity)
        {
            return Active.Has(abilityEntity)
                   && IsAbilityCooldownPassed(abilityEntity)
                   && !IsActivationBlocked(ownerEntity, abilityEntity);
        }

        // Первая способность владельца, у которой есть все теги из tags. Пустой набор не находит ничего,
        // иначе он совпал бы с любой способностью. Теги внутри владельца считаются уникальными,
        // при двух подходящих какая из них найдётся, не определено.
        public bool TryGetAbilityByTags(ProtoEntity ownerEntity, TagId tags, out ProtoEntity abilityEntity)
        {
            abilityEntity = _invalidEntity;
            if (tags.IsEmpty || !AbilityMap.Has(ownerEntity))
                return false;

            ref var map = ref AbilityMap.Get(ownerEntity);
            if (!map.Abilities.IsCreated)
                return false;

            foreach (var packed in map.Abilities)
            {
                if (!packed.Unpack(World, out var ability) || !AbilityTags.Has(ability))
                    continue;

                ref var abilityTags = ref AbilityTags.Get(ability);
                if (!abilityTags.Tags.HasAll(tags))
                    continue;

                abilityEntity = ability;
                return true;
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsAbilityCooldownPassed(ProtoEntity abilityEntity)
        {
            //проверяем кулдаун абилки, если он не прошел - игнорируем
            if (!Cooldown.Has(abilityEntity) || !CooldownState.Has(abilityEntity))
                return true;

            ref var coolDownComponent = ref Cooldown.Get(abilityEntity);
            ref var coolDownStateComponent = ref CooldownState.Get(abilityEntity);
            var timePassed = (GameTime.Time - coolDownStateComponent.LastTime) - coolDownComponent.Value;
            return timePassed > 0;
        }


#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProtoPackedEntity GetAbilityBySlot(ProtoEntity ownerEntity, int slotId)
        {
            if(AbilityMap.Has(ownerEntity) == false)
                return default;
            
            ref var abilityMapComponent = ref AbilityMap.Get(ownerEntity);
            var abilityMap = abilityMapComponent.AbilitySlots;

            abilityMap.TryGetValue(slotId,out var packedAbility);
            return packedAbility;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetAbilitySlot(ProtoEntity ownerEntity, ProtoEntity abilityEntity)
        {
            ref var abilityMap = ref AbilityMap.Get(ownerEntity);

            foreach (var abilityPair in abilityMap.AbilitySlots)
            {
                ref var abilityPacked = ref abilityPair.Value;
                if (!abilityPacked.Unpack(World, out var targetAbility)) continue;
                if (abilityEntity.Equals(targetAbility)) return abilityPair.Key;
            }

            return -1;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsAnyAbilityInUse(ProtoEntity entity)
        {
            if (!AbilityMap.Has(entity)) return false;

            ref var abilityMapComponent = ref AbilityMap.Get(entity);
            var abilityMap = abilityMapComponent.AbilitySlots;
            
            foreach (var pair in abilityMap)
            {
                var packedAbility = pair.Value;
                if (!packedAbility.Unpack(World, out var abilityEntity))
                    continue;

                if (AbilityUsing.Has(abilityEntity)) return true;
            }
            return false;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProtoPackedEntity GetNonDefaultAbilityInUse(ProtoEntity entity)
        {
            if (!AbilityOwnerAspect.AbilityInProcessing.Has(entity))
                return default;

            ref var processingComponent = ref AbilityOwnerAspect
                .AbilityInProcessing.Get(entity);

            if (processingComponent.IsDefault) return default;

            return processingComponent.Ability;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProtoEntity GetActiveAbility(ref ProtoPackedEntity owner, ref AbilityId abilityId)
        {
            foreach (var abilityEntity in AbilityFilter)
            {
                ref var ownerLinkComponent = ref ownershipAspect.OwnerLink.Get(abilityEntity);
                if (!owner.Equals(ownerLinkComponent.Value))
                {
                    continue;
                }

                ref var abilityIdComponent = ref AbilityId.Get(abilityEntity);
                if (abilityId != abilityIdComponent.AbilityId) continue;

                return abilityEntity;
            }

            return default;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IsActiveAbilityEntity(ref ProtoPackedEntity owner, ProtoEntity targetAbility)
        {
            foreach (var abilityEntity in AbilityFilter)
            {
                ref var ownerLinkComponent = ref ownershipAspect.OwnerLink.Get(abilityEntity);
                if (!owner.Equals(ownerLinkComponent.Value))
                {
                    continue;
                }

                if (!targetAbility.Equals(abilityEntity))
                {
                    continue;
                }
                
                return (int)abilityEntity;
            }

            return -1;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ComposeAbilitySpecification(AbilitySpecification specification, ProtoEntity abilityEntity)
        {
            ref var radiusComponent = ref Radius.GetOrAddComponent(abilityEntity);
            ref var category = ref Category.GetOrAddComponent(abilityEntity);
            ref var relationship = ref Relationship.GetOrAddComponent(abilityEntity);
            ref var abilityCooldownComponent = ref CooldownState.GetOrAddComponent(abilityEntity);
            ref var cooldownComponent = ref Cooldown.GetOrAddComponent(abilityEntity);
            ref var baseCooldown = ref BaseCooldown.GetOrAddComponent(abilityEntity);

            baseCooldown.Value = specification.Cooldown;
            cooldownComponent.Value = specification.Cooldown;
            abilityCooldownComponent.LastTime = GameTime.Time - specification.Cooldown;
            radiusComponent.Value = specification.Radius;
            relationship.Value = specification.RelationshipId;
            category.Value = specification.CategoryId;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ActivateAbility(ProtoEntity entity, ProtoEntity abilityEntity)
        {
            // Без цели способность идёт без целей. Цели прошлого применения остались бы на владельце и ушли бы в каст
            if (Targets.Has(entity))
                Targets.Get(entity).Count = 0;

            PutInHandAndApply(entity, abilityEntity);
        }

        // Кладёт способность в руку и просит применить. Цели владельца уже стоят
        private void PutInHandAndApply(ProtoEntity entity, ProtoEntity abilityEntity)
        {
            var packedAbilityEntity = World.PackEntity(abilityEntity);
            ref var setInHand = ref SetInHandAbilitySelfRequest.GetOrAddComponent(entity);
            setInHand.Value = packedAbilityEntity;

            ref var abilityUseRequest = ref ApplyAbilitySelfRequest.GetOrAddComponent(entity);
            abilityUseRequest.Value = packedAbilityEntity;
        }

        /// <summary>
        /// Puts the ability in hand and applies it to the target. Any caller (AI, player input, game systems) uses this.
        /// </summary>
#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ActivateAbility(ProtoEntity entity, ProtoEntity abilityEntity, ProtoPackedEntity target)
        {
            SetTarget(entity, target);
            PutInHandAndApply(entity, abilityEntity);
        }

        /// <summary>
        /// Sets the single target the owner's next ability is applied to (copied into the ability context on apply).
        /// </summary>
#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetTarget(ProtoEntity entity, ProtoPackedEntity target)
        {
            ref var targets = ref Targets.GetOrAddComponent(entity);
            targets.Entities ??= new ProtoPackedEntity[12];
            targets.Entities[0] = target;
            targets.Count = 1;
        }

        // Добавляет ещё одну цель к целям следующего применения. Первую ставит SetTarget.
        // Цель, которая уже есть, и цель сверх ёмкости списка не добавляются
#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        public bool AddTarget(ProtoEntity entity, ProtoPackedEntity target)
        {
            ref var targets = ref Targets.GetOrAddComponent(entity);
            targets.Entities ??= new ProtoPackedEntity[12];
            if (targets.Count >= targets.Entities.Length)
                return false;

            for (var i = 0; i < targets.Count; i++)
            {
                if (targets.Entities[i].Equals(target))
                    return false;
            }

            targets.Entities[targets.Count++] = target;
            return true;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ActivateAbility( ProtoEntity abilityEntity)
        {
            if (!ownershipAspect.Owner.Has(abilityEntity)) return;

            ref var ownerLinkComponent = ref ownershipAspect.OwnerLink.Get(abilityEntity);
            if (!ownerLinkComponent.Value.Unpack(World, out var ownerEntity))
            {
                return;
            }

            ActivateAbility(ownerEntity, abilityEntity);
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ActivateAbilitySlot( int entity, int slot)
        {
            ref var setInHand = ref SetInHandAbilityBySlot.GetOrAddComponent((ProtoEntity)entity);
            setInHand.AbilityCellId = slot;

            ref var abilityUseRequest = ref ActivateAbilityBySlot.GetOrAddComponent((ProtoEntity)entity);
            abilityUseRequest.AbilitySlot = slot;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ActivateAbilityId(ref ProtoPackedEntity entity, int abilityId)
        {
            var requestEntity = World.NewEntity();
            ref var activateRequest = ref ActivateAbilityById.Add(requestEntity);
            activateRequest.AbilityId = abilityId;
            activateRequest.Target = entity;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        public bool TryGetInHandAbility( ProtoEntity entity, out ProtoEntity abilityEntity)
        {
            abilityEntity = _invalidEntity;
            if (!AbilityInHandLink.Has(entity))
                return false;

            ref var inHandAbility = ref AbilityInHandLink.Get(entity);
            if (!inHandAbility.AbilityEntity.Unpack(World, out var ability))
                return false;

            abilityEntity = ability;
            return true;
        }

#if ENABLE_IL2CPP
    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        public bool TryGetDefaultAbility(ProtoEntity entity, out ProtoEntity abilityEntity)
        {
            abilityEntity = _invalidEntity;
            if (!AbilityMap.Has(entity)) return false;

            ref var map = ref AbilityMap.Get(entity);

            foreach (var abilityPair in map.AbilitySlots)
            {
                ref var mapAbilityEntity = ref abilityPair.Value;
                if (!mapAbilityEntity.Unpack(World, out var abilityEntityValue)) continue;
                if (!Default.Has(abilityEntityValue)) continue;
                abilityEntity = abilityEntityValue;
                return true;
            }

            return false;
        }

#if ENABLE_IL2CPP
        [Il2CppSetOption(Option.NullChecks, false)]
        [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProtoEntity TryGetAbility(ProtoEntity entity, int slot)
        {
            if (!AbilityOwnerAspect.AbilityMap.Has(entity)) return default;

            ref var map = ref AbilityOwnerAspect.AbilityMap.Get(entity);
            if (!map.AbilitySlots.TryGetValue(slot, out var packedEntity))
                return default;

            return packedEntity.Unpack(World, out var ability)
                ? ability
                : default;
        }
    }
}