#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Neokteo.Core;
using Neokteo.Game;
using Neokteo.Game.UI;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → 지도 미리보기.
    ///   미리보기: 시드·막을 넣으면 게임과 같은 지도(RunController.BuildActMap)를 그리고 지표(MapMetrics)를 보여 준다.
    ///   일괄 통계: 시드 여러 개로 지도를 만들어 지표의 평균·분포(MapMetricsBatch)를 낸다.
    /// 데이터는 지금 에셋(GameDatabase)을 읽는다. 에셋·시트는 바꾸지 않는다.
    /// </summary>
    public sealed class MapPreviewWindow : EditorWindow
    {
        const float SidePanel = 310f;
        const float Margin = 46f;
        const float NodeRadius = 13f;
        const float BossRadius = 19f;
        static readonly Color PaperColor = new Color(0.13f, 0.12f, 0.11f);
        static readonly Color EdgeColor = new Color(0.62f, 0.58f, 0.5f, 0.7f);
        static readonly Color BandLineColor = new Color(1f, 1f, 1f, 0.06f);

        [MenuItem("Neokteo/지도 미리보기", priority = 51)]
        public static void Open()
        {
            var w = GetWindow<MapPreviewWindow>("지도 미리보기");
            w.minSize = new Vector2(820, 560);
        }

        [SerializeField] int tab;
        [SerializeField] int seed = 1000;
        [SerializeField] int actIndex;
        [SerializeField] bool firstClear;
        [SerializeField] int batchCount = 1000;
        [SerializeField] bool batchAllActs = true;
        [SerializeField] string batchReport = "";

        RunData data;
        List<ActDef> acts = new List<ActDef>();
        RuleSet rules;
        string dataSource = "";
        List<List<MapNode>> map;
        RuleSet mapRules;
        MapMetrics metrics;
        MapGenerator.ShapeInfo shape;
        EnemyDef boss;
        MapNode hovered;
        Vector2 sideScroll, batchScroll;

        void OnEnable()
        {
            wantsMouseMove = true;
            LoadData();
        }

        // ---------------------------------------------------------------- 데이터

        void LoadData()
        {
            GameDatabaseSO db = null;
            foreach (var guid in AssetDatabase.FindAssets("t:GameDatabaseSO"))
            {
                var d = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (d == null) continue;
                if (db == null || d.name == "Season1Database") db = d;
            }
            data = db != null ? db.BuildRunData() : null;
            dataSource = data != null ? db.name : "코드 속 Season1Data (GameDatabase 없음)";
            if (data == null) data = Season1Data.CreateRunData();

            rules = (data.Rules ?? new RuleSet()).Clone();   // 게임처럼 복사하고 고친 값으로
            rules.Sanitize();
            acts = data.ResolveActs();
            actIndex = Mathf.Clamp(actIndex, 0, Math.Max(0, acts.Count - 1));
            Regenerate();
        }

        void Regenerate()
        {
            hovered = null;
            if (acts.Count == 0) { map = null; metrics = null; return; }
            var act = acts[actIndex];
            boss = RunController.PickBoss(act, actIndex, seed, firstClear);
            map = RunController.BuildActMap(data, rules, act, actIndex, seed, boss, out mapRules, out shape);
            metrics = MapMetrics.Compute(map, mapRules);
            Repaint();
        }

        // ---------------------------------------------------------------- 화면

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                tab = GUILayout.Toolbar(tab, new[] { "미리보기", "일괄 통계" }, EditorStyles.toolbarButton, GUILayout.Width(180));
                GUILayout.FlexibleSpace();
                GUILayout.Label("데이터: " + dataSource, EditorStyles.miniLabel);
                if (GUILayout.Button("데이터 다시 읽기", EditorStyles.toolbarButton, GUILayout.Width(100))) LoadData();
            }
            if (acts.Count == 0)
            {
                EditorGUILayout.HelpBox("막 데이터가 없습니다.", MessageType.Warning);
                return;
            }
            if (tab == 0) DrawPreviewTab(); else DrawBatchTab();
        }

        void DrawPreviewTab()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                actIndex = EditorGUILayout.Popup(actIndex, acts.Select((a, i) => $"{i + 1}막 {a.Name}").ToArray(), GUILayout.Width(180));
                GUILayout.Label("시드", GUILayout.Width(28));
                seed = EditorGUILayout.IntField(seed, GUILayout.Width(90));
                if (GUILayout.Button("◀", GUILayout.Width(26))) seed--;
                if (GUILayout.Button("▶", GUILayout.Width(26))) seed++;
                if (GUILayout.Button("무작위", GUILayout.Width(56))) seed = UnityEngine.Random.Range(0, int.MaxValue);
                firstClear = GUILayout.Toggle(firstClear, "첫 클리어 런 (스토리 보스)", GUILayout.Width(170));
                if (EditorGUI.EndChangeCheck()) Regenerate();
                GUILayout.FlexibleSpace();
            }

            var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var mapRect = new Rect(area.x + 4, area.y + 4, area.width - SidePanel - 12, area.height - 8);
            var sideRect = new Rect(mapRect.xMax + 8, area.y + 4, SidePanel, area.height - 8);

            DrawMap(mapRect);
            GUILayout.BeginArea(sideRect);
            sideScroll = EditorGUILayout.BeginScrollView(sideScroll);
            DrawMetrics();
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ---------------------------------------------------------------- 지도 그리기

        Vector2 NodePos(MapNode n, Rect r)
        {
            int floors = map.Count;
            int lanes = Math.Max(2, mapRules.MapLanes);
            float x = r.x + Margin + (r.width - Margin * 2f) * n.Column / (lanes - 1);
            float y = r.yMax - Margin - (r.height - Margin * 2f) * n.Floor / Math.Max(1, floors - 1);
            return new Vector2(x, y);
        }

        void DrawMap(Rect r)
        {
            if (map == null) return;
            var e = Event.current;

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
            {
                MapNode near = null;
                foreach (var row in map)
                    foreach (var n in row)
                        if (Vector2.Distance(NodePos(n, r), e.mousePosition) <= (n.Type == NodeType.Boss ? BossRadius : NodeRadius) + 3f) near = n;
                if (near != hovered) { hovered = near; Repaint(); }
            }
            if (e.type != EventType.Repaint) return;

            EditorGUI.DrawRect(r, PaperColor);

            // 층 줄과 구간 이름
            int lastChoice = map.Count - 3;
            var bandStyle = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, 1f, 1f, 0.45f) } };
            for (int f = 0; f < map.Count; f++)
            {
                float y = r.yMax - Margin - (r.height - Margin * 2f) * f / Math.Max(1, map.Count - 1);
                EditorGUI.DrawRect(new Rect(r.x, y, r.width, 1f), BandLineColor);
                string label = f == 0 ? "0 시작" : f == map.Count - 1 ? $"{f} 보스" : f == map.Count - 2 ? $"{f} 쉼터" :
                    $"{f} " + (MapGenerator.BandOf(f, mapRules) == MapGenerator.Band.Early ? "초반" : MapGenerator.BandOf(f, mapRules) == MapGenerator.Band.Late ? "후반" : "중반");
                GUI.Label(new Rect(r.x + 4, y - 16, 60, 16), label, bandStyle);
            }

            // 길
            foreach (var row in map)
                foreach (var n in row)
                    foreach (var next in n.Next)
                    {
                        bool lit = hovered != null && (hovered == n || hovered == next);
                        Handles.color = lit ? Color.white : EdgeColor;
                        Handles.DrawAAPolyLine(lit ? 4f : 2.5f, NodePos(n, r), NodePos(next, r));
                    }

            // 칸
            var letter = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.black } };
            var tiny = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.9f, 0.5f) } };
            foreach (var row in map)
                foreach (var n in row)
                {
                    var p = NodePos(n, r);
                    float radius = n.Type == NodeType.Boss ? BossRadius : NodeRadius;
                    if (n.Enemy != null && n.Type != NodeType.Boss)
                    {
                        Handles.color = Pal.Emotion(n.Enemy.StartEmotion);
                        Handles.DrawWireDisc(p, Vector3.forward, radius + 4f, 3f);
                        if (n.Group != null)
                            GUI.Label(new Rect(p.x + radius - 2, p.y + radius - 4, 24, 14), "×" + n.Enemies.Count, tiny);
                    }
                    Handles.color = TypeColor(n.Type);
                    Handles.DrawSolidDisc(p, Vector3.forward, radius);
                    if (n == hovered)
                    {
                        Handles.color = Color.white;
                        Handles.DrawWireDisc(p, Vector3.forward, radius + 8f, 2f);
                    }
                    GUI.Label(new Rect(p.x - 20, p.y - 10, 40, 20), TypeLetter(n.Type), letter);
                    if (n.Enemy != null && n.Enemy.Early && n.Type == NodeType.Battle)
                        GUI.Label(new Rect(p.x + radius - 2, p.y - radius - 12, 20, 14), "초", tiny);
                }

            DrawLegend(r);
            if (hovered != null) DrawTooltip(hovered, NodePos(hovered, r), r);
        }

        void DrawLegend(Rect r)
        {
            var style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, 1f, 1f, 0.7f) } };
            float x = r.xMax - 70, y = r.y + 8;
            foreach (NodeType t in Enum.GetValues(typeof(NodeType)))
            {
                Handles.color = TypeColor(t);
                Handles.DrawSolidDisc(new Vector2(x, y + 7), Vector3.forward, 5f);
                GUI.Label(new Rect(x + 9, y, 70, 14), UiText.NodeName(t), style);
                y += 15;
            }
            foreach (Emotion em in Enum.GetValues(typeof(Emotion)))
            {
                Handles.color = Pal.Emotion(em);
                Handles.DrawWireDisc(new Vector2(x, y + 7), Vector3.forward, 5f, 2f);
                GUI.Label(new Rect(x + 9, y, 70, 14), DebugText.EmotionName(em), style);
                y += 15;
            }
        }

        void DrawTooltip(MapNode n, Vector2 p, Rect r)
        {
            var lines = new List<string> { $"{n.Floor}층 {n.Index}번 · {UiText.NodeName(n.Type)}" };
            if (n.Enemy != null)
            {
                if (n.Group != null) lines.Add($"묶음 {n.Group.Id} · 한 합계 {n.TotalHan}");
                foreach (var e in n.Enemies)
                {
                    lines.Add($"{e.Name} ({e.Id})");
                    lines.Add($"한 {e.MaxHan} · {DebugText.EmotionName(e.StartEmotion)}" + (e.Early ? " · 초반 넋" : ""));
                }
            }
            lines.Add($"다음 {n.Next.Count}칸 · 이전 {n.Prev.Count}칸");
            string text = string.Join("\n", lines);
            var style = new GUIStyle(EditorStyles.helpBox) { fontSize = 11, richText = false };
            var size = style.CalcSize(new GUIContent(text));
            var box = new Rect(p.x + 20, p.y - size.y / 2f, size.x + 8, size.y + 4);
            if (box.xMax > r.xMax) box.x = p.x - 20 - box.width;
            box.y = Mathf.Clamp(box.y, r.y, r.yMax - box.height);
            EditorGUI.DrawRect(box, new Color(0.08f, 0.08f, 0.09f, 0.95f));
            GUI.Label(box, text, style);
        }

        static Color TypeColor(NodeType t)
        {
            switch (t)
            {
                case NodeType.Battle: return new Color(0.82f, 0.8f, 0.74f);
                case NodeType.Elite: return new Color(0.86f, 0.36f, 0.3f);
                case NodeType.Rest: return new Color(0.45f, 0.75f, 0.45f);
                case NodeType.Shop: return new Color(0.9f, 0.75f, 0.35f);
                case NodeType.Boss: return new Color(0.6f, 0.15f, 0.18f);
                default: return new Color(0.5f, 0.68f, 0.9f);
            }
        }

        static string TypeLetter(NodeType t)
        {
            switch (t)
            {
                case NodeType.Battle: return "전";
                case NodeType.Elite: return "엘";
                case NodeType.Rest: return "쉼";
                case NodeType.Shop: return "상";
                case NodeType.Boss: return "보";
                default: return "이";
            }
        }

        // ---------------------------------------------------------------- 지표

        void DrawMetrics()
        {
            if (metrics == null) return;
            var m = metrics;
            EditorGUILayout.LabelField("지도", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("보스", boss != null ? $"{boss.Name} (한 {boss.MaxHan})" : "없음");
            EditorGUILayout.LabelField("층 × 가로 × 길", $"{mapRules.MapFloors} × {mapRules.MapLanes} × {mapRules.MapPaths}");
            EditorGUILayout.LabelField("칸 수 (보스 제외)", m.TotalNodes.ToString());
            EditorGUILayout.LabelField("층별 칸 수", string.Join(" ", m.NodesPerFloor));

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("모양 조건", EditorStyles.boldLabel);
            if (shape != null)
            {
                EditorGUILayout.LabelField("후보", $"{shape.Candidates}장 중 통과 {shape.Passed}장, {shape.Chosen + 1}번째를 씀");
                if (shape.Penalty == 0)
                    EditorGUILayout.HelpBox("모양 조건을 모두 맞췄어요.", MessageType.None);
                else
                    EditorGUILayout.HelpBox($"조건 미달 (점수 {shape.Penalty}):\n" + string.Join("\n", shape.Problems), MessageType.Warning);
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("모양", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("쓴 가로 칸", $"{m.ColumnsUsed} / {m.Lanes}");
            EditorGUILayout.LabelField("가로 폭 사용", $"{m.WidthSpread * 100:0}%");
            EditorGUILayout.LabelField("길 수", m.PathCount.ToString());
            EditorGUILayout.LabelField("갈림길 / 합류", $"{m.Forks} / {m.Merges}");
            EditorGUILayout.LabelField("같은 종류 섞인 갈림길", $"{m.SameTypeForks} ({m.SameTypeForkRate * 100:0}%)");
            EditorGUILayout.LabelField("고를 것 없는 최장 구간", $"{m.LongestStraight}칸");

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("구성", EditorStyles.boldLabel);
            foreach (var t in new[] { NodeType.Battle, NodeType.Event, NodeType.Rest, NodeType.Shop, NodeType.Elite })
                EditorGUILayout.LabelField(UiText.NodeName(t), $"{m.TypeCounts[(int)t]}칸 · 길 하나에 {m.PathMin[(int)t]}~{m.PathMax[(int)t]}");
            EditorGUILayout.LabelField("이벤트·상점 없는 길", m.HasDryPath ? "있음" : "없음");
            EditorGUILayout.LabelField("길 하나의 넋 한 합", $"{m.PathHanMin} ~ {m.PathHanMax}");
            EditorGUILayout.LabelField("초반 전투 넋 평균 한", $"{m.EarlyBattleHan:0.0}");
        }

        // ---------------------------------------------------------------- 일괄 통계

        void DrawBatchTab()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("시작 시드", GUILayout.Width(56));
                seed = EditorGUILayout.IntField(seed, GUILayout.Width(90));
                GUILayout.Label("지도 수", GUILayout.Width(44));
                batchCount = Mathf.Clamp(EditorGUILayout.IntField(batchCount, GUILayout.Width(70)), 1, 100000);
                batchAllActs = GUILayout.Toggle(batchAllActs, "모든 막", GUILayout.Width(70));
                if (!batchAllActs)
                    actIndex = EditorGUILayout.Popup(actIndex, acts.Select((a, i) => $"{i + 1}막 {a.Name}").ToArray(), GUILayout.Width(160));
                firstClear = GUILayout.Toggle(firstClear, "첫 클리어 런", GUILayout.Width(90));
                if (GUILayout.Button("통계 내기", GUILayout.Width(80))) RunBatch();
                if (GUILayout.Button("복사", GUILayout.Width(50))) EditorGUIUtility.systemCopyBuffer = batchReport;
                GUILayout.FlexibleSpace();
            }
            batchScroll = EditorGUILayout.BeginScrollView(batchScroll);
            EditorGUILayout.SelectableLabel(batchReport, EditorStyles.textArea, GUILayout.ExpandHeight(true),
                GUILayout.MinHeight(EditorStyles.textArea.CalcHeight(new GUIContent(batchReport), position.width - 30)));
            EditorGUILayout.EndScrollView();
        }

        void RunBatch()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"데이터 {dataSource}, 시드 {seed}~{seed + batchCount - 1}" + (firstClear ? ", 첫 클리어 런" : ""));
            var indices = batchAllActs ? Enumerable.Range(0, acts.Count) : new[] { actIndex };
            bool cancelled = false;
            try
            {
                foreach (int ai in indices)
                {
                    var act = acts[ai];
                    var batch = new MapMetricsBatch();
                    for (int i = 0; i < batchCount; i++)
                    {
                        if (i % 200 == 0 && EditorUtility.DisplayCancelableProgressBar("지도 일괄 통계", $"{ai + 1}막 {i} / {batchCount}", (float)i / batchCount))
                        {
                            cancelled = true;
                            break;
                        }
                        int s = seed + i;
                        var b = RunController.PickBoss(act, ai, s, firstClear);
                        var m = RunController.BuildActMap(data, rules, act, ai, s, b, out var r, out var sh);
                        batch.Add(m, r, sh);
                    }
                    sb.AppendLine();
                    sb.AppendLine($"===== {ai + 1}막 {act.Name} =====");
                    sb.Append(batch.Report(UiText.NodeName));
                    if (cancelled) break;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            sb.AppendLine();
            sb.AppendLine(cancelled ? "(중간에 취소)" : $"({watch.Elapsed.TotalSeconds:0.0}초)");
            batchReport = sb.ToString();
            Repaint();
        }
    }
}
#endif
