namespace UniGame.Ecs.Proto.Effects.Components
{
    using System;
    using Game.Code.Configuration.Runtime.Effects.Abstract;

    /// <summary>
    /// Ключ стака эффекта. Эффекты с одним ключом на одной цели сливаются в один. Ключ это конфиг эффекта.
    /// </summary>
#if ENABLE_IL2CPP
    using Unity.IL2CPP.CompilerServices;

    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    [Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
    [Serializable]
    public struct EffectStackComponent
    {
        public IEffectConfiguration Key;
    }
}