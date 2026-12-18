using System;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>코드로 UGUI를 만드는 도우미. 프리팹 없이 화면 전체를 코드로 짠다.</summary>
    public static class UiKit
    {
        static Font font;
        static Sprite rounded;
        static Sprite circle;

        /// <summary>게임에 넣는 글꼴의 Resources 경로 (확장자 없이)</summary>
        public const string BundledFontPath = "Fonts/MainFont";

        public static Font KoreanFont
        {
            get
            {
                if (font == null)
                {
                    // 1순위: 게임에 넣은 글꼴 (Assets/Resources/Fonts/MainFont.ttf 또는 .otf).
                    //        어느 PC·Steam Deck에서도 같은 글꼴로 나온다.
                    font = Resources.Load<Font>(BundledFontPath);
                    if (font == null)
                    {
                        // 2순위: OS 글꼴 (한국어 Windows의 맑은 고딕 등). 한글 글꼴이 없는 PC에서는 한글이 깨지므로 출시 전에 꼭 1순위를 넣는다.
                        Debug.LogWarning($"[UiKit] Resources/{BundledFontPath} 글꼴이 없어 OS 글꼴을 쓴다. 다른 PC에서는 한글이 깨질 수 있다.");
                        font = Font.CreateDynamicFontFromOSFont(
                            new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Arial" }, 32);
                    }
                }
                return font;
            }
        }

        /// <summary>제목용 붓글씨 글꼴의 Resources 경로 (나눔붓글씨, SIL OFL — 같은 폴더 OFL-NanumBrushScript.txt)</summary>
        public const string TitleFontPath = "Fonts/TitleFont";
        static Font titleFont;
        static bool titleFontTried;

        /// <summary>제목·막 이름·넋 이름에 쓰는 붓글씨. 없으면 본문 글꼴.</summary>
        public static Font TitleFont
        {
            get
            {
                if (!titleFontTried)
                {
                    titleFontTried = true;
                    titleFont = Resources.Load<Font>(TitleFontPath);
                    if (titleFont == null) Debug.LogWarning($"[UiKit] Resources/{TitleFontPath} 글꼴이 없어 본문 글꼴을 쓴다.");
                }
                return titleFont != null ? titleFont : KoreanFont;
            }
        }

        /// <summary>
        /// 글자를 붓글씨로 바꾼다. 붓글씨는 같은 크기에서 작아 보여서 키우고, 가짜 굵게는 뭉개지므로 끈다.
        /// </summary>
        public static Text Brush(Text t, float sizeScale = 1.3f)
        {
            t.font = TitleFont;
            if (t.font != KoreanFont)
            {
                t.fontSize = Mathf.RoundToInt(t.fontSize * sizeScale);
                t.fontStyle = FontStyle.Normal;
            }
            return t;
        }

        /// <summary>모서리가 둥근 9-slice 스프라이트 (코드로 생성)</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded == null) rounded = MakeRounded(64, 18);
                return rounded;
            }
        }

        /// <summary>원 스프라이트 (코드로 생성)</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = MakeCircle(128);
                return circle;
            }
        }

        static Sprite soft;
        static Sprite vignette;

        /// <summary>가운데가 밝고 가장자리로 부드럽게 사라지는 원 (빛 번짐·안개·불티용)</summary>
        public static Sprite Soft
        {
            get
            {
                if (soft == null) soft = MakeRadial(128, d => { float a = Mathf.Clamp01(1f - d); return a * a * (3f - 2f * a); });
                return soft;
            }
        }

        /// <summary>가운데는 투명하고 모서리로 갈수록 진해지는 비네트 (검은색으로 칠해 쓴다)</summary>
        public static Sprite Vignette
        {
            get
            {
                if (vignette == null) vignette = MakeRadial(256, d => Mathf.Pow(Mathf.Clamp01((d - 0.45f) / 0.97f), 1.6f));
                return vignette;
            }
        }

        /// <summary>위→아래 세로 그라디언트 스프라이트. 늘려서 화면 전체에 깐다.</summary>
        public static Sprite Gradient(Color top, Color bottom)
        {
            const int h = 256;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);
                pixels[y] = Color.Lerp(bottom, top, t * t * (3f - 2f * t));
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite ring;
        static Sprite paper;

        /// <summary>모서리가 둥근 테두리 선만 있는 9-slice 스프라이트 (카드 안쪽 겹테두리용)</summary>
        public static Sprite RoundedRing
        {
            get
            {
                if (ring == null) ring = MakeRing(64, 16, 3f);
                return ring;
            }
        }

        /// <summary>한지 결 (얼룩과 섬유). Tiled로 깔고 먹색을 옅게 칠해 쓴다.</summary>
        public static Sprite Paper
        {
            get
            {
                if (paper == null) paper = MakePaper(128);
                return paper;
            }
        }

        static Sprite MakeRing(int size, int radius, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float outer = Mathf.Clamp01(radius - d + 0.5f);
                    float inner = Mathf.Clamp01(radius - thickness - d + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(outer - inner) * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static Sprite MakePaper(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var rng = new System.Random(1234);   // 연출 전용 고정 무늬
            var a = new float[size * size];

            // 고르게 흩어진 얼룩 (값 노이즈를 흐리게)
            for (int i = 0; i < a.Length; i++) a[i] = (float)rng.NextDouble() * 0.35f;
            for (int pass = 0; pass < 2; pass++)
            {
                var b = new float[a.Length];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float s = 0f;
                        for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                                s += a[((y + oy + size) % size) * size + (x + ox + size) % size];
                        b[y * size + x] = s / 9f;
                    }
                a = b;
            }

            // 섬유: 짧고 가는 곡선 몇 가닥
            for (int f = 0; f < 70; f++)
            {
                float x = (float)rng.NextDouble() * size, y = (float)rng.NextDouble() * size;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                int len = 6 + rng.Next(18);
                float strength = 0.25f + (float)rng.NextDouble() * 0.35f;
                for (int s = 0; s < len; s++)
                {
                    ang += ((float)rng.NextDouble() - 0.5f) * 0.5f;
                    x += Mathf.Cos(ang);
                    y += Mathf.Sin(ang);
                    int px = ((int)x % size + size) % size, py = ((int)y % size + size) % size;
                    a[py * size + px] = Mathf.Max(a[py * size + px], strength);
                }
            }

            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a[i]) * 255));
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>감정 표식: 먹색 테두리 원 + 감정 색 + 한자. 반환값은 크기를 정해 둔 RectTransform.</summary>
        public static RectTransform EmotionBadge(Transform parent, Neokteo.Core.Emotion e, float size)
        {
            var edge = Dot(parent, Pal.A(Pal.Ink, 0.9f), "Emotion");
            var rt = edge.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            var fill = Dot(rt, Pal.Emotion(e), "Fill");
            Place(fill.rectTransform, Center, Vector2.zero, new Vector2(size * 0.84f, size * 0.84f));
            var glyph = FillLabel(fill.transform, Pal.EmotionGlyph(e), Mathf.Max(8, Mathf.RoundToInt(size * 0.5f)), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            glyph.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            return rt;
        }

        /// <summary>
        /// 도형 스프라이트. alpha(u, v)가 그 점의 진하기(0~1)를 돌려준다. u·v는 0~1이고 v는 아래→위.
        /// 한 칸을 4x4로 나눠 재서 가장자리를 부드럽게 한다. 흰색이므로 Image.color로 칠해 쓴다.
        /// </summary>
        public static Sprite Shape(int w, int h, Func<float, float, float> alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];
            const int S = 4;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                            sum += Mathf.Clamp01(alpha((x + (sx + 0.5f) / S) / w, (y + (sy + 0.5f) / S) / h));
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)(sum / (S * S) * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>중심에서의 거리(0=중심, 1=변 가운데)를 알파로 바꾸는 원형 텍스처</summary>
        static Sprite MakeRadial(int size, Func<float, float> alphaOfDistance)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alphaOfDistance(d)) * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static Sprite MakeCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ---------------- 기본 배치 ----------------

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>부모를 꽉 채우고 안쪽 여백만 둔다.</summary>
        public static RectTransform Fill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>앵커 한 점(0~1)을 기준으로 위치와 크기를 정한다. pivot은 앵커와 같게 둔다.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모 영역의 비율(0~1)로 차지할 칸을 정한다.</summary>
        public static RectTransform Span(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        public static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        // ---------------- 부품 ----------------

        public static Image Panel(Transform parent, Color color, string name = "Panel", bool roundedCorners = true)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (roundedCorners)
            {
                img.sprite = Rounded;
                img.type = Image.Type.Sliced;
            }
            img.raycastTarget = false;
            return img;
        }

        public static Image Dot(Transform parent, Color color, string name = "Dot")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Circle;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
                                 TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Label");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = KoreanFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        /// <summary>부모를 꽉 채우는 글자</summary>
        public static Text FillLabel(Transform parent, string text, int size, Color color,
                                     TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, float pad = 0)
        {
            var t = Label(parent, text, size, color, align, style);
            Fill(t.rectTransform, pad, pad, pad, pad);
            return t;
        }

        /// <summary>Btn으로 만든 버튼이 눌릴 때마다 불린다 (클릭 소리용)</summary>
        public static Action ButtonClicked;

        public static Button Btn(Transform parent, string text, Color color, Action onClick, int fontSize = 28, bool interactable = true)
        {
            var img = Panel(parent, interactable ? color : Pal.Disabled, "Button");
            // 그림 판 (Resources/Image의 버튼 조각). 크기가 달라도 양끝 금테가 늘어나지 않게 9-slice로.
            if (UiArt.ApplySliced(img, UiArt.ButtonFor(color), UiArt.ButtonBorder, 0.8f) && !interactable)
                img.color = new Color(0.55f, 0.55f, 0.58f, 1f);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.6f);
            colors.colorMultiplier = 1.2f;
            btn.colors = colors;
            btn.interactable = interactable;
            btn.onClick.AddListener(() =>
            {
                if (ButtonClicked != null) ButtonClicked();   // 클릭 소리 (RunView가 연결)
                if (onClick != null) onClick();
            });
            FillLabel(img.transform, text, fontSize, interactable ? Pal.Text : Pal.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal, 8);
            return btn;
        }

        /// <summary>임의의 패널을 클릭 가능하게 만든다.</summary>
        public static Button MakeClickable(Image target, Action onClick, bool interactable = true)
        {
            target.raycastTarget = true;
            var btn = target.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.interactable = interactable;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>
        /// 가로 막대 게이지. 반환값은 막대 전체의 RectTransform.
        /// gauge에 게이지 조각 색 이름(Red·Teal·Purple·Blue)을 주면 그림 게이지로 그린다 (같은 조각을 어둡게 깐 위에 비율만큼 채움).
        /// </summary>
        public static RectTransform Bar(Transform parent, Color fill, float ratio, string text, int fontSize = 22, string gauge = null)
        {
            var art = gauge != null ? UiArt.Get(UiArt.Gauge(gauge)) : null;
            if (art != null)
            {
                var back = Panel(parent, new Color(0.28f, 0.26f, 0.3f, 1f), "Bar", false);
                back.sprite = art;
                var fillArt = Panel(back.transform, Color.white, "Fill", false);
                fillArt.sprite = art;
                fillArt.type = Image.Type.Filled;
                fillArt.fillMethod = Image.FillMethod.Horizontal;
                fillArt.fillOrigin = (int)Image.OriginHorizontal.Left;
                Fill(fillArt.rectTransform);
                fillArt.fillAmount = GaugeAmount(ratio);
                var artLabel = Label(back.transform, text, fontSize, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                Span(artLabel.rectTransform, new Vector2(UiArt.GaugeFillStart, 0f), new Vector2(UiArt.GaugeFillEnd, 1f));
                artLabel.gameObject.AddComponent<Outline>().effectColor = Pal.A(Color.black, 0.75f);
                return back.rectTransform;
            }

            var bg = Panel(parent, Pal.Mul(fill, 0.3f), "Bar");
            var fillImg = Panel(bg.transform, fill, "Fill");
            var frt = fillImg.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            fillImg.enabled = ratio > 0.001f;
            var label = FillLabel(bg.transform, text, fontSize, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -1);
            return bg.rectTransform;
        }

        /// <summary>Bar로 만든 막대의 값과 글자를 바꾼다 (화면을 다시 그리지 않고 고칠 때)</summary>
        public static void SetBar(RectTransform bar, float ratio, string text)
        {
            if (bar == null) return;
            var fill = bar.Find("Fill") as RectTransform;
            if (fill != null)
            {
                var img = fill.GetComponent<Image>();
                if (img.type == Image.Type.Filled) img.fillAmount = GaugeAmount(ratio);   // 그림 게이지
                else
                {
                    fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
                    img.enabled = ratio > 0.001f;
                }
            }
            var label = bar.GetComponentInChildren<Text>();
            if (label != null) label.text = text;
        }

        /// <summary>그림 게이지의 채움 비율: 왼쪽 장식까지는 늘 채우고, 그 뒤를 값만큼.</summary>
        static float GaugeAmount(float ratio)
        {
            return Mathf.Lerp(UiArt.GaugeFillStart, UiArt.GaugeFillEnd, Mathf.Clamp01(ratio));
        }

        /// <summary>막대 위 비율 at의 가로 위치(0~1). 그림 게이지면 채움 구간 안으로 옮긴다 (눈금 표시용).</summary>
        public static float BarAnchor(RectTransform bar, float at)
        {
            var fill = bar != null ? bar.Find("Fill") : null;
            var img = fill != null ? fill.GetComponent<Image>() : null;
            return img != null && img.type == Image.Type.Filled ? GaugeAmount(at) : at;
        }

        /// <summary>작은 꼬리표 (예: "격앙 2")</summary>
        public static RectTransform Chip(Transform parent, string text, Color color, int fontSize = 20)
        {
            var img = Panel(parent, color, "Chip");
            FillLabel(img.transform, text, fontSize, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold, 2);
            return img.rectTransform;
        }

        public static UiHover Hover(GameObject go, Action enter, Action exit)
        {
            var h = go.AddComponent<UiHover>();
            h.Enter = enter;
            h.Exit = exit;
            return h;
        }

        /// <summary>마우스를 올리면 부드럽게 커지고 떼면 돌아온다. 위치는 건드리지 않는다.</summary>
        public static void HoverGrow(RectTransform rt, float scale)
        {
            var m = UiMotion.Attach(rt);
            m.ScaleOnly = true;
            m.Sharpness = 18f;
            Hover(rt.gameObject, () => m.Scale = scale, () => m.Scale = 1f);
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>세로 스크롤 격자. 반환값은 카드를 넣을 content.</summary>
        public static RectTransform ScrollGrid(Transform parent, Vector2 cell, Vector2 spacing, int columns)
        {
            var view = Panel(parent, Pal.A(Color.black, 0.15f), "ScrollView");
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();

            var content = Rect(view.transform, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = spacing;
            grid.padding = new RectOffset(20, 20, 20, 20);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view.rectTransform;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            return content;
        }
    }
}
