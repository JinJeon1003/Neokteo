using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>넋 카드(넋의 행동 하나) 에셋. enemy_cards.csv로 관리하고, 넋의 패턴 칸에서 #id로 부른다.</summary>
    [CreateAssetMenu(menuName = "Neokteo/Enemy Card", fileName = "NewEnemyCard")]
    public sealed class EnemyCardDataSO : ScriptableObject
    {
        public string id;
        [Tooltip("행동 예고에 보이는 이름")]
        public string displayName;
        [Tooltip("효과 글 (예: 호소5 상대[손패감소1,1턴], 자신[주는피해+2,2턴], 감정=두려움)")]
        public string abilities;
        [Tooltip("0보다 크면 정신력을 이만큼 치르고 이 호소를 막을 수 있음 (공양)")]
        public int appeaseCost;

        public EnemyCardDef ToDef()
        {
            return new EnemyCardDef { Id = id, Name = displayName, Abilities = ParseAbilities(), AppeaseCost = appeaseCost };
        }

        Ability[] ParseAbilities()
        {
            try { return AbilityText.ParseEnemy(abilities); }
            catch (System.FormatException e)
            {
                Debug.LogError($"넋 카드 {id}: {e.Message}", this);
                return new Ability[0];
            }
        }
    }
}
