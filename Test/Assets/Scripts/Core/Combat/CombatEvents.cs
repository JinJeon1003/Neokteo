namespace Neokteo.Core
{
    /// <summary>전투에서 일어난 일의 종류. 화면은 이 목록을 차례로 재생해 연출한다 (상태 비교로 짐작하지 않는다).</summary>
    public enum CombatEventType
    {
        TurnStarted,        // Remaining = 턴 번호
        CardPlayed,         // Card, HandIndex (낸 순간의 손패 자리)
        EmotionMatched,     // 감정이 맞았다 (이어지는 피해가 배율을 받는다)
        EmotionMissed,      // 감정이 어긋났다. Remaining = 격앙
        EnemyEnraged,       // 격앙이 차서 넋이 폭주한다 (다음 호소가 강해짐). Remaining = 격앙
        EnemyCalmed,        // 폭주한 호소를 쏟고 격앙이 0으로 가라앉았다
        RelicTriggered,     // 유물이 발동했다. Text = 유물 이름
        EnemyDamaged,       // Amount = 깎인 한, Absorbed = 넋의 방어가 막은 양, Remaining / Max = 남은 한. Source가 Status면 턴피해
        MinionDamaged,      // Amount, Remaining = 맞은 소환수의 남은 한 (0이면 사라짐), Index = 소환수 자리
        WardGained,         // Amount (카드·유물·푸른 불)
        PowerGained,        // Amount
        CardsDrawn,         // Amount
        HandFull,           // 손패가 가득 차서 더 뽑지 못했다. Amount = 최대 장수
        SanityPaid,         // Amount (카드 대가·공양), Remaining / Max = 남은 정신력
        DebtGained,         // Amount
        StacksChanged,      // Amount = 변화량(+/-), Remaining = 지금 쌓임
        EnemyTurn,          // 넋(과 소환수)의 차례가 시작된다
        IntentAppeased,      // 공양으로 강한 호소를 막았다
        PlayerHit,          // Amount = 방어 전 피해, Absorbed = 방어로 막은 양, Remaining / Max = 남은 정신력, Source (Status면 EnemyIndex = -1)
        EnemyEmotionShifted,// Emotion = 새 감정
        EnemyWardGained,    // Amount, Remaining = 넋의 방어
        MinionsSummoned,    // Amount = 나타난 수, Remaining = 지금 수
        EnemyPhaseChanged,  // 한이 다 풀렸지만 다음 모습으로 이어진다. Text = 새 이름
        EnemyDefeated,      // 넋 하나의 한이 다 풀렸다. Remaining = 남은 넋 수 (0이면 승리)
        PlayerDefeated,     // 패배
        Speech,             // Line = 대사
        ResonanceChanged,   // Amount = 변화량(+/-), Remaining = 지금 공명
        AgitationChanged,   // 카드 효과로 격앙이 바뀌었다. Amount = 변화량, Remaining = 지금 격앙
        EnemyStaggered,     // 넋이 탈진했다. Remaining = 남은 턴
        EnemyRecovered,     // 넋의 탈진이 풀렸다
        EnemyIdle,          // 탈진한 넋이 이번 차례에 아무것도 하지 않았다
        TalismanPlaced,     // Text = 부적 이름, Index = 자리, Remaining = 놓인 수
        TalismanTriggered,  // Text = 부적 이름, Index = 자리, Amount = 효과량
        TalismanExpired,    // Text = 부적 이름, Index = 사라진 자리, Remaining = 남은 수
        StatusApplied,      // 버프·디버프가 붙었다 (매달림도 손패감소로 여기에). Status = 종류, Amount, Remaining = 턴 수(0이면 전투 내내), EnemyIndex = 붙은 넋 (주인공이면 -1)
        EnemyActing,        // 넋 하나가 행동을 시작한다. 다음 EnemyActing·EnemyIdle까지가 그 넋의 차례다 (탈진한 넋은 대신 EnemyIdle)
    }

    /// <summary>피해의 출처 (Status: 턴피해 디버프)</summary>
    public enum HitSource { Enemy, Minion, Stack, Status }

    /// <summary>전투 이벤트 하나. 종류에 따라 쓰는 칸이 다르다 (CombatEventType 주석 참고).</summary>
    public sealed class CombatEvent
    {
        public CombatEventType Type;
        public CardDef Card;
        public int HandIndex = -1;
        public int Index;
        public int EnemyIndex = -1;   // 어느 넋의 일인가 (EnemyUnit.Index). 넋과 상관없는 일이면 -1. CardPlayed: 카드가 향한 넋, PlayerHit: 친 넋
        public int Amount;
        public int Absorbed;
        public int Before;      // 일어나기 전 값 (EnemyDamaged·MinionDamaged: 한, PlayerHit: 정신력). 넘치는 피해가 있어도 막대를 바르게 되돌린다
        public int Remaining;
        public int Max;
        public HitSource Source;
        public Emotion Emotion;
        public StatusKind Status;
        public string Text;
        public DialogueLine Line;

        /// <summary>디버그 표시용</summary>
        public override string ToString() { return $"{Type} {Amount}/{Absorbed} → {Remaining}"; }
    }

    /// <summary>
    /// 대사 한 줄. 데이터에는 "화자: 대사"로 적는다. 화자가 없으면 서술이다.
    /// (나중에 Ink를 들이면 Ink 태그에서 화자를 채운다)
    /// </summary>
    public sealed class DialogueLine
    {
        public string Speaker;
        public string Text;

        /// <summary>"화자: 대사"를 나눈다. 화자 칸이 너무 길거나 "["로 시작하면 화자 없는 서술로 본다.</summary>
        public static DialogueLine Parse(string raw)
        {
            raw = raw ?? "";
            int i = raw.IndexOf(": ", System.StringComparison.Ordinal);
            if (i > 0 && i <= 12 && !raw.StartsWith("["))
                return new DialogueLine { Speaker = raw.Substring(0, i).Trim(), Text = raw.Substring(i + 2).Trim() };
            return new DialogueLine { Speaker = null, Text = raw.Trim() };
        }

        /// <summary>화자가 있는 대사인가 (없으면 서술)</summary>
        public bool HasSpeaker => !string.IsNullOrEmpty(Speaker);

        /// <summary>데이터에 적는 "화자: 대사" 꼴로 되돌린다</summary>
        public override string ToString() { return HasSpeaker ? $"{Speaker}: {Text}" : Text; }
    }
}
