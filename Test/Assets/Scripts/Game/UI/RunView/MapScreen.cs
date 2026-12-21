using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 갈림길 지도 화면 (한지 두루마리 위에 먹으로 그린 지도)</summary>
    public sealed partial class RunView
    {
        // 지도 배치 (지도 판 아래 가운데 기준). 층이 많아 화면을 넘으면 세로로 스크롤한다
        const float MapLaneGap = 170f;     // 가로 칸 간격
        const float MapFloorGap = 112f;    // 층 간격
        const float MapJitterX = 34f;      // 칸을 흩뿌리는 폭 (가로)
        const float MapJitterY = 22f;      // 칸을 흩뿌리는 폭 (세로)
        const float MapBottomPad = 110f;   // 첫 층 아래 여백 (푸른 불·"첫 길을 고른다" 자리)
        const float MapTopPad = 110f;      // 보스 위 여백
        const float MapPaperMargin = 150f; // 한지 판 좌우 여백
        const float MapDashGap = 15f;      // 점선 간격
        const float MapDashLength = 8f;

        // 같은 막·같은 층에서 다시 그릴 때 스크롤 위치를 지킨다
        int mapScrollKey = int.MinValue;
        float mapScrollY;
        ScrollRect mapScroll;

        /// <summary>시드·막·칸으로 정해지는 -1 ~ 1 값 (매번 같은 모양)</summary>
        float MapNoise(int a, int b, int salt)
        {
            int h = unchecked(run.Seed * 31 + run.ActIndex * 7919 + a * 73856093 + b * 19349663 + salt * 83492791);
            h ^= h >> 13;
            h = unchecked(h * 1274126177);
            h ^= h >> 16;
            return ((h & 0xffff) / 65535f) * 2f - 1f;
        }

        Vector2 MapPos(MapNode n)
        {
            if (n.Type == NodeType.Boss) return new Vector2(0f, MapBottomPad + n.Floor * MapFloorGap + 24f);
            // 칸마다 어긋나게 흩뿌린다. 층의 양 끝 칸은 안쪽으로만 흔들어 판 밖으로 나가지 않게 한다
            float jx = MapNoise(n.Floor, n.Column, 1) * MapJitterX;
            float jy = MapNoise(n.Floor, n.Column, 2) * MapJitterY;
            if (n.Floor == 0) jy = Mathf.Abs(jy) * 0.5f;   // 첫 층은 아래 여백을 지킨다
            float x = (n.Column - (run.MapRules.MapLanes - 1) / 2f) * MapLaneGap + jx;
            return new Vector2(x, MapBottomPad + n.Floor * MapFloorGap + jy);
        }

        /// <summary>세로 스크롤 지도 판의 크기를 층 수·가로 칸 수에 맞춘다. 반환값은 보이는 높이.</summary>
        float FitMapBoard(MapView v)
        {
            float top = -v.scroll.viewport.offsetMax.y;   // 위 제목 줄 높이
            float viewHeight = Mathf.Max(100f, screen.rect.height - top);
            float mapHeight = MapBottomPad + (run.MapRules.MapFloors - 1) * MapFloorGap + MapTopPad;

            v.content.sizeDelta = new Vector2(0f, Mathf.Max(mapHeight, viewHeight));
            v.SetPaperWidth((run.MapRules.MapLanes - 1) * MapLaneGap + MapPaperMargin * 2f);
            v.origin.anchoredPosition = new Vector2(0f, Mathf.Max(0f, (viewHeight - mapHeight) / 2f));   // 지도가 화면보다 낮으면 가운데에 놓는다
            v.scroll.vertical = mapHeight > viewHeight;
            mapScroll = v.scroll;
            return viewHeight;
        }

        /// <summary>스크롤 위치: 같은 층이면 그대로, 새 층이면 서 있는 곳이 화면 가운데쯤 오게</summary>
        void ScrollMapTo(RectTransform content, float viewHeight, float focusY)
        {
            float max = Mathf.Max(0f, content.sizeDelta.y - viewHeight);
            int key = run.ActIndex * 1000 + run.Floor;
            float s = key == mapScrollKey ? mapScrollY : Mathf.Clamp(focusY - viewHeight * 0.4f, 0f, max);
            mapScrollKey = key;
            mapScrollY = Mathf.Clamp(s, 0f, max);
            content.anchoredPosition = new Vector2(0f, -mapScrollY);
            mapScroll.onValueChanged.AddListener(_ => mapScrollY = Mathf.Clamp(-content.anchoredPosition.y, 0f, max));
        }

        /// <summary>지도 칸 툴팁: 그 순간 칸이 화면 위쪽에 있으면 아래로 띄운다</summary>
        void AttachMapTooltip(RectTransform target, string text)
        {
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = true;
            UiKit.Hover(target.gameObject, () =>
            {
                var c = new Vector3[4];
                screen.GetWorldCorners(c);
                ShowTooltip(target, text, target.position.y > (c[0].y + c[1].y) / 2f);
            }, HideTooltip);
        }

        void BuildMap()
        {
            var v = Instantiate(UiLibrarySO.Instance.map, screen, false);
            v.title.text = $"이번 막 끝에서 기다리는 넋: {(run.PlannedBoss != null ? run.PlannedBoss.Name : "-")}";

            float viewHeight = FitMapBoard(v);
            var map = run.Map;

            // ---- 길 (휘어진 먹 점선) ----
            foreach (var row in map)
            {
                foreach (var n in row)
                {
                    foreach (var next in n.Next)
                    {
                        bool walked = run.IsVisited(n) && run.IsVisited(next);
                        bool open = run.IsChoice(next) && run.Position == n;
                        Color c = walked ? Pal.A(Pal.ButtonWarm, 0.9f) : open ? Pal.A(Pal.Ink, 0.9f) : Pal.A(Pal.Ink, 0.38f);
                        float bend = MapNoise(n.Floor * 16 + n.Column, next.Column, 3) * 16f;
                        MapDashes(v.dash, MapPos(n), MapPos(next), NodeRadius(v, n), NodeRadius(v, next), bend, c, walked || open ? 4.5f : 3.2f);
                    }
                }
            }

            // ---- 칸 ----
            MapNode glowNode = null;
            foreach (var row in map)
            {
                foreach (var n in row)
                {
                    bool visited = run.IsVisited(n);
                    int choice = -1;
                    for (int i = 0; i < run.Choices.Count; i++) if (run.Choices[i] == n) choice = i;
                    bool past = n.Floor < run.Floor && !visited;
                    bool isBoss = n.Type == NodeType.Boss;
                    float alpha = past ? 0.35f : (visited || choice >= 0 || isBoss) ? 1f : 0.8f;

                    var node = UiKit.Clone(isBoss ? v.bossNode : v.node);
                    ((RectTransform)node.transform).anchoredPosition = MapPos(n);
                    node.Bind(UiText.NodeGlyph(n.Type), MapInk(n.Type), alpha);

                    node.halo.gameObject.SetActive(choice >= 0);
                    if (choice >= 0) StartCoroutine(PulseRoutine(node.halo));

                    // 넋의 감정 색 테두리 (이름·한은 점괘가 있어야 보인다)
                    node.BindEnemies(isBoss ? new EnemyDef[0] : n.Enemies, alpha);

                    node.visited.gameObject.SetActive(visited);   // 칸마다 조금씩 다르게 돌린다
                    node.visited.localRotation = Quaternion.Euler(0f, 0f, MapNoise(n.Floor, n.Column, 4) * 180f);

                    string tip = $"<b>{UiText.NodeName(n.Type)}</b>\n" +
                                 ((n.Type == NodeType.Battle || n.Type == NodeType.Elite) && !run.IsRevealed(n)
                                     ? (n.Group != null ? $"넋 {n.Enemies.Count}명이 함께 기다린다…" : "어떤 넋이 기다릴까…") + (n.Type == NodeType.Elite ? "\n(유물 보상)" : "")
                                     : NodeDetail(n)) +
                                 (n.Enemy != null && n.Type != NodeType.Boss ? EmotionHint(n.Enemies) : "");
                    if (choice >= 0)
                    {
                        int index = choice;
                        UiKit.MakeClickable(node.disc, () => { Sfx(SoundId.NodeChoose); Do(() => run.ChooseNode(index)); });
                        UiKit.HoverGrow(node.disc.rectTransform, 1.18f);
                        tip += "\n<color=#d9b45a>눌러서 이 길로 간다</color>";
                    }
                    AttachMapTooltip(node.disc.rectTransform, tip);

                    if (run.Position == n) glowNode = n;
                }
            }

            // ---- 달래가 서 있는 곳 (푸른 불) ----
            // 막의 시작이면 첫 층 아래에, 아니면 서 있는 칸 오른쪽 위에 불이 붙는다
            float nodeSize = v.node.disc.rectTransform.sizeDelta.x;
            Vector2 here = glowNode != null
                ? MapPos(glowNode) + new Vector2(nodeSize * 0.62f, nodeSize * 0.5f)
                : new Vector2(0f, MapBottomPad - 66f);
            v.here.anchoredPosition = here;
            v.here.SetAsLastSibling();
            StartCoroutine(FlickerRoutine(v.hereFire));
            v.startLabel.gameObject.SetActive(glowNode == null);
            v.startLabel.text = $"{run.Character.Name} — 첫 길을 고른다";
            ScrollMapTo(v.content, viewHeight, v.origin.anchoredPosition.y + here.y);
        }

        static float NodeRadius(MapView v, MapNode n) =>
            (n.Type == NodeType.Boss ? v.bossNode : v.node).disc.rectTransform.sizeDelta.x * 0.5f + 8f;

        /// <summary>칸 글자 색: 종류 색을 먹처럼 어둡게 (한지 위에서 읽히게)</summary>
        static Color MapInk(NodeType t) => Pal.Mul(UiText.NodeColor(t), t == NodeType.Boss ? 1f : 0.82f);

        /// <summary>두 칸 사이를 살짝 휜 점선으로 잇는다 (칸 둘레는 비운다)</summary>
        static void MapDashes(Image dash, Vector2 a, Vector2 b, float skipA, float skipB, float bend, Color color, float width)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1f) return;
            Vector2 normal = new Vector2(-d.y, d.x) / len;
            Vector2 ctrl = (a + b) / 2f + normal * bend;

            // 곡선 길이를 대충 재서 점선 간격을 고르게 한다
            const int Samples = 24;
            var pts = new Vector2[Samples + 1];
            var acc = new float[Samples + 1];
            for (int i = 0; i <= Samples; i++)
            {
                float t = i / (float)Samples;
                pts[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctrl + t * t * b;
                if (i > 0) acc[i] = acc[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
            }
            float total = acc[Samples];
            float from = skipA, to = total - skipB;
            if (to <= from) return;
            int count = Mathf.Max(1, Mathf.FloorToInt((to - from) / MapDashGap));
            float start = from + ((to - from) - (count - 1) * MapDashGap) / 2f;   // 양 끝 여백을 고르게

            int seg = 1;
            for (int k = 0; k < count; k++)
            {
                float s = start + k * MapDashGap;
                while (seg < Samples && acc[seg] < s) seg++;
                float f = Mathf.InverseLerp(acc[seg - 1], acc[seg], s);
                Vector2 p = Vector2.Lerp(pts[seg - 1], pts[seg], f);
                Vector2 dir = pts[seg] - pts[seg - 1];

                var img = UiKit.Clone(dash);   // 길쭉한 타원 = 붓으로 찍은 점
                img.color = color;
                var rt = img.rectTransform;
                rt.sizeDelta = new Vector2(MapDashLength, width);
                rt.anchoredPosition = p;
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }
        }

        /// <summary>고를 수 있는 칸 둘레가 천천히 숨 쉰다</summary>
        IEnumerator PulseRoutine(RectTransform rt)
        {
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                rt.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * 4f));
                yield return null;
            }
        }

        /// <summary>지도 칸 툴팁: 넋의 감정만 알려 준다</summary>
        static string EmotionHint(IReadOnlyList<EnemyDef> enemies)
        {
            var names = enemies.Select(e => e.StartEmotion).Distinct()
                .Select(e => $"<color=#{ColorUtility.ToHtmlStringRGB(Pal.Emotion(e))}>{DebugText.EmotionName(e)}</color>");
            return $"\n{string.Join(" · ", names)}의 기운이 느껴진다";
        }

        static string NodeDetail(MapNode n)
        {
            switch (n.Type)
            {
                case NodeType.Battle: return DebugText.EnemyLines(n);
                case NodeType.Elite: return $"{n.Enemy.Name}\n한 {n.Enemy.MaxHan}\n(유물 보상)";
                case NodeType.Boss: return $"{n.Enemy.Name}\n한 {n.Enemy.MaxHan}";
                case NodeType.Rest: return "회복 · 정화 · 강화";
                case NodeType.Shop: return "카드 · 유물 · 카드 제거";
                default: return "무슨 일이 기다릴까";
            }
        }
    }
}
