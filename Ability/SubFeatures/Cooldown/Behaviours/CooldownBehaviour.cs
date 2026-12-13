namespace UniGame.Ecs.Proto.Ability.SubFeatures.Cooldown.Behaviours
{
    using System;
    using Characteristics.Cooldown.Components;
    using Components;
    using FakeTimeline.Data;
    using LeoEcs.Shared.Extensions;
    using LeoEcs.Timer.Components;
    using Leopotam.EcsProto;

    /// <summary>
    /// Кулдаун способности. База кулдауна нужна модификациям, они считают от неё текущий кулдаун.
    /// </summary>
    [Serializable]
    public sealed class CooldownBehaviour : TimelineAbilityBehaviour
    {
        public float cooldownValue;

        public override void ComposeBehaviour(ProtoWorld world, ProtoEntity abilityEntity, ProtoEntity playableEntity)
        {
            ref var cooldownComponent = ref world.GetOrAddComponent<CooldownComponent>(abilityEntity);
            cooldownComponent.Value = cooldownValue;

            ref var baseCooldown = ref world.GetOrAddComponent<BaseCooldownComponent>(abilityEntity);
            baseCooldown.Value = cooldownValue;
            baseCooldown.Modifications ??= new System.Collections.Generic.List<Characteristics.Modification>();

            world.GetOrAddComponent<CooldownCompleteComponent>(abilityEntity);
            world.AddComponent<CooldownRestartPlayableComponent>(playableEntity);
        }
    }
}