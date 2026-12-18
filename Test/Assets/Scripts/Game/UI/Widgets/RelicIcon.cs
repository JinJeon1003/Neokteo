using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 유물 아이콘: 동그란 패(牌). 테두리 색으로 종류를 나눈다 (시작 보너스형 금빛, 전투 발동형 붉은빛, 이벤트 전용 푸른 불).
    /// 그림(art)이 있으면 그림을, 없으면 한자 한 글자(glyph, 비면 효과 종류별 기본 글자)를 넣는다.
    /// 돌려주는 RectTransform의 Image는 툴팁·클릭을 받을 수 있다 (raycastTarget은 부르는 쪽이 켠다).
    /// </summary>
    public static class RelicIcon
    {
        public static RectTransform Build(Transform parent, RelicDef relic, float size, Sprite art, string glyph)
        {
            Color rim = RimColor(relic);

            // 그림 테 (Resources/Image의 링 조각). 있으면 링 안 한지 위에 글자·그림을 올린다.
            var ringSprite = UiArt.Get(UiArt.RelicRing(relic));
            if (ringSprite != null) return BuildRing(parent, relic, size, art, glyph, rim, ringSprite);

            // 바깥 테두리 (종류 색)
            var root = UiKit.Dot(parent, rim, "Relic_" + relic.Id);
            var rt = root.rectTransform;
            rt.sizeDelta = new Vector2(size, size);

            // 은은한 빛 (테두리 바깥)
            var glow = UiKit.Dot(rt, Pal.A(rim, 0.18f), "Glow");
            UiKit.Place(glow.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * size * 1.3f);
            glow.transform.SetAsFirstSibling();

            // 안쪽 먹빛 원판
            float inner = size * 0.84f;
            var disc = UiKit.Dot(rt, Color.Lerp(Pal.Ink, rim, 0.12f), "Disc");
            UiKit.Place(disc.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * inner);

            // 안쪽 가는 테 (패에 새긴 선)
            var ring = UiKit.Dot(disc.rectTransform, Pal.A(rim, 0.45f), "Ring");
            UiKit.Place(ring.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * inner * 0.86f);
            var ringHole = UiKit.Dot(ring.rectTransform, Color.Lerp(Pal.Ink, rim, 0.12f), "RingHole");
            UiKit.Place(ringHole.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * (inner * 0.86f - Mathf.Max(2f, size * 0.04f)));

            if (art != null)
            {
                var img = UiKit.Rect(disc.rectTransform, "Art").gameObject.AddComponent<Image>();
                img.sprite = art;
                img.preserveAspect = true;
                img.raycastTarget = false;
                UiKit.Place(img.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * inner * 0.8f);
            }
            else
            {
                string g = string.IsNullOrEmpty(glyph) ? DefaultGlyph(relic.Effect) : glyph;
                int fontSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.48f));
                var label = UiKit.FillLabel(disc.rectTransform, g, fontSize, Color.Lerp(Pal.Parchment, rim, 0.35f),
                                            TextAnchor.MiddleCenter, FontStyle.Bold);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Pal.A(Color.black, 0.7f);
                shadow.effectDistance = new Vector2(1f, -1f) * Mathf.Max(1f, size / 48f);
            }
            return rt;
        }

        static RectTransform BuildRing(Transform parent, RelicDef relic, float size, Sprite art, string glyph, Color rim, Sprite ringSprite)
        {
            var root = UiKit.Rect(parent, "Relic_" + relic.Id);
            root.sizeDelta = new Vector2(size, size);
            var hit = root.gameObject.AddComponent<Image>();   // 툴팁·클릭을 받는 투명 판
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var ring = UiKit.Rect(root, "Ring").gameObject.AddComponent<Image>();
            ring.sprite = ringSprite;
            ring.preserveAspect = true;
            ring.raycastTarget = false;
            UiKit.Fill(ring.rectTransform);

            float inner = size * 0.6f;   // 링 안쪽 한지
            if (art != null)
            {
                var img = UiKit.Rect(root, "Art").gameObject.AddComponent<Image>();
                img.sprite = art;
                img.preserveAspect = true;
                img.raycastTarget = false;
                UiKit.Place(img.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * inner);
            }
            else
            {
                string g = string.IsNullOrEmpty(glyph) ? DefaultGlyph(relic.Effect) : glyph;
                int fontSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.42f));
                var label = UiKit.Label(root, g, fontSize, Color.Lerp(Pal.Ink, rim, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Place(label.rectTransform, UiKit.Center, Vector2.zero, Vector2.one * inner);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
            }
            return root;
        }

        /// <summary>테두리 색: 이벤트 전용 → 푸른 불, 전투 중 발동 → 붉은빛, 그 밖(시작 보너스) → 금빛</summary>
        public static Color RimColor(RelicDef relic)
        {
            if (relic.EventOnly) return Color.Lerp(Pal.BlueFire, Pal.Ink, 0.25f);
            if (relic.Effect >= RelicEffectType.MatchWard) return Color.Lerp(Pal.Danger, Pal.Ink, 0.2f);
            return Color.Lerp(Pal.Gold, Pal.Ink, 0.15f);
        }

        /// <summary>글자가 비었을 때 효과 종류별 기본 글자</summary>
        static string DefaultGlyph(RelicEffectType effect)
        {
            switch (effect)
            {
                case RelicEffectType.MaxSanity: return "魂";
                case RelicEffectType.StartWard: return "守";
                case RelicEffectType.StartPower: return "力";
                case RelicEffectType.DebtDongtiReduction: return "約";
                case RelicEffectType.GoldPercent: return "錢";
                case RelicEffectType.MatchWard: return "鏡";
                case RelicEffectType.MissGuard: return "結";
                case RelicEffectType.LowSanityDamage: return "血";
                case RelicEffectType.OfferingDiscount: return "器";
                case RelicEffectType.TurnPowerBurden: return "負";
                default: return "寶";
            }
        }
    }
}
