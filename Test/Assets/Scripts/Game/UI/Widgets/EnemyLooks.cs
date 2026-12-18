using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>넋의 임시 모습 (그림이 없을 때 도형으로 그린다). EnemyDataSO의 look 칸에서 고른다.</summary>
    public enum EnemyLook
    {
        Default,     // 감정 색 넋불 + "魂"
        Wisp,        // 도깨비불
        Wraith,      // 허기귀
        LostSoul,    // 길 잃은 혼
        Jangseung,   // 장승귀
        Drowned,     // 물귀신
        Mourner,     // 곡하는 혼 (상복)
        Scarecrow,   // 허수아비귀
        Crow,        // 까마귀
    }

    /// <summary>
    /// 넋의 임시 모습을 도형으로 그린다 (임시 초안: 진짜 그림이 나오면 EnemyDataSO의 art 칸으로 바뀐다).
    /// 200x200 칸의 가운데가 원점이고, 넋은 왼쪽(달래 쪽)을 본다.
    /// </summary>
    public static class EnemyLooks
    {
        /// <returns>숨쉬듯 커졌다 작아질 빛 (SpiritShimmer의 core). Default는 null을 돌려주고 호출한 쪽이 그린다.</returns>
        public static Image Build(EnemyLook look, RectTransform body, Color emo)
        {
            switch (look)
            {
                case EnemyLook.Wisp: return Wisp(body, emo);
                case EnemyLook.Wraith: return Wraith(body, emo);
                case EnemyLook.LostSoul: return LostSoul(body, emo);
                case EnemyLook.Jangseung: return Jangseung(body, emo);
                case EnemyLook.Drowned: return Drowned(body, emo);
                case EnemyLook.Mourner: return Mourner(body, emo);
                case EnemyLook.Scarecrow: return Scarecrow(body, emo);
                case EnemyLook.Crow: return Crow(body, emo);
                default: return null;
            }
        }

        // ---------------- 모습들 ----------------

        /// <summary>도깨비불: 일렁이는 불꽃 두 겹, 까만 눈</summary>
        static Image Wisp(RectTransform b, Color c)
        {
            var glow = Glow(b, c, 0.55f, 190f, new Vector2(0f, -5f));
            var outer = P(b, "Flame", Flame(), Pal.A(Color.Lerp(c, Pal.BlueFire, 0.4f), 0.9f), new Vector2(0f, 12f), new Vector2(110f, 150f));
            Wobble(outer.rectTransform, 3f, 2.3f, 0.06f, 6f, new Vector2(0.3f, 1f));
            var inner = P(b, "Inner", Flame(), Pal.A(Color.Lerp(Color.white, c, 0.25f), 0.9f), new Vector2(0f, -4f), new Vector2(60f, 90f));
            Wobble(inner.rectTransform, 4f, 3.1f, 0.08f, 7.3f, new Vector2(0.3f, 1f));
            P(b, "Eye", UiKit.Circle, Pal.Ink, new Vector2(-22f, -6f), new Vector2(10f, 14f));
            P(b, "Eye", UiKit.Circle, Pal.Ink, new Vector2(-3f, -6f), new Vector2(10f, 14f));
            P(b, "Mouth", UiKit.Circle, Pal.A(Pal.Ink, 0.8f), new Vector2(-12f, -26f), new Vector2(14f, 8f));
            return glow;
        }

        /// <summary>허기귀: 앙상한 몸, 앞으로 뻗은 긴 팔, 벌어졌다 닫히는 입</summary>
        static Image Wraith(RectTransform b, Color c)
        {
            var skin = Color.Lerp(Pal.Hex("3a3442"), c, 0.25f);
            var glow = Glow(b, c, 0.35f, 200f, Vector2.zero);
            for (int i = 0; i < 2; i++)
            {
                var arm = P(b, "Arm", UiKit.Rounded, Pal.Mul(skin, 0.85f), new Vector2(-2f, 8f - i * 20f), new Vector2(92f, 11f), i == 0 ? 10f : -14f, new Vector2(1f, 0.5f));
                arm.type = Image.Type.Sliced;
                Sway.Add(arm.rectTransform, 6f, 1.6f, i * 1.1f);
                var hand = P(arm.rectTransform, "Claw", UiKit.Circle, Pal.Mul(skin, 0.7f), Vector2.zero, new Vector2(16f, 14f));
                Anchor(hand.rectTransform, new Vector2(0f, 0.5f));
            }
            var body = P(b, "Body", Ghost(), skin, new Vector2(12f, 0f), new Vector2(110f, 150f));
            for (int i = 0; i < 3; i++)   // 드러난 갈비뼈
                P(body.rectTransform, "Rib", null, Pal.A(Pal.Text, 0.18f), new Vector2(4f, -14f - i * 11f), new Vector2(46f - i * 6f, 3f), -6f);
            P(body.rectTransform, "Socket", UiKit.Circle, Pal.A(Pal.Ink, 0.85f), new Vector2(-24f, 32f), new Vector2(20f, 16f));
            P(body.rectTransform, "Socket", UiKit.Circle, Pal.A(Pal.Ink, 0.85f), new Vector2(2f, 34f), new Vector2(20f, 16f));
            P(body.rectTransform, "Eye", UiKit.Soft, Color.Lerp(c, Color.white, 0.5f), new Vector2(-25f, 32f), new Vector2(14f, 14f));
            P(body.rectTransform, "Eye", UiKit.Soft, Color.Lerp(c, Color.white, 0.5f), new Vector2(1f, 34f), new Vector2(14f, 14f));
            var mouth = P(body.rectTransform, "Mouth", UiKit.Circle, Pal.Ink, new Vector2(-12f, 2f), new Vector2(24f, 36f));
            Wobble(mouth.rectTransform, 0f, 1f, 0.18f, 2.5f, new Vector2(0f, 1f));
            return glow;
        }

        /// <summary>길 잃은 혼: 작고 창백한 넋이 구부정하게 등불을 들고 있다</summary>
        static Image LostSoul(RectTransform b, Color c)
        {
            var glow = Glow(b, c, 0.35f, 180f, Vector2.zero);
            var body = P(b, "Body", Ghost(), Pal.A(Color.Lerp(Pal.Text, c, 0.15f), 0.8f), new Vector2(12f, -12f), new Vector2(92f, 122f), 8f);
            Sway.Add(body.rectTransform, 3f, 0.9f);
            P(body.rectTransform, "Eye", UiKit.Circle, Pal.A(Pal.Ink, 0.8f), new Vector2(-16f, 16f), new Vector2(6f, 9f));
            P(body.rectTransform, "Eye", UiKit.Circle, Pal.A(Pal.Ink, 0.8f), new Vector2(2f, 17f), new Vector2(6f, 9f));
            P(body.rectTransform, "Mouth", UiKit.Circle, Pal.A(Pal.Ink, 0.5f), new Vector2(-8f, 2f), new Vector2(8f, 5f));

            // 등불: 끈 위쪽을 축으로 흔들린다
            var lantern = Group(b, "Lantern", new Vector2(-52f, 6f), new Vector2(40f, 60f), new Vector2(0.5f, 1f));
            P(lantern, "String", null, Pal.A(Pal.Text, 0.6f), new Vector2(0f, 18f), new Vector2(2f, 24f));
            P(lantern, "Light", UiKit.Soft, Pal.A(Pal.Hex("ffb35c"), 0.6f), new Vector2(0f, -10f), new Vector2(64f, 64f));
            var lamp = P(lantern, "Lamp", UiKit.Rounded, Pal.Hex("e0a050"), new Vector2(0f, -8f), new Vector2(16f, 20f));
            lamp.type = Image.Type.Sliced;
            Sway.Add(lantern, 9f, 1.3f);
            return glow;
        }

        /// <summary>장승귀: 관모를 쓴 나무 장승. 부릅뜬 눈, 이를 드러낸 웃음, 몸통의 글씨</summary>
        static Image Jangseung(RectTransform b, Color c)
        {
            var wood = Pal.Hex("6b4a30");
            var glow = Glow(b, c, 0.3f, 200f, Vector2.zero);
            var totem = Group(b, "Totem", new Vector2(0f, -100f), new Vector2(200f, 200f), new Vector2(0.5f, 0f));   // 밑동을 축으로 흔들린다
            var post = P(totem, "Post", UiKit.Rounded, wood, new Vector2(0f, -12f), new Vector2(72f, 176f));
            post.type = Image.Type.Sliced;
            var hat = P(totem, "Hat", UiKit.Rounded, Pal.Hex("1c1a1f"), new Vector2(0f, 72f), new Vector2(88f, 34f));
            hat.type = Image.Type.Sliced;
            var crown = P(totem, "Crown", UiKit.Rounded, Pal.Hex("1c1a1f"), new Vector2(0f, 92f), new Vector2(50f, 26f));
            crown.type = Image.Type.Sliced;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s < 0 ? -15f : 15f;
                var eye = P(totem, "Eye", UiKit.Circle, Pal.Text, new Vector2(x, 38f), new Vector2(26f, 26f));
                P(eye.rectTransform, "Pupil", UiKit.Circle, Pal.Ink, new Vector2(-4f, 0f), new Vector2(11f, 11f));
                P(eye.rectTransform, "Glint", UiKit.Soft, Pal.A(c, 0.8f), new Vector2(-4f, 0f), new Vector2(12f, 12f));
                P(totem, "Brow", null, Pal.Ink, new Vector2(x, 55f), new Vector2(26f, 6f), s * -16f);
                P(totem, "Cheek", UiKit.Soft, Pal.A(Pal.Danger, 0.55f), new Vector2(s * 26f, 12f), new Vector2(22f, 14f));
            }
            var nose = P(totem, "Nose", UiKit.Rounded, Pal.Mul(wood, 0.75f), new Vector2(0f, 20f), new Vector2(14f, 30f));
            nose.type = Image.Type.Sliced;
            var mouth = P(totem, "Mouth", UiKit.Rounded, Pal.Ink, new Vector2(0f, -4f), new Vector2(46f, 16f));
            mouth.type = Image.Type.Sliced;
            for (int i = 0; i < 4; i++)
                P(totem, "Tooth", null, Pal.Text, new Vector2(-15f + i * 10f, -1f), new Vector2(7f, 7f));
            var letters = UiKit.Label(totem, "大\n將\n軍", 18, Pal.A(Pal.Ink, 0.8f));
            letters.alignment = TextAnchor.MiddleCenter;
            letters.raycastTarget = false;
            UiKit.Place(letters.rectTransform, UiKit.Center, new Vector2(0f, -56f), new Vector2(30f, 78f));
            Sway.Add(totem, 2f, 0.8f);
            return glow;
        }

        /// <summary>물귀신: 젖은 머리칼에 가려진 얼굴, 한쪽만 보이는 눈, 떨어지는 물방울과 발밑 물결</summary>
        static Image Drowned(RectTransform b, Color c)
        {
            var water = Color.Lerp(c, Pal.BlueFire, 0.5f);
            var glow = Glow(b, water, 0.35f, 200f, Vector2.zero);
            for (int i = 0; i < 2; i++)
            {
                var ring = P(b, "Ripple", Ring(), Pal.A(Pal.BlueFire, 0.4f - i * 0.12f), new Vector2(0f, -80f), new Vector2(150f - i * 40f, 30f - i * 8f));
                Wobble(ring.rectTransform, 0f, 1f, 0.08f, 1.8f + i * 0.6f, Vector2.one);
            }
            P(b, "Body", Ghost(), Pal.A(Pal.Hex("24363f"), 0.92f), Vector2.zero, new Vector2(100f, 150f));
            P(b, "Face", UiKit.Circle, Pal.Hex("c9d3d6"), new Vector2(-6f, 40f), new Vector2(48f, 56f));
            var hair = P(b, "Hair", HairShape(), Pal.Hex("0d1014"), new Vector2(2f, 28f), new Vector2(88f, 150f));
            Wobble(hair.rectTransform, 1.5f, 0.9f, 0.02f, 1.1f, new Vector2(1f, 0f));
            P(b, "Eye", UiKit.Soft, Color.Lerp(c, Color.white, 0.4f), new Vector2(-16f, 42f), new Vector2(13f, 13f));
            for (int i = 0; i < 4; i++)
            {
                var drop = P(b, "Drop", UiKit.Soft, Pal.A(Pal.BlueFire, 0.85f), new Vector2(-30f + i * 20f, -36f - (i % 2) * 14f), new Vector2(7f, 10f));
                Drip.Add(drop, 40f, 1.2f + i * 0.2f, i * 0.37f);
            }
            return glow;
        }

        /// <summary>곡하는 혼: 삼베 상복과 두건, 소매로 얼굴을 가리고 흐느낀다</summary>
        static Image Mourner(RectTransform b, Color c)
        {
            var hemp = Pal.Hex("c8b98f");
            var glow = Glow(b, c, 0.3f, 190f, Vector2.zero);
            var figure = Group(b, "Figure", Vector2.zero, new Vector2(200f, 200f), new Vector2(0.5f, 0.5f));
            P(figure, "Robe", Ghost(), hemp, new Vector2(6f, -15f), new Vector2(112f, 150f));
            P(figure, "Belt", null, Pal.Hex("5a4a32"), new Vector2(6f, -20f), new Vector2(92f, 6f), -4f);
            P(figure, "Hood", Triangle(), Pal.Mul(hemp, 0.88f), new Vector2(-2f, 64f), new Vector2(74f, 62f));
            P(figure, "Shadow", UiKit.Circle, Pal.A(Pal.Ink, 0.88f), new Vector2(-8f, 42f), new Vector2(34f, 30f));
            var sleeve = P(figure, "Sleeve", UiKit.Rounded, Pal.Mul(hemp, 0.95f), new Vector2(-16f, -6f), new Vector2(26f, 62f), 38f, new Vector2(0.5f, 0f));
            sleeve.type = Image.Type.Sliced;
            Sway.Add(sleeve.rectTransform, 3f, 7f);   // 흐느끼며 떨리는 팔
            for (int i = 0; i < 2; i++)
            {
                var tear = P(figure, "Tear", UiKit.Soft, Pal.A(Color.Lerp(Pal.BlueFire, Color.white, 0.5f), 0.9f), new Vector2(-22f + i * 10f, 34f), new Vector2(5f, 8f));
                Drip.Add(tear, 30f, 1.5f, i * 0.7f);
            }
            var sob = Sway.Add(figure, 0f, 1f);
            sob.BobAmp = 2.5f;
            sob.BobSpeed = 6f;
            return glow;
        }

        /// <summary>허수아비귀: 장대에 매달린 누더기, 자루 머리에 꿰맨 X 눈, 삐죽한 짚</summary>
        static Image Scarecrow(RectTransform b, Color c)
        {
            var rag = Pal.Hex("5d4b3a");
            var straw = Pal.Hex("d8b45a");
            var glow = Glow(b, c, 0.3f, 200f, Vector2.zero);
            var body = Group(b, "Scarecrow", new Vector2(0f, -100f), new Vector2(200f, 200f), new Vector2(0.5f, 0f));   // 바람에 흔들린다
            P(body, "Pole", null, Pal.Hex("7a5a36"), new Vector2(8f, -15f), new Vector2(10f, 170f));
            P(body, "Bar", null, Pal.Hex("7a5a36"), new Vector2(5f, 25f), new Vector2(150f, 9f));
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = P(body, "Sleeve", UiKit.Rounded, rag, new Vector2(s * 50f + 5f, 24f), new Vector2(44f, 22f));
                arm.type = Image.Type.Sliced;
                for (int i = 0; i < 3; i++)
                {
                    var tuft = P(body, "Straw", null, straw, new Vector2(s * 74f + 5f, 24f + (i - 1) * 6f), new Vector2(18f, 3f), s * (i - 1) * 18f);
                    Sway.Add(tuft.rectTransform, 8f, 3f, i);
                }
            }
            var coat = P(body, "Coat", UiKit.Rounded, rag, new Vector2(6f, -4f), new Vector2(86f, 84f));
            coat.type = Image.Type.Sliced;
            P(body, "Patch", null, Pal.Hex("8a6b46"), new Vector2(22f, -14f), new Vector2(20f, 18f), 10f);
            P(body, "Patch", null, Pal.Hex("4a3a2c"), new Vector2(-12f, -30f), new Vector2(16f, 14f), -8f);
            var head = P(body, "Head", UiKit.Circle, Pal.Hex("cdb38a"), new Vector2(5f, 58f), new Vector2(56f, 56f));
            foreach (var x in new[] { -10f, 12f })
                for (int s = -1; s <= 1; s += 2)
                    P(head.rectTransform, "Stitch", null, Pal.Ink, new Vector2(x, 6f), new Vector2(14f, 3f), s * 45f);
            P(head.rectTransform, "Mouth", null, Pal.Ink, new Vector2(-2f, -12f), new Vector2(26f, 2f));
            for (int i = 0; i < 4; i++)
                P(head.rectTransform, "Tick", null, Pal.Ink, new Vector2(-11f + i * 6f, -12f), new Vector2(2f, 7f));
            P(body, "Brim", UiKit.Circle, Pal.Hex("8a6a3a"), new Vector2(5f, 82f), new Vector2(96f, 16f), -6f);
            var crown = P(body, "Crown", UiKit.Rounded, Pal.Hex("8a6a3a"), new Vector2(7f, 94f), new Vector2(44f, 26f), -6f);
            crown.type = Image.Type.Sliced;
            Sway.Add(body, 4f, 1.1f);
            return glow;
        }

        /// <summary>까마귀: 붉은 눈, 노란 부리, 퍼덕이는 날개</summary>
        static Image Crow(RectTransform b, Color c)
        {
            var black = Pal.Hex("15121a");
            var glow = Glow(b, c, 0.35f, 190f, Vector2.zero);
            var bird = Group(b, "Crow", Vector2.zero, new Vector2(200f, 200f), new Vector2(0.5f, 0.5f));
            var wingBack = P(bird, "Wing", WingShape(), Pal.Hex("211c28"), new Vector2(26f, 12f), new Vector2(104f, 52f), 24f, new Vector2(0.85f, 0.3f));
            Sway.Add(wingBack.rectTransform, 12f, 4f, 0.3f);
            P(bird, "Tail", Triangle(), black, new Vector2(64f, -30f), new Vector2(40f, 62f), -112f);
            P(bird, "Leg", null, Pal.Hex("c9a24a"), new Vector2(0f, -48f), new Vector2(3f, 24f));
            P(bird, "Leg", null, Pal.Hex("c9a24a"), new Vector2(14f, -48f), new Vector2(3f, 24f));
            P(bird, "Body", UiKit.Circle, black, new Vector2(10f, -5f), new Vector2(112f, 80f), 15f);
            var wing = P(bird, "Wing", WingShape(), Pal.Hex("2a2433"), new Vector2(22f, 6f), new Vector2(104f, 52f), 12f, new Vector2(0.85f, 0.3f));
            Sway.Add(wing.rectTransform, 15f, 4f);
            P(bird, "Head", UiKit.Circle, black, new Vector2(-40f, 26f), new Vector2(50f, 50f));
            P(bird, "Beak", Triangle(), Pal.Hex("c9a24a"), new Vector2(-72f, 22f), new Vector2(16f, 32f), 90f);
            P(bird, "EyeGlow", UiKit.Soft, Pal.A(Pal.Danger, 0.9f), new Vector2(-48f, 32f), new Vector2(16f, 16f));
            P(bird, "Eye", UiKit.Circle, Pal.Hex("ff5a4a"), new Vector2(-48f, 32f), new Vector2(6f, 6f));
            var hop = Sway.Add(bird, 2f, 2.2f);
            hop.BobAmp = 4f;
            hop.BobSpeed = 2.2f;
            return glow;
        }

        // ---------------- 부위 만들기 ----------------

        /// <summary>부위 하나: 부모 가운데 기준 위치·크기·기울기</summary>
        static Image P(RectTransform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size,
                       float rot = 0f, Vector2? pivot = null)
        {
            var img = UiKit.Panel(parent, color, name, false);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, rot);
            return img;
        }

        /// <summary>여러 부위를 함께 흔들 빈 묶음</summary>
        static RectTransform Group(RectTransform parent, string name, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var rt = UiKit.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor)
        {
            rt.anchorMin = rt.anchorMax = anchor;
        }

        static Image Glow(RectTransform parent, Color c, float alpha, float size, Vector2 pos)
        {
            return P(parent, "Glow", UiKit.Soft, Pal.A(c, alpha), pos, new Vector2(size, size));
        }

        static void Wobble(RectTransform rt, float rotAmp, float rotSpeed, float scaleAmp, float scaleSpeed, Vector2 axis)
        {
            var s = Sway.Add(rt, rotAmp, rotSpeed);
            s.ScaleAmp = scaleAmp;
            s.ScaleSpeed = scaleSpeed;
            s.ScaleAxis = axis;
        }

        // ---------------- 도형 (한 번만 만든다) ----------------

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, int w, int h, Func<float, float, float> alpha)
        {
            Sprite s;
            if (!cache.TryGetValue(key, out s) || s == null) cache[key] = s = UiKit.Shape(w, h, alpha);
            return s;
        }

        static float In(bool inside) { return inside ? 1f : 0f; }

        /// <summary>아래는 둥글고 위로 뾰족한 불꽃</summary>
        static Sprite Flame()
        {
            return Cached("flame", 64, 96, (u, v) =>
            {
                const float a = 1.5f, r = 0.3f, c = 0.32f;
                float x = Mathf.Abs(u - 0.5f), y = v * a;
                if (y <= c) return In(x * x + (y - c) * (y - c) <= r * r);
                float k = (y - c) / (a - c);
                return In(x <= r * Mathf.Pow(1f - k, 1.3f));
            });
        }

        /// <summary>둥근 머리에 아래로 퍼지는 몸, 물결치는 밑단 (넋·옷자락)</summary>
        static Sprite Ghost()
        {
            return Cached("ghost", 64, 80, (u, v) =>
            {
                const float a = 1.25f, r = 0.4f;
                float x = Mathf.Abs(u - 0.5f), y = v * a, top = a - r;
                if (y >= top) return In(x * x + (y - top) * (y - top) <= r * r);
                float half = r + 0.07f * (top - y) / top;
                float hem = 0.06f + 0.05f * Mathf.Sin(u * Mathf.PI * 6f);
                return In(x <= half && y >= hem);
            });
        }

        /// <summary>정수리부터 늘어져 끝이 갈라진 긴 머리칼</summary>
        static Sprite HairShape()
        {
            return Cached("hair", 64, 96, (u, v) =>
            {
                const float a = 1.5f, r = 0.36f;
                float x = Mathf.Abs(u - 0.5f), y = v * a, top = a - r;
                if (y >= top) return In(x * x + (y - top) * (y - top) <= r * r);
                float half = r + 0.12f * (top - y) / top;
                float hem = 0.18f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 5f));
                return In(x <= half && y >= hem);
            });
        }

        /// <summary>위를 향한 삼각형 (두건·부리·꼬리)</summary>
        static Sprite Triangle()
        {
            return Cached("triangle", 64, 64, (u, v) => In(Mathf.Abs(u - 0.5f) <= 0.5f * (1f - v)));
        }

        /// <summary>테두리만 있는 원 (물결)</summary>
        static Sprite Ring()
        {
            return Cached("ring", 64, 64, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                return In(d >= 0.4f && d <= 0.5f);
            });
        }

        /// <summary>깃털 끝이 갈라진 날개 (왼쪽이 깃 끝)</summary>
        static Sprite WingShape()
        {
            return Cached("wing", 96, 48, (u, v) =>
            {
                float ex = (u - 0.5f) / 0.5f, ey = (v - 0.55f) / 0.45f;
                if (ex * ex + ey * ey > 1f) return 0f;
                float feathers = 0.3f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 5f)) * (1f - u);
                return In(v >= feathers + 0.1f * (1f - u));
            });
        }
    }
}
