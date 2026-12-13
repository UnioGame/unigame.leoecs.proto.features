namespace Game.Code.Configuration.Runtime.Effects
{
    /// <summary>
    /// Что делать, если на цели уже живёт эффект того же конфига.
    /// </summary>
    public enum EffectStacking
    {
        // Эффекты живут рядом и работают каждый сам по себе
        None,

        // Новый эффект не создаётся, живой доживает до самого дальнего из двух сроков
        Refresh
    }
}