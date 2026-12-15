namespace Game.Ecs.Steering.Data
{
    using System;

    /// <summary>
    /// Общие настройки фичи, лежат в ассете фичи.
    /// </summary>
    [Serializable]
    public class SteeringSettings
    {
        // Приоритет запроса движения, который поставили напрямую, а не через SteeringTools. Так ходит ИИ.
        // Чем больше число, тем важнее. Приоритеты других фич лежат в их собственных настройках.
        public int requestPriority = 20;

        // Показывать над юнитами, какая фича ими сейчас управляет, и рисовать линию туда, куда они идут.
        // Работает только в редакторе. Видно в окне сцены, а в окне игры видно, если включены Gizmos.
        public bool drawGizmos = true;
    }
}