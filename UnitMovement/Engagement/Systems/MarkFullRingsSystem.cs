namespace Game.Ecs.Engagement.Systems
{
    using System;
    using System.Collections.Generic;
    using Aspects;
    using Components;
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
    /// Отмечает цели, у которых ни в одном слое нет места для нового атакующего или уже стоит потолок атакующих.
    /// Полнота считается по самим местам, а не по тем, кто ждёт снаружи. Иначе ожидающий ушёл бы
    /// к другой цели, отметка пропала бы, и на следующем кадре он вернулся бы обратно.
    /// Стоит после занятия мест и входа в бой. Так она видит места, занятые в этом кадре, и тех, кто в нём уже бьётся.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class MarkFullRingsSystem : IProtoRunSystem
    {
        private ProtoWorld _world;
        private EngagementAspect _engagementAspect;
        private EngagementSettings _settings;

        private readonly List<(float3 Point, ProtoEntity Owner)> _taken = new();
        // Сколько атакующих заняли место у цели, по номеру цели. Живёт один проход
        private readonly Dictionary<int, int> _attackersAt = new();

        private ProtoIt _rings = It
            .Chain<SpotRingComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        private ProtoIt _claims = It
            .Chain<SpotClaimComponent>()
            .End();

        private ProtoIt _bodies = It
            .Chain<NavMeshAgentComponent>()
            .Inc<TransformPositionComponent>()
            .End();

        public void Run()
        {
            SpotTools.CollectTaken(_world, _engagementAspect, _claims, _taken);
            _attackersAt.Clear();

            foreach (var entity in _claims)
            {
                if (_engagementAspect.SpotClaim.Get(entity).Target.Unpack(_world, out var claimed))
                    _attackersAt[(int)claimed] = _attackersAt.TryGetValue((int)claimed, out var count) ? count + 1 : 1;
            }

            foreach (var target in _rings)
            {
                var full = !_engagementAspect.PrepareToDeath.Has(target) && !HasFreeSpot(target);
                var marked = _engagementAspect.SpotRingFull.Has(target);

                if (full && !marked)
                    _engagementAspect.SpotRingFull.Add(target);
                else if (!full && marked)
                    _engagementAspect.SpotRingFull.Del(target);
            }
        }

        private bool HasFreeSpot(ProtoEntity target)
        {
            ref var ring = ref _engagementAspect.SpotRing.Get(target);
            if (ring.MaxAttackers > 0 && _attackersAt.TryGetValue((int)target, out var standing) && standing >= ring.MaxAttackers)
                return false;

            var center = _engagementAspect.Position.Get(target).Position;
            var radius = _settings.attackerRadius;
            var layers = math.clamp(ring.Layers, 1, SpotTools.MaxLayers);

            for (var layer = 0; layer < layers; layer++)
            {
                var distance = SpotTools.LayerDistance(ring.Radius, radius, _settings.spotGap, layer);
                var count = SpotTools.SpotCount(radius, distance);
                for (var i = 0; i < count; i++)
                {
                    var spot = center + SpotTools.Offset(i, count, distance);
                    if (SpotTools.IsFree(_engagementAspect, _bodies, _taken, spot, radius, target, target))
                        return true;
                }
            }

            return false;
        }
    }
}