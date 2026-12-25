namespace Game.Ecs.Engagement.Tests
{
    using Game.Ecs.Engagement.Tools;
    using NUnit.Framework;
    using Unity.Mathematics;

    public class SpotToolsTests
    {
        private const float Epsilon = 1e-4f;

        [Test]
        public void Offset_FirstSpot_LooksAlongPositiveZ()
        {
            var offset = SpotTools.Offset(0, 4, 2f);

            AssertNear(new float3(0f, 0f, 2f), offset);
        }

        [Test]
        public void Offset_SecondOfFour_IsClockwiseFromAbove()
        {
            // Сверху +Z вверх, +X вправо. По часовой стрелке после +Z идёт +X
            var offset = SpotTools.Offset(1, 4, 1f);

            AssertNear(new float3(1f, 0f, 0f), offset);
        }

        [Test]
        public void Offset_AllSpots_LieOnRingAtGroundLevel([Values(1, 3, 7, 12)] int count)
        {
            const float distance = 1.3f;

            for (var i = 0; i < count; i++)
            {
                var offset = SpotTools.Offset(i, count, distance);
                Assert.AreEqual(0f, offset.y, Epsilon, $"spot {i}");
                Assert.AreEqual(distance, math.length(offset), Epsilon, $"spot {i}");
            }
        }

        [Test]
        public void Offset_NeighbourSpots_AreEvenlySpaced([Values(3, 5, 8)] int count)
        {
            var step = math.distance(SpotTools.Offset(0, count, 1f), SpotTools.Offset(1, count, 1f));

            for (var i = 1; i < count; i++)
            {
                var next = (i + 1) % count;
                var gap = math.distance(SpotTools.Offset(i, count, 1f), SpotTools.Offset(next, count, 1f));
                Assert.AreEqual(step, gap, Epsilon, $"spots {i} and {next}");
            }
        }

        [Test]
        public void Offset_ZeroCount_GivesFiniteSpot()
        {
            // Кольцо без мест не должно давать NaN, иначе точка движения уедет в бесконечность
            var offset = SpotTools.Offset(0, 0, 1f);

            Assert.IsTrue(math.all(math.isfinite(offset)));
        }

        [Test]
        public void Distance_BodiesTouchPlusGap()
        {
            Assert.AreEqual(1f, SpotTools.Distance(0.5f, 0.4f, 0.1f), Epsilon);
        }

        [Test]
        public void LayerDistance_NextLayerDoesNotCloseSpotInFront()
        {
            var first = SpotTools.LayerDistance(0.2f, 0.27f, 0.23f, 0);
            var second = SpotTools.LayerDistance(0.2f, 0.27f, 0.23f, 1);

            Assert.AreEqual(0.7f, first, Epsilon);
            Assert.AreEqual(2f * 0.27f * SpotTools.Contact, second - first, Epsilon);
        }

        [Test]
        public void SpotCount_BodiesTouchAroundTroop()
        {
            // Вокруг мечника 7 мест в первом слое и 13 во втором
            Assert.AreEqual(7, SpotTools.SpotCount(0.27f, SpotTools.LayerDistance(0.2f, 0.27f, 0.23f, 0)));
            Assert.AreEqual(13, SpotTools.SpotCount(0.27f, SpotTools.LayerDistance(0.2f, 0.27f, 0.23f, 1)));
        }

        [Test]
        public void SpotCount_BodyWiderThanDistance_GivesAtLeastOne()
        {
            Assert.GreaterOrEqual(SpotTools.SpotCount(2f, 1f), 1);
            Assert.AreEqual(1, SpotTools.SpotCount(1f, 0f));
        }

        [Test]
        public void LayerGap_SameForAnyTarget()
        {
            // Зазор между краями тел это место минус оба тела. От размера цели он не зависит
            foreach (var target in new[] { 0.2f, 0.85f, 4.4f })
            {
                var gap = SpotTools.LayerDistance(target, 0.27f, 0.23f, 1) - target - 0.27f;
                Assert.AreEqual(SpotTools.LayerGap(0.27f, 0.23f, 1), gap, Epsilon, $"target {target}");
            }
        }

        [Test]
        public void LayerCount_StopsAtReach()
        {
            // Удар 1.05 от края минус зазор 0.3. Второй слой с зазором 0.72 м достаём, третий с 1.2 м уже нет
            Assert.AreEqual(2, SpotTools.LayerCount(0.27f, 0.23f, 0.75f));
            Assert.AreEqual(1, SpotTools.LayerCount(0.27f, 0.23f, 0.6f));
        }

        [Test]
        public void LayerCount_FirstLayerEvenWhenReachShorterThanGap()
        {
            Assert.AreEqual(1, SpotTools.LayerCount(0.27f, 0.23f, 0.1f));
        }

        [Test]
        public void LayerGap_SecondLayerOnlyForLongerReach()
        {
            // Гоблин бьёт на 1.05 от края, Громила на 0.9. Зазор второго слоя 0.72 м,
            // гоблин его достаёт, Громила нет. Тело бьющего на это не влияет, крупный стоит дальше от центра
            var second = SpotTools.LayerGap(0.27f, 0.23f, 1);

            Assert.LessOrEqual(second, 1.05f - 0.3f);
            Assert.Greater(second, 0.9f - 0.3f);
        }

        [Test]
        public void RotateFlat_KeepsLengthAndTurnsBothWays()
        {
            var forward = new float3(0f, 0f, 1f);
            var left = SpotTools.RotateFlat(forward, math.radians(40f));
            var right = SpotTools.RotateFlat(forward, -math.radians(40f));

            Assert.AreEqual(1f, math.length(left), Epsilon);
            Assert.AreEqual(math.cos(math.radians(40f)), math.dot(left, forward), Epsilon);
            Assert.AreEqual(-left.x, right.x, Epsilon);
            Assert.AreEqual(0f, left.y, Epsilon);
        }

        [Test]
        public void FlatDirection_IgnoresHeight_AndFallsBackOnSamePoint()
        {
            var direction = SpotTools.FlatDirection(float3.zero, new float3(3f, 5f, 0f));

            Assert.AreEqual(1f, direction.x, Epsilon);
            Assert.AreEqual(0f, direction.y, Epsilon);
            Assert.AreEqual(new float3(0f, 0f, 1f), SpotTools.FlatDirection(float3.zero, new float3(0f, 2f, 0f)));
        }

        [Test]
        public void FlatDistanceSq_IgnoresHeight()
        {
            var distance = SpotTools.FlatDistanceSq(new float3(0f, 0f, 0f), new float3(3f, 10f, 4f));

            Assert.AreEqual(25f, distance, Epsilon);
        }

        // Атакующий на +Z в 4 м от кольца радиусом 1.1. Прямо видно до 74 градусов
        private const float Attacker = 4f;
        private const float Ring = 1.1f;

        [Test]
        public void VisibleAngle_InsideRing_IsZero()
        {
            Assert.AreEqual(0f, SpotTools.VisibleAngle(Ring, 0.5f), Epsilon);
        }

        [Test]
        public void VisibleAngle_FarAway_ApproachesQuarterTurn()
        {
            Assert.AreEqual(math.acos(Ring / Attacker), SpotTools.VisibleAngle(Ring, Attacker), Epsilon);
            Assert.Greater(SpotTools.VisibleAngle(Ring, 100f), math.radians(89f));
        }

        [Test]
        public void WrapAngle_StaysWithinHalfTurn([Values(-7f, -3.2f, 0f, 3.1f, 3.2f, 7f)] float angle)
        {
            var wrapped = SpotTools.WrapAngle(angle);

            Assert.Greater(wrapped, -math.PI - Epsilon);
            Assert.LessOrEqual(wrapped, math.PI + Epsilon);
            Assert.AreEqual(math.cos(angle), math.cos(wrapped), Epsilon);
            Assert.AreEqual(math.sin(angle), math.sin(wrapped), Epsilon);
        }

        [Test]
        public void IsReachable_VisibleSpot_IgnoresBlockedNeighbours()
        {
            // Атакующий напротив места 0. Из пяти мест место 1 на 72 градусах видно напрямую
            Assert.IsTrue(SpotTools.IsReachable(0, 4, 0f, Visible(), new[] { false, true, true, true }));
            Assert.IsTrue(SpotTools.IsReachable(1, 5, 0f, Visible(), new[] { true, false, true, true, true }));
        }

        [Test]
        public void IsReachable_SideSpot_BehindTangent_NotBlockedByFront()
        {
            // Четыре места. Место 1 на 90 градусах уже за касательной, но переднее место 0 на пути к нему не стоит
            Assert.IsTrue(SpotTools.IsReachable(1, 4, 0f, Visible(), new[] { true, false, true, true }));
        }

        [Test]
        public void IsReachable_BackSpot_OpenWhenOneSideClear()
        {
            // Пять мест через 72 градуса. Место 2 на 144 за спиной цели справа, место 3 на 216 слева
            Assert.IsTrue(SpotTools.IsReachable(2, 5, 0f, Visible(), new[] { true, false, false, true, true }));
            Assert.IsTrue(SpotTools.IsReachable(2, 5, 0f, Visible(), new[] { true, true, false, false, false }));
        }

        [Test]
        public void IsReachable_BackSpot_ClosedWhenBothSidesBlocked()
        {
            // Справа на пути место 1, слева места 3 и 4
            Assert.IsFalse(SpotTools.IsReachable(2, 5, 0f, Visible(), new[] { false, true, false, true, false }));
            Assert.IsFalse(SpotTools.IsReachable(2, 5, 0f, Visible(), new[] { true, true, false, false, true }));
        }

        [Test]
        public void IsReachable_TurnsWithFacing()
        {
            // Атакующий сзади, на 180 градусах. Теперь место 0 за спиной цели, а места 2 и 3 перед ним
            var facing = math.PI;

            Assert.IsTrue(SpotTools.IsReachable(2, 5, facing, Visible(), new[] { false, true, false, true, true }));
            Assert.IsFalse(SpotTools.IsReachable(0, 5, facing, Visible(), new[] { false, true, false, false, true }));
            Assert.IsTrue(SpotTools.IsReachable(0, 5, facing, Visible(), new[] { false, true, false, false, false }));
        }

        private static float Visible() => SpotTools.VisibleAngle(Ring, Attacker);

        private static void AssertNear(float3 expected, float3 actual)
        {
            Assert.Less(math.distance(expected, actual), Epsilon, $"expected {expected}, got {actual}");
        }
    }
}