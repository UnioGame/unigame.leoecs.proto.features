namespace Game.Ecs.Route.Data
{
    using System;

    [Serializable]
    public class RouteSettings
    {
        // Ближе этого (метры) точка считается пройденной, даже если юнит не пересёк её линию.
        public float waypointReach = 1.5f;

        // Насколько для юнита важно идти по маршруту, если другие фичи ведут его в другое место.
        // Чем больше число, тем важнее. Должно быть больше, чем у ИИ, и меньше, чем у боя.
        public int steeringPriority = 30;
    }
}