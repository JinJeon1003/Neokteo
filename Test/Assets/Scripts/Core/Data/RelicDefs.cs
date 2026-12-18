namespace Neokteo.Core
{
    /// <summary>유물 효과 종류</summary>
    public enum RelicEffectType
    {
        MaxSanity,            // 최대 정신력 +Amount (얻는 즉시 같은 만큼 회복)
        StartWard,            // 전투 첫 턴 방어 +Amount
        StartPower,           // 전투 첫 턴 신력 +Amount
        DebtDongtiReduction,  // 빚 1당 동티 증가량 -Amount
        GoldPercent,          // 전투 골드 보상 +Amount%

        // ---- 전투 중에 발동 ----
        MatchWard,            // 감정을 맞출 때마다 방어 +Amount
        MissGuard,            // 전투마다 처음 Amount번은 감정이 어긋나도 격앙이 오르지 않는다
        LowSanityDamage,      // 정신력이 위기(RuleSet.LowSanityPercent 이하)일 때 카드의 한 피해 +Amount
        OfferingDiscount,     // 공양 비용 -Amount (0 아래로는 안 내려감)
        TurnPowerBurden       // 턴마다 신력 +Amount, 대신 넋이 격앙 RuleSet.BurdenStartAgitation으로 시작한다
    }

    public sealed class RelicDef
    {
        public string Id;
        public string Name;
        public string Description;
        public RelicEffectType Effect;
        public int Amount;
        public bool EventOnly;       // true면 상점·엘리트 보상에는 나오지 않고 이벤트로만 얻음
    }
}
