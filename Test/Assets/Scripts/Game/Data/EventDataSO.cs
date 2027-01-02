using System;
using System.Linq;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>이벤트 데이터 에셋. Create → Neokteo → Event</summary>
    [CreateAssetMenu(menuName = "Neokteo/Event", fileName = "NewEvent")]
    public sealed class EventDataSO : ScriptableObject
    {
        [Serializable]
        public struct EffectEntry
        {
            public EffectType type;
            [Tooltip("Dongti/Sanity/MaxSanity/Gold: +면 증가·회복·획득, -면 감소·피해·지출. GainCard: 장수. StartCombat: 1이면 이긴 뒤 유물 보상. OpenReward: 최소 등급 (0 일반, 1 고급, 2 희귀)")]
            public int amount;
            [Tooltip("1~99면 그 확률(%)로만 적용. 0이면 항상 적용")]
            [Range(0, 99)] public int chance;
            [Tooltip("체크하면 바로 앞 확률 효과가 실패했을 때만 적용 (성공/실패 갈림용)")]
            public bool onFail;
            [Tooltip("GainCard 전용: 얻을 카드")]
            public CardDataSO card;
            [Tooltip("GainRelic 전용: 얻을 유물")]
            public RelicDataSO relic;
            [Tooltip("SetFlag: 플래그 이름 / StartCombat: normal 또는 elite / PickFamilyCard: 계열 이름 (비우면 덱에 가장 많은 계열)")]
            public string flag;
        }

        [Serializable]
        public struct OptionEntry
        {
            public string text;
            [TextArea] public string resultText;
            [Tooltip("이 플래그가 있어야 선택지가 보임 (비우면 항상)")]
            public string requireFlag;
            [Tooltip("이 플래그가 있으면 선택지가 숨겨짐")]
            public string hideIfFlag;
            [Tooltip("고르면 치르는 엽전 (모자라면 못 고름)")]
            public int goldCost;
            [Tooltip("푸른 불이 안전하다고 알려 주는 선택지 (1막)")]
            public bool safe;
            public EffectEntry[] effects;
        }

        public string id;
        public string title;
        [TextArea] public string description;
        [Tooltip("이 플래그가 있어야 이벤트가 등장 (복선 회수용, 비우면 항상)")]
        public string requireFlag;
        public OptionEntry[] options;

        public EventDef ToDef()
        {
            return new EventDef
            {
                Id = id,
                Title = title,
                Description = description,
                RequireFlag = requireFlag,
                Options = (options ?? new OptionEntry[0]).Select(o => new EventOptionDef
                {
                    Text = o.text,
                    ResultText = o.resultText,
                    RequireFlag = o.requireFlag,
                    HideIfFlag = o.hideIfFlag,
                    GoldCost = o.goldCost,
                    Safe = o.safe,
                    Effects = (o.effects ?? new EffectEntry[0]).Select(ToEffect).ToArray()
                }).ToArray()
            };
        }

        static EffectDef ToEffect(EffectEntry e)
        {
            string arg;
            switch (e.type)
            {
                case EffectType.GainCard: arg = e.card != null ? e.card.id : ""; break;
                case EffectType.GainRelic: arg = e.relic != null ? e.relic.id : ""; break;
                default: arg = e.flag; break;
            }
            return new EffectDef { Type = e.type, Amount = e.amount, Arg = arg, Chance = e.chance, OnFail = e.onFail };
        }
    }
}
