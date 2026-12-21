using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 전투 화면의 넋. 그림이 있으면 그 그림을 쓰고 자세마다 그림을 바꾼다 (EnemyDataSO의 art / artAttack / artCast / artHit).
    /// 그림이 없으면 모습 프리팹(EnemyDataSO의 lookPrefab, 비면 감정 색 넋불)을 쓴다. 어느 쪽이든 넋의 일렁임(SpiritShimmer)이 붙는다.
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

        [SerializeField] RectTransform poseRt;      // 자세 층 (자세마다 밀리고 기울고 커진다)
        [SerializeField] RectTransform body;        // 모습 프리팹이 들어갈 칸
        [SerializeField] Image artImage;            // 그림이 있을 때 쓰는 칸
        [SerializeField] SpiritShimmer shimmer;

        PoseArt art;
        bool hasArt;

        FigurePose pose = FigurePose.Idle;
        FigurePose pending;
        float pendingAt = -1f, poseUntil;
        Vector2 offset;
        float rot, scale = 1f;

        /// <param name="root">돌진·흔들림을 받는 바깥 칸</param>
        /// <param name="look">그림이 없을 때 쓸 모습 프리팹 (비면 기본 넋불)</param>
        /// <param name="key">넋 id. 같은 넋은 다시 그려도 같은 박자로 일렁인다.</param>
        public static EnemyFigure Create(RectTransform root, PoseArt art, EnemyLookView look, Color emotionColor, string key)
        {
            var f = Instantiate(UiLibrarySO.Instance.enemyFigure, root, false);
            f.Bind(art, look, emotionColor, key);
            return f;
        }

        /// <summary>delay초 뒤에 자세를 잡고, 잠깐 머문 뒤 기본 자세로 돌아간다.</summary>
        public void Play(FigurePose p, float delay = 0f)
        {
            pending = p;
            pendingAt = Time.unscaledTime + delay;
        }

        void Bind(PoseArt poseArt, EnemyLookView look, Color emotionColor, string key)
        {
            art = poseArt;
            hasArt = art.HasArt;
            artImage.gameObject.SetActive(hasArt);
            Image core = null;
            if (hasArt) artImage.sprite = art.Idle;
            else
            {
                var view = Instantiate(look != null ? look : UiLibrarySO.Instance.defaultEnemyLook, body, false);
                view.SetEmotion(emotionColor);
                core = view.Core;
            }
            shimmer.Bind(core, emotionColor, key);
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
                if (hasArt) artImage.sprite = art.For(pose);
            }
            if (pose != FigurePose.Idle && now >= poseUntil)
            {
                pose = FigurePose.Idle;
                if (hasArt) artImage.sprite = art.Idle;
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
