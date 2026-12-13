namespace UniGame.Ecs.Proto.Characteristics
{
    using System.Collections.Generic;
    using Base.Components;
    using UnityEngine;
    
    public static class ModificationExtensions
    {
        private const float HundredPercent = 100.0f;
        
        public static float Apply(this IEnumerable<Modification> modifications, float baseValue)
        {
            var currentValue = baseValue;
            foreach (var modification in modifications)
            {
                if (modification.isPercent) continue;
                currentValue += modification.baseValue * modification.counter;
            }

            var percentModification = HundredPercent;
            foreach (var modification in modifications)
            {
                if (!modification.isPercent) continue;
                percentModification += modification.baseValue * modification.counter;
            }

            currentValue *= percentModification / HundredPercent;

            return Mathf.Max(currentValue, 0.0f);
        }

        // Такая же модификация уже в списке, тогда растёт её счётчик, а не список.
        // Счётчик живёт в записи списка, у переданной модификации он не важен.
        public static void AddModification(this IList<Modification> modifications, Modification modification)
        {
            var index = IndexOfSame(modifications, modification);
            if (index < 0)
            {
                modification.counter = 1;
                modifications.Add(modification);
                return;
            }

            if (!modification.allowedSummation)
                return;

            var stored = modifications[index];
            stored.counter++;
            modifications[index] = stored;
        }

        // Снимает одно наложение. Последнее убирает запись из списка
        public static void RemoveModification(this IList<Modification> modifications, Modification modification)
        {
            var index = IndexOfSame(modifications, modification);
            if (index < 0)
                return;

            var stored = modifications[index];
            stored.counter--;
            if (stored.counter > 0)
                modifications[index] = stored;
            else
                modifications.RemoveAt(index);
        }

        // Та же модификация, что запись на сущности модификации, без учёта счётчика
        public static bool IsSame(this Modification modification, ref ModificationComponent stored, bool storedMaxLimit)
        {
            return stored.BaseValue.Equals(modification.baseValue)
                   && stored.IsPercent == modification.isPercent
                   && stored.AllowedSummation == modification.allowedSummation
                   && storedMaxLimit == modification.isMaxLimitModification;
        }

        // Та же модификация без учёта счётчика
        private static int IndexOfSame(IList<Modification> modifications, Modification modification)
        {
            for (var i = 0; i < modifications.Count; i++)
            {
                var stored = modifications[i];
                if (stored.baseValue.Equals(modification.baseValue)
                    && stored.isPercent == modification.isPercent
                    && stored.isMaxLimitModification == modification.isMaxLimitModification
                    && stored.allowedSummation == modification.allowedSummation)
                    return i;
            }

            return -1;
        }
    }
}