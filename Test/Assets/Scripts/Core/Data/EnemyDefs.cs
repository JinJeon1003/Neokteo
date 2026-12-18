namespace Neokteo.Core
{
    /// <summary>넋의 행동 예고 한 칸</summary>
    public sealed class IntentDef
    {
        public IntentType Type;
        public int Value;
        public Emotion? NewEmotion;      // Shift 전용
        public int BlockCost;            // 호소 전용: 0보다 크면 정신력을 이만큼 치르고 이 호소를 막을 수 있음 (공양)
    }

    /// <summary>쌓이는 기믹 (길 잃음, 한 쌓임, 곡 소리 등)</summary>
    public sealed class StackTraitDef
    {
        public string Name;
        public int GainPerTurn;          // 넋의 행동이 끝날 때마다 +N
        public int GainOnDamage;         // 호소가 정신력에 피해를 줄 때마다 +N (방어로 다 막으면 안 쌓임)
        public int DamagePerStack;       // 쌓인 수 1당 호소 피해 +N
        public int Threshold;            // 0이면 폭발 없음. 이 수에 닿으면 폭발하고 0으로 돌아감
        public int BurstDamage;          // 폭발 피해 (방어로 막을 수 있음)
    }

    /// <summary>소환 기믹 (도깨비불, 물귀신, 군집 전투 등)</summary>
    public sealed class SummonTraitDef
    {
        public string MinionName;
        public int MinionHan;            // 소환수 한 마리의 한
        public int MinionDamage;         // 소환수 한 마리가 매 턴 주는 정신력 피해
        public int InitialMinions;       // 전투 시작 때 이미 있는 수
        public int SummonEvery;          // N턴마다 소환 (0이면 추가 소환 없음)
        public int SummonCount;          // 한 번에 소환하는 수
        public int MaxMinions;           // 동시에 존재할 수 있는 최대 수
        public int ExposedTurns;         // 소환수를 모두 처치하면 본체가 약점을 드러내는 턴 수 (0이면 없음)
        public int ExposedPercent;       // 약점 노출 중 받는 피해 비율 (%, 예: 200)
    }

    /// <summary>넋(적) 정의</summary>
    public sealed class EnemyDef
    {
        public string Id;
        public string Name;
        public int MaxHan;
        public Emotion StartEmotion;
        public IntentDef[] Pattern;      // 순서대로 반복
        public bool Early;               // 초반 넋: 지도의 첫 층·초반 구간 전투에만 나온다 (일반 넋 전용)

        // ---- 기믹 ----
        public StackTraitDef Stack;      // 쌓이는 기믹 (없으면 null)
        public SummonTraitDef Summon;    // 소환 기믹 (없으면 null)
        public int WardPerTurn;          // 넋이 매 턴 쌓는 방어 (카드 피해를 먼저 막아 줌)
        public int AllyWardPerTurn;      // 매 턴 시작에 플레이어가 얻는 방어 (엄마 혼의 도움)
        public string AllyWardBonusFlag; // 이 플래그가 있으면 도움이 더 커짐
        public int AllyWardBonus;

        // ---- 연출·스토리 ----
        public string[] IntroLines;      // 전투 시작 때 나오는 대사 (여러 줄 가능, "달래: ..." 처럼 화자를 적는다)
        public string[] HalfLines;       // 한이 절반 아래로 내려갔을 때
        public string[] OutroLines;      // 한이 풀렸을 때
        public string[] AltFlags;        // 이 중 하나라도 플래그가 있으면 아래 Alt 대사를 대신 쓴다 (복선 반영)
        public string[] AltIntroLines;
        public string[] AltHalfLines;
        public string SetFlagOnVictory;  // 이기면 이 플래그를 기록 (복선용)
        public EnemyDef NextPhase;       // 한이 풀린 뒤 이어지는 다음 단계 (2단계 보스)
    }
}
