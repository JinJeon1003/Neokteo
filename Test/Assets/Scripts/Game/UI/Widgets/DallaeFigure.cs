using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 전투 화면의 달래.
    /// 그림이 있으면 그 그림을 쓰고 자세마다 그림을 바꾼다. 없으면 프리팹의 임시 실루엣
    /// (흰 저고리, 다홍치마, 댕기머리, 무당 방울)을 쓴다.
    /// 모양은 프리팹(Prefabs/Figures/Dallae)에 있고, 여기서는 부위를 움직이기만 한다.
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

        [SerializeField] RectTransform figure;       // 몸 전체 (발을 축으로 기울고 숨쉰다)
        [SerializeField] Image artImage;             // 그림 모드에서 쓰는 칸
        [SerializeField] GameObject silhouette;      // 도형 실루엣 묶음 (그림이 있으면 끈다)

        [Header("실루엣 부위")]
        [SerializeField] RectTransform skirt;
        [SerializeField] RectTransform head, braid, frontArm, backArm, bells, ribbons, eye;
        [SerializeField] RectTransform[] goreum;
        [SerializeField] float[] goreumBase;         // 고름 가닥의 기본 각도

        [Header("엄마의 푸른 불")]
        [SerializeField] RectTransform fire;
        [SerializeField] RectTransform[] fireTrail;

        PoseArt art;
        bool hasArt;

        FigurePose pose = FigurePose.Idle;
        FigurePose pending;
        float pendingAt = -1f, poseUntil;
        float lean, front, back, headTilt, flare, bellShake;

        /// <summary>prefab을 root 안에 꽉 차게 만든다. prefab이 비면 UiLibrary의 기본 달래.</summary>
        public static DallaeFigure Create(RectTransform root, PoseArt art, DallaeFigure prefab = null)
        {
            var d = Instantiate(prefab != null ? prefab : UiLibrarySO.Instance.dallaeFigure, root, false);
            d.Bind(art);
            return d;
        }

        public void Bind(PoseArt poseArt)
        {
            art = poseArt;
            hasArt = art.HasArt && artImage != null;
            if (artImage != null)
            {
                artImage.gameObject.SetActive(hasArt);
                if (hasArt) artImage.sprite = art.Idle;
            }
            if (silhouette != null) silhouette.SetActive(!hasArt);
            Update();   // 첫 프레임부터 제자리에
        }

        /// <summary>delay초 뒤에 자세를 잡고, 잠깐 머문 뒤 기본 자세로 돌아간다.</summary>
        public void Play(FigurePose p, float delay = 0f)
        {
            pending = p;
            pendingAt = Time.unscaledTime + delay;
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
                if (hasArt) artImage.sprite = art.For(pose);
            }
            if (pose != FigurePose.Idle && now >= poseUntil)
            {
                pose = FigurePose.Idle;
                if (hasArt) artImage.sprite = art.Idle;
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

            if (!hasArt && skirt != null)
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
    }
}
