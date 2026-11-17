namespace UniGame.Ecs.Proto.Gameplay.Armor
{
    using System;
    using Cysharp.Threading.Tasks;
    using Damage;
    using LeoEcs.Shared.Extensions;
    using Leopotam.EcsProto;
    using Systems;

    /// <summary>
    /// Плоская броня в конвейере урона: перед списанием здоровья каждый удар ослабляется на броню цели.
    /// Добавь в список damageFeatures у Damage Feature; самой цели нужна характеристика Armor.
    /// </summary>
    [Serializable]
    public sealed class DamageArmorFeature : DamageSubFeature
    {
        public sealed override UniTask BeforeDamageSystem(IProtoSystems ecsSystems)
        {
            // reduce every hit by the flat armor of the target
            ecsSystems.Add(new ApplyArmorToDamageSystem());

            return UniTask.CompletedTask;
        }
    }
}
