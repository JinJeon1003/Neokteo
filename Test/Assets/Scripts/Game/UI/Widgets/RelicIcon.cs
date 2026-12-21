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
            var view = UnityEngine.Object.Instantiate(UiLibrarySO.Instance.relic, parent, false);
            view.name = "Relic_" + relic.Id;
            var rt = (RectTransform)view.transform;
            rt.sizeDelta = new Vector2(size, size);
            Bind(view, relic, art, glyph);
            return rt;
        }

        /// <summary>이미 놓인 아이콘을 채운다 (글자 크기는 지금 크기에 맞춘다).</summary>
        public static void Bind(RelicView view, RelicDef relic, Sprite art, string glyph)
        {
            view.Bind(relic, ((RectTransform)view.transform).sizeDelta.x, art, string.IsNullOrEmpty(glyph) ? DefaultGlyph(relic.Effect) : glyph);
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
