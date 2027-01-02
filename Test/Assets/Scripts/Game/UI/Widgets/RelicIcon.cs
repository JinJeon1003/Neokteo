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
            view.Bind(relic, ((RectTransform)view.transform).sizeDelta.x, art, string.IsNullOrEmpty(glyph) ? DefaultGlyph(relic) : glyph);
        }

        /// <summary>테두리 색: 이벤트 전용 → 푸른 불, 전투 중 발동 → 붉은빛, 그 밖(시작 보너스) → 금빛</summary>
        public static Color RimColor(RelicDef relic)
        {
            if (relic.EventOnly) return Color.Lerp(Pal.BlueFire, Pal.Ink, 0.25f);
            if (relic.ActsInCombat) return Color.Lerp(Pal.Danger, Pal.Ink, 0.2f);
            return Color.Lerp(Pal.Gold, Pal.Ink, 0.15f);
        }

        /// <summary>글자가 비었을 때 첫 효과로 정하는 기본 글자</summary>
        static string DefaultGlyph(RelicDef relic)
        {
            if (relic.Abilities.Length == 0) return "寶";
            var a = relic.Abilities[0];
            if (a.Kind == AbilityKind.Modify)
                switch (a.Modifier)
                {
                    case ModifierKind.MaxSanity: return "魂";
                    case ModifierKind.DebtDongti: return "約";
                    case ModifierKind.GoldPercent: return "錢";
                    case ModifierKind.MissGuard: return "結";
                    case ModifierKind.LowSanityHan: return "血";
                    case ModifierKind.AppeaseCost: return "器";
                }
            switch (a.Trigger)
            {
                case AbilityTrigger.FightStart: return a.Stat == AbilityStat.Ward ? "守" : "力";
                case AbilityTrigger.EmotionMatched: return "鏡";
                case AbilityTrigger.TurnStart: return "負";
                default: return "寶";
            }
        }
    }
}
