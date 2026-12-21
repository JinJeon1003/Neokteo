using System;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>UGUI 도우미. 화면 모양은 프리팹(UiLibrary)에 있고, 여기에는 연출용 판·글자와 클릭·호버를 잇는 함수만 둔다.</summary>
    public static class UiKit
    {
        static Font font;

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

        // 도형은 PNG로 구워 UiLibrary에 연결해 둔다 (Assets/Art/UI/Shapes)
        public static Sprite Rounded => UiLibrarySO.Instance.rounded;
        public static Sprite Circle => UiLibrarySO.Instance.circle;
        public static Sprite Soft => UiLibrarySO.Instance.soft;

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

        /// <summary>게이지의 값과 글자를 바꾼다 (화면을 다시 그리지 않고 고칠 때)</summary>
        public static void SetBar(RectTransform bar, float ratio, string text)
        {
            if (bar != null) bar.GetComponent<GaugeView>().Set(ratio, text);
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

        /// <summary>화면 프리팹 안에 꺼 둔 틀을 복제해 켠다 (같은 부모의 마지막에 붙는다).</summary>
        public static T Clone<T>(T template) where T : Component
        {
            var c = UnityEngine.Object.Instantiate(template, template.transform.parent, false);
            c.gameObject.SetActive(true);
            return c;
        }
    }
}
