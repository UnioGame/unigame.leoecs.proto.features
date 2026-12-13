namespace Game.Modules.leoecs.proto.features.Ability.SubFeatures.Effects.Systems
{
    using System;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.Ecs.Proto.Ability.Aspects;
    using UniGame.Ecs.Proto.Ability.SubFeatures.FakeTimeline.Aspects;
    using UniGame.Ecs.Proto.Ability.SubFeatures.FakeTimeline.Components.Requests;
    using UniGame.Ecs.Proto.Effects;
    using UniGame.Ecs.Proto.Effects.Aspects;
    using UniGame.Ecs.Proto.Effects.Components;
    using UniGame.Ecs.Proto.Effects.Data;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Extensions;

    /// <summary>
    /// Шаг способности «наложить эффекты». Накладывает эффекты шага на каждую цель применения, источник
    /// это владелец способности. Эффекты шага по одной цели это один удар, они делят контекст HitContext.
    /// У каждой цели свой удар и своя цепь перескоков.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ApplyAbilityEffectsSystem : IProtoInitSystem, IProtoRunSystem
    {
        // Сколько перескоков у удара способности. Удар перескока дальше не идёт
        private const int AbilityHitChain = 1;

        private ProtoWorld _world;
        
        private AbilityAspect _abilityAspect;
        private EffectAspect _effectAspect;
        private TimelineAspect _timelineAspect;

        private ProtoIt _applyEffectsFilter = It
            .Chain<EffectsComponent>()
            .Inc<ExecuteTimelinePlayableRequest>()
            .End();

        public void Init(IProtoSystems systems)
        {
            _world = systems.GetWorld();
        }

        public void Run()
        {
            foreach (var applyEffectsRequest in _applyEffectsFilter)
            {
                ref var executeComponent = ref _timelineAspect.TimelineExecute.Get(applyEffectsRequest);
                if (!executeComponent.TimelineContextEntity.Unpack(_world, out var contextEntity))
                {
                    continue;
                }

                ref var abilityContextComponent = ref _abilityAspect.AbilityContext.Get(contextEntity);
                var source = abilityContextComponent.abilityOwner;
                var targetCount = abilityContextComponent.TargetCount();

                ref var effectsComponent = ref _effectAspect.EffectsComponent.Get(applyEffectsRequest);

                // Без целей запросы эффектов всё равно создаются, с пустой целью
                var count = targetCount > 0 ? targetCount : 1;
                for (var i = 0; i < count; i++)
                {
                    var target = targetCount > 0 ? abilityContextComponent.GetTarget(i) : default;

                    // Удар способности может перескочить один раз
                    var hit = new HitContext
                    {
                        ChainLeft = AbilityHitChain,
                        Effects = effectsComponent.Effects,
                        EffectsOwner = _world.PackEntity(applyEffectsRequest),
                        HasEffectsOwner = true,
                    };
                    effectsComponent.Effects.CreateRequests(_world, source, target, hit);
                }
            }
        }
    }
}