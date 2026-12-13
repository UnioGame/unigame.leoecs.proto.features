namespace UniGame.Proto.Ability
{
    using System;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Proto;
    using Unity.Collections;

    /// <summary>
    /// Контекст одного применения способности: чья она, какая именно и по каким целям. Живёт на сущности
    /// таймлайна, пока он играет.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct AbilityContextComponent : IProtoAutoReset<AbilityContextComponent>
    {
        public ProtoPackedEntity abilityOwner;
        public ProtoPackedEntity abilityEntity;
        public NativeList<ProtoPackedEntity> targets;
        
        public void SetHandlers(IProtoPool<AbilityContextComponent> pool) => pool.SetResetHandler(AutoReset);
        
        public static void AutoReset(ref AbilityContextComponent c)
        {
            if (c.targets.IsCreated)
            {
                c.targets.Clear();
            }
            else
            {
                c.targets = new NativeList<ProtoPackedEntity>(12, Allocator.Persistent);
            }
        }

        // Сколько целей у применения. Шаги бьют каждую
        public int TargetCount() => targets.IsCreated ? targets.Length : 0;

        public ProtoPackedEntity GetTarget(int index) => targets[index];

        public ProtoPackedEntity FirstTarget()
        {
            if (targets.Length > 0)
            {
                return targets[0];
            }

            return default;
        }
    }
}