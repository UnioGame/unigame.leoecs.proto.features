namespace Game.Ecs.Engagement.Tests
{
    using Game.Ecs.Engagement.Tools;
    using NUnit.Framework;
    using Unity.Mathematics;

    public class SpotSolverTests
    {
        private const float Epsilon = 1e-4f;
        // Опорное тело. Соседние места равных тел закрываются ближе 0.9 м
        private const float Radius = 0.5f;
        // Обычное и крупное тело для тестов размера
        private const float Small = 0.3f;
        private const float Big = 0.6f;
        private const float Bonus = 1f;
        private const float Penalty = 1.5f;
        private const int None = SpotSolver.None;

        private SpotSolver _solver;

        [SetUp]
        public void SetUp() => _solver = new SpotSolver();

        [Test]
        public void IsNear_SkipsOnlyRingsOutOfReach()
        {
            var ring = _solver.AddRing(float3.zero, 8, 1f);
            var point = new float3(2.4f, 0f, 0f);

            Assert.IsTrue(_solver.IsNear(ring, point, 1.5f));
            Assert.IsFalse(_solver.IsNear(ring, point, 1.3f));
        }

        [Test]
        public void FreeRing_TakesNearestSpot()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var attacker = Attacker(new float3(0f, 0f, 5f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(attacker, ring, 0);
        }

        [Test]
        public void CurrentSpot_KeptWhenOtherIsSlightlyCloser()
        {
            // Место 1 сбоку дальше места 0 примерно на метр
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var attacker = Attacker(new float3(0.6f, 0f, 3f), ring, currentRing: ring, currentSpot: 1);

            _solver.Solve(1.5f, Penalty, Radius);

            AssertSpot(attacker, ring, 1);
        }

        [Test]
        public void CurrentSpot_LeftWhenOtherIsMuchCloser()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var attacker = Attacker(new float3(0.6f, 0f, 3f), ring, currentRing: ring, currentSpot: 1);

            _solver.Solve(0.3f, Penalty, Radius);

            AssertSpot(attacker, ring, 0);
        }

        [Test]
        public void LockedAttacker_KeepsSpotEvenIfOtherIsCloser()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var locked = Attacker(new float3(5f, 0f, 5f), ring, currentRing: ring, currentSpot: 0, locked: true);
            var newcomer = Attacker(new float3(0f, 0f, 1.2f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(locked, ring, 0);
            Assert.AreEqual(ring, _solver.GetResult(newcomer).Ring);
            Assert.AreNotEqual(0, _solver.GetResult(newcomer).Spot);
        }

        [Test]
        public void CurrentSpot_NotTakenByCloserNewcomer()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var owner = Attacker(new float3(0f, 0f, 4f), ring, currentRing: ring, currentSpot: 0);
            var newcomer = Attacker(new float3(0f, 0f, 1.5f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(owner, ring, 0);
            Assert.AreNotEqual(0, _solver.GetResult(newcomer).Spot);
        }

        [Test]
        public void SameSpot_GoesToCloserAttacker()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var far = Attacker(new float3(0f, 0f, 6f), ring);
            var near = Attacker(new float3(0f, 0f, 3f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(near, ring, 0);
            Assert.AreNotEqual(0, _solver.GetResult(far).Spot);
        }

        [Test]
        public void SpotBehindCrowd_TakenWhenNothingElseIsFree()
        {
            // Проход сквозь толпу это штраф, а не запрет. Иначе атакующий стоял бы без дела
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            Fighter(ring, 0);
            Fighter(ring, 1);
            Fighter(ring, 3);
            var attacker = Attacker(new float3(0f, 0f, 5f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(attacker, ring, 2);
        }

        [Test]
        public void SpotBehindCrowd_LosesToOtherTargetByPenalty()
        {
            // У ближней цели свободно только место за спиной, за толпой. У дальней свободно на виду.
            // Без штрафа путь за спину короче, со штрафом дальняя цель дешевле
            var crowded = _solver.AddRing(float3.zero, 4, 1f);
            Fighter(crowded, 0);
            Fighter(crowded, 1);
            Fighter(crowded, 3);
            var other = _solver.AddRing(new float3(8.2f, 0f, 5f), 4, 1f);
            var attacker = _solver.AddAttacker(new float3(0f, 0f, 5f), None, None, None, false, false, Radius);
            _solver.AddCandidate(attacker, crowded, 0f);
            _solver.AddCandidate(attacker, other, 0f);

            _solver.Solve(Bonus, 0f, Radius);
            Assert.AreEqual(crowded, _solver.GetResult(attacker).Ring, "без штрафа");

            _solver.Solve(Bonus, Penalty, Radius);
            Assert.AreEqual(other, _solver.GetResult(attacker).Ring, "со штрафом");
        }

        [Test]
        public void SpotOfApproachingAttacker_CountsAsCrowd()
        {
            // Хозяева мест 1 и 3 ещё идут к ним, но проход за спину всё равно лежит через их места
            var crowded = _solver.AddRing(float3.zero, 4, 1f);
            Fighter(crowded, 0);
            Attacker(new float3(4f, 0f, 0f), crowded, crowded, 1);
            Attacker(new float3(-4f, 0f, 0f), crowded, crowded, 3);
            var other = _solver.AddRing(new float3(8.2f, 0f, 5f), 4, 1f);
            var attacker = _solver.AddAttacker(new float3(0f, 0f, 5f), None, None, None, false, false, Radius);
            _solver.AddCandidate(attacker, crowded, 0f);
            _solver.AddCandidate(attacker, other, 0f);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(other, _solver.GetResult(attacker).Ring);
        }

        [Test]
        public void SpotAssignedInSameSolve_CountsAsCrowd()
        {
            // Места 1 и 3 раздаются в этом же проходе подошедшим сбоку. Путь за спину лежит через них,
            // поэтому третий берёт дальнюю цель, а не место за новыми соседями
            var crowded = _solver.AddRing(float3.zero, 4, 1f);
            Fighter(crowded, 0);
            var right = Attacker(new float3(4f, 0f, 0f), crowded);
            var left = Attacker(new float3(-4f, 0f, 0f), crowded);
            var other = _solver.AddRing(new float3(8.2f, 0f, 5f), 4, 1f);
            var attacker = _solver.AddAttacker(new float3(0f, 0f, 5f), None, None, None, false, false, Radius);
            _solver.AddCandidate(attacker, crowded, 0f);
            _solver.AddCandidate(attacker, other, 0f);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(right, crowded, 1);
            AssertSpot(left, crowded, 3);
            Assert.AreEqual(other, _solver.GetResult(attacker).Ring);
        }

        [Test]
        public void FullRing_GoesToNextTarget()
        {
            var full = _solver.AddRing(float3.zero, 2, 1f);
            Fighter(full, 0);
            Fighter(full, 1);
            var next = _solver.AddRing(new float3(6f, 0f, 0f), 4, 1f);
            var attacker = _solver.AddAttacker(new float3(0f, 0f, 4f), None, None, None, false, false, Radius);
            _solver.AddCandidate(attacker, full, 0f);
            _solver.AddCandidate(attacker, next, 3f);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(next, _solver.GetResult(attacker).Ring);
        }

        [Test]
        public void FullRing_NoOtherTarget_NoSpot()
        {
            var full = _solver.AddRing(float3.zero, 2, 1f);
            Fighter(full, 0);
            Fighter(full, 1);
            var attacker = Attacker(new float3(0f, 0f, 4f), full);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(None, _solver.GetResult(attacker).Ring);
            Assert.AreEqual(None, _solver.GetResult(attacker).Spot);
        }

        [Test]
        public void BlockedSpot_IsNotGiven()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            _solver.Block(ring, 0);
            var attacker = Attacker(new float3(0f, 0f, 5f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(ring, _solver.GetResult(attacker).Ring);
            Assert.AreNotEqual(0, _solver.GetResult(attacker).Spot);
        }

        [Test]
        public void NeighbourRings_DoNotPutTwoAttackersAtOnePoint()
        {
            // Место 1 первого кольца (1, 0, 0) и место 3 второго (1.2, 0, 0) почти в одной точке
            var left = _solver.AddRing(float3.zero, 4, 1f);
            var right = _solver.AddRing(new float3(2.2f, 0f, 0f), 4, 1f);
            Fighter(left, 1);
            var attacker = Attacker(new float3(1.5f, 0f, 0.1f), right);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(right, _solver.GetResult(attacker).Ring);
            Assert.AreNotEqual(3, _solver.GetResult(attacker).Spot);
        }

        [Test]
        public void MutualPair_ExactlyOneWaits()
        {
            var ringA = _solver.AddRing(float3.zero, 4, 1f);
            var ringB = _solver.AddRing(new float3(0f, 0f, 4f), 4, 1f);
            var a = _solver.AddAttacker(float3.zero, ringA, None, None, false, false, Radius);
            _solver.AddCandidate(a, ringB, 0f);
            var b = _solver.AddAttacker(new float3(0f, 0f, 4f), ringB, None, None, false, false, Radius);
            _solver.AddCandidate(b, ringA, 0f);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(ringB, _solver.GetResult(a).Ring);
            Assert.AreEqual(ringA, _solver.GetResult(b).Ring);
            Assert.AreNotEqual(_solver.GetResult(a).WaitsForTarget, _solver.GetResult(b).WaitsForTarget);
        }

        [Test]
        public void MutualPair_PreviousWaiterKeepsWaiting([Values(true, false)] bool firstWaited)
        {
            // Иначе ждущий менялся бы, и пара шла бы навстречу то одним, то другим
            var ringA = _solver.AddRing(float3.zero, 4, 1f);
            var ringB = _solver.AddRing(new float3(0f, 0f, 4f), 4, 1f);
            var a = _solver.AddAttacker(float3.zero, ringA, ringB, 2, false, firstWaited, Radius);
            _solver.AddCandidate(a, ringB, 0f);
            var b = _solver.AddAttacker(new float3(0f, 0f, 4f), ringB, ringA, 0, false, !firstWaited, Radius);
            _solver.AddCandidate(b, ringA, 0f);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(firstWaited, _solver.GetResult(a).WaitsForTarget);
            Assert.AreEqual(!firstWaited, _solver.GetResult(b).WaitsForTarget);
        }

        [Test]
        public void MutualPair_FighterDoesNotMakeOtherWait()
        {
            // Кто уже бьётся, стоит и так. Второй идёт к нему, а не ждёт
            var ringA = _solver.AddRing(float3.zero, 4, 1f);
            var ringB = _solver.AddRing(new float3(0f, 0f, 1.6f), 4, 1f);
            var a = _solver.AddAttacker(float3.zero, ringA, ringB, 2, true, false, Radius);
            _solver.AddCandidate(a, ringB, 0f);
            var b = _solver.AddAttacker(new float3(0f, 0f, 3f), ringB, None, None, false, false, Radius);
            _solver.AddCandidate(b, ringA, 0f);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.IsFalse(_solver.GetResult(a).WaitsForTarget);
            Assert.IsFalse(_solver.GetResult(b).WaitsForTarget);
        }

        [Test]
        public void Solve_Twice_GivesSameResult()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var first = Attacker(new float3(0f, 0f, 5f), ring);
            var second = Attacker(new float3(5f, 0f, 0f), ring);

            _solver.Solve(Bonus, Penalty, Radius);
            var before = (_solver.GetResult(first).Spot, _solver.GetResult(second).Spot);
            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(before, (_solver.GetResult(first).Spot, _solver.GetResult(second).Spot));
        }

        [Test]
        public void PathLength_VisibleSpot_IsStraight()
        {
            var length = SpotSolver.PathLength(new float3(0f, 0f, 5f), float3.zero, 1f, 0, 4);

            Assert.AreEqual(4f, length, Epsilon);
        }

        [Test]
        public void PathLength_SpotBehindTarget_GoesAroundByTangentAndArc()
        {
            var length = SpotSolver.PathLength(new float3(0f, 0f, 5f), float3.zero, 1f, 2, 4);

            var expected = math.sqrt(24f) + (math.PI - math.acos(0.2f));
            Assert.AreEqual(expected, length, Epsilon);
        }

        [Test]
        public void CrowdOnPath_CountsSideWithFewerStanding()
        {
            // Шесть мест, атакующий у места 0. До места 3 справа стоят 1 и 2, слева только 5
            var standing = new[] { false, true, true, false, false, true };
            var visible = SpotTools.VisibleAngle(1f, 5f);

            Assert.AreEqual(1, SpotSolver.CrowdOnPath(3, 6, 0f, visible, standing, 0));
        }

        [Test]
        public void CrowdOnPath_VisibleSpot_IsZero()
        {
            var standing = new[] { true, true, true, true, true, true };
            var visible = SpotTools.VisibleAngle(1f, 5f);

            Assert.AreEqual(0, SpotSolver.CrowdOnPath(1, 6, 0f, visible, standing, 0));
        }

        [Test]
        public void OwnersSpot_DoesNotCloseOwnRing()
        {
            // Цель стоит у воина и ещё не дошла до своего места. Её место в 0.4 м от места её же кольца
            var troopRing = _solver.AddRing(new float3(0f, 0f, -1f), 4, 0.7f);
            var targetRing = _solver.AddRing(float3.zero, 4, 0.7f);
            var target = _solver.AddAttacker(float3.zero, targetRing, troopRing, 0, true, false, Radius);
            _solver.AddCandidate(target, troopRing, 0f);
            var attacker = Attacker(new float3(0f, 0f, -2.5f), targetRing);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(target, troopRing, 0);
            AssertSpot(attacker, targetRing, 2);
        }

        [Test]
        public void HoldersOldSpot_GoesToOtherInSameSolve()
        {
            // Хозяин места 1 стоит напротив места 0 и уходит на него. Новичок сбоку хочет место 1
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var holder = Attacker(new float3(0f, 0f, 3f), ring, currentRing: ring, currentSpot: 1);
            var newcomer = Attacker(new float3(3f, 0f, 0f), ring);

            _solver.Solve(0.3f, Penalty, Radius);

            AssertSpot(holder, ring, 0);
            AssertSpot(newcomer, ring, 1);
        }

        [Test]
        public void HolderWithoutSpot_ReleasesItInSameSolve()
        {
            // Хозяин места 1 больше не хочет эту цель. Место 1 достаётся новичку сразу
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var other = _solver.AddRing(new float3(10f, 0f, 0f), 4, 1f);
            var holder = _solver.AddAttacker(new float3(10f, 0f, 3f), None, ring, 1, false, false, Radius);
            _solver.AddCandidate(holder, other, 0f);
            var newcomer = Attacker(new float3(3f, 0f, 0f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(other, _solver.GetResult(holder).Ring);
            AssertSpot(newcomer, ring, 1);
        }

        [Test]
        public void CheaperHeldSpot_WaitedForUntilHolderDecides()
        {
            // Хозяин места 0 уходит к своей цели далеко, но решает это позже, чем новичок выбирает. Новичок ждёт и берёт место 0
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            var far = _solver.AddRing(new float3(10f, 0f, 0f), 4, 1f);
            var holder = _solver.AddAttacker(new float3(10f, 0f, 3f), None, ring, 0, false, false, Radius);
            _solver.AddCandidate(holder, ring, 0f);
            _solver.AddCandidate(holder, far, 0f);
            var newcomer = Attacker(new float3(0f, 0f, 1.5f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(holder, far, 0);
            AssertSpot(newcomer, ring, 0);
        }

        [Test]
        public void BigAttackers_DoNotStandOnNeighbourSpots()
        {
            // Восемь мест на метре под опорное тело 0.3. Тела 0.6 встают на 1.3 м, соседние места друг другу закрывают
            var ring = _solver.AddRing(float3.zero, 8, 1f);
            Fighter(ring, 0, Big);
            var attacker = Attacker(new float3(3.5f, 0f, 3.5f), ring, radius: Big);

            _solver.Solve(Bonus, Penalty, Small);

            Assert.AreEqual(ring, _solver.GetResult(attacker).Ring);
            Assert.AreEqual(2, _solver.GetResult(attacker).Spot);
        }

        [Test]
        public void SmallAttacker_StandsNextToBig()
        {
            // Крупный стоит дальше от центра, поэтому мелкому рядом с ним место есть
            var ring = _solver.AddRing(float3.zero, 8, 1f);
            Fighter(ring, 0, Big);
            var attacker = Attacker(new float3(3.5f, 0f, 3.5f), ring, radius: Small);

            _solver.Solve(Bonus, Penalty, Small);

            AssertSpot(attacker, ring, 1);
        }

        [Test]
        public void SmallAttackers_StandOnNeighbourSpots()
        {
            var ring = _solver.AddRing(float3.zero, 8, 1f);
            Fighter(ring, 0, Small);
            var attacker = Attacker(new float3(3.5f, 0f, 3.5f), ring, radius: Small);

            _solver.Solve(Bonus, Penalty, Small);

            AssertSpot(attacker, ring, 1);
        }

        [Test]
        public void BigAttacker_ClosesSpotOfNeighbourRing([Values(false, true)] bool big)
        {
            // Место 1 левого кольца на (1, 0, 0), крупный встаёт на (1.3, 0, 0). Место 3 правого кольца на (1.75, 0, 0)
            // годится мелкому, только если слева тоже мелкий
            var left = _solver.AddRing(float3.zero, 4, 1f);
            var right = _solver.AddRing(new float3(2.75f, 0f, 0f), 4, 1f);
            Fighter(left, 1, big ? Big : Small);
            var attacker = Attacker(new float3(1.75f, 0f, 0.3f), right, radius: Small);

            _solver.Solve(Bonus, Penalty, Small);

            Assert.AreEqual(right, _solver.GetResult(attacker).Ring);
            Assert.AreEqual(!big, _solver.GetResult(attacker).Spot == 3);
        }

        [Test]
        public void LimitedTarget_GivesNoSpotOverLimit()
        {
            var ring = _solver.AddRing(float3.zero, 4, 1f);
            _solver.LimitAttackers(ring, 1);
            var near = Attacker(new float3(0f, 0f, 3f), ring);
            var far = Attacker(new float3(0f, 0f, 6f), ring);

            _solver.Solve(Bonus, Penalty, Radius);

            AssertSpot(near, ring, 0);
            Assert.AreEqual(None, _solver.GetResult(far).Ring);
        }

        [Test]
        public void Layers_ShareOneLimit()
        {
            // Внутренний слой из одного места, внешний из четырёх. На цель можно двоим, третьему места нет,
            // хотя свободные места во внешнем слое остались
            var inner = _solver.AddRing(float3.zero, 1, 1f, 7);
            var outer = _solver.AddRing(float3.zero, 4, 2f, 7, inner);
            _solver.LimitAttackers(inner, 2);
            var attackers = new int[3];
            for (var i = 0; i < attackers.Length; i++)
            {
                attackers[i] = _solver.AddAttacker(new float3(i * 3f - 3f, 0f, 5f), None, None, None, false, false, Radius);
                _solver.AddCandidate(attackers[i], inner, 0f);
                _solver.AddCandidate(attackers[i], outer, 0f);
            }

            _solver.Solve(Bonus, Penalty, Radius);

            var placed = 0;
            foreach (var attacker in attackers)
            {
                if (_solver.GetResult(attacker).Ring != None)
                    placed++;
            }

            Assert.AreEqual(2, placed);
            Assert.AreEqual(inner, _solver.RingRoot(outer));
        }

        [Test]
        public void MutualPair_OnOuterLayer_ExactlyOneWaits()
        {
            // b встаёт во внешнем слое цели a, а a у b. Это та же встречная пара
            var ringA = _solver.AddRing(float3.zero, 1, 0.5f, 1);
            var ringAOuter = _solver.AddRing(float3.zero, 4, 1f, 1, ringA);
            var ringB = _solver.AddRing(new float3(0f, 0f, 4f), 4, 1f, 2);
            var a = _solver.AddAttacker(float3.zero, ringA, None, None, false, false, Radius);
            _solver.AddCandidate(a, ringB, 0f);
            var b = _solver.AddAttacker(new float3(0f, 0f, 4f), ringB, None, None, false, false, Radius);
            _solver.AddCandidate(b, ringAOuter, 0f);

            _solver.Solve(Bonus, Penalty, Radius);

            Assert.AreEqual(ringB, _solver.GetResult(a).Ring);
            Assert.AreEqual(ringAOuter, _solver.GetResult(b).Ring);
            Assert.AreNotEqual(_solver.GetResult(a).WaitsForTarget, _solver.GetResult(b).WaitsForTarget);
        }

        [Test]
        public void OuterLayer_SpotBehindTakenSpot_IsFree([Values(0f, 0.005f, 0.02f)] float closer)
        {
            // Слои мечника под тело 0.27. Место 0 второго слоя стоит прямо за местом 0 первого.
            // При шаге слоя ровно по правилу оно свободно, на полсантиметра ближе тоже. На два сантиметра ближе оно закрыто
            const float body = 0.27f;
            var near = SpotTools.LayerDistance(0.2f, body, 0.23f, 0);
            var far = SpotTools.LayerDistance(0.2f, body, 0.23f, 1) - closer;
            var inner = _solver.AddRing(float3.zero, SpotTools.SpotCount(body, near), near, 1);
            var outer = _solver.AddRing(float3.zero, SpotTools.SpotCount(body, far), far, 1, inner);
            Fighter(inner, 0, body);
            var attacker = Attacker(new float3(0f, 0f, 5f), outer, radius: body);

            _solver.Solve(Bonus, Penalty, body);

            Assert.AreEqual(outer, _solver.GetResult(attacker).Ring);
            Assert.AreEqual(closer < SpotTools.ContactTolerance, _solver.GetResult(attacker).Spot == 0);
        }

        private int Attacker(float3 position, int ring, int currentRing = None, int currentSpot = None, bool locked = false,
            float radius = Radius)
        {
            var attacker = _solver.AddAttacker(position, None, currentRing, currentSpot, locked, false, radius);
            _solver.AddCandidate(attacker, ring, 0f);
            return attacker;
        }

        // Бьющийся на месте spot кольца ring
        private void Fighter(int ring, int spot, float radius = Radius) =>
            Attacker(_solver.SpotPosition(ring, spot), ring, ring, spot, true, radius);

        private void AssertSpot(int attacker, int ring, int spot)
        {
            var result = _solver.GetResult(attacker);
            Assert.AreEqual(ring, result.Ring, "кольцо");
            Assert.AreEqual(spot, result.Spot, "место");
        }
    }
}