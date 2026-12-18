using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 전투 화면의 달래.
    /// 그림이 있으면 그 그림을 쓰고 자세마다 그림을 바꾼다. 없으면 도형으로 그린 임시 실루엣
    /// (흰 저고리, 다홍치마, 댕기머리, 무당 방울)을 쓴다.
    /// 돌진·흔들림 연출은 바깥 RectTransform(root)을 움직이므로, 여기서는 안쪽 몸(figure)과 장식만 움직인다.
    /// 화면을 다시 그려도 끊기지 않게 숨쉬기·흔들림은 실제 시간으로 계산한다.
    /// </summary>
    public sealed class DallaeFigure : MonoBehaviour
    {
        struct PoseShape
        {
            public float Lean, Front, Back, Head;   // 몸 기울기(+는 뒤로), 앞팔·뒷팔 각도(+는 앞으로), 고개(+는 위로)
            public float Hold, Sharpness;
            public bool EyesClosed;
        }

        static PoseShape ShapeOf(FigurePose p)
        {
            switch (p)
            {
                case FigurePose.Attack: return new PoseShape { Lean = -9f, Front = 160f, Back = 30f, Head = -4f, Hold = 0.45f, Sharpness = 26f };
                case FigurePose.Cast: return new PoseShape { Lean = -2f, Front = 100f, Back = 75f, Head = 7f, Hold = 0.5f, Sharpness = 16f };
                case FigurePose.Hit: return new PoseShape { Lean = 11f, Front = 12f, Back = -38f, Head = 14f, Hold = 0.4f, Sharpness = 30f, EyesClosed = true };
                default: return new PoseShape { Lean = 0f, Front = 35f, Back = -6f, Head = 0f, Sharpness = 9f };
            }
        }

        // 몸 크기 (발 가운데가 원점)
        const float Width = 160f, Height = 200f;

        RectTransform figure;
        PoseArt art;
        Image artImage;

        // 실루엣 부위 (그림 모드에서는 비어 있다)
        RectTransform skirt, head, braid, frontArm, backArm, bells, ribbons, eye;
        readonly RectTransform[] goreum = new RectTransform[2];
        readonly float[] goreumBase = new float[2];

        // 엄마의 푸른 불
        RectTransform fire;
        readonly RectTransform[] fireTrail = new RectTransform[3];

        FigurePose pose = FigurePose.Idle;
        FigurePose pending;
        float pendingAt = -1f, poseUntil;
        float lean, front, back, headTilt, flare, bellShake;

        public static DallaeFigure Create(RectTransform root, PoseArt art)
        {
            var d = root.gameObject.AddComponent<DallaeFigure>();
            d.art = art;
            d.Build(root);
            d.Update();   // 첫 프레임부터 제자리에
            return d;
        }

        /// <summary>delay초 뒤에 자세를 잡고, 잠깐 머문 뒤 기본 자세로 돌아간다.</summary>
        public void Play(FigurePose p, float delay = 0f)
        {
            pending = p;
            pendingAt = Time.unscaledTime + delay;
        }

        // ---------------- 만들기 ----------------

        void Build(RectTransform root)
        {
            // 뒤에서 은은하게 감싸는 푸른 기운 (엄마의 혼) + 발밑 그림자
            Put(root, "Aura", UiKit.Soft, Pal.A(Pal.BlueFire, 0.10f), new Vector2(0.5f, 0f), new Vector2(0f, 105f), new Vector2(230f, 250f), new Vector2(0.5f, 0.5f));
            Put(root, "Shadow", UiKit.Soft, new Color(0f, 0f, 0f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(140f, 24f), new Vector2(0.5f, 0.5f));

            figure = UiKit.Rect(root, "Figure");
            figure.anchorMin = figure.anchorMax = new Vector2(0.5f, 0f);
            figure.pivot = new Vector2(0.5f, 0f);   // 발을 축으로 기울고 숨쉰다
            figure.anchoredPosition = Vector2.zero;
            figure.sizeDelta = new Vector2(Width, Height);

            if (art.Idle != null)
            {
                artImage = UiKit.Panel(figure, Color.white, "Art", false);
                artImage.sprite = art.Idle;
                artImage.preserveAspect = true;
                artImage.raycastTarget = false;
                UiKit.Fill(artImage.rectTransform);
            }
            else BuildSilhouette();

            BuildFire(root);
        }

        void BuildSilhouette()
        {
            var bottom = new Vector2(0.5f, 0f);
            var top = new Vector2(0.5f, 1f);

            // 뒷팔 (몸 뒤)
            backArm = Arm("BackArm", new Vector2(-10f, 156f), new Vector2(24f, 56f), Pal.Mul(Pal.DallaeJeogori, 0.78f), Pal.Mul(Pal.DallaeTrim, 0.8f));

            // 다홍치마: 가슴께에서 발까지 넓게 퍼진다. 위쪽(허리)을 축으로 살랑인다.
            skirt = Put(figure, "Chima", Sprites.Skirt, Pal.DallaeChima, bottom, new Vector2(0f, 124f), new Vector2(134f, 124f), top);
            var folds = Put(skirt, "Folds", Sprites.SkirtFolds, new Color(0f, 0f, 0f, 0.28f), bottom, Vector2.zero, Vector2.zero, bottom);
            UiKit.Fill(folds);

            // 흰 저고리
            var torso = Put(figure, "Jeogori", Sprites.Jeogori, Pal.DallaeJeogori, bottom, new Vector2(0f, 104f), new Vector2(64f, 56f), bottom);
            // 깃: 목에서 앞섶으로 비스듬히 내려오는 쪽빛 띠, 위쪽은 흰 동정
            var collar = Put(torso, "Git", null, Pal.DallaeTrim, top, new Vector2(-3f, -1f), new Vector2(8f, 40f), top);
            collar.localRotation = Quaternion.Euler(0f, 0f, 30f);
            var dongjeong = Put(collar, "Dongjeong", null, Pal.Text, top, Vector2.zero, new Vector2(8f, 14f), top);
            dongjeong.anchorMin = new Vector2(0f, 1f);
            dongjeong.anchorMax = new Vector2(1f, 1f);
            dongjeong.sizeDelta = new Vector2(0f, 14f);
            // 고름: 앞섶에 맨 자주 띠 두 가닥
            var knot = Put(torso, "GoreumKnot", null, Pal.DallaeGoreum, bottom, new Vector2(15f, 17f), new Vector2(7f, 7f), new Vector2(0.5f, 0.5f));
            knot.localRotation = Quaternion.Euler(0f, 0f, 45f);
            goreum[0] = Put(torso, "Goreum", null, Pal.DallaeGoreum, bottom, new Vector2(15f, 17f), new Vector2(5f, 36f), top);
            goreum[1] = Put(torso, "Goreum", null, Pal.Mul(Pal.DallaeGoreum, 0.85f), bottom, new Vector2(15f, 17f), new Vector2(5f, 24f), top);
            goreumBase[0] = 5f;
            goreumBase[1] = -14f;
            knot.SetAsLastSibling();

            // 댕기머리: 뒤통수에서 등으로 늘어진 땋은 머리, 끝에 붉은 댕기
            braid = Put(figure, "Braid", null, Color.clear, bottom, new Vector2(-19f, 182f), new Vector2(14f, 84f), top);
            float y = -4f;
            for (int i = 0; i < 6; i++)
            {
                float w = 11f - i * 0.6f;
                Put(braid, "Plait", UiKit.Circle, Pal.DallaeHair, top, new Vector2(i % 2 == 0 ? -1f : 1f, y), new Vector2(w, 15f), top);
                y -= 11f;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var ribbon = Put(braid, "Daenggi", null, Pal.DallaeDaenggi, top, new Vector2(0f, y - 2f), new Vector2(6f, 17f), top);
                ribbon.localRotation = Quaternion.Euler(0f, 0f, 18f * s);
            }

            // 목과 얼굴
            Put(figure, "Neck", null, Pal.Mul(Pal.DallaeSkin, 0.85f), bottom, new Vector2(3f, 150f), new Vector2(11f, 12f), bottom);
            head = Put(figure, "Head", null, Color.clear, bottom, new Vector2(3f, 154f), new Vector2(46f, 46f), new Vector2(0.5f, 0.05f));
            var face = Put(head, "Face", UiKit.Circle, Pal.DallaeSkin, top, Vector2.zero, Vector2.zero, top);
            UiKit.Fill(face);
            var blush = Put(head, "Blush", UiKit.Soft, Pal.A(Pal.DallaeBlush, 0.45f), new Vector2(0.5f, 0.5f), new Vector2(12f, -9f), new Vector2(13f, 8f), new Vector2(0.5f, 0.5f));
            blush.SetAsLastSibling();
            eye = Put(head, "Eye", null, Pal.Ink, new Vector2(0.5f, 0.5f), new Vector2(10f, -1f), new Vector2(4f, 5f), new Vector2(0.5f, 0.5f));
            var hair = Put(head, "Hair", Sprites.HairCap, Pal.DallaeHair, top, Vector2.zero, Vector2.zero, top);
            UiKit.Fill(hair, -2f, 1f, -1f, -3f);

            // 앞팔: 무당 방울을 쥐고 있다
            frontArm = Arm("FrontArm", new Vector2(8f, 156f), new Vector2(26f, 58f), Pal.DallaeJeogori, Pal.DallaeTrim);
            var hand = frontArm.Find("Hand") as RectTransform;

            // 방울: 손에서 위로 솟은 자루 끝에 금빛 방울 다발. 팔이 돌아도 늘 위를 향하게 Update에서 되돌린다.
            bells = Put(hand, "Bells", null, Color.clear, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 40f), new Vector2(0.5f, 0f));
            Put(bells, "Stick", null, Pal.DallaeBellStick, bottom, Vector2.zero, new Vector2(3f, 24f), bottom);
            var bellPos = new[] { new Vector2(-4f, 22f), new Vector2(4f, 22f), new Vector2(0f, 27f), new Vector2(-4f, 32f), new Vector2(4f, 32f), new Vector2(0f, 37f) };
            foreach (var p in bellPos)
            {
                var b = Put(bells, "Bell", UiKit.Circle, Pal.Gold, bottom, p, new Vector2(8f, 8f), new Vector2(0.5f, 0.5f));
                Put(b, "Shine", UiKit.Circle, Pal.A(Color.white, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(-1.2f, 1.2f), new Vector2(3f, 3f), new Vector2(0.5f, 0.5f));
            }
            // 오방색 천: 자루 밑에서 아래로 늘어진다
            ribbons = Put(hand, "Ribbons", null, Color.clear, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 30f), top);
            var cloth = new[] { Pal.Danger, Pal.Power, Pal.Gold };
            for (int i = 0; i < cloth.Length; i++)
            {
                var c = Put(ribbons, "Cloth", null, cloth[i], top, new Vector2((i - 1) * 3f, 0f), new Vector2(3.5f, 26f - i * 3f), top);
                c.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 9f);
            }
        }

        /// <summary>어깨를 축으로 도는 소매(배래가 둥근 한복 소매) + 쪽빛 끝동 + 손</summary>
        RectTransform Arm(string name, Vector2 shoulder, Vector2 size, Color sleeveColor, Color cuffColor)
        {
            var top = new Vector2(0.5f, 1f);
            var arm = Put(figure, name, Sprites.Sleeve, sleeveColor, new Vector2(0.5f, 0f), shoulder, size, top);
            var cuff = Put(arm, "Kkeutdong", Sprites.SleeveCuff, cuffColor, top, Vector2.zero, Vector2.zero, top);
            UiKit.Fill(cuff);
            Put(arm, "Hand", UiKit.Circle, Pal.DallaeSkin, new Vector2(0.5f, 0f), new Vector2(0f, -3f), new Vector2(11f, 11f), new Vector2(0.5f, 0.5f));
            return arm;
        }

        void BuildFire(RectTransform root)
        {
            for (int i = fireTrail.Length - 1; i >= 0; i--)
                fireTrail[i] = Put(root, "FireTrail", UiKit.Soft, Pal.A(Pal.BlueFire, 0.35f - i * 0.09f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * (22f - i * 4f), new Vector2(0.5f, 0.5f));
            fire = Put(root, "BlueFire", UiKit.Soft, Pal.A(Pal.BlueFire, 0.55f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(46f, 46f), new Vector2(0.5f, 0.5f));
            Put(fire, "Core", UiKit.Soft, Pal.A(Color.Lerp(Pal.BlueFire, Color.white, 0.6f), 0.95f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 22f), new Vector2(0.5f, 0.5f));
        }

        static RectTransform Put(RectTransform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var img = UiKit.Panel(parent, color, name, false);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // ---------------- 움직임 ----------------

        void Update()
        {
            float now = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (pendingAt >= 0f && now >= pendingAt)
            {
                pose = pending;
                pendingAt = -1f;
                poseUntil = now + ShapeOf(pose).Hold;
                if (pose == FigurePose.Attack) bellShake = 1f;
                if (pose == FigurePose.Cast) flare = 1f;
                if (artImage != null) artImage.sprite = art.For(pose);
            }
            if (pose != FigurePose.Idle && now >= poseUntil)
            {
                pose = FigurePose.Idle;
                if (artImage != null) artImage.sprite = art.Idle;
            }

            var target = ShapeOf(pose);
            float k = 1f - Mathf.Exp(-target.Sharpness * dt);
            lean = Mathf.Lerp(lean, target.Lean, k);
            front = Mathf.Lerp(front, target.Front, k);
            back = Mathf.Lerp(back, target.Back, k);
            headTilt = Mathf.Lerp(headTilt, target.Head, k);
            bellShake = Mathf.Max(0f, bellShake - dt * 2.2f);
            flare = Mathf.Max(0f, flare - dt * 1.8f);

            // 숨쉬기: 발을 축으로 살짝 늘었다 줄었다
            float breath = Mathf.Sin(now * 1.6f);
            figure.localScale = new Vector3(1f + 0.006f * breath, 1f + 0.014f * breath, 1f);
            figure.localRotation = Quaternion.Euler(0f, 0f, lean);

            if (skirt != null)
            {
                skirt.localRotation = Quaternion.Euler(0f, 0f, 1.2f * Mathf.Sin(now * 1.1f) - lean * 0.25f);
                skirt.localScale = new Vector3(1f + 0.015f * Mathf.Sin(now * 1.3f + 0.5f), 1f, 1f);
                head.localRotation = Quaternion.Euler(0f, 0f, headTilt + 1.5f * Mathf.Sin(now * 0.8f));
                braid.localRotation = Quaternion.Euler(0f, 0f, headTilt * 0.4f - lean * 0.8f + 3f * Mathf.Sin(now * 1.2f - 0.6f));
                float frontRot = front + 3f * Mathf.Sin(now * 1.4f);
                frontArm.localRotation = Quaternion.Euler(0f, 0f, frontRot);
                backArm.localRotation = Quaternion.Euler(0f, 0f, back + 2f * Mathf.Sin(now * 1.4f + 1f));
                for (int i = 0; i < goreum.Length; i++)
                    goreum[i].localRotation = Quaternion.Euler(0f, 0f, goreumBase[i] + 4f * Mathf.Sin(now * 1.7f + i * 1.3f) + lean * 0.6f);

                // 방울은 늘 위로, 천은 늘 아래로 (팔과 몸이 돈 만큼 되돌린다)
                float armWorld = lean + frontRot;
                float jingle = 2f * Mathf.Sin(now * 2.3f) + 14f * bellShake * Mathf.Sin(now * 42f);
                bells.localRotation = Quaternion.Euler(0f, 0f, -armWorld + jingle);
                ribbons.localRotation = Quaternion.Euler(0f, 0f, -armWorld + 5f * Mathf.Sin(now * 1.9f) - jingle * 0.5f);

                // 눈 깜빡임 (맞을 때는 질끈 감는다)
                bool closed = target.EyesClosed || Mathf.Repeat(now, 3.7f) < 0.12f;
                eye.localScale = new Vector3(1f, closed ? 0.15f : 1f, 1f);
            }

            // 엄마의 푸른 불: 달래 뒤쪽 어깨 위를 맴돌며 일렁인다. 기운을 모을 때는 크게 타오른다.
            for (int i = -1; i < fireTrail.Length; i++)
            {
                var rt = i < 0 ? fire : fireTrail[i];
                float t = now - (i + 1) * 0.09f;
                rt.anchoredPosition = new Vector2(-62f + 14f * Mathf.Cos(t * 0.9f), 158f + 10f * Mathf.Sin(t * 1.3f) + flare * 14f);
            }
            float flicker = 1f + 0.1f * Mathf.Sin(now * 7.3f) + 0.05f * Mathf.Sin(now * 13.1f);
            fire.localScale = Vector3.one * (flicker + flare * 0.6f);
        }

        // ---------------- 도형 (한 번만 만든다) ----------------

        static class Sprites
        {
            static Sprite skirt, skirtFolds, jeogori, sleeve, sleeveCuff, hairCap;

            public static Sprite Skirt => skirt != null ? skirt : (skirt = UiKit.Shape(128, 128, (u, v) => SkirtIn(u, v) ? 1f : 0f));
            public static Sprite SkirtFolds => skirtFolds != null ? skirtFolds : (skirtFolds = UiKit.Shape(128, 128, FoldAlpha));
            public static Sprite Jeogori => jeogori != null ? jeogori : (jeogori = UiKit.Shape(64, 64, (u, v) => Taper(u, v, 0.33f, 0.46f, 0.05f, 0.22f) ? 1f : 0f));
            public static Sprite Sleeve => sleeve != null ? sleeve : (sleeve = UiKit.Shape(48, 96, (u, v) => Taper(u, v, 0.48f, 0.30f, 0.3f, 0.3f) ? 1f : 0f));
            public static Sprite SleeveCuff => sleeveCuff != null ? sleeveCuff : (sleeveCuff = UiKit.Shape(48, 96, (u, v) => v < 0.2f && Taper(u, v, 0.48f, 0.30f, 0.3f, 0.3f) ? 1f : 0f));
            public static Sprite HairCap => hairCap != null ? hairCap : (hairCap = UiKit.Shape(64, 64, HairAlpha));

            static float SkirtHalf(float v) { return 0.15f + 0.35f * Mathf.Pow(1f - v, 0.85f); }

            static bool SkirtIn(float u, float v)
            {
                float x = Mathf.Abs(u - 0.5f);
                float hem = 0.015f + 0.07f * (x / 0.5f) * (x / 0.5f);   // 밑단은 가장자리가 살짝 올라간다
                return v >= hem && x <= SkirtHalf(v);
            }

            /// <summary>치마 주름: 허리에서 퍼져 내려가는 세로 그늘 + 밑단 그늘</summary>
            static float FoldAlpha(float u, float v)
            {
                if (!SkirtIn(u, v)) return 0f;
                float s = (u - 0.5f) / SkirtHalf(v);
                float fold = Mathf.Pow(Mathf.Abs(Mathf.Sin(s * Mathf.PI * 2.2f)), 4f) * Mathf.Clamp01((1f - v) * 2.5f);
                float edge = Mathf.Clamp01((Mathf.Abs(s) - 0.75f) * 4f) * 0.6f;   // 양옆은 둥글게 어둡게
                float hem = v < 0.12f ? 0.5f : 0f;
                return Mathf.Max(fold, Mathf.Max(edge, hem));
            }

            /// <summary>머리: 둥근 머리 가운데 오른쪽 아래(얼굴)만 비운다. 오른쪽이 앞(넋 쪽)이다.</summary>
            static float HairAlpha(float u, float v)
            {
                float dx = u - 0.5f, dy = v - 0.5f;
                if (dx * dx + dy * dy > 0.25f) return 0f;
                float fx = u - 0.74f, fy = v - 0.34f;
                return fx * fx + fy * fy < 0.16f ? 0f : 1f;
            }

            /// <summary>위아래 폭이 다른 사다리꼴, 모서리는 둥글게 (u·v 0~1)</summary>
            static bool Taper(float u, float v, float halfBottom, float halfTop, float rBottom, float rTop)
            {
                float x = Mathf.Abs(u - 0.5f);
                float half = Mathf.Lerp(halfBottom, halfTop, v);
                if (x > half) return false;
                if (rTop > 0f && v > 1f - rTop && x > half - rTop)
                {
                    float dx = x - (half - rTop), dy = v - (1f - rTop);
                    if (dx * dx + dy * dy > rTop * rTop) return false;
                }
                if (rBottom > 0f && v < rBottom && x > half - rBottom)
                {
                    float dx = x - (half - rBottom), dy = rBottom - v;
                    if (dx * dx + dy * dy > rBottom * rBottom) return false;
                }
                return true;
            }
        }
    }
}
