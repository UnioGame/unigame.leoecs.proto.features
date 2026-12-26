namespace UniGame.Ecs.Proto.Effects
{
    using Aspects;
    using Components;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;

    /// <summary>
    /// Стак эффектов. Только что собранный эффект с ключом стака ищет на цели живой эффект с тем же ключом.
    /// Нашёл, тогда продлевает его и удаляется сам. Так периодический урон одного конфига не бьёт дважды.
    /// Стак со слоями ещё и отдаёт живому свои слои.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    public static class EffectStackTools
    {
        // Сливает эффект с живым того же ключа на цели. Вернул true, значит, сущности эффекта больше нет.
        // Мгновенный эффект не сливается, иначе второй удар в кадре пропал бы.
        public static bool TryMerge(ProtoWorld world, EffectAspect aspect, ProtoEntity effect, ProtoEntity target)
        {
            if (!aspect.Stack.Has(effect) || !aspect.Duration.Has(effect) || !aspect.List.Has(target))
                return false;

            ref var fresh = ref aspect.Duration.Get(effect);
            if (fresh.Duration == 0f)
                return false;

            ref var key = ref aspect.Stack.Get(effect);
            ref var list = ref aspect.List.Get(target);
            foreach (var packed in list.Effects)
            {
                if (!packed.Unpack(world, out var live) || live == effect || !aspect.Stack.Has(live) ||
                    !aspect.Duration.Has(live) || aspect.DestroyEffect.Has(live))
                    continue;

                ref var liveKey = ref aspect.Stack.Get(live);
                if (!ReferenceEquals(liveKey.Key, key.Key))
                    continue;

                // Живой мгновенный эффект доживает кадр, продлевать его нечего
                ref var liveDuration = ref aspect.Duration.Get(live);
                if (liveDuration.Duration == 0f)
                    continue;

                Refresh(ref liveDuration, fresh.Duration, fresh.CreatingTime);
                if (aspect.Layers.Has(effect) && aspect.Layers.Has(live))
                {
                    ref var liveLayers = ref aspect.Layers.Get(live);
                    liveLayers.Count = AddLayers(liveLayers.Count, aspect.Layers.Get(effect).Count, liveLayers.Max);
                }

                world.DelEntity(effect);
                return true;
            }

            return false;
        }

        // Слои после наложения. Наложение без числа даёт один слой, потолок ноль значит без потолка
        public static int AddLayers(int live, int added, int max)
        {
            var sum = live + Mathf.Max(1, added);
            return max > 0 ? Mathf.Min(sum, max) : sum;
        }

        // Конец срока не раньше, чем через duration от now. Отрицательный срок значит навсегда
        private static void Refresh(ref EffectDurationComponent live, float duration, float now)
        {
            if (live.Duration < 0f)
                return;

            if (duration < 0f)
            {
                live.Duration = duration;
                return;
            }

            var end = Mathf.Max(live.CreatingTime + live.Duration, now + duration);
            live.CreatingTime = now;
            live.Duration = end - now;
        }
    }
}