using System.Linq;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>
    /// 주인공 캐릭터 에셋. Create → Neokteo → Character. GameDatabase의 Characters 칸에 넣는다.
    /// 수치·시작 유물은 characters.csv, 시작 덱·카드 풀은 cards.csv의 캐릭터 칸이 기준이다. 그림은 에셋에서 관리한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Neokteo/Character", fileName = "NewCharacter")]
    public sealed class CharacterDataSO : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        [Tooltip("시작 정신력(최대). 0이면 규칙의 StartSanity")]
        public int maxSanity;
        [Tooltip("시작 엽전. 음수면 규칙의 StartGold")]
        public int gold = -1;

        [Tooltip("이 캐릭터만의 시작 카드 (GameDatabase의 공용 시작 덱과 합친다). 같은 카드를 여러 장 넣으려면 여러 번 넣는다")]
        public CardDataSO[] starterDeck;
        [Tooltip("이 캐릭터만의 보상·상점 카드 (GameDatabase의 공용 보상 풀과 합친다)")]
        public CardDataSO[] cardPool;
        [Tooltip("런 시작 때 가진 유물 (다른 캐릭터의 보상에는 나오지 않는다)")]
        public RelicDataSO[] startRelics;

        [Header("그림 (시트에 없음, 에셋에서 관리)")]
        [Tooltip("기본 자세. 비우면 RunView의 그림, 그것도 없으면 도형 실루엣")]
        public Sprite art;
        public Sprite artAttack;
        public Sprite artCast;
        public Sprite artHit;
        [Tooltip("전투·캐릭터 고르기에 서는 모습 프리팹. 비우면 UiLibrary의 기본 주인공")]
        public Neokteo.Game.UI.DallaeFigure figurePrefab;

        public CharacterDef ToDef(RuleSet rules)
        {
            return new CharacterDef
            {
                Id = id,
                Name = string.IsNullOrEmpty(displayName) ? id : displayName,
                Description = description,
                MaxSanity = maxSanity,
                Gold = gold,
                StarterDeck = (starterDeck ?? new CardDataSO[0]).Where(c => c != null).Select(c => c.ToDef()).ToList(),
                CardPool = (cardPool ?? new CardDataSO[0]).Where(c => c != null).Select(c => c.ToDef()).ToList(),
                StartRelics = (startRelics ?? new RelicDataSO[0]).Where(r => r != null).Select(r => r.ToDef(rules)).ToList(),
            };
        }
    }
}
