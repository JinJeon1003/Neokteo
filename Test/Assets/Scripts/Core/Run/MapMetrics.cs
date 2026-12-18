using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neokteo.Core
{
    /// <summary>
    /// 지도 한 장의 모양·구성 지표. 지도 미리보기 창과 일괄 통계에서 "좋은 지도"를 판단하는 데 쓴다.
    /// 지도를 바꾸지 않는다. 층 0이 시작, 마지막 층이 보스, 그 앞 층이 쉼터 층이라고 본다.
    /// </summary>
    public sealed class MapMetrics
    {
        public static readonly int TypeCount = Enum.GetValues(typeof(NodeType)).Length;

        public int Floors;
        public int Lanes;
        public int[] NodesPerFloor;        // 층별 칸 수 (보스 층 포함)
        public int TotalNodes;             // 보스 칸 제외
        public int ColumnsUsed;            // 한 번이라도 칸이 놓인 가로 칸 수 (보스 제외)
        public double WidthSpread;         // 고르는 층(1층~쉼터 앞)의 (가장 오른쪽−가장 왼쪽+1)/가로 칸 평균, 0~1
        public int Forks;                  // 고르는 층으로 갈라지는 칸 수 (Next 2개 이상)
        public int SameTypeForks;          // 그중 다음 칸에 같은 종류가 섞인 갈림길
        public int Merges;                 // 위 칸에서 합류하는 칸 수 (Prev 2개 이상, 보스 제외)
        public long PathCount;             // 시작에서 보스까지의 서로 다른 길 수
        public int LongestStraight;        // 고를 것 없이 이어지는 가장 긴 칸 수 (쉼터 층 앞까지)
        public bool HasDryPath;            // 이벤트·상점을 한 번도 안 지나고 쉼터 층에 닿는 길이 있는가
        public int[] TypeCounts;           // NodeType별 칸 수 (보스 포함)
        public int[] PathMin, PathMax;     // NodeType별로, 보스까지의 길 하나가 지나는 수의 최소·최대
        public int PathHanMin, PathHanMax; // 길 하나가 만나는 넋(전투·엘리트)의 한 합 최소·최대
        public double EarlyBattleHan;      // 0층·초반 구간 전투 넋의 평균 한 (전투가 없으면 0)

        public double SameTypeForkRate => Forks > 0 ? (double)SameTypeForks / Forks : 0;

        public static MapMetrics Compute(List<List<MapNode>> map, RuleSet rules)
        {
            var m = new MapMetrics
            {
                Floors = map.Count,
                Lanes = rules.MapLanes,
                NodesPerFloor = map.Select(r => r.Count).ToArray(),
                TypeCounts = new int[TypeCount],
                PathMin = new int[TypeCount],
                PathMax = new int[TypeCount],
            };
            int restFloor = map.Count - 2;
            int lastChoice = map.Count - 3;
            var columns = new HashSet<int>();
            double spread = 0; int spreadFloors = 0;
            double earlyHan = 0; int earlyCount = 0;

            for (int f = 0; f < map.Count; f++)
            {
                var row = map[f];
                foreach (var n in row)
                {
                    m.TypeCounts[(int)n.Type]++;
                    if (n.Type == NodeType.Boss) continue;
                    m.TotalNodes++;
                    columns.Add(n.Column);
                    if (n.Prev.Count >= 2) m.Merges++;

                    var kids = n.Next.Where(k => k.Floor >= 1 && k.Floor <= lastChoice).ToList();
                    if (kids.Count >= 2)
                    {
                        m.Forks++;
                        if (kids.Select(k => k.Type).Distinct().Count() < kids.Count) m.SameTypeForks++;
                    }

                    bool early = f <= rules.MapEarlyFloors && f < restFloor;
                    if (early && n.Type == NodeType.Battle && n.Enemy != null) { earlyHan += n.Enemy.MaxHan; earlyCount++; }
                }
                if (f >= 1 && f <= lastChoice && row.Count > 0)
                {
                    spread += (double)(row.Max(n => n.Column) - row.Min(n => n.Column) + 1) / Math.Max(1, m.Lanes);
                    spreadFloors++;
                }
            }
            m.ColumnsUsed = columns.Count;
            m.WidthSpread = spreadFloors > 0 ? spread / spreadFloors : 0;
            m.EarlyBattleHan = earlyCount > 0 ? earlyHan / earlyCount : 0;

            // ---- 위층부터 내려오며 길 단위 값 (DP) ----
            var paths = new Dictionary<MapNode, long>();
            var straight = new Dictionary<MapNode, int>();
            var min = new Dictionary<MapNode, int[]>();
            var max = new Dictionary<MapNode, int[]>();
            var hanMin = new Dictionary<MapNode, int>();
            var hanMax = new Dictionary<MapNode, int>();
            for (int f = map.Count - 1; f >= 0; f--)
            {
                foreach (var n in map[f])
                {
                    int han = (n.Type == NodeType.Battle || n.Type == NodeType.Elite) && n.Enemy != null ? n.Enemy.MaxHan : 0;
                    var lo = new int[TypeCount];
                    var hi = new int[TypeCount];
                    if (n.Next.Count == 0)
                    {
                        paths[n] = 1;
                        hanMin[n] = han; hanMax[n] = han;
                    }
                    else
                    {
                        paths[n] = n.Next.Sum(k => paths[k]);
                        for (int t = 0; t < TypeCount; t++)
                        {
                            lo[t] = n.Next.Min(k => min[k][t]);
                            hi[t] = n.Next.Max(k => max[k][t]);
                        }
                        hanMin[n] = han + n.Next.Min(k => hanMin[k]);
                        hanMax[n] = han + n.Next.Max(k => hanMax[k]);
                    }
                    lo[(int)n.Type]++; hi[(int)n.Type]++;
                    min[n] = lo; max[n] = hi;

                    // 고를 것 없는 칸이 이어지는 길이 (쉼터 층·보스는 세지 않는다)
                    straight[n] = f < restFloor && n.Next.Count == 1 ? 1 + (straight.TryGetValue(n.Next[0], out int s) ? s : 0) : 0;
                    m.LongestStraight = Math.Max(m.LongestStraight, straight[n]);
                }
            }
            var starts = map.Count > 0 ? map[0] : new List<MapNode>();
            if (starts.Count > 0)
            {
                m.PathCount = starts.Sum(n => paths[n]);
                for (int t = 0; t < TypeCount; t++)
                {
                    m.PathMin[t] = starts.Min(n => min[n][t]);
                    m.PathMax[t] = starts.Max(n => max[n][t]);
                }
                m.PathHanMin = starts.Min(n => hanMin[n]);
                m.PathHanMax = starts.Max(n => hanMax[n]);
            }

            // ---- 이벤트·상점 없는 길 ----
            var dry = new HashSet<MapNode>();
            for (int f = 0; f <= restFloor && f < map.Count; f++)
                foreach (var n in map[f])
                    if (n.Type != NodeType.Event && n.Type != NodeType.Shop && (f == 0 || n.Prev.Any(dry.Contains))) dry.Add(n);
            m.HasDryPath = restFloor >= 0 && restFloor < map.Count && map[restFloor].Any(dry.Contains);
            return m;
        }
    }

    /// <summary>여러 지도의 지표를 모아 평균·분포를 낸다 (지도 미리보기 창의 일괄 통계).</summary>
    public sealed class MapMetricsBatch
    {
        public int Maps;
        int dry, forks, sameForks, longestMax;
        double nodes, spread, merges, pathCount, longest, earlyHan, hanMin, hanMax;
        readonly List<int[]> perFloor = new List<int[]>();       // 층별 [최소, 최대] 칸 수
        readonly List<double> perFloorSum = new List<double>();  // 층별 칸 수 합
        readonly int[][] bandTypes = { new int[MapMetrics.TypeCount], new int[MapMetrics.TypeCount], new int[MapMetrics.TypeCount] };
        readonly int[] pathMinLow = Fill(int.MaxValue), pathMaxHigh = Fill(0);
        readonly double[] pathMinAvg = new double[MapMetrics.TypeCount], pathMaxAvg = new double[MapMetrics.TypeCount];
        readonly Dictionary<long, int> pathCountHist = new Dictionary<long, int>();

        static int[] Fill(int v) { var a = new int[MapMetrics.TypeCount]; for (int i = 0; i < a.Length; i++) a[i] = v; return a; }

        int shapeMaps, shapeFailed;
        double shapePassed;
        readonly Dictionary<string, int> shapeProblems = new Dictionary<string, int>();

        /// <summary>shape를 넘기면 모양 조건 통과율도 모은다</summary>
        public void Add(List<List<MapNode>> map, RuleSet rules, MapGenerator.ShapeInfo shape = null)
        {
            var m = MapMetrics.Compute(map, rules);
            Maps++;
            if (shape != null)
            {
                shapeMaps++;
                shapePassed += shape.Candidates > 0 ? (double)shape.Passed / shape.Candidates : 0;
                if (shape.Penalty > 0)
                {
                    shapeFailed++;
                    foreach (var p in shape.Problems)
                    {
                        string key = new string(p.TakeWhile(ch => !char.IsDigit(ch) && ch != '(').ToArray()).Trim();   // 조건 종류별로 센다 (값은 뺀다)
                        shapeProblems[key] = shapeProblems.TryGetValue(key, out int k) ? k + 1 : 1;
                    }
                }
            }
            if (m.HasDryPath) dry++;
            forks += m.Forks; sameForks += m.SameTypeForks;
            nodes += m.TotalNodes; spread += m.WidthSpread; merges += m.Merges;
            pathCount += m.PathCount; longest += m.LongestStraight; longestMax = Math.Max(longestMax, m.LongestStraight);
            earlyHan += m.EarlyBattleHan; hanMin += m.PathHanMin; hanMax += m.PathHanMax;
            for (int f = 0; f < m.NodesPerFloor.Length; f++)
            {
                if (perFloor.Count <= f) { perFloor.Add(new[] { int.MaxValue, 0 }); perFloorSum.Add(0); }
                perFloorSum[f] += m.NodesPerFloor[f];
                perFloor[f][0] = Math.Min(perFloor[f][0], m.NodesPerFloor[f]);
                perFloor[f][1] = Math.Max(perFloor[f][1], m.NodesPerFloor[f]);
            }
            for (int t = 0; t < MapMetrics.TypeCount; t++)
            {
                pathMinLow[t] = Math.Min(pathMinLow[t], m.PathMin[t]);
                pathMaxHigh[t] = Math.Max(pathMaxHigh[t], m.PathMax[t]);
                pathMinAvg[t] += m.PathMin[t];
                pathMaxAvg[t] += m.PathMax[t];
            }
            long bucket = m.PathCount;
            pathCountHist[bucket] = pathCountHist.TryGetValue(bucket, out int c) ? c + 1 : 1;

            int last = map.Count - 3;
            for (int f = 1; f <= last; f++)
            {
                var band = (int)MapGenerator.BandOf(f, rules);
                foreach (var n in map[f]) bandTypes[band][(int)n.Type]++;
            }
        }

        /// <summary>보고서 글. typeName은 칸 종류 이름 (화면 말로 바꾸는 쪽이 넘긴다)</summary>
        public string Report(Func<NodeType, string> typeName)
        {
            if (Maps == 0) return "지도가 없다.";
            var sb = new StringBuilder();
            double n = Maps;
            sb.AppendLine($"지도 {Maps}장");
            sb.AppendLine($"칸 수 평균 {nodes / n:0.0} (보스 제외), 가로 폭 사용 {spread / n * 100:0}%, 합류 {merges / n:0.0}");
            sb.AppendLine($"길 수 평균 {pathCount / n:0.0}, 고를 것 없는 최장 구간 평균 {longest / n:0.0}칸 (최대 {longestMax})");
            sb.AppendLine($"갈림길 {forks / n:0.0}개/장, 같은 종류가 섞인 갈림길 {(forks > 0 ? 100.0 * sameForks / forks : 0):0.0}%");
            sb.AppendLine($"이벤트·상점 없는 길이 있는 지도 {100.0 * dry / n:0.0}%");
            sb.AppendLine($"초반 전투 넋 평균 한 {earlyHan / n:0.0}, 길 하나의 넋 한 합 최소 {hanMin / n:0} ~ 최대 {hanMax / n:0}");
            if (shapeMaps > 0)
            {
                sb.AppendLine($"모양 조건: 후보 통과율 평균 {shapePassed / shapeMaps * 100:0}%, 조건 미달 지도 {100.0 * shapeFailed / shapeMaps:0.0}%");
                foreach (var kv in shapeProblems.OrderByDescending(k => k.Value))
                    sb.AppendLine($"  미달 {kv.Key}: {100.0 * kv.Value / shapeMaps:0.0}%");
            }

            sb.AppendLine();
            sb.AppendLine("층별 칸 수 (평균 / 최소~최대)");
            for (int f = 0; f < perFloorSum.Count; f++)
                sb.AppendLine($"  {f}층: {perFloorSum[f] / n:0.0} / {perFloor[f][0]}~{perFloor[f][1]}");

            sb.AppendLine();
            sb.AppendLine("구간별 칸 종류 (%)");
            string[] bandName = { "초반", "중반", "후반" };
            var types = new[] { NodeType.Battle, NodeType.Event, NodeType.Rest, NodeType.Shop, NodeType.Elite };
            for (int b = 0; b < 3; b++)
            {
                double total = bandTypes[b].Sum();
                if (total == 0) continue;
                sb.Append($"  {bandName[b]}:");
                foreach (var t in types) sb.Append($" {typeName(t)} {100 * bandTypes[b][(int)t] / total:0}");
                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("길 하나가 지나는 수 (평균 최소~평균 최대, 전체 최소~최대)");
            foreach (var t in types)
                sb.AppendLine($"  {typeName(t)}: {pathMinAvg[(int)t] / n:0.0}~{pathMaxAvg[(int)t] / n:0.0}  ({pathMinLow[(int)t]}~{pathMaxHigh[(int)t]})");

            sb.AppendLine();
            sb.Append("길 수 분포:");
            foreach (var kv in pathCountHist.OrderBy(k => k.Key).Take(30)) sb.Append($" {kv.Key}:{kv.Value}");
            sb.AppendLine(pathCountHist.Count > 30 ? " …" : "");
            return sb.ToString();
        }
    }
}
