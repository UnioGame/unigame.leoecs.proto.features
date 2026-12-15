namespace Game.Ecs.Engagement.Tools
{
    using System.Collections.Generic;
    using Data;
    using Unity.Mathematics;

    /// <summary>
    /// Раздаёт места у целей всем атакующим сразу. У атакующего одна или несколько целей с ценой (насколько
    /// цель хуже лучшей, в метрах).
    /// Цена места складывается из пути до него вокруг цели, цены цели и штрафа за стоящие места на пути.
    /// Своё место с прошлого раза дешевле на бонус, и другие его не отбирают, иначе места менялись бы каждый кадр.
    /// Пары берутся от дешёвой к дорогой, а взятую пару пересчитываем, потому что розданное место сразу мешает проходу.
    /// Мира не знает, система заполняет кольца, места под запретом, атакующих и цели, потом зовёт Solve.
    /// </summary>
    public sealed class SpotSolver
    {
        public const int None = -1;
        private const int Many = -2;

        private struct Ring
        {
            public float3 Center;
            public int Count;
            public float Distance;
            public int FirstSpot;
            public int Owner;
            public int Tag;
            // Первый слой той же цели. У слоёв одной цели общий хозяин и общий потолок атакующих
            public int Root;
            // Сколько атакующих может стоять у цели во всех её слоях. Ноль значит без потолка
            public int MaxAttackers;
            public bool Wanted;
        }

        private struct Attacker
        {
            public float3 Position;
            public float Radius;
            public int OwnRing;
            public int CurrentRing;
            public int CurrentSpot;
            public bool Locked;
            public bool WasWaiting;
        }

        private struct Candidate
        {
            public int Attacker;
            public int Ring;
            public float Cost;
        }

        private struct Pair
        {
            public float Cost;
            public int Attacker;
            public int Ring;
            public int Spot;
            public int Crowd;
        }

        private sealed class PairComparer : IComparer<Pair>
        {
            public int Compare(Pair x, Pair y)
            {
                var cost = x.Cost.CompareTo(y.Cost);
                if (cost != 0) return cost;
                if (x.Attacker != y.Attacker) return x.Attacker.CompareTo(y.Attacker);
                if (x.Ring != y.Ring) return x.Ring.CompareTo(y.Ring);
                return x.Spot.CompareTo(y.Spot);
            }
        }

        private static readonly PairComparer Comparer = new();

        private readonly List<Ring> _rings = new();
        private readonly List<Attacker> _attackers = new();
        private readonly List<Candidate> _candidates = new();
        private readonly List<bool> _blocked = new();
        private readonly List<Pair> _pairs = new();
        // Пары, которые ждут решения хозяина. Возвращаются в раздачу, когда кто-то из хозяев решил
        private readonly List<Pair> _deferred = new();
        private readonly List<SpotAssignment> _results = new();
        private readonly List<float> _costs = new();
        // Кольца, за места в которых кто-то спорит. Пометки на остальных никто не читает
        private readonly List<int> _wanted = new();
        private bool[] _standing = new bool[16];
        // Рядом с местом стоит чужое место. Хранит, чьё. Свой атакующий сквозь себя проходит
        private int[] _near = new int[16];
        // Свободный радиус места. Это расстояние до ближайшего тела на отданном месте минус доля Contact этого тела.
        // Атакующий встаёт на место, если сюда влезает такая же доля его тела
        private float[] _clearance = new float[16];
        private bool[] _path = new bool[16];
        private bool[] _occupied = new bool[16];
        private int[] _holder = new int[16];
        // Сколько атакующих уже встало у цели. Хранится по номеру первого слоя
        private int[] _attackersAt = new int[16];
        private float _reference;
        // Самое крупное тело в раздаче. Дальше суммы тел места друг другу не мешают
        private float _largest;

        public int AttackerCount => _attackers.Count;

        public int RingCount => _rings.Count;

        public void Clear()
        {
            _rings.Clear();
            _attackers.Clear();
            _candidates.Clear();
            _blocked.Clear();
        }

        // Кольцо мест вокруг цели. distance это расстояние от центра цели до мест. tag решатель не читает,
        // по нему система узнаёт цель кольца. Следующий слой той же цели передаёт в root её первое кольцо.
        // Возвращает номер кольца.
        public int AddRing(float3 center, int count, float distance, int tag = None, int root = None)
        {
            _rings.Add(new Ring
            {
                Center = center,
                Count = count,
                Distance = distance,
                FirstSpot = _blocked.Count,
                Owner = None,
                Tag = tag,
                Root = root == None ? _rings.Count : root,
            });

            for (var i = 0; i < count; i++)
                _blocked.Add(false);

            return _rings.Count - 1;
        }

        public int SpotCount(int ring) => _rings[ring].Count;

        public int RingTag(int ring) => _rings[ring].Tag;

        public int RingRoot(int ring) => _rings[ring].Root;

        public float RingDistance(int ring) => _rings[ring].Distance;

        // Сколько атакующих может стоять у цели во всех её слоях. root это её первое кольцо, ноль значит без потолка.
        public void LimitAttackers(int root, int max)
        {
            var data = _rings[root];
            data.MaxAttackers = max;
            _rings[root] = data;
        }

        // Есть ли у кого-то это кольцо среди целей.
        public bool IsWanted(int ring) => _rings[ring].Wanted;

        // Может ли хоть одно место кольца оказаться ближе reach к точке. Места стоят на расстоянии Distance от центра,
        // поэтому кольцо с центром дальше Distance + reach можно не перебирать.
        public bool IsNear(int ring, float3 point, float reach)
        {
            var data = _rings[ring];
            var outer = data.Distance + reach;
            return SpotTools.FlatDistanceSq(data.Center, point) < outer * outer;
        }

        public float3 SpotPosition(int ring, int spot)
        {
            var data = _rings[ring];
            return data.Center + SpotTools.Offset(spot, data.Count, data.Distance);
        }

        // На место нельзя встать (нет NavMesh, там бьётся кто-то, кто в раздаче не участвует).
        // Сквозь такое место нельзя и пройти.
        public void Block(int ring, int spot) => _blocked[_rings[ring].FirstSpot + spot] = true;

        // Атакующий с телом радиуса radius. ownRing это кольцо вокруг него самого, если оно есть. currentRing и
        // currentSpot это его место с прошлого раза. locked значит, что он уже бьётся на этом месте и его не трогаем.
        // wasWaiting значит, что в прошлый раз он ждал встречную цель. Возвращает номер атакующего.
        public int AddAttacker(float3 position, int ownRing, int currentRing, int currentSpot, bool locked, bool wasWaiting,
            float radius)
        {
            _attackers.Add(new Attacker
            {
                Position = position,
                Radius = radius,
                OwnRing = ownRing,
                CurrentRing = currentRing,
                CurrentSpot = currentSpot,
                Locked = locked && currentRing != None && currentSpot != None,
                WasWaiting = wasWaiting,
            });

            var index = _attackers.Count - 1;
            if (ownRing == None)
                return index;

            for (var r = 0; r < _rings.Count; r++)
            {
                var ring = _rings[r];
                if (ring.Root != _rings[ownRing].Root)
                    continue;

                ring.Owner = index;
                _rings[r] = ring;
            }

            return index;
        }

        // Цель атакующего. cost это насколько она хуже лучшей его цели, в метрах.
        public void AddCandidate(int attacker, int ring, float cost)
        {
            _candidates.Add(new Candidate { Attacker = attacker, Ring = ring, Cost = cost });

            var data = _rings[ring];
            data.Wanted = true;
            _rings[ring] = data;
        }

        public SpotAssignment GetResult(int attacker) => _results[attacker];

        // reference это опорное тело, под которое построены кольца. Тело крупнее встаёт дальше от центра на разницу.
        public void Solve(float currentBonus, float crowdPenalty, float reference)
        {
            _reference = reference;
            Prepare();

            // Свои места с прошлого раза мешают проходу, даже если хозяин ещё идёт к месту
            for (var a = 0; a < _attackers.Count; a++)
            {
                var attacker = _attackers[a];
                if (attacker.CurrentRing == None || attacker.CurrentSpot == None)
                    continue;

                var current = _rings[attacker.CurrentRing].FirstSpot + attacker.CurrentSpot;
                _standing[current] = true;
                _holder[current] = a;
                MarkAround(a, attacker.CurrentRing, attacker.CurrentSpot, false);
                if (attacker.Locked)
                    Assign(a, attacker.CurrentRing, attacker.CurrentSpot, 0f);
            }

            CollectPairs(currentBonus, crowdPenalty);
            for (var i = _pairs.Count / 2 - 1; i >= 0; i--)
                SiftDown(i);

            do
            {
                SolvePairs(crowdPenalty);
            }
            while (ReleaseUnassignedHolders());

            MarkMutualWaiting();
        }

        private void SolvePairs(float crowdPenalty)
        {
            while (_pairs.Count > 0)
            {
                var pair = PopCheapest();
                if (_results[pair.Attacker].Ring != None)
                    continue;

                var spot = _rings[pair.Ring].FirstSpot + pair.Spot;
                if (_occupied[spot] || IsTooClose(pair.Ring, pair.Spot, pair.Attacker) || IsLimited(pair.Ring))
                    continue;

                if (!IsOpenFor(spot, pair.Attacker))
                {
                    _deferred.Add(pair);
                    continue;
                }

                // Толпа только растёт, поэтому цена пары может стать выше, но не ниже
                var crowd = IsCurrent(pair.Attacker, pair.Ring, pair.Spot) ? 0 : CrowdFor(pair.Attacker, pair.Ring, pair.Spot);
                if (crowd > pair.Crowd)
                {
                    pair.Cost += crowdPenalty * (crowd - pair.Crowd);
                    pair.Crowd = crowd;
                    Push(pair);
                    continue;
                }

                // Место подешевле держит хозяин, который ещё не решил. Ждём его, иначе возьмём дорогое место за толпой
                if (WaitsForHolder(pair))
                {
                    _deferred.Add(pair);
                    continue;
                }

                Assign(pair.Attacker, pair.Ring, pair.Spot, pair.Cost);
                var attacker = _attackers[pair.Attacker];
                if (attacker.CurrentRing == None || attacker.CurrentSpot == None)
                    continue;

                if (attacker.CurrentRing != pair.Ring || attacker.CurrentSpot != pair.Spot)
                    _holder[_rings[attacker.CurrentRing].FirstSpot + attacker.CurrentSpot] = None;
                ReturnDeferred();
            }
        }

        private bool WaitsForHolder(Pair pair)
        {
            foreach (var deferred in _deferred)
            {
                if (deferred.Attacker != pair.Attacker || deferred.Cost >= pair.Cost)
                    continue;

                var holder = _holder[_rings[deferred.Ring].FirstSpot + deferred.Spot];
                if (holder != None && _results[holder].Ring == None)
                    return true;
            }

            return false;
        }

        // Хозяин остался без места. Его место с прошлого раза отдаём тем, кто его ждал
        private bool ReleaseUnassignedHolders()
        {
            var released = false;
            for (var a = 0; a < _attackers.Count; a++)
            {
                var attacker = _attackers[a];
                if (_results[a].Ring != None || attacker.CurrentRing == None || attacker.CurrentSpot == None)
                    continue;

                var spot = _rings[attacker.CurrentRing].FirstSpot + attacker.CurrentSpot;
                if (_holder[spot] != a)
                    continue;

                _holder[spot] = None;
                released = true;
            }

            return released && ReturnDeferred();
        }

        // Хозяин решил. Отложенные пары снова в раздаче, при выборе каждую проверим заново
        private bool ReturnDeferred()
        {
            var returned = _deferred.Count > 0;
            foreach (var pair in _deferred)
                Push(pair);
            _deferred.Clear();
            return returned;
        }

        // Почему атакующие без места его не получили. Вызывать после Solve. Для каждого атакующего без места
        // перебирает места его целей и относит каждое к первой причине отказа. Раздачу не меняет, нужно для замеров.
        public void CountRejections(SpotRejections stats)
        {
            stats.Solves++;
            foreach (var candidate in _candidates)
            {
                if (_results[candidate.Attacker].Ring != None)
                    continue;

                stats.Candidates++;
                var ring = _rings[candidate.Ring];
                for (var i = 0; i < ring.Count; i++)
                {
                    var spot = ring.FirstSpot + i;
                    if (_blocked[spot])
                        stats.Blocked++;
                    else if (_occupied[spot])
                        stats.Taken++;
                    else if (!IsOpenFor(spot, candidate.Attacker))
                        stats.Held++;
                    else if (IsTooClose(candidate.Ring, i, candidate.Attacker))
                        stats.TooClose++;
                    else if (IsLimited(candidate.Ring))
                        stats.Limited++;
                    else
                        stats.Free++;
                }
            }
        }

        // Длина пути от from до места index вокруг цели, по плоскости. Место видно напрямую, тогда по прямой.
        // Место за целью, тогда до касательной к кольцу и дальше по дуге.
        public static float PathLength(float3 from, float3 center, float distance, int index, int count)
        {
            var spot = center + SpotTools.Offset(index, count, distance);
            var straight = math.sqrt(SpotTools.FlatDistanceSq(spot, from));
            var away = math.sqrt(SpotTools.FlatDistanceSq(center, from));
            if (away <= distance)
                return straight;

            var visible = SpotTools.VisibleAngle(distance, away);
            var angle = math.abs(SpotTools.WrapAngle(SpotAngle(index, count) - SpotTools.Facing(center, from)));
            if (angle <= visible)
                return straight;

            return math.sqrt(away * away - distance * distance) + distance * (angle - visible);
        }

        // Сколько стоящих мест придётся обойти по пути к месту index. Считаем по той стороне кольца,
        // где их меньше. Место видно напрямую, тогда ноль.
        // Дуга начинается за полшага до касательной, место там стоит прямо на пути к ней.
        // standing хранит стоящие места всех колец, first это первое место этого кольца.
        public static int CrowdOnPath(int index, int count, float facing, float visible, bool[] standing, int first)
        {
            var step = 2f * math.PI / math.max(count, 1);
            var angle = SpotTools.WrapAngle(index * step - facing);
            if (math.abs(angle) <= visible)
                return 0;

            var start = math.max(visible - step * 0.5f, 0f);
            var turn = angle > 0f ? 1f : -1f;
            var far = math.abs(angle);
            var near = 0;
            var around = 0;

            for (var i = 0; i < count; i++)
            {
                if (i == index || !standing[first + i])
                    continue;

                var other = turn * SpotTools.WrapAngle(i * step - facing);
                if (other > start && other < far)
                    near++;
                else if (other > far || other < -start)
                    around++;
            }

            return math.min(near, around);
        }

        private static float SpotAngle(int index, int count) => 2f * math.PI * index / math.max(count, 1);

        private void Prepare()
        {
            var spots = _blocked.Count;
            if (_standing.Length < spots)
            {
                _standing = new bool[math.max(spots, _standing.Length * 2)];
                _near = new int[_standing.Length];
                _clearance = new float[_standing.Length];
                _occupied = new bool[_standing.Length];
                _holder = new int[_standing.Length];
            }

            if (_attackersAt.Length < _rings.Count)
                _attackersAt = new int[math.max(_rings.Count, _attackersAt.Length * 2)];
            for (var r = 0; r < _rings.Count; r++)
                _attackersAt[r] = 0;

            for (var i = 0; i < spots; i++)
            {
                _standing[i] = _blocked[i];
                _near[i] = None;
                _clearance[i] = float.MaxValue;
                _occupied[i] = _blocked[i];
                _holder[i] = None;
            }

            _pairs.Clear();
            _deferred.Clear();
            _results.Clear();
            _costs.Clear();
            _wanted.Clear();
            for (var r = 0; r < _rings.Count; r++)
            {
                if (_rings[r].Wanted)
                    _wanted.Add(r);
            }

            _largest = _reference;
            for (var a = 0; a < _attackers.Count; a++)
            {
                _largest = math.max(_largest, _attackers[a].Radius);
                _results.Add(new SpotAssignment { Ring = None, Spot = None });
                _costs.Add(0f);
            }
        }

        private void CollectPairs(float currentBonus, float crowdPenalty)
        {
            foreach (var candidate in _candidates)
            {
                if (_results[candidate.Attacker].Ring != None)
                    continue;

                var attacker = _attackers[candidate.Attacker];
                var ring = _rings[candidate.Ring];
                var path = false;
                var facing = 0f;
                var visible = 0f;

                for (var i = 0; i < ring.Count; i++)
                {
                    if (_occupied[ring.FirstSpot + i])
                        continue;

                    // Стоящие места на пути одни и те же для всех мест кольца, считаем их один раз
                    var crowd = 0;
                    if (!IsCurrent(candidate.Attacker, candidate.Ring, i))
                    {
                        if (!path)
                            PreparePath(candidate.Attacker, candidate.Ring, out facing, out visible);
                        path = true;
                        crowd = CrowdOnPath(i, ring.Count, facing, visible, _path, 0);
                    }

                    var cost = PathLength(attacker.Position, ring.Center, ring.Distance, i, ring.Count)
                        + candidate.Cost
                        + crowdPenalty * crowd;

                    if (attacker.CurrentRing == candidate.Ring && attacker.CurrentSpot == i)
                        cost -= currentBonus;

                    _pairs.Add(new Pair { Cost = cost, Attacker = candidate.Attacker, Ring = candidate.Ring, Spot = i, Crowd = crowd });
                }
            }
        }

        private int CrowdFor(int attacker, int ring, int spot)
        {
            PreparePath(attacker, ring, out var facing, out var visible);
            return CrowdOnPath(spot, _rings[ring].Count, facing, visible, _path, 0);
        }

        // Отмечает в _path места кольца, которые мешают атакующему пройти, и откуда он смотрит на кольцо
        private void PreparePath(int attacker, int ring, out float facing, out float visible)
        {
            var position = _attackers[attacker].Position;
            var data = _rings[ring];
            facing = SpotTools.Facing(data.Center, position);
            visible = SpotTools.VisibleAngle(data.Distance, math.sqrt(SpotTools.FlatDistanceSq(data.Center, position)));
            if (_path.Length < data.Count)
                _path = new bool[data.Count];
            for (var i = 0; i < data.Count; i++)
            {
                var near = _near[data.FirstSpot + i];
                _path[i] = _standing[data.FirstSpot + i] || (near != None && near != attacker);
            }
        }

        // Пары лежат кучей. Самая дешёвая в начале списка
        private Pair PopCheapest()
        {
            var top = _pairs[0];
            var last = _pairs.Count - 1;
            _pairs[0] = _pairs[last];
            _pairs.RemoveAt(last);
            if (_pairs.Count > 0)
                SiftDown(0);
            return top;
        }

        private void Push(Pair pair)
        {
            _pairs.Add(pair);
            var i = _pairs.Count - 1;
            while (i > 0)
            {
                var parent = (i - 1) / 2;
                if (Comparer.Compare(_pairs[i], _pairs[parent]) >= 0)
                    break;
                (_pairs[i], _pairs[parent]) = (_pairs[parent], _pairs[i]);
                i = parent;
            }
        }

        private void SiftDown(int i)
        {
            var count = _pairs.Count;
            while (true)
            {
                var left = i * 2 + 1;
                if (left >= count)
                    return;

                var right = left + 1;
                var child = right < count && Comparer.Compare(_pairs[right], _pairs[left]) < 0 ? right : left;
                if (Comparer.Compare(_pairs[child], _pairs[i]) >= 0)
                    return;

                (_pairs[i], _pairs[child]) = (_pairs[child], _pairs[i]);
                i = child;
            }
        }

        // К своему месту атакующий уже идёт, толпу на пути к нему не считаем. Толпа колеблется, пока все двигаются,
        // и со штрафом больше бонуса места менялись бы туда-сюда
        private bool IsCurrent(int attacker, int ring, int spot)
        {
            var data = _attackers[attacker];
            return data.CurrentRing == ring && data.CurrentSpot == spot;
        }

        private bool IsOpenFor(int spot, int attacker) => _holder[spot] == None || _holder[spot] == attacker;

        // Встал ли атакующий в любом слое цели, у которой ring один из слоёв
        private bool IsAtTarget(int attacker, int ring)
        {
            var result = _results[attacker].Ring;
            return result != None && _rings[result].Root == _rings[ring].Root;
        }

        private bool IsLimited(int ring)
        {
            var root = _rings[ring].Root;
            var max = _rings[root].MaxAttackers;
            return max > 0 && _attackersAt[root] >= max;
        }

        // Допуск тот же, что у проверки полноты в SpotTools.IsBlocked, иначе они расходились бы на стыке слоёв
        private bool IsTooClose(int ring, int spot, int attacker) =>
            _clearance[_rings[ring].FirstSpot + spot] < _attackers[attacker].Radius * SpotTools.Contact - SpotTools.ContactTolerance;

        // Где встанет атакующий на месте. Тело крупнее опорного уходит от центра на разницу тел
        private float3 AttackerPoint(int attacker, int ring, int spot)
        {
            var data = _rings[ring];
            var distance = data.Distance + _attackers[attacker].Radius - _reference;
            return data.Center + SpotTools.Offset(spot, data.Count, distance);
        }

        // Отмечает места колец рядом с местом атакующего. Они мешают проходу, а если место отдано, на них нельзя встать.
        // Проход меряется для опорного тела, встать нельзя тому, чья доля тела не влезает до этого атакующего.
        // Место хозяина кольца его же кольцо не закрывает. Хозяин стоит на своём месте или идёт к нему,
        // а кольцо едет вместе с ним. Иначе атакующий, вставший у цели, сам закрывал себе одно место
        private void MarkAround(int attacker, int ring, int spot, bool closes)
        {
            var point = AttackerPoint(attacker, ring, spot);
            var radius = _attackers[attacker].Radius;
            var reach = (radius + _largest) * SpotTools.Contact;
            var reachSq = reach * reach;
            var near = (radius + _reference) * SpotTools.Contact;
            var nearSq = near * near;

            foreach (var r in _wanted)
            {
                var data = _rings[r];
                if (data.Owner == attacker || !IsNear(r, point, reach))
                    continue;

                for (var i = 0; i < data.Count; i++)
                {
                    var distanceSq = SpotTools.FlatDistanceSq(SpotPosition(r, i), point);
                    if (distanceSq >= reachSq)
                        continue;

                    var index = data.FirstSpot + i;
                    if (closes)
                        _clearance[index] = math.min(_clearance[index], math.sqrt(distanceSq) - radius * SpotTools.Contact);
                    if (distanceSq < nearSq)
                        _near[index] = _near[index] == None || _near[index] == attacker ? attacker : Many;
                }
            }
        }

        private void Assign(int attacker, int ring, int spot, float cost)
        {
            _occupied[_rings[ring].FirstSpot + spot] = true;
            _standing[_rings[ring].FirstSpot + spot] = true;
            MarkAround(attacker, ring, spot, true);
            _attackersAt[_rings[ring].Root]++;
            _results[attacker] = new SpotAssignment { Ring = ring, Spot = spot };
            _costs[attacker] = cost;
        }

        // Встречная пара. Ждёт тот, кто ждал и раньше, иначе тот, кому место обошлось дороже.
        // Кто уже бьётся, тот стоит и так, второй идёт к нему без ожидания.
        private void MarkMutualWaiting()
        {
            for (var a = 0; a < _attackers.Count; a++)
            {
                var ring = _results[a].Ring;
                var self = _attackers[a];
                if (ring == None || self.OwnRing == None)
                    continue;

                var b = _rings[ring].Owner;
                if (b == None || b <= a || !IsAtTarget(b, self.OwnRing))
                    continue;

                var other = _attackers[b];
                if (self.Locked || other.Locked)
                    continue;

                var waiter = self.WasWaiting != other.WasWaiting
                    ? (self.WasWaiting ? a : b)
                    : (_costs[a] > _costs[b] ? a : b);

                var result = _results[waiter];
                result.WaitsForTarget = true;
                _results[waiter] = result;
            }
        }
    }

    /// <summary>
    /// Что досталось атакующему. Ring и Spot равны SpotSolver.None, если места нет.
    /// </summary>
    public struct SpotAssignment
    {
        public int Ring;
        public int Spot;

        // Цель назначена на место у этого атакующего. Он стоит и ждёт её.
        public bool WaitsForTarget;
    }
}