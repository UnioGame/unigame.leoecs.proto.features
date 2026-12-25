namespace Game.Ecs.Engagement.Tools
{
    using System.Collections.Generic;
    using Aspects;
    using Data;
    using Leopotam.EcsProto;
    using UniGame.LeoEcs.Shared.Extensions;
    using Unity.Mathematics;
    using UnityEngine.AI;

    public static class SpotTools
    {
        // Тела соседей могут чуть заходить друг в друга, иначе места на самом касании мигали бы.
        // Соседа закрывает тот, кто ближе этой доли суммы тел.
        public const float Contact = 0.9f;

        // Соседние слои стоят ровно на расстоянии, где места друг другу ещё не мешают.
        // Без сантиметра допуска такое место закрывало бы округление.
        public const float ContactTolerance = 0.01f;

        // Где место номер index относительно центра цели. Места идут по кругу от +Z по часовой стрелке.
        public static float3 Offset(int index, int count, float distance)
        {
            var angle = 2f * math.PI * index / math.max(count, 1);
            return new float3(math.sin(angle), 0f, math.cos(angle)) * distance;
        }

        // На каком расстоянии от центра цели стоит место. Тела касаются, плюс зазор.
        public static float Distance(float targetRadius, float attackerRadius, float gap) =>
            targetRadius + attackerRadius + gap;

        // Расстояние от центра цели до слоя layer. Слой дальше предыдущего ровно настолько, чтобы стоящий сзади
        // не закрывал место перед собой.
        public static float LayerDistance(float targetRadius, float attackerRadius, float gap, int layer) =>
            targetRadius + attackerRadius + LayerGap(attackerRadius, gap, layer);

        // Зазор между краями тел атакующего и цели на слое layer. Крупный атакующий стоит дальше от центра
        // на разницу тел, поэтому зазор у него тот же.
        public static float LayerGap(float attackerRadius, float gap, int layer) =>
            gap + layer * 2f * Contact * attackerRadius;

        // Сколько тел радиуса attackerRadius встаёт по кругу на расстоянии distance, касаясь друг друга.
        // Тело не меньше расстояния закрывает собой весь круг, тогда место одно.
        public static int SpotCount(float attackerRadius, float distance)
        {
            if (attackerRadius >= distance)
                return 1;

            var half = math.asin(attackerRadius / distance);
            return math.max(1, (int)math.floor(math.PI / math.max(half, 1e-4f)));
        }

        // Ближе этого к цели ждущий мешал бы тем, кто стоит на местах, и тем, кто к ним идёт.
        // Это расстояние до внешнего слоя мест плюс поперечник ждущего.
        public static float WaitNear(EngagementAspect aspect, EngagementSettings settings, ProtoEntity entity, ProtoEntity target)
        {
            if (!aspect.SpotRing.Has(target))
                return 0f;

            ref var ring = ref aspect.SpotRing.Get(target);
            var radius = BodyRadius(aspect, entity);
            var outer = math.clamp(ring.Layers, 1, MaxLayers) - 1;
            var layer = LayerDistance(ring.Radius, settings.attackerRadius, settings.spotGap, outer);
            return layer + radius - settings.attackerRadius + radius * 2f;
        }

        // Дальше этого от центра цели ждущий не стоит. Это дальность удара от края плюс waitDistance, но не ближе near.
        public static float WaitFar(EngagementAspect aspect, EngagementSettings settings, ProtoEntity entity, ProtoEntity target,
            float reach, float near)
        {
            var bodies = BodyRadius(aspect, entity) + BodyRadius(aspect, target);
            return math.max(near, bodies + reach + settings.waitDistance);
        }

        // Направление от a к b по земле. Совпали, и направление +Z.
        public static float3 FlatDirection(float3 a, float3 b)
        {
            var direction = b - a;
            direction.y = 0f;
            return math.lengthsq(direction) > 1e-4f ? math.normalize(direction) : new float3(0f, 0f, 1f);
        }

        // Поворот направления по земле на angle радиан.
        public static float3 RotateFlat(float3 direction, float angle)
        {
            math.sincos(angle, out var sin, out var cos);
            return new float3(direction.x * cos + direction.z * sin, 0f, direction.z * cos - direction.x * sin);
        }

        // Сколько слоёв мест вокруг цели. Первый есть всегда, следующие, пока до них достаёт ударом.
        // reach это дальность удара от края тела минус зазор входа в бой.
        public static int LayerCount(float attackerRadius, float gap, float reach)
        {
            var layers = 1;
            while (layers < MaxLayers && LayerGap(attackerRadius, gap, layers) <= reach)
                layers++;
            return layers;
        }

        // Дальше и мест слишком много, и бить оттуда ближнему бою незачем.
        public const int MaxLayers = 4;

        // Радиус тела юнита. Это боевой радиус, у здания без агента радиус его мест, иначе радиус агента.
        // Агент на ходу шире тела, поэтому его радиус берётся последним. Нет ничего, и тело точка.
        public static float BodyRadius(EngagementAspect aspect, ProtoEntity entity)
        {
            if (aspect.CombatRadius.Has(entity))
                return aspect.CombatRadius.Get(entity).Value;

            if (aspect.SpotRing.Has(entity))
                return aspect.SpotRing.Get(entity).Radius;

            var agent = aspect.Agent.Has(entity) ? aspect.Agent.Get(entity).Value : null;
            return agent != null ? agent.radius : 0f;
        }

        // Расстояние по земле между краями тел. Меньше нуля, если тела заходят друг в друга.
        public static float EdgeDistance(EngagementAspect aspect, ProtoEntity entity, float3 position,
            ProtoEntity target, float3 targetPosition) =>
            math.sqrt(FlatDistanceSq(position, targetPosition)) - BodyRadius(aspect, entity) - BodyRadius(aspect, target);

        public static float FlatDistanceSq(float3 a, float3 b)
        {
            var d = a - b;
            d.y = 0f;
            return math.lengthsq(d);
        }

        // Идёт ли target на место в кольце у entity. Тот, кто сам ждёт entity, не идёт.
        public static bool IsComing(ProtoWorld world, EngagementAspect aspect, ProtoEntity target, ProtoEntity entity)
        {
            if (!aspect.SpotClaim.Has(target))
                return false;

            ref var claim = ref aspect.SpotClaim.Get(target);
            return !claim.WaitsForTarget && claim.Target.Unpack(world, out var claimed) && claimed.Equals(entity);
        }

        // Собирает в taken мировые точки всех занятых мест и тех, кто их занял. claims это фильтр по SpotClaimComponent.
        public static void CollectTaken(ProtoWorld world, EngagementAspect aspect, ProtoIt claims, List<(float3 Point, ProtoEntity Owner)> taken)
        {
            taken.Clear();

            foreach (var entity in claims)
            {
                ref var claim = ref aspect.SpotClaim.Get(entity);
                if (!claim.Target.Unpack(world, out var target) || !aspect.Position.Has(target))
                    continue;

                taken.Add((aspect.Position.Get(target).Position + claim.Offset, entity));
            }
        }

        // Можно ли встать на место. Нельзя, если рядом уже кто-то занял место, даже у соседней цели.
        // Нельзя рядом с бьющимся юнитом (он не уйдёт до конца боя) и без NavMesh под местом.
        // Остальные юниты, даже стоящие, место не загораживают. Их толкают в толпе, и кольцо мигало бы.
        // Сам атакующий и его цель не мешают тоже, bodies это все агенты с позицией.
        public static bool IsFree(EngagementAspect aspect, ProtoIt bodies, List<(float3 Point, ProtoEntity Owner)> taken,
            float3 spot, float radius, ProtoEntity attacker, ProtoEntity target) =>
            !IsBlocked(aspect, bodies, taken, spot, radius, attacker, target)
            && HasNavMesh(spot);

        public static bool HasNavMesh(float3 spot) =>
            NavMesh.SamplePosition(spot, out _, 0.3f, NavMesh.AllAreas);

        // Стоит ли на месте кто-то, кто не уйдёт. Это чужое занятое место или бьющийся юнит.
        // Сквозь такое место нельзя и пройти, поэтому по нему же проверяем дугу до места за спиной цели.
        // Место самой цели её кольцо не закрывает, кольцо едет вместе с ней.
        public static bool IsBlocked(EngagementAspect aspect, ProtoIt bodies, List<(float3 Point, ProtoEntity Owner)> taken,
            float3 spot, float radius, ProtoEntity attacker, ProtoEntity target)
        {
            foreach (var (point, owner) in taken)
            {
                if (owner.Equals(attacker) || owner.Equals(target))
                    continue;

                var separation = (radius + BodyRadius(aspect, owner)) * Contact - ContactTolerance;
                if (FlatDistanceSq(point, spot) < separation * separation)
                    return true;
            }

            foreach (var body in bodies)
            {
                if (body.Equals(attacker) || body.Equals(target) || !aspect.Engaged.Has(body))
                    continue;

                var bodyAgent = aspect.Agent.Get(body).Value;
                if (bodyAgent == null || !bodyAgent.isActiveAndEnabled)
                    continue;

                var reach = radius + BodyRadius(aspect, body);
                if (FlatDistanceSq(aspect.Position.Get(body).Position, spot) < reach * reach * 0.8f)
                    return true;
            }

            return false;
        }

        // Угол направления на атакующего в той же мере, что у мест кольца. 0 значит +Z, дальше по часовой стрелке.
        public static float Facing(float3 center, float3 attacker) =>
            math.atan2(attacker.x - center.x, attacker.z - center.z);

        // До какого угла от направления на атакующего кольцо видно ему напрямую. Дальше касательной
        // к кольцу места прячутся за целью. Атакующий внутри кольца прямо не видит ни одного места.
        public static float VisibleAngle(float spotDistance, float attackerDistance) =>
            attackerDistance <= spotDistance ? 0f : math.acos(spotDistance / attackerDistance);

        // Можно ли дойти до места index, не проходя сквозь закрытые места кольца. facing это угол на атакующего.
        // Место в пределах visible видно напрямую. До дальнего идём к касательной и вокруг цели в ту сторону,
        // где на дуге нет закрытых мест. Дуга начинается за полшага до касательной, место там стоит прямо на пути.
        // blocked хранит для каждого места кольца, закрыто ли оно.
        public static bool IsReachable(int index, int count, float facing, float visible, IReadOnlyList<bool> blocked)
        {
            var step = 2f * math.PI / math.max(count, 1);
            var angle = WrapAngle(index * step - facing);
            if (math.abs(angle) <= visible)
                return true;

            var start = math.max(visible - step * 0.5f, 0f);
            var turn = angle > 0f ? 1f : -1f;
            var far = math.abs(angle);
            var nearClear = true;
            var farClear = true;
            for (var i = 0; i < count; i++)
            {
                if (i == index || !blocked[i])
                    continue;

                var other = turn * WrapAngle(i * step - facing);
                if (other > start && other < far)
                    nearClear = false;
                else if (other > far || other < -start)
                    farClear = false;
            }

            return nearClear || farClear;
        }

        // Угол в пределах от −π до π.
        public static float WrapAngle(float angle)
        {
            var wrapped = math.fmod(angle + math.PI, 2f * math.PI);
            if (wrapped <= 0f)
                wrapped += 2f * math.PI;
            return wrapped - math.PI;
        }
    }
}