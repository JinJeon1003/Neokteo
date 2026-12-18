namespace Neokteo.Core
{
    /// <summary>넋의 감정 상태: 그리움 / 두려움 / 원망</summary>
    public enum Emotion { Longing, Fear, Resentment }

    /// <summary>카드 종류: 말 / 부적 / 제물 / 공수 / 약속 / 저주</summary>
    public enum CardType { Word, Talisman, Offering, Oracle, Oath, Curse }

    /// <summary>카드 등급: 일반 / 고급 / 희귀. 보상·상점에서 나오는 비중과 값이 다르다.</summary>
    public enum CardGrade { Common, Uncommon, Rare }

    /// <summary>넋의 행동: 호소(정신력 피해) / 매달림(다음 턴 드로 감소) / 감정 변화</summary>
    public enum IntentType { Wail, Cling, Shift }
}
