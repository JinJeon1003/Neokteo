using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>카드 데이터 에셋. Project 창 우클릭 → Create → Neokteo → Card</summary>
    [CreateAssetMenu(menuName = "Neokteo/Card", fileName = "NewCard")]
    public sealed class CardDataSO : ScriptableObject
    {
        public string id;
        public string displayName;
        [Tooltip("카드 그림 (비우면 종류 한자로 대신 표시)")]
        public Sprite art;
        public CardType type;
        [Tooltip("등급: 보상·상점에서 나오는 비중과 값")]
        public CardGrade grade;
        public int cost = 1;
        public int hanDamage;
        public bool hasEmotion;
        public Emotion matchEmotion;
        public int ward;
        public int gainPower;
        public int draw;
        public int debt;
        public int sanityCost;
        public bool exhaust;
        [Tooltip("넋의 쌓임(길 잃음·곡 소리 등)을 이만큼 풀어 줌")]
        public int reduceStacks;
        [Tooltip("true면 낼 수 없는 카드 (저주)")]
        public bool unplayable;
        [Tooltip("강화하면 이 카드로 바뀜. 비우면 강화 불가")]
        public CardDataSO upgraded;
        [Tooltip("효과 글 (예: 공명당한2 맞춤:뽑기1 부적[방어3]). 칸 값에 덧붙는다")]
        public string effects;
        [Tooltip("계열 (공명·쏟아내기·부적 진 등). 보상에서 같은 계열이 조금 더 잘 나온다")]
        public string family;
        [TextArea, Tooltip("비우면 칸·효과로 설명을 자동으로 만든다")] public string description;

        public CardDef ToDef()
        {
            return ToDef(0);
        }

        CardEffect[] ParseEffects()
        {
            try { return CardEffectText.Parse(effects); }
            catch (System.FormatException e)
            {
                Debug.LogError($"카드 {id}: {e.Message}", this);
                return new CardEffect[0];
            }
        }

        // 강화 연결이 서로 물려 있어도 무한 반복하지 않게 깊이를 제한한다.
        CardDef ToDef(int depth)
        {
            return new CardDef
            {
                Id = id,
                Name = displayName,
                Type = type,
                Grade = grade,
                Cost = cost,
                HanDamage = hanDamage,
                MatchEmotion = hasEmotion ? (Emotion?)matchEmotion : null,
                Ward = ward,
                GainPower = gainPower,
                Draw = draw,
                Debt = debt,
                SanityCost = sanityCost,
                Exhaust = exhaust,
                ReduceStacks = reduceStacks,
                Unplayable = unplayable,
                Effects = ParseEffects(),
                Family = string.IsNullOrWhiteSpace(family) ? null : family.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description,
                Upgraded = (upgraded != null && depth < 3) ? upgraded.ToDef(depth + 1) : null
            };
        }
    }
}
