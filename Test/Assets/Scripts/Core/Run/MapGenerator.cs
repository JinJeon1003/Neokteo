using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    public enum NodeType { Battle, Event, Rest, Boss, Elite, Shop }

    /// <summary>지도의 한 칸. 아래층에서 위층으로 길(Next)이 이어진다.</summary>
    public sealed class MapNode
    {
        public NodeType Type;
        public EnemyDef Enemy;      // Battle / Elite / Boss 전용 (묶음이면 가장 왼쪽 넋)
        public EnemyGroupDef Group; // 넋이 함께 나오는 칸이면 그 묶음 (Battle 전용, 하나면 null)
        public int Floor;           // 0부터 (마지막 층은 보스)
        public int Column;          // 0 ~ MapLanes-1 (화면 가로 위치)
        public int Index;           // 같은 층 안에서의 번호 (왼쪽부터). 저장에 쓴다
        public readonly List<MapNode> Next = new List<MapNode>();
        public readonly List<MapNode> Prev = new List<MapNode>();

        /// <summary>이 칸에서 마주할 넋 전부 (왼쪽부터). 전투 칸이 아니면 비어 있다.</summary>
        public IReadOnlyList<EnemyDef> Enemies =>
            Group != null ? Group.Enemies : Enemy != null ? new[] { Enemy } : (IReadOnlyList<EnemyDef>)Array.Empty<EnemyDef>();

        /// <summary>마주할 넋들의 한을 더한 값</summary>
        public int TotalHan => Enemies.Sum(e => e.MaxHan);
    }

    /// <summary>
    /// 한 막의 지도를 만든다. 같은 랜덤이면 항상 같은 지도.
    /// 아래층의 여러 시작점에서 위로 길을 MapPaths번 긋는다. 한 층에 왼쪽·가운데·오른쪽 중 하나로 올라가며,
    /// 이미 있는 길과 엇갈리지 않게 한다. 길이 겹치면 합류, 한 칸에서 여러 길이 나가면 갈림길이 된다.
    /// </summary>
    public static class MapGenerator
    {
        /// <summary>지도 모양을 고른 결과 (지도 미리보기 창이 보여 준다. 게임은 쓰지 않는다)</summary>
        public sealed class ShapeInfo
        {
            public int Candidates;                              // 만들어 본 모양 수
            public int Passed;                                  // 모양 조건을 모두 통과한 수
            public int Chosen;                                  // 고른 후보 번호 (0부터)
            public int Penalty;                                 // 고른 후보의 조건 미달 점수 (0이면 통과)
            public List<string> Problems = new List<string>();  // 고른 후보가 못 맞춘 조건
        }

        public static List<List<MapNode>> Generate(Random rng, ActDef act, EnemyDef boss, bool hasShop, RuleSet rules)
        {
            return Generate(rng, act, boss, hasShop, rules, out _);
        }

        /// <summary>
        /// 모양 후보를 MapCandidates장 만들어 모양 조건(층별 칸 수·고를 것 없는 구간·갈림길 수·가로 폭·고개)을 가장 잘 맞춘 것을 고른 뒤
        /// 칸 종류와 넋을 정한다. 후보마다 rng에서 뽑은 시드로 따로 만들어서 같은 rng면 항상 같은 지도.
        /// </summary>
        public static List<List<MapNode>> Generate(Random rng, ActDef act, EnemyDef boss, bool hasShop, RuleSet rules, out ShapeInfo info)
        {
            int floors = rules.MapFloors;
            info = new ShapeInfo { Candidates = Math.Max(1, rules.MapCandidates), Penalty = int.MaxValue };

            // ---- 모양: 후보 중 가장 좋은 것 ----
            List<List<MapNode>> map = null;
            double bestWidth = -1;
            for (int c = 0; c < info.Candidates; c++)
            {
                var candidate = DrawShape(new Random(rng.Next()), boss, rules);
                var problems = new List<string>();
                int penalty = ShapePenalty(candidate, rules, problems, out double width);
                if (penalty == 0) info.Passed++;
                if (penalty < info.Penalty || (penalty == info.Penalty && width > bestWidth))
                {
                    map = candidate;
                    bestWidth = width;
                    info.Penalty = penalty;
                    info.Chosen = c;
                    info.Problems = problems;
                }
            }

            // ---- 칸 종류 ----
            var typed = new HashSet<MapNode>();
            for (int f = 0; f < floors - 1; f++)
            {
                foreach (var node in map[f])
                {
                    node.Type = PickType(rng, f, node, act, hasShop, rules, typed);
                    typed.Add(node);
                }
            }
            if (rules.MapGuaranteeStop != 0) GuaranteeStops(rng, map, floors);

            // ---- 넋 ----
            for (int f = 0; f < floors - 1; f++)
            {
                bool early = f <= rules.MapEarlyFloors && f < floors - 2;   // 첫 층과 초반 구간은 초반 넋
                foreach (var node in map[f])
                {
                    if (node.Type == NodeType.Battle) node.Enemy = PickEnemy(rng, NormalPool(act.NormalEnemies, early), node);
                    else if (node.Type == NodeType.Elite) node.Enemy = PickEnemy(rng, act.Elites, node);
                }
            }
            PlaceGroups(rng, map, act, rules);
            return map;
        }

        /// <summary>
        /// 초반 구간이 끝난 뒤의 일반 전투 칸을 NodeGroupPercent 확률로 넋 묶음으로 바꾼다.
        /// 다른 것을 모두 정한 뒤에 하므로 확률을 바꿔도 지도 모양·칸 종류·나머지 칸의 넋은 그대로다.
        /// </summary>
        static void PlaceGroups(Random rng, List<List<MapNode>> map, ActDef act, RuleSet rules)
        {
            if (act.Groups.Count == 0 || rules.NodeGroupPercent <= 0) return;
            for (int f = rules.MapEarlyFloors + 1; f < map.Count - 1; f++)
            {
                foreach (var node in map[f])
                {
                    if (node.Type != NodeType.Battle || rng.Next(100) >= rules.NodeGroupPercent) continue;
                    // 바로 아래 칸과 같은 묶음은 되도록 피한다
                    var pick = act.Groups[rng.Next(act.Groups.Count)];
                    for (int attempt = 0; attempt < 3 && act.Groups.Count > 1 && node.Prev.Any(p => p.Group == pick); attempt++)
                        pick = act.Groups[rng.Next(act.Groups.Count)];
                    node.Group = pick;
                    node.Enemy = pick.Enemies[0];
                }
            }
        }

        /// <summary>
        /// 길을 MapPaths번 그어 모양을 만든다 (칸 종류는 아직 없음). 보스 칸까지 이어 층별 목록으로 돌려준다.
        /// 고개(MapChokeFloor)가 있으면 시작 칸과 걸음을 고개 칸들에 닿을 수 있는 쪽으로만 고른다.
        /// </summary>
        static List<List<MapNode>> DrawShape(Random rng, EnemyDef boss, RuleSet rules)
        {
            int floors = rules.MapFloors;
            int lanes = rules.MapLanes;
            var grid = new MapNode[floors - 1, lanes];   // 보스 층은 따로

            // 고개: chokeFloor 층에서는 chokeStart부터 chokeWidth칸에만 칸이 생기게 길을 모은다
            int chokeFloor = rules.MapChokeFloor;
            bool useChoke = chokeFloor >= 1 && chokeFloor <= floors - 3;
            int chokeWidth = Math.Max(1, Math.Min(rules.MapChokeWidth, lanes));
            int chokeStart = useChoke ? rng.Next(lanes - chokeWidth + 1) : 0;
            int ChokeDist(int col) => col < chokeStart ? chokeStart - col : Math.Max(0, col - (chokeStart + chokeWidth - 1));
            bool CanReach(int col, int floor) => !useChoke || floor > chokeFloor || ChokeDist(col) <= chokeFloor - floor;

            // 시작 칸 수를 정했으면(MapStartNodes) 서로 다른 시작 칸을 먼저 뽑아 두고, 길은 그중 한 곳에서만 출발한다
            List<int> fixedStarts = null;
            if (rules.MapStartNodes > 0)
            {
                var pool = Enumerable.Range(0, lanes).Where(c => CanReach(c, 0)).ToList();
                int count = Math.Min(rules.MapStartNodes, pool.Count);
                fixedStarts = new List<int>();
                for (int i = 0; i < count; i++)
                {
                    int k = rng.Next(pool.Count);
                    fixedStarts.Add(pool[k]);
                    pool.RemoveAt(k);
                }
            }

            int firstStart = -1;
            int pathCount = Math.Max(rules.MapPaths, fixedStarts?.Count ?? 0);   // 시작 칸이 길 수보다 많으면 길을 그만큼 더 긋는다
            for (int p = 0; p < pathCount; p++)
            {
                int col;
                if (fixedStarts != null)
                {
                    // 앞의 길들이 시작 칸을 하나씩 맡고, 남은 길은 그중 아무 곳에서나 출발한다
                    col = p < fixedStarts.Count ? fixedStarts[p] : fixedStarts[rng.Next(fixedStarts.Count)];
                }
                else
                {
                    var starts = Enumerable.Range(0, lanes).Where(c => CanReach(c, 0)).ToList();
                    if (p == 1 && starts.Count > 1) starts.Remove(firstStart);   // 시작점이 적어도 두 곳은 되게 한다
                    col = starts[rng.Next(starts.Count)];
                    if (p == 0) firstStart = col;
                }

                for (int f = 0; f < floors - 2; f++)
                {
                    var from = grid[f, col] ?? (grid[f, col] = new MapNode { Floor = f, Column = col });

                    var options = new List<int>();
                    for (int c = col - 1; c <= col + 1; c++)
                        if (c >= 0 && c < lanes && !Crosses(grid, f, col, c, lanes)) options.Add(c);
                    var reach = options.Where(c => CanReach(c, f + 1)).ToList();
                    if (reach.Count > 0) options = reach;   // 엇갈림 때문에 못 닿으면 이 후보는 고개 조건에서 걸러진다
                    int next = options[rng.Next(options.Count)];   // 똑바로 올라가는 길은 늘 가능하다

                    var to = grid[f + 1, next] ?? (grid[f + 1, next] = new MapNode { Floor = f + 1, Column = next });
                    Link(from, to);
                    col = next;
                }
            }

            var map = new List<List<MapNode>>();
            for (int f = 0; f < floors - 1; f++)
            {
                var row = new List<MapNode>();
                for (int c = 0; c < lanes; c++)
                    if (grid[f, c] != null) row.Add(grid[f, c]);
                for (int i = 0; i < row.Count; i++) row[i].Index = i;
                map.Add(row);
            }

            // 보스: 바로 앞 층의 모든 칸과 이어진다
            var bossNode = new MapNode { Type = NodeType.Boss, Enemy = boss, Floor = floors - 1, Column = lanes / 2, Index = 0 };
            foreach (var n in map[floors - 2]) Link(n, bossNode);
            map.Add(new List<MapNode> { bossNode });
            return map;
        }

        /// <summary>
        /// 모양 조건을 못 맞춘 정도 (0이면 모두 통과). 못 맞춘 조건은 problems에 적는다.
        /// width는 같은 점수끼리 비교할 때 쓰는 가로 폭 사용(0~1).
        /// </summary>
        static int ShapePenalty(List<List<MapNode>> map, RuleSet rules, List<string> problems, out double width)
        {
            var m = MapMetrics.Compute(map, rules);
            width = m.WidthSpread;
            int penalty = 0;
            int lastChoice = rules.MapFloors - 3;
            bool useChoke = rules.MapChokeFloor >= 1 && rules.MapChokeFloor <= lastChoice;

            if (rules.MapStartNodes > 0 && m.NodesPerFloor[0] != rules.MapStartNodes)
            {
                // 가로 칸·길 수·고개 때문에 원하는 수만큼 못 만든 경우
                penalty += Math.Abs(rules.MapStartNodes - m.NodesPerFloor[0]) * 10;
                problems.Add($"시작 칸 {m.NodesPerFloor[0]}개 (원하는 수 {rules.MapStartNodes}, 길 수·가로 칸·고개 확인)");
            }

            var few = new List<string>();
            var many = new List<string>();
            for (int f = 1; f <= lastChoice; f++)
            {
                if (useChoke && f == rules.MapChokeFloor) continue;
                int n = m.NodesPerFloor[f];
                if (n < rules.MapFloorNodesMin) { penalty += (rules.MapFloorNodesMin - n) * 10; few.Add($"{f}층 {n}칸"); }
                if (n > rules.MapFloorNodesMax) { penalty += (n - rules.MapFloorNodesMax) * 10; many.Add($"{f}층 {n}칸"); }
            }
            if (few.Count > 0) problems.Add($"칸이 적은 층 (최소 {rules.MapFloorNodesMin}): " + string.Join(", ", few));
            if (many.Count > 0) problems.Add($"칸이 많은 층 (최대 {rules.MapFloorNodesMax}): " + string.Join(", ", many));

            if (rules.MapMaxStraight > 0 && m.LongestStraight > rules.MapMaxStraight)
            {
                penalty += (m.LongestStraight - rules.MapMaxStraight) * 10;
                problems.Add($"고를 것 없는 구간 {m.LongestStraight}칸 (최대 {rules.MapMaxStraight})");
            }
            if (m.Forks < rules.MapForksMin)
            {
                penalty += (rules.MapForksMin - m.Forks) * 10;
                problems.Add($"갈림길 {m.Forks}개 (최소 {rules.MapForksMin})");
            }
            // 가로 폭은 고개 층을 빼고 잰다 (고개는 일부러 좁다)
            double spread = 0; int spreadFloors = 0;
            for (int f = 1; f <= lastChoice; f++)
            {
                if ((useChoke && f == rules.MapChokeFloor) || map[f].Count == 0) continue;
                spread += (double)(map[f].Max(n => n.Column) - map[f].Min(n => n.Column) + 1) / Math.Max(1, rules.MapLanes);
                spreadFloors++;
            }
            width = spreadFloors > 0 ? spread / spreadFloors : 0;
            int widthPercent = (int)Math.Round(width * 100);
            if (widthPercent < rules.MapWidthMinPercent)
            {
                penalty += rules.MapWidthMinPercent - widthPercent;
                problems.Add($"가로 폭 사용 {widthPercent}% (최소 {rules.MapWidthMinPercent}%, 고개 층 제외)");
            }
            if (useChoke)
            {
                int n = m.NodesPerFloor[rules.MapChokeFloor];
                int w = Math.Max(1, Math.Min(rules.MapChokeWidth, rules.MapLanes));
                if (n > w)
                {
                    penalty += (n - w) * 20;
                    problems.Add($"고개 {rules.MapChokeFloor}층 {n}칸 (최대 {w})");
                }
            }
            return penalty;
        }

        public enum Band { Early, Mid, Late }

        /// <summary>층의 구간. 첫 층(전투)과 쉼터 층은 중반으로 본다 (비율을 쓰지 않는다)</summary>
        public static Band BandOf(int floor, RuleSet rules)
        {
            int lastChoice = rules.MapFloors - 3;   // 쉼터 층 바로 앞
            if (floor < 1 || floor > lastChoice) return Band.Mid;
            if (floor <= rules.MapEarlyFloors) return Band.Early;
            if (floor > lastChoice - rules.MapLateFloors) return Band.Late;
            return Band.Mid;
        }

        /// <summary>초반 구간은 초반 넋만, 나머지는 초반 넋이 아닌 넋만. 해당하는 넋이 없으면 전체</summary>
        static List<EnemyDef> NormalPool(List<EnemyDef> all, bool early)
        {
            var pool = all.Where(e => e != null && e.Early == early).ToList();
            return pool.Count > 0 ? pool : all;
        }

        /// <summary>
        /// 첫 층에서 쉼터 층까지 이벤트·상점을 한 번도 지나지 않는 길이 있으면,
        /// 그 길 위의 칸(전투 우선) 하나를 이벤트로 바꾼다. 그런 길이 없어질 때까지 반복.
        /// </summary>
        static void GuaranteeStops(Random rng, List<List<MapNode>> map, int floors)
        {
            int restFloor = floors - 2;
            for (int guard = 0; guard < 100; guard++)
            {
                // 시작에서 쉬지 않고 닿는 칸
                var fromStart = new HashSet<MapNode>();
                for (int f = 0; f <= restFloor; f++)
                    foreach (var n in map[f])
                        if (!IsStop(n) && (f == 0 || n.Prev.Any(fromStart.Contains))) fromStart.Add(n);
                if (!map[restFloor].Any(fromStart.Contains)) return;

                // 쉼터 층까지 쉬지 않고 닿는 칸
                var toEnd = new HashSet<MapNode>();
                for (int f = restFloor; f >= 0; f--)
                    foreach (var n in map[f])
                        if (!IsStop(n) && (f == restFloor || n.Next.Any(toEnd.Contains))) toEnd.Add(n);

                var onDry = new List<MapNode>();
                for (int f = 1; f < restFloor; f++)
                    foreach (var n in map[f])
                        if (fromStart.Contains(n) && toEnd.Contains(n)) onDry.Add(n);
                if (onDry.Count == 0) return;   // 바꿀 칸이 없다 (지도가 너무 짧음)

                var battles = onDry.Where(n => n.Type == NodeType.Battle).ToList();
                var pickFrom = battles.Count > 0 ? battles : onDry;
                pickFrom[rng.Next(pickFrom.Count)].Type = NodeType.Event;
            }
        }

        static bool IsStop(MapNode n) => n.Type == NodeType.Event || n.Type == NodeType.Shop;

        static void Link(MapNode from, MapNode to)
        {
            if (from.Next.Contains(to)) return;
            from.Next.Add(to);
            to.Prev.Add(from);
            from.Next.Sort((a, b) => a.Column.CompareTo(b.Column));
        }

        /// <summary>(f, col) → (f+1, next) 길이 같은 층의 다른 길과 엇갈리는지</summary>
        static bool Crosses(MapNode[,] grid, int f, int col, int next, int lanes)
        {
            for (int a = 0; a < lanes; a++)
            {
                if (a == col || grid[f, a] == null) continue;
                foreach (var to in grid[f, a].Next)
                    if ((a - col) * (to.Column - next) < 0) return true;
            }
            return false;
        }

        /// <summary>
        /// 첫 층은 모두 전투, 보스 바로 앞 층은 모두 쉼터. 나머지는 구간별 확률로 정하되
        /// 쉼터·상점·엘리트는 바로 아래 칸과 같은 종류가 이어지지 않게 하고, 엘리트는 EliteMinFloor부터.
        /// MapForkVariety면 같은 칸에서 갈라진 형제 칸과 다른 종류를 되도록 고른다 (못 찾으면 형제 조건만 푼다).
        /// </summary>
        static NodeType PickType(Random rng, int floor, MapNode node, ActDef act, bool hasShop, RuleSet rules, HashSet<MapNode> typed)
        {
            int floors = rules.MapFloors;
            if (floor == 0) return NodeType.Battle;
            if (floor == floors - 2) return NodeType.Rest;

            var siblingTypes = new HashSet<NodeType>();
            if (rules.MapForkVariety != 0)
                foreach (var p in node.Prev)
                    foreach (var s in p.Next)
                        if (s != node && typed.Contains(s)) siblingTypes.Add(s.Type);

            NodeType? fallback = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                var type = RollType(rng, floor, act, hasShop, rules);
                bool repeats = (type == NodeType.Rest || type == NodeType.Shop || type == NodeType.Elite)
                               && node.Prev.Any(p => p.Type == type);
                bool restBeforeRest = type == NodeType.Rest && floor == floors - 3;   // 다음 층이 모두 쉼터
                if (repeats || restBeforeRest) continue;
                if (!siblingTypes.Contains(type)) return type;
                if (fallback == null) fallback = type;
            }
            return fallback ?? NodeType.Battle;
        }

        /// <summary>층 구간의 칸 종류 비율로 고른다 (구간 비율이 모두 0이면 중반 비율). 상점이 없거나 엘리트를 못 내는 층이면 전투로 바꾼다.</summary>
        static NodeType RollType(Random rng, int floor, ActDef act, bool hasShop, RuleSet rules)
        {
            int battle = rules.NodeBattleWeight, ev = rules.NodeEventWeight, rest = rules.NodeRestWeight, shop = rules.NodeShopWeight, elite = rules.NodeEliteWeight;
            var band = BandOf(floor, rules);
            if (band == Band.Early && rules.NodeEarlyBattleWeight + rules.NodeEarlyEventWeight + rules.NodeEarlyRestWeight + rules.NodeEarlyShopWeight + rules.NodeEarlyEliteWeight > 0)
            {
                battle = rules.NodeEarlyBattleWeight; ev = rules.NodeEarlyEventWeight; rest = rules.NodeEarlyRestWeight; shop = rules.NodeEarlyShopWeight; elite = rules.NodeEarlyEliteWeight;
            }
            else if (band == Band.Late && rules.NodeLateBattleWeight + rules.NodeLateEventWeight + rules.NodeLateRestWeight + rules.NodeLateShopWeight + rules.NodeLateEliteWeight > 0)
            {
                battle = rules.NodeLateBattleWeight; ev = rules.NodeLateEventWeight; rest = rules.NodeLateRestWeight; shop = rules.NodeLateShopWeight; elite = rules.NodeLateEliteWeight;
            }

            int roll = rng.Next(battle + ev + rest + shop + elite);
            if ((roll -= battle) < 0) return NodeType.Battle;
            if ((roll -= ev) < 0) return NodeType.Event;
            if ((roll -= rest) < 0) return NodeType.Rest;
            if ((roll -= shop) < 0) return hasShop ? NodeType.Shop : NodeType.Battle;
            return floor >= rules.EliteMinFloor && act.Elites.Count > 0 ? NodeType.Elite : NodeType.Battle;
        }

        /// <summary>바로 아래 칸과 같은 넋은 되도록 피한다</summary>
        static EnemyDef PickEnemy(Random rng, List<EnemyDef> pool, MapNode node)
        {
            if (pool.Count == 0) return null;
            EnemyDef pick = pool[rng.Next(pool.Count)];
            for (int attempt = 0; attempt < 3 && pool.Count > 1 && node.Prev.Any(p => p.Enemy == pick); attempt++)
                pick = pool[rng.Next(pool.Count)];
            return pick;
        }
    }
}
