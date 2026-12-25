namespace Game.Ecs.Engagement.Systems
{
    using System;
    using System.Collections.Generic;
    using Aspects;
    using Components;
    using Components.Requests;
    using Core.Components;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Tools;
    using UniGame.Ecs.Proto.Movement.Components;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
    using UniGame.LeoEcs.Shared.Components;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;

    /// <summary>
    /// Раздаёт места у целей всем атакующим ближнего боя сразу, каждый кадр. Целей у атакующего несколько,
    /// распределитель выбирает и цель, и место. Места у цели стоят слоями, дальний слой атакующий берёт,
    /// только если достаёт с него ударом. Новое место берётся, когда юнит у схватки (одна из целей
    /// ближе claimRange, или он ждёт), своё место держится и издалека.
    /// Место не годится, если под ним нет NavMesh или там бьётся юнит, которому место не раздают.
    /// Кому места не досталось, ждёт или ищет его снаружи (WaitingForSpotComponent), если у него нет SkipWaitingComponent.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class AssignSpotsSystem : IProtoRunSystem
    {
        private struct Attacker
        {
            public ProtoEntity Entity;
            public ProtoPackedEntity Target;
            public float Reach;
        }

        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private EngagementSettings _settings;
        private SpotRejections _rejections;

        // Всё ниже живёт один проход и очищается в его конце
        private readonly SpotSolver _solver = new();
        private readonly Dictionary<int, int> _ringByEntity = new();
        private readonly HashSet<int> _attackerSet = new();
        private readonly List<Attacker> _attackers = new();
        private readonly int[] _candidateRings = new int[EngageSelfRequest.Max * SpotTools.MaxLayers];
        private readonly float[] _candidateCosts = new float[EngageSelfRequest.Max * SpotTools.MaxLayers];
        // Самая большая дальность удара ближнего боя среди атакующих. По ней считаем, сколько слоёв у целей
        private float _meleeReach;

        private ProtoItExc _rings = It
            .Chain<SpotRingComponent>()
            .Inc<TransformPositionComponent>()
            .Exc<PrepareToDeathComponent>()
            .End();

        private ProtoItExc _engaging = It
            .Chain<EngageSelfRequest>()
            .Inc<TransformPositionComponent>()
            .Inc<NavMeshAgentComponent>()
            .Exc<PrepareToDeathComponent>()
            .End();

        private ProtoIt _fighters = It
            .Chain<EngagedComponent>()
            .Inc<NavMeshAgentComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        public void Run()
        {
            foreach (var entity in _engaging)
            {
                ref var request = ref _engagementAspect.Engage.Get(entity);
                if (request.Count > 0 && request.Reach <= _settings.maxMeleeReach)
                    _meleeReach = math.max(_meleeReach, request.Reach);
            }

            foreach (var target in _rings)
                AddLayers(target);

            foreach (var entity in _engaging)
            {
                ref var request = ref _engagementAspect.Engage.Get(entity);
                AddAttacker(entity, ref request);
            }

            // Бьющийся юнит, которому место не раздают, стоит и не уйдёт. Рядом с ним места нет
            foreach (var fighter in _fighters)
            {
                if (!_attackerSet.Contains((int)fighter))
                    BlockAround(fighter);
            }

            SolveAndApply();
        }

        // Слои мест вокруг цели. Без атакующих ближнего боя слоёв столько же, сколько было
        private void AddLayers(ProtoEntity target)
        {
            ref var ring = ref _engagementAspect.SpotRing.Get(target);
            if (_meleeReach > 0f)
            {
                var reach = _meleeReach - _settings.holdMargin;
                ring.Layers = SpotTools.LayerCount(_settings.attackerRadius, _settings.spotGap, reach);
            }

            var center = _engagementAspect.Position.Get(target).Position;
            var root = SpotSolver.None;
            for (var layer = 0; layer < LayersOf(target); layer++)
            {
                var distance = SpotTools.LayerDistance(ring.Radius, _settings.attackerRadius, _settings.spotGap, layer);
                var count = SpotTools.SpotCount(_settings.attackerRadius, distance);
                var index = _solver.AddRing(center, count, distance, (int)target, root);
                if (layer == 0)
                    root = index;
            }

            _solver.LimitAttackers(root, ring.MaxAttackers);
            _ringByEntity[(int)target] = root;
        }

        private int LayersOf(ProtoEntity target) =>
            math.clamp(_engagementAspect.SpotRing.Get(target).Layers, 1, SpotTools.MaxLayers);

        private void AddAttacker(ProtoEntity entity, ref EngageSelfRequest request)
        {
            if (request.Reach > _settings.maxMeleeReach || request.Count == 0)
                return;

            var radius = SpotTools.BodyRadius(_engagementAspect, entity);
            var reach = request.Reach - _settings.holdMargin;

            var position = _engagementAspect.Position.Get(entity).Position;

            var hasClaim = _engagementAspect.SpotClaim.Has(entity);
            var claimed = default(ProtoEntity);
            if (hasClaim)
                hasClaim = _engagementAspect.SpotClaim.Get(entity).Target.Unpack(_world, out claimed);

            var currentRing = SpotSolver.None;
            var currentSpot = SpotSolver.None;
            var wasWaiting = false;
            var waitTarget = default(ProtoPackedEntity);
            var count = 0;

            // Новое место берём, только когда юнит уже у схватки. Это значит, что одна из его целей ближе
            // claimRange, или у него есть место, или он ждёт. Тогда сравниваем все его цели, даже дальние.
            // Иначе брали бы место за толпой у ближней цели, а свободная цель в паре шагов
            // в сравнение не попала бы
            var nearFight = hasClaim || _engagementAspect.Waiting.Has(entity);
            for (var i = 0; i < request.Count && !nearFight; i++)
            {
                if (request.GetTarget(i).Unpack(_world, out var target) && !target.Equals(entity)
                    && _ringByEntity.ContainsKey((int)target)
                    && IsNearRing(target, position))
                    nearFight = true;
            }

            if (!nearFight)
                return;

            for (var i = 0; i < request.Count; i++)
            {
                if (!request.GetTarget(i).Unpack(_world, out var target)
                    || target.Equals(entity)
                    || !_ringByEntity.TryGetValue((int)target, out var root))
                    continue;

                var layers = LayersOf(target);
                if (hasClaim && claimed.Equals(target))
                {
                    ref var claim = ref _engagementAspect.SpotClaim.Get(entity);
                    if (claim.Layer < layers && claim.Index < _solver.SpotCount(root + claim.Layer))
                    {
                        currentRing = root + claim.Layer;
                        currentSpot = claim.Index;
                    }

                    wasWaiting = claim.WaitsForTarget;
                }

                // Кому места не достанется, ждёт у лучшей из целей, где вообще можно было взять место
                if (count == 0)
                    waitTarget = request.GetTarget(i);

                // Слои одной цели идут подряд. Первый берём всегда, дальний, только если с него достаём.
                // Зазор до цели на слое одинаков для любого тела, крупный просто стоит дальше от центра
                for (var layer = 0; layer < layers; layer++)
                {
                    var ring = root + layer;
                    if (layer > 0 && SpotTools.LayerGap(_settings.attackerRadius, _settings.spotGap, layer) > reach)
                        break;

                    _candidateRings[count] = ring;
                    _candidateCosts[count] = request.GetCost(i) + layer * _settings.layerPenalty;
                    count++;
                }
            }

            if (count == 0)
                return;

            var locked = currentSpot != SpotSolver.None && IsFightingOn(entity, claimed);
            var ownRing = _ringByEntity.TryGetValue((int)entity, out var own) ? own : SpotSolver.None;

            var index = _solver.AddAttacker(position, ownRing, currentRing, currentSpot, locked, wasWaiting, radius);
            for (var i = 0; i < count; i++)
                _solver.AddCandidate(index, _candidateRings[i], _candidateCosts[i]);

            _attackerSet.Add((int)entity);
            _attackers.Add(new Attacker { Entity = entity, Target = waitTarget, Reach = request.Reach });
        }

        // claimRange рассчитан на цель обычного размера. У цели крупнее (здание) он растёт на разницу радиусов.
        // Иначе её центр всегда дальше claimRange, и места у неё не взять.
        private bool IsNearRing(ProtoEntity target, float3 position)
        {
            var extra = math.max(0f, _engagementAspect.SpotRing.Get(target).Radius - _settings.attackerRadius);
            var range = _settings.claimRange + extra;
            return SpotTools.FlatDistanceSq(_engagementAspect.Position.Get(target).Position, position) <= range * range;
        }

        private bool IsFightingOn(ProtoEntity entity, ProtoEntity target)
        {
            if (!_engagementAspect.Engaged.Has(entity))
                return false;

            return _engagementAspect.Engaged.Get(entity).Target.Unpack(_world, out var engaged) && engaged.Equals(target);
        }

        private void BlockAround(ProtoEntity fighter)
        {
            var agent = _engagementAspect.Agent.Get(fighter).Value;
            if (agent == null || !agent.isActiveAndEnabled)
                return;

            var position = _engagementAspect.Position.Get(fighter).Position;
            var reach = _settings.attackerRadius + SpotTools.BodyRadius(_engagementAspect, fighter);
            var reachSq = reach * reach * 0.8f;
            var own = _ringByEntity.TryGetValue((int)fighter, out var ownRing) ? ownRing : SpotSolver.None;

            for (var ring = 0; ring < _solver.RingCount; ring++)
            {
                if (ring == own || !_solver.IsWanted(ring) || !_solver.IsNear(ring, position, reach))
                    continue;

                for (var spot = 0; spot < _solver.SpotCount(ring); spot++)
                {
                    if (SpotTools.FlatDistanceSq(_solver.SpotPosition(ring, spot), position) < reachSq)
                        _solver.Block(ring, spot);
                }
            }
        }

        private void SolveAndApply()
        {
            if (_attackers.Count > 0)
            {
                BlockWithoutNavMesh();
                _solver.Solve(_settings.currentSpotBonus, _settings.crowdPenalty, _settings.attackerRadius);
                _solver.CountRejections(_rejections);

                for (var i = 0; i < _attackers.Count; i++)
                    Apply(_attackers[i], _solver.GetResult(i));
            }

            _solver.Clear();
            _meleeReach = 0f;
            _ringByEntity.Clear();
            _attackerSet.Clear();
            _attackers.Clear();
        }

        // NavMesh проверяем только у колец, за места в которых кто-то спорит
        private void BlockWithoutNavMesh()
        {
            for (var ring = 0; ring < _solver.RingCount; ring++)
            {
                if (!_solver.IsWanted(ring))
                    continue;

                for (var spot = 0; spot < _solver.SpotCount(ring); spot++)
                {
                    if (!SpotTools.HasNavMesh(_solver.SpotPosition(ring, spot)))
                        _solver.Block(ring, spot);
                }
            }
        }

        private void Apply(Attacker attacker, SpotAssignment result)
        {
            var entity = attacker.Entity;
            if (result.Ring == SpotSolver.None)
            {
                Wait(attacker);
                return;
            }

            // Цель берём из назначенного кольца. Распределитель мог выбрать любую из целей атакующего
            var target = (ProtoEntity)_solver.RingTag(result.Ring);

            if (_engagementAspect.Waiting.Has(entity))
                _engagementAspect.Waiting.Del(entity);

            // Тело крупнее опорного стоит дальше от центра на разницу тел
            var radius = SpotTools.BodyRadius(_engagementAspect, entity);
            var distance = _solver.RingDistance(result.Ring) + radius - _settings.attackerRadius;

            ref var claim = ref _engagementAspect.SpotClaim.GetOrAdd(entity);
            claim.Target = _world.PackEntity(target);
            claim.Layer = result.Ring - _solver.RingRoot(result.Ring);
            claim.Index = result.Spot;
            claim.Offset = SpotTools.Offset(result.Spot, _solver.SpotCount(result.Ring), distance);
            claim.WaitsForTarget = result.WaitsForTarget;
        }

        private void Wait(Attacker attacker)
        {
            var entity = attacker.Entity;
            if (_engagementAspect.SpotClaim.Has(entity))
                _engagementAspect.SpotClaim.Del(entity);

            // Кто не ждёт места, идёт дальше. Ведёт его уже не эта фича
            if (_engagementAspect.SkipWaiting.Has(entity))
            {
                if (_engagementAspect.Waiting.Has(entity))
                    _engagementAspect.Waiting.Del(entity);
                return;
            }

            ref var waiting = ref _engagementAspect.Waiting.GetOrAdd(entity);
            waiting.Target = attacker.Target;
            waiting.Reach = attacker.Reach;
        }
    }
}