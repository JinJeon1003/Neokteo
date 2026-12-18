using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 화면 뒤 분위기 층: 그라디언트 하늘 · 달빛 번짐 · 흐르는 안개 · 가라앉는 재 · 비네트.
    /// 아트 없이 코드로만 그린다. 막이 바뀌면 SetTheme으로 색만 바꾼다.
    /// 매 프레임 움직이므로 자체 Canvas를 달아 다른 UI가 다시 그려지지 않게 한다.
    /// </summary>
    public sealed class Atmosphere : MonoBehaviour
    {
        const int AshCount = 26;
        const int MistCount = 3;

        struct Ash
        {
            public Image Img;
            public float X, Y, Speed, Sway, Phase, Life, Age, Size;
        }

        Image sky;
        Image moonGlow;
        Image vignetteImg;
        readonly Image[] mist = new Image[MistCount];
        readonly Ash[] ashes = new Ash[AshCount];
        RectTransform area;
        Theme theme;
        int themeKey = int.MinValue;
        float time;
        System.Random rng = new System.Random(7);   // 연출 전용 (게임 시드와 무관)

        static readonly Dictionary<int, Sprite> skyCache = new Dictionary<int, Sprite>();

        /// <summary>parent를 꽉 채우는 분위기 층을 만든다. 클릭은 받지 않는다.</summary>
        public static Atmosphere Create(Transform parent, int act, bool moon = true)
        {
            var rt = UiKit.Fill(UiKit.Rect(parent, "Atmosphere"));
            rt.gameObject.AddComponent<Canvas>();   // 하위 캔버스: 매 프레임 움직여도 바깥 UI는 다시 짓지 않는다
            var a = rt.gameObject.AddComponent<Atmosphere>();
            a.area = rt;
            a.Build(moon);
            a.SetTheme(act);
            return a;
        }

        void Build(bool moon)
        {
            sky = UiKit.Panel(area, Color.white, "Sky", false);
            UiKit.Fill(sky.rectTransform);

            moonGlow = Soft("MoonGlow");
            UiKit.Place(moonGlow.rectTransform, UiKit.TopRight, new Vector2(-180, 120), new Vector2(1100, 1100));
            moonGlow.gameObject.SetActive(moon);

            for (int i = 0; i < MistCount; i++)
            {
                mist[i] = Soft("Mist");
                UiKit.Place(mist[i].rectTransform, UiKit.BottomCenter, Vector2.zero, new Vector2(2100 + i * 300, 460 + i * 110));
            }

            for (int i = 0; i < AshCount; i++)
            {
                var img = Soft("Ash");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
                ashes[i].Img = img;
                Respawn(ref ashes[i], true);
            }

            // 비네트: 가장자리를 어둠이 먹어 들어오게 진하고 안쪽까지
            vignetteImg = UiKit.Panel(area, new Color(0f, 0f, 0f, 0.94f), "Vignette", false);
            vignetteImg.sprite = UiKit.Vignette;
            vignetteImg.type = Image.Type.Simple;
            UiKit.Fill(vignetteImg.rectTransform, -30, -30, -30, -30);
        }

        Image Soft(string name)
        {
            var img = UiKit.Panel(area, Color.white, name, false);
            img.sprite = UiKit.Soft;
            img.type = Image.Type.Simple;
            return img;
        }

        /// <summary>막 번호(시작 화면은 -1)에 맞는 색으로 바꾼다.</summary>
        public void SetTheme(int act)
        {
            if (act == themeKey) return;
            themeKey = act;
            theme = Pal.ActTheme(act);

            Sprite s;
            if (!skyCache.TryGetValue(act, out s) || s == null)
            {
                s = UiKit.Gradient(theme.Top, theme.Bottom);
                skyCache[act] = s;
            }
            sky.sprite = s;
            sky.color = Color.white;
            moonGlow.color = Pal.A(theme.Glow, 0.07f);
            for (int i = 0; i < AshCount; i++) ashes[i].Img.color = Pal.A(theme.Ash, 0f);
        }

        void Respawn(ref Ash e, bool anywhere)
        {
            var size = Size();
            e.Size = 3f + (float)rng.NextDouble() * 7f;
            e.X = (float)rng.NextDouble() * size.x;
            // 화면 위쪽 어둠 속에서 슬며시 나타난다
            e.Y = anywhere ? (float)rng.NextDouble() * size.y : size.y * (0.35f + 0.65f * (float)rng.NextDouble());
            e.Speed = 8f + (float)rng.NextDouble() * 22f;
            e.Sway = 15f + (float)rng.NextDouble() * 40f;
            e.Phase = (float)rng.NextDouble() * 10f;
            e.Life = 9f + (float)rng.NextDouble() * 10f;
            e.Age = anywhere ? (float)rng.NextDouble() * e.Life : 0f;
            e.Img.rectTransform.sizeDelta = new Vector2(e.Size, e.Size) * 2.2f;   // 부드러운 가장자리 몫
        }

        Vector2 Size()
        {
            var r = area != null ? area.rect.size : Vector2.zero;
            return r.x > 1f ? r : new Vector2(1920, 1080);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            time += dt;
            var size = Size();

            // 달빛: 천천히 숨쉬듯
            if (moonGlow.gameObject.activeSelf)
                moonGlow.color = Pal.A(theme.Glow, 0.06f + 0.02f * Mathf.Sin(time * 0.35f));

            // 안개: 아래쪽에서 좌우로 느리게 흐른다
            for (int i = 0; i < MistCount; i++)
            {
                float dir = i % 2 == 0 ? 1f : -1f;
                float x = dir * 260f * Mathf.Sin(time * (0.035f + i * 0.018f) + i * 2.1f);
                float y = -60f + i * 150f + 25f * Mathf.Sin(time * 0.11f + i);
                mist[i].rectTransform.anchoredPosition = new Vector2(x, y);
                mist[i].color = Pal.A(theme.Mist, 0.09f + 0.03f * Mathf.Sin(time * 0.2f + i * 1.7f));
            }

            // 재: 위에서 천천히 가라앉으며 이리저리 흩날리다 사라진다
            for (int i = 0; i < AshCount; i++)
            {
                ref var e = ref ashes[i];
                e.Age += dt;
                e.Y -= e.Speed * dt;
                if (e.Age >= e.Life || e.Y < -30f) { Respawn(ref e, false); continue; }

                float k = e.Age / e.Life;
                float fade = Mathf.Clamp01(k * 4f) * Mathf.Clamp01((1f - k) * 3f);
                e.Img.color = Pal.A(theme.Ash, 0.4f * fade);
                float drift = e.Sway * Mathf.Sin(time * 0.5f + e.Phase) + 0.4f * e.Sway * Mathf.Sin(time * 1.3f + e.Phase * 2f);
                e.Img.rectTransform.anchoredPosition = new Vector2(e.X + drift, e.Y);
            }
        }
    }
}
