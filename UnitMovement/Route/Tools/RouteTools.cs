namespace Game.Ecs.Route.Tools
{
    using Components;
    using Unity.Mathematics;

    /// <summary>
    /// Геометрия маршрута на плоскости XZ. Высота точек и юнитов не учитывается.
    /// </summary>
    public static class RouteTools
    {
        // Считает для каждой точки «вперёд» (биссектриса поворота) и «вбок». Вбок на повороте длиннее,
        // только так сдвиг на 1 держит юнита в метре от оси и до поворота, и после.
        public static void BuildFrames(float3[] points, float3[] forward, float3[] side)
        {
            var count = points.Length;
            for (var i = 0; i < count; i++)
            {
                var dirIn = i > 0 ? FlatDirection(points[i - 1], points[i]) : float3.zero;
                var dirOut = i < count - 1 ? FlatDirection(points[i], points[i + 1]) : float3.zero;

                var bisector = dirIn + dirOut;
                bisector = math.lengthsq(bisector) > 1e-6f ? math.normalize(bisector) : new float3(0f, 0f, 1f);
                forward[i] = bisector;

                var segment = math.lengthsq(dirIn) > 0f ? dirIn : dirOut;
                var right = Right(bisector);
                var keep = math.lengthsq(segment) > 0f ? math.dot(right, Right(segment)) : 1f;
                side[i] = right / math.max(keep, 0.3f);
            }
        }

        // К какой точке маршрута идти с этого места. Обычно к концу ближайшего участка, а если юнит ещё
        // перед началом маршрута, то к первой точке. Возвращает -1, если точек нет.
        public static int NearestWaypoint(ref RouteComponent route, float3 position, out float distanceSq)
        {
            distanceSq = float.MaxValue;
            var points = route.Points;
            if (points == null || points.Length == 0)
                return -1;

            var unit = Flat(position);
            if (points.Length == 1)
            {
                distanceSq = math.distancesq(unit, Flat(points[0]));
                return 0;
            }

            var best = -1;
            for (var i = 0; i < points.Length - 1; i++)
            {
                var a = Flat(points[i]);
                var ab = Flat(points[i + 1]) - a;
                var t = math.saturate(math.dot(unit - a, ab) / math.max(math.lengthsq(ab), 1e-6f));
                var distance = math.distancesq(unit, a + ab * t);
                if (distance >= distanceSq)
                    continue;

                distanceSq = distance;
                best = i == 0 && t <= 0f ? 0 : i + 1;
            }

            return best;
        }

        private static float3 Flat(float3 point) => new(point.x, 0f, point.z);

        private static float3 FlatDirection(float3 from, float3 to)
        {
            var direction = Flat(to - from);
            return math.lengthsq(direction) > 1e-6f ? math.normalize(direction) : float3.zero;
        }

        // Вправо от направления на плоскости.
        private static float3 Right(float3 forward) => new(forward.z, 0f, -forward.x);
    }
}