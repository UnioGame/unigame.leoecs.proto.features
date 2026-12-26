namespace UniGame.Ecs.Proto.Gameplay.Armor.Systems
{
    using System;
    using Characteristics.Armor.Aspects;
    using Damage.Aspects;
    using Damage.Components.Request;
    using LeoEcs.Shared.Extensions;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

    /// <summary>
    /// Плоская броня: каждый удар по цели с бронёй ослабляется на её значение, но не меньше 1 урона.
    /// Так броня наказывает частые слабые удары (10 → 7) сильнее редких сильных (30 → 27).
    /// Урон с признаком IgnoreArmor броня не замечает.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    [ECSDI]
    public class ApplyArmorToDamageSystem : IProtoRunSystem
    {
        // a hit through armor still deals at least this much damage
        private const float MinDamage = 1f;

        private ProtoWorld _world;
        private ArmorAspect _armorAspect;
        private DamageAspect _damageAspect;

        private ProtoIt _filter = It
            .Chain<ApplyDamageRequest>()
            .End();

        public void Run()
        {
            foreach (var entity in _filter)
            {
                ref var request = ref _damageAspect.ApplyDamage.Get(entity);
                if (request.Value <= 0f || request.IgnoreArmor)
                    continue;
                if (!request.Destination.Unpack(_world, out var destinationEntity))
                    continue;
                if (!_armorAspect.Armor.Has(destinationEntity))
                    continue;

                ref var armorComponent = ref _armorAspect.Armor.Get(destinationEntity);
                var reducedDamage = request.Value - armorComponent.Value;
                request.Value = reducedDamage < MinDamage ? MinDamage : reducedDamage;
            }
        }
    }
}
