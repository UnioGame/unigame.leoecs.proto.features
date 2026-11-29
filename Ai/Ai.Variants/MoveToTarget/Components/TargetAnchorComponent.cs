namespace UniGame.Ecs.Proto.GameAi.MoveToTarget.Components
{
    using System;
    using Unity.Mathematics;

    /// <summary>
    /// Точка, которую юнит охраняет, например его пост. Когда ИИ выбирает, к кому идти, он считает
    /// близость целей от этой точки, а не от самого юнита. Так из двух врагов юнит пойдёт к тому,
    /// кто ближе к его посту. Без компонента близость считается от юнита.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct TargetAnchorComponent
    {
        public float3 Position;
    }
}