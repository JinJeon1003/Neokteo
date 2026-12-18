using System;
using System.Collections;
using System.Collections.Generic;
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
        const float MapTitleHeight = 64f;  // 위 제목 줄 (지도 판은 그 아래)
        const float MapPaperMargin = 150f; // 한지 판 좌우 여백
        const float MapNodeSize = 58f;
        const float MapBossSize = 128f;
        const float MapDashGap = 15f;      // 점선 간격
        const float MapDashLength = 8f;

        // 같은 막·같은 층에서 다시 그릴 때 스크롤 위치를 지킨다
        int mapScrollKey = int.MinValue;
        float mapScrollY;
        ScrollRect mapScroll;

        static Sprite mapRing, mapBrushRing;

        /// <summary>가는 원 테두리 (칸 테두리·고를 수 있는 칸의 숨 쉬는 테)</summary>
        static Sprite MapRing => mapRing != null ? mapRing : (mapRing = UiKit.Shape(96, 96, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Clamp01((d - 0.84f) * 40f) * Mathf.Clamp01((0.96f - d) * 40f);
        }));

        /// <summary>붓으로 한 번에 그은 동그라미 (지나온 칸 표시). 굵기가 들쭉날쭉하고 끝이 살짝 겹친다.</summary>
        static Sprite MapBrushRing => mapBrushRing != null ? mapBrushRing : (mapBrushRing = UiKit.Shape(128, 128, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f;
            float ang = Mathf.Atan2(y, x);                       // -π ~ π
            float t = (ang + Mathf.PI) / (Mathf.PI * 2f);        // 0 ~ 1 (붓이 지나간 순서)
            float radius = 0.40f + 0.025f * Mathf.Sin(ang * 3f + 0.7f) + 0.03f * t;   // 끝으로 갈수록 바깥으로 비껴 나간다
            float width = 0.018f + 0.05f * Mathf.Sin(t * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(ang * 5f));
            float d = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - radius);
            float a = Mathf.Clamp01((width - d) * 220f);
            // 시작점 근처는 붓이 처음 닿아 조금 엷다
            return a * (0.55f + 0.45f * Mathf.Clamp01(t * 6f));
        }));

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

        float MapPaperWidth => (run.MapRules.MapLanes - 1) * MapLaneGap + MapPaperMargin * 2f;

        /// <summary>세로 스크롤 지도 판. 반환값은 칸을 놓을 기준점(판 아래 가운데, 크기 0)</summary>
        RectTransform BuildMapBoard(out float viewHeight, out RectTransform content)
        {
            var view = UiKit.Panel(screen, Color.clear, "MapView");
            view.raycastTarget = true;   // 빈 곳을 끌어도 스크롤
            view.gameObject.AddComponent<RectMask2D>();
            UiKit.Fill(view.rectTransform, 0, 0, 0, MapTitleHeight);

            viewHeight = Mathf.Max(100f, screen.rect.height - MapTitleHeight);
            float mapHeight = MapBottomPad + (run.MapRules.MapFloors - 1) * MapFloorGap + MapTopPad;

            content = UiKit.Rect(view.transform, "MapContent");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(1f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.sizeDelta = new Vector2(0f, Mathf.Max(mapHeight, viewHeight));
            content.anchoredPosition = Vector2.zero;

            BuildMapPaper(content);

            // 지도가 화면보다 낮으면 가운데에 놓는다
            var origin = UiKit.Rect(content, "MapOrigin");
            origin.anchorMin = origin.anchorMax = new Vector2(0.5f, 0f);
            origin.pivot = UiKit.Center;
            origin.sizeDelta = Vector2.zero;
            origin.anchoredPosition = new Vector2(0f, Mathf.Max(0f, (viewHeight - mapHeight) / 2f));

            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view.rectTransform;
            sr.horizontal = false;
            sr.vertical = mapHeight > viewHeight;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 60f;
            sr.inertia = true;
            mapScroll = sr;
            return origin;
        }

        /// <summary>한지 판: 바탕색 + 결 + 가장자리 그을림 + 양옆 두루마리 막대</summary>
        void BuildMapPaper(RectTransform content)
        {
            float w = MapPaperWidth;

            var shadow = UiKit.Panel(content, Pal.A(Color.black, 0.45f), "PaperShadow", false);
            shadow.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            shadow.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            shadow.rectTransform.sizeDelta = new Vector2(w + 40f, 0f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            shadow.sprite = UiKit.Soft;
            shadow.type = Image.Type.Simple;

            var paper = UiKit.Panel(content, Pal.Mul(Pal.Parchment, 0.86f), "Paper", false);
            var prt = paper.rectTransform;
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 1f);
            prt.sizeDelta = new Vector2(w, 0f);
            prt.anchoredPosition = Vector2.zero;

            var grain = UiKit.Panel(paper.transform, Pal.A(Pal.Ink, 0.13f), "Grain", false);
            grain.sprite = UiKit.Paper;
            grain.type = Image.Type.Tiled;
            UiKit.Fill(grain.rectTransform);

            var burn = UiKit.Panel(paper.transform, Pal.A(Pal.Ink, 0.55f), "Edge", false);
            burn.sprite = UiKit.Vignette;
            burn.type = Image.Type.Simple;
            UiKit.Fill(burn.rectTransform, -60f, -60f, -60f, -60f);

            // 양옆 두루마리 막대 (나무)
            for (int side = -1; side <= 1; side += 2)
            {
                var rod = UiKit.Panel(content, Pal.Mul(Pal.Relic, 0.8f), "Rod", false);
                var rrt = rod.rectTransform;
                rrt.anchorMin = new Vector2(0.5f, 0f);
                rrt.anchorMax = new Vector2(0.5f, 1f);
                rrt.sizeDelta = new Vector2(16f, 0f);
                rrt.anchoredPosition = new Vector2(side * (w / 2f + 4f), 0f);
                var shine = UiKit.Panel(rod.transform, Pal.A(Pal.Parchment, 0.18f), "Shine", false);
                UiKit.Fill(shine.rectTransform, 3f, 0f, 9f, 0f);
            }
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
            string boss = run.PlannedBoss != null ? run.PlannedBoss.Name : "-";
            var title = UiKit.Label(screen, $"이번 막 끝에서 기다리는 넋: {boss}", 26, Pal.TextDim);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0, -16), new Vector2(900, 36));

            // 시작 화면으로: 층에 들어설 때 이미 저장했으므로 "이어하기"로 이 자리에 돌아온다
            var toTitle = UiKit.Btn(screen, "시작 화면으로", Pal.Button, ShowTitle, 20);
            UiKit.Place((RectTransform)toTitle.transform, UiKit.TopRight, new Vector2(-20, -12), new Vector2(190, 46));
            if (!useSave) AttachTooltip((RectTransform)toTitle.transform, "저장을 끈 상태라 이 런은 이어할 수 없다.", true);

            var area = BuildMapBoard(out float viewHeight, out var mapContent);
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
                        MapDashes(area, MapPos(n), MapPos(next), NodeRadius(n), NodeRadius(next), bend, c, walked || open ? 4.5f : 3.2f);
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
                    float size = isBoss ? MapBossSize : MapNodeSize;
                    var pos = MapPos(n);

                    if (choice >= 0)
                    {
                        var halo = UiKit.Panel(area, Pal.A(Pal.Ink, 0.55f), "Halo", false);
                        halo.sprite = MapRing;
                        UiKit.Place(halo.rectTransform, UiKit.Center, pos, new Vector2(size + 26f, size + 26f));
                        StartCoroutine(PulseRoutine(halo.rectTransform));
                    }

                    float alpha = past ? 0.35f : (visited || choice >= 0 || isBoss) ? 1f : 0.8f;
                    if (n.Enemy != null && (n.Type == NodeType.Battle || n.Type == NodeType.Elite))
                    {
                        // 넋의 감정 색 테두리 (이름·한은 점괘가 있어야 보인다)
                        var emo = UiKit.Panel(area, Pal.A(Pal.Emotion(n.Enemy.StartEmotion), 0.9f * alpha), "Emotion", false);
                        emo.sprite = MapRing;
                        UiKit.Place(emo.rectTransform, UiKit.Center, pos, new Vector2(size + 12f, size + 12f));
                    }
                    var dot = MapNodeIcon(area, n.Type, pos, size, alpha);
                    var rt = dot.rectTransform;

                    if (visited)
                    {
                        // 지나온 칸: 주홍 붓 동그라미 (칸마다 조금씩 다르게 돌린다)
                        var ring = UiKit.Panel(area, Pal.A(Pal.Danger, 0.85f), "Visited", false);
                        ring.sprite = MapBrushRing;
                        UiKit.Place(ring.rectTransform, UiKit.Center, pos, new Vector2(size + 34f, size + 34f));
                        ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, MapNoise(n.Floor, n.Column, 4) * 180f);
                    }

                    string tip = $"<b>{UiText.NodeName(n.Type)}</b>\n" +
                                 ((n.Type == NodeType.Battle || n.Type == NodeType.Elite) && !run.IsRevealed(n)
                                     ? "어떤 넋이 기다릴까…" + (n.Type == NodeType.Elite ? "\n(유물 보상)" : "")
                                     : NodeDetail(n)) +
                                 (n.Enemy != null && n.Type != NodeType.Boss ? EmotionHint(n.Enemy.StartEmotion) : "");
                    if (choice >= 0)
                    {
                        int index = choice;
                        UiKit.MakeClickable(dot, () => { Sfx(SoundId.NodeChoose); Do(() => run.ChooseNode(index)); });
                        UiKit.HoverGrow(rt, 1.18f);
                        tip += "\n<color=#d9b45a>눌러서 이 길로 간다</color>";
                    }
                    AttachMapTooltip(rt, tip);

                    if (run.Position == n) glowNode = n;
                }
            }

            // ---- 달래가 서 있는 곳 (푸른 불) ----
            // 막의 시작이면 첫 층 아래에, 아니면 서 있는 칸 오른쪽 위에 불이 붙는다
            Vector2 here = glowNode != null
                ? MapPos(glowNode) + new Vector2(MapNodeSize * 0.62f, MapNodeSize * 0.5f)
                : new Vector2(0f, MapBottomPad - 66f);
            var glow = UiKit.Panel(area, Pal.A(Pal.BlueFire, 0.5f), "HereGlow", false);
            glow.sprite = UiKit.Soft;
            UiKit.Place(glow.rectTransform, UiKit.Center, here, new Vector2(70, 70));
            var fire = UiKit.Dot(area, Pal.BlueFire, "Here");
            UiKit.Place(fire.rectTransform, UiKit.Center, here, new Vector2(24, 24));
            StartCoroutine(FlickerRoutine(fire));
            if (glowNode == null)
            {
                var start = UiKit.Label(area, $"{run.Character.Name} — 첫 길을 고른다", 20, Pal.Ink, TextAnchor.MiddleLeft);
                UiKit.Place(start.rectTransform, UiKit.Center, here + new Vector2(130f, 0f), new Vector2(220, 30));
            }
            ScrollMapTo(mapContent, viewHeight, area.anchoredPosition.y + here.y);

            // ---- 범례 (왼쪽 아래, 세로) ----
            var legend = new[] { NodeType.Boss, NodeType.Elite, NodeType.Battle, NodeType.Event, NodeType.Rest, NodeType.Shop };
            for (int i = 0; i < legend.Length; i++)
            {
                float y = 20f + (legend.Length - 1 - i) * 38f;
                var d = UiKit.Dot(screen, Pal.Mul(Pal.Parchment, 0.86f), "Legend");
                UiKit.Place(d.rectTransform, UiKit.BottomLeft, new Vector2(24, y), new Vector2(30, 30));
                UiKit.FillLabel(d.transform, UiText.NodeGlyph(legend[i]), 17, MapInk(legend[i]), TextAnchor.MiddleCenter, FontStyle.Bold);
                var l = UiKit.Label(screen, UiText.NodeName(legend[i]), 18, Pal.TextDim, TextAnchor.MiddleLeft);
                UiKit.Place(l.rectTransform, UiKit.BottomLeft, new Vector2(62, y), new Vector2(110, 30));
            }
        }

        static float NodeRadius(MapNode n) => (n.Type == NodeType.Boss ? MapBossSize : MapNodeSize) * 0.5f + 8f;

        /// <summary>칸 글자 색: 종류 색을 먹처럼 어둡게 (한지 위에서 읽히게)</summary>
        static Color MapInk(NodeType t) => Pal.Mul(UiText.NodeColor(t), t == NodeType.Boss ? 1f : 0.82f);

        /// <summary>칸: 한지색 원(아래 길을 가린다) + 먹 테두리 + 종류 한자</summary>
        static Image MapNodeIcon(RectTransform parent, NodeType type, Vector2 pos, float size, float alpha)
        {
            bool boss = type == NodeType.Boss;
            Color ink = MapInk(type);

            var disc = UiKit.Dot(parent, Pal.A(Pal.Mul(Pal.Parchment, 0.9f), alpha), "Node");
            UiKit.Place(disc.rectTransform, UiKit.Center, pos, new Vector2(size, size));

            var ring = UiKit.Panel(disc.transform, Pal.A(ink, 0.85f * alpha), "Ring", false);
            ring.sprite = MapRing;
            UiKit.Fill(ring.rectTransform);
            if (boss)
            {
                var inner = UiKit.Panel(disc.transform, Pal.A(ink, 0.6f * alpha), "Ring2", false);
                inner.sprite = MapRing;
                UiKit.Fill(inner.rectTransform, 10f, 10f, 10f, 10f);
            }

            UiKit.FillLabel(disc.transform, UiText.NodeGlyph(type), boss ? 60 : 30, Pal.A(ink, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
            return disc;
        }

        /// <summary>두 칸 사이를 살짝 휜 점선으로 잇는다 (칸 둘레는 비운다)</summary>
        static void MapDashes(RectTransform parent, Vector2 a, Vector2 b, float skipA, float skipB, float bend, Color color, float width)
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

                var img = UiKit.Panel(parent, color, "Dash", false);
                img.sprite = UiKit.Circle;   // 길쭉한 타원 = 붓으로 찍은 점
                var rt = img.rectTransform;
                rt.anchorMin = UiKit.Center;
                rt.anchorMax = UiKit.Center;
                rt.pivot = UiKit.Center;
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
        static string EmotionHint(Emotion e)
        {
            return $"\n<color=#{ColorUtility.ToHtmlStringRGB(Pal.Emotion(e))}>{DebugText.EmotionName(e)}의 기운이 느껴진다</color>";
        }

        static string NodeDetail(MapNode n)
        {
            switch (n.Type)
            {
                case NodeType.Battle: return $"{n.Enemy.Name}\n한 {n.Enemy.MaxHan}";
                case NodeType.Elite: return $"{n.Enemy.Name}\n한 {n.Enemy.MaxHan}\n(유물 보상)";
                case NodeType.Boss: return $"{n.Enemy.Name}\n한 {n.Enemy.MaxHan}";
                case NodeType.Rest: return "회복 · 정화 · 강화";
                case NodeType.Shop: return "카드 · 유물 · 카드 제거";
                default: return "무슨 일이 기다릴까";
            }
        }
    }
}
