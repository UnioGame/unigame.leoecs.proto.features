namespace Game.Ecs.Engagement.Systems
{
    using System;
    using Aspects;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.Ecs.Proto.Movement.Components;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

    /// <summary>
    /// Агент с местом у цели или в бою сжимается до радиуса боя, иначе возвращает радиус хода. Так вокруг цели
    /// встаёт больше атакующих, идущий на место не расталкивает соседей, а на ходу юниты держат дистанцию.
    /// Путь мимо стен это не меняет, он идёт по запечённому NavMesh.
    /// Радиус обхода у агента один, поэтому его и меняем, второго коллайдера нет.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ApplyCombatRadiusSystem : IProtoRunSystem
    {
        private EngagementAspect _engagementAspect;

        private ProtoIt _claimed = It
            .Chain<CombatRadiusComponent>()
            .Inc<SpotClaimComponent>()
            .Inc<NavMeshAgentComponent>()
            .End();

        // Бьёт без места, например цель без мест вокруг
        private ProtoItExc _fighting = It
            .Chain<CombatRadiusComponent>()
            .Inc<EngagedComponent>()
            .Inc<NavMeshAgentComponent>()
            .Exc<SpotClaimComponent>()
            .End();

        private ProtoItExc _walking = It
            .Chain<CombatRadiusComponent>()
            .Inc<NavMeshAgentComponent>()
            .Exc<EngagedComponent>()
            .Exc<SpotClaimComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _claimed)
                SetRadius(entity, _engagementAspect.CombatRadius.Get(entity).Value);

            foreach (var entity in _fighting)
                SetRadius(entity, _engagementAspect.CombatRadius.Get(entity).Value);

            foreach (var entity in _walking)
                SetRadius(entity, _engagementAspect.CombatRadius.Get(entity).Walk);
        }

        // Каждая запись уходит в движок навигации, поэтому пишем, только когда радиус другой
        private void SetRadius(ProtoEntity entity, float radius)
        {
            var agent = _engagementAspect.Agent.Get(entity).Value;
            if (agent != null && agent.radius != radius)
                agent.radius = radius;
        }
    }
}