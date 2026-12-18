using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 전투 화면의 넋. 그림이 있으면 그 그림을 쓰고 자세마다 그림을 바꾼다 (EnemyDataSO의 art / artAttack / artCast / artHit).
    /// 그림이 없으면 감정 색 넋불과 "魂" 글자로 된 임시 모습을 쓴다. 어느 쪽이든 넋의 일렁임(SpiritShimmer)이 붙는다.
    /// 돌진·흔들림·사라짐 연출은 바깥 RectTransform(root)을 움직이므로, 여기서는 안쪽(자세 층)만 움직인다.
    /// 넋은 왼쪽(달래 쪽)을 보고 있다.
    /// </summary>
    public sealed class EnemyFigure : MonoBehaviour
    {
        struct PoseShape
        {
            public Vector2 Offset;
            public float Rot, Scale, Hold, Sharpness;
        }

        static PoseShape ShapeOf(FigurePose p)
        {
            switch (p)
            {
                case FigurePose.Attack: return new PoseShape { Offset = new Vector2(-12f, 0f), Rot = 7f, Scale = 1.14f, Hold = 0.45f, Sharpness = 24f };   // 달래 쪽으로 덮쳐 든다
                case FigurePose.Cast: return new PoseShape { Offset = new Vector2(0f, 10f), Rot = 0f, Scale = 1.08f, Hold = 0.5f, Sharpness = 14f };      // 부풀며 떠오른다
                case FigurePose.Hit: return new PoseShape { Offset = new Vector2(14f, 0f), Rot = -9f, Scale = 0.92f, Hold = 0.35f, Sharpness = 30f };     // 뒤로 밀리며 움츠린다
                default: return new PoseShape { Scale = 1f, Sharpness = 8f };
            }
        }

        RectTransform poseRt;
        Image artImage;
        PoseArt art;

        FigurePose pose = FigurePose.Idle;
        FigurePose pending;
        float pendingAt = -1f, poseUntil;
        Vector2 offset;
        float rot, scale = 1f;

        /// <param name="root">돌진·흔들림을 받는 바깥 칸 (크기 = size)</param>
        /// <param name="key">넋 id. 같은 넋은 다시 그려도 같은 박자로 일렁인다.</param>
        /// <param name="look">그림이 없을 때 쓸 임시 모습</param>
        public static EnemyFigure Create(RectTransform root, PoseArt art, EnemyLook look, Color emotionColor, float size, string key)
        {
            var f = root.gameObject.AddComponent<EnemyFigure>();
            f.art = art;
            f.Build(root, look, emotionColor, size, key);
            return f;
        }

        /// <summary>delay초 뒤에 자세를 잡고, 잠깐 머문 뒤 기본 자세로 돌아간다.</summary>
        public void Play(FigurePose p, float delay = 0f)
        {
            pending = p;
            pendingAt = Time.unscaledTime + delay;
        }

        void Build(RectTransform root, EnemyLook look, Color emoColor, float size, string key)
        {
            poseRt = UiKit.Fill(UiKit.Rect(root, "Pose"));
            var body = UiKit.Fill(UiKit.Rect(poseRt, "Body"));
            Image core = null;

            if (art.HasArt)
            {
                artImage = UiKit.Panel(body, Color.white, "Art", false);
                artImage.sprite = art.Idle;
                artImage.preserveAspect = true;
                artImage.raycastTarget = false;
                UiKit.Fill(artImage.rectTransform, 8, 8, 8, 8);
            }
            else if (look != EnemyLook.Default)
            {
                core = EnemyLooks.Build(look, body, emoColor);   // 도형으로 그린 임시 모습
            }
            else
            {
                core = UiKit.Panel(body, Pal.A(emoColor, 0.75f), "Core", false);
                core.sprite = UiKit.Soft;
                core.raycastTarget = false;
                UiKit.Place(core.rectTransform, UiKit.Center, Vector2.zero, new Vector2(size * 0.8f, size * 0.8f));
                var glyph = UiKit.FillLabel(body, "魂", 68, Pal.A(Pal.Text, 0.9f));
                glyph.gameObject.AddComponent<Shadow>().effectColor = Pal.A(emoColor, 0.6f);
            }

            // 기운·넋불·떠오르내림은 자세 층 안에서 (자세와 함께 커지고 기운다)
            SpiritShimmer.Attach(poseRt, body, core, emoColor, size, key);
        }

        void Update()
        {
            float now = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (pendingAt >= 0f && now >= pendingAt)
            {
                pose = pending;
                pendingAt = -1f;
                poseUntil = now + ShapeOf(pose).Hold;
                if (artImage != null) artImage.sprite = art.For(pose);
            }
            if (pose != FigurePose.Idle && now >= poseUntil)
            {
                pose = FigurePose.Idle;
                if (artImage != null) artImage.sprite = art.Idle;
            }

            var target = ShapeOf(pose);
            float k = 1f - Mathf.Exp(-target.Sharpness * dt);
            offset = Vector2.Lerp(offset, target.Offset, k);
            rot = Mathf.Lerp(rot, target.Rot, k);
            scale = Mathf.Lerp(scale, target.Scale, k);

            poseRt.anchoredPosition = offset;
            poseRt.localRotation = Quaternion.Euler(0f, 0f, rot);
            poseRt.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
