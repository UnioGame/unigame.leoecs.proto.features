namespace Game.Ecs.Engagement.Converters
{
    using System;
    using Components;
    using Leopotam.EcsProto;
    using UniGame.LeoEcs.Converter.Runtime;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;
    using UnityEngine.AI;
    using UnityEngine.Serialization;

    /// <summary>
    /// Места для атакующих ближнего боя вокруг юнита. Без мест юнита бьют откуда достанут.
    /// Места стоят слоями вокруг тела радиуса radius, у юнита это его радиус в бою. У здания агента нет, радиус только для мест.
    /// В редакторе рисует места. Зелёное свободно, серое без NavMesh, красное занято (линия к тому, кто занял).
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public class SpotRingConverter : GameObjectConverter
#if UNITY_EDITOR
        , UniGame.LeoEcs.Converter.Runtime.Abstract.ILeoEcsGizmosDrawer
#endif
    {
        // Тело обычного атакующего, зазор и дальность удара от края минус зазор входа в бой для мест в редакторе.
        // В игре берутся из настроек и раздачи мест
        private const float DefaultAttackerRadius = 0.27f;
        private const float DefaultGap = 0.23f;
        private const float DefaultReach = 0.75f;

        // Сколько атакующих может бить юнита одновременно. Ноль значит, сколько влезет.
        [SerializeField]
        [Min(0)]
        [FormerlySerializedAs("spots")]
        private int maxAttackers;

        // Агент юнита. В бою его радиус сжимается до radius, вне боя возвращается.
        [SerializeField]
        private NavMeshAgent agent;

        // Радиус тела в бою, это половина ширины модели в позе покоя на 0.9. Модели соседей чуть заходят друг в друга.
        // У здания подбирается так, чтобы места легли на NavMesh вокруг него.
        [SerializeField]
        [Min(0.05f)]
        private float radius = 0.2f;

        protected override void OnApply(GameObject target, ProtoWorld world, ProtoEntity entity)
        {
            ref var ring = ref world.GetOrAddComponent<SpotRingComponent>(entity);
            ring.MaxAttackers = maxAttackers;
            ring.Radius = radius;
            ring.Layers = 1;

            if (agent == null)
                return;

            ref var combat = ref world.GetOrAddComponent<CombatRadiusComponent>(entity);
            combat.Value = radius;
            combat.Walk = agent.radius;
        }

#if UNITY_EDITOR
        public bool drawGizmos = true;

        [NonSerialized]
        private ProtoIt _claims;
        [NonSerialized]
        private ProtoWorld _claimsWorld;

        public void DrawGizmos(GameObject target)
        {
            if (!drawGizmos || target == null)
                return;

            Unity.Mathematics.float3 center = target.transform.position;
            var gap = DefaultGap;
            var attacker = DefaultAttackerRadius;
            var layers = Tools.SpotTools.LayerCount(attacker, gap, DefaultReach);

            var converter = target.GetComponent<ProtoEcsMonoConverter>();
            var world = converter != null ? converter.World : null;
            var self = default(ProtoEntity);
            var alive = Application.isPlaying && world != null && world.IsAlive()
                && converter.PackedEntity.Unpack(world, out self);
            if (alive)
            {
                var settings = world.GetGlobal<Data.EngagementSettings>();
                if (settings != null)
                {
                    gap = settings.spotGap;
                    attacker = settings.attackerRadius;
                }

                var pool = (ProtoPool<SpotRingComponent>)world.Pool(typeof(SpotRingComponent));
                if (pool.Has(self))
                    layers = Mathf.Clamp(pool.Get(self).Layers, 1, Tools.SpotTools.MaxLayers);
            }

            UnityEditor.Handles.color = new Color(1f, 1f, 1f, 0.25f);
            for (var layer = 0; layer < layers; layer++)
            {
                var distance = Tools.SpotTools.LayerDistance(radius, attacker, gap, layer);
                var count = Tools.SpotTools.SpotCount(attacker, distance);
                for (var i = 0; i < count; i++)
                {
                    var spot = center + Tools.SpotTools.Offset(i, count, distance);
                    Gizmos.color = NavMesh.SamplePosition(spot, out _, 0.3f, NavMesh.AllAreas) ? Color.green : Color.gray;
                    Gizmos.DrawWireSphere(spot, 0.1f);
                }

                UnityEditor.Handles.DrawWireDisc(center, Vector3.up, distance);
            }

            if (alive)
                DrawClaims(world, self, center);
        }

        // Занятые места красным, линия к тому, кто занял
        private void DrawClaims(ProtoWorld world, ProtoEntity self, Unity.Mathematics.float3 center)
        {
            // Мир пересоздаётся при перезапуске игры, а итератор привязан к своему миру
            if (_claims == null || _claimsWorld != world)
            {
                _claims = Leopotam.EcsProto.QoL.It.Chain<SpotClaimComponent>().End();
                _claims.Init(world);
                _claimsWorld = world;
            }

            var pool = (ProtoPool<SpotClaimComponent>)world.Pool(typeof(SpotClaimComponent));
            var positions = world.Pool(typeof(UniGame.LeoEcs.Shared.Components.TransformPositionComponent))
                as ProtoPool<UniGame.LeoEcs.Shared.Components.TransformPositionComponent>;

            Gizmos.color = Color.red;
            foreach (var entity in _claims)
            {
                ref var claim = ref pool.Get(entity);
                if (!claim.Target.Unpack(world, out var claimTarget) || !claimTarget.Equals(self))
                    continue;

                var spot = center + claim.Offset;
                Gizmos.DrawWireSphere(spot, 0.15f);
                if (positions != null && positions.Has(entity))
                    Gizmos.DrawLine(spot, positions.Get(entity).Position);
            }
        }
#endif
    }
}