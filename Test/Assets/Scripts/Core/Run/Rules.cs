using System;
using System.ComponentModel;

namespace Neokteo.Core
{
    /// <summary>
    /// 밸런스 수치 모음. 여기 적힌 값이 기본값이고, Game 쪽 RulesSO 에셋이 있으면 그 값으로 덮어쓴다.
    /// 런을 시작할 때 한 번 복사해서 쓰므로 런 도중에는 바뀌지 않는다 (시드 재현 유지).
    /// RunController.Rules / CombatEngine.Rules로 읽는다.
    /// </summary>
    [Serializable]
    public sealed class RuleSet
    {
        // ---- 전투 ----
        [Description("턴마다 뽑는 카드 수")] public int HandSize = 5;
        [Description("손패 최대 장수 (가득 차면 더 뽑지 않는다)")] public int MaxHandSize = 10;
        [Description("턴마다 받는 신력")] public int PowerPerTurn = 3;
        [Description("런 시작 정신력(최대)")] public int StartSanity = 30;
        [Description("감정이 맞을 때 한 감소 배율")] public double MatchMultiplier = 1.5;
        [Description("격앙 1단계당 호소 피해 증가")] public int AgitationAttackBonus = 2;
        [Description("격앙이 이 값에 닿으면 넋이 폭주한다 (다음 호소에 배율을 곱하고 격앙 0). 0이면 폭주 없음")] public int EnrageAt = 3;
        [Description("폭주한 넋의 호소 피해 배율")] public double EnrageMultiplier = 2.0;
        [Description("정신력이 최대의 이 % 이하이면 위기 (위기 유물 발동, 화면 가장자리 경고)")] public int LowSanityPercent = 30;
        [Description("무거운 짐 유물(턴마다 신력+)을 가지면 넋이 이 격앙으로 시작한다")] public int BurdenStartAgitation = 1;
        [Description("빚 1당 동티 증가량")] public int DongtiPerDebt = 10;
        [Description("공명 최대치 (감정이 맞으면 +1, 전투마다 0에서 시작)")] public int ResonanceMax = 10;
        [Description("감정이 어긋나면 줄어드는 공명")] public int ResonanceMissLoss = 1;
        [Description("폭주한 호소를 방어로 다 막으면 넋이 탈진하는 턴 수 (탈진: 행동하지 않고 받는 한 피해 배율). 0이면 탈진 없음")] public int StaggerTurns = 1;
        [Description("탈진한 넋이 받는 한 피해 배율")] public double StaggerDamageMultiplier = 2.0;
        [Description("한 번에 놓을 수 있는 지속 부적 수 (넘치면 턴 수가 있는 부적부터, 없으면 가장 오래된 부적이 사라진다)")] public int TalismanMax = 3;

        // ---- 지도 (바꾸면 지도 모양이 달라져 진행 중인 저장은 이어할 수 없다) ----
        [Description("[지도] 층 수. 마지막 층은 보스, 그 바로 앞 층은 모두 쉼터")] public int MapFloors = 8;
        [Description("[지도] 가로 칸 수")] public int MapLanes = 7;
        [Description("[지도] 아래에서 위로 그어 보는 길 수 (갈림길·합류가 생긴다)")] public int MapPaths = 6;
        [Description("점괘: 고를 수 있는 층 너머로 넋이 보이는 층 수")] public int MapRevealFloors = 2;

        // ---- 지도 칸 종류 확률 (합이 100이 아니어도 비율로 쓴다) ----
        [Description("[지도] 칸 비율: 전투")] public int NodeBattleWeight = 40;
        [Description("[지도] 칸 비율: 이벤트")] public int NodeEventWeight = 18;
        [Description("[지도] 칸 비율: 쉼터")] public int NodeRestWeight = 12;
        [Description("[지도] 칸 비율: 상점")] public int NodeShopWeight = 12;
        [Description("[지도] 칸 비율: 엘리트")] public int NodeEliteWeight = 18;
        [Description("[지도] 엘리트가 나올 수 있는 가장 낮은 층 번호 (0부터)")] public int EliteMinFloor = 2;

        // ---- 지도 구간 (위의 칸 비율은 중반 비율. 초반·후반은 아래 비율을 쓴다) ----
        [Description("[지도] 초반 구간 층 수 (첫 전투 층 바로 다음부터). 이 구간은 초반 칸 비율과 초반 넋을 쓴다")] public int MapEarlyFloors = 2;
        [Description("[지도] 후반 구간 층 수 (쉼터 층 바로 앞까지). 이 구간은 후반 칸 비율을 쓴다")] public int MapLateFloors = 2;
        [Description("[지도] 초반 칸 비율: 전투")] public int NodeEarlyBattleWeight = 50;
        [Description("[지도] 초반 칸 비율: 이벤트")] public int NodeEarlyEventWeight = 30;
        [Description("[지도] 초반 칸 비율: 쉼터")] public int NodeEarlyRestWeight = 5;
        [Description("[지도] 초반 칸 비율: 상점")] public int NodeEarlyShopWeight = 15;
        [Description("[지도] 초반 칸 비율: 엘리트")] public int NodeEarlyEliteWeight = 0;
        [Description("[지도] 후반 칸 비율: 전투")] public int NodeLateBattleWeight = 30;
        [Description("[지도] 후반 칸 비율: 이벤트")] public int NodeLateEventWeight = 15;
        [Description("[지도] 후반 칸 비율: 쉼터")] public int NodeLateRestWeight = 15;
        [Description("[지도] 후반 칸 비율: 상점")] public int NodeLateShopWeight = 10;
        [Description("[지도] 후반 칸 비율: 엘리트")] public int NodeLateEliteWeight = 30;
        [Description("[지도] 1이면 한 칸에서 갈라진 다음 칸들이 되도록 서로 다른 종류가 되게 한다")] public int MapForkVariety = 1;
        [Description("[지도] 1이면 이벤트·상점을 한 번도 지나지 않는 길이 없게 전투 칸을 이벤트로 바꾼다")] public int MapGuaranteeStop = 1;
        [Description("[지도] 초반 구간 뒤의 일반 전투 칸이 넋 묶음(groups.csv)이 될 확률(%). 0이면 하나씩만")] public int NodeGroupPercent = 20;

        // ---- 지도 모양 조건 (후보를 여러 장 만들어 가장 잘 맞춘 것을 쓴다) ----
        [Description("[지도] 모양 후보 수. 이만큼 만들어 아래 조건을 가장 잘 맞춘 모양을 쓴다 (1이면 첫 후보)")] public int MapCandidates = 16;
        [Description("[지도] 시작 층(0층) 칸 수. 0이면 길마다 무작위 (적어도 2곳). 길 수보다 많으면 길을 더 긋고, 가로 칸보다 많으면 그만큼만")] public int MapStartNodes = 0;
        [Description("[지도] 고르는 층(1층~쉼터 앞)의 층별 최소 칸 수")] public int MapFloorNodesMin = 2;
        [Description("[지도] 고르는 층의 층별 최대 칸 수")] public int MapFloorNodesMax = 5;
        [Description("[지도] 고를 것 없이 이어지는 칸 수의 최대 (0이면 제한 없음)")] public int MapMaxStraight = 3;
        [Description("[지도] 갈림길(한 칸에서 고르는 층으로 2갈래 이상) 최소 수")] public int MapForksMin = 3;
        [Description("[지도] 고르는 층의 가로 폭 사용 최소 % (층마다 가장 왼쪽~오른쪽 칸 폭 / 가로 칸 수의 평균)")] public int MapWidthMinPercent = 50;
        [Description("[지도] 고개: 모든 길이 모이는 층 번호 (0이면 없음, 1~쉼터 층 앞)")] public int MapChokeFloor = 0;
        [Description("[지도] 고개 층의 칸 수 (1~2)")] public int MapChokeWidth = 1;

        // ---- 런 ----
        [Description("전투 후 카드 보상 선택지 수")] public int RewardChoices = 3;
        [Description("다음 막이 있는 보스(1·2막)를 이긴 뒤 고르는 유물 선택지 수 (0이면 없음)")] public int BossRelicChoices = 3;
        [Description("카드 보상: 덱에 같은 계열 카드가 있으면 그 카드가 나올 비중 +%")] public int FamilyRewardBonusPercent = 50;
        [Description("카드 보상·상점 등급 비중 (일반 전투·이벤트): 일반")] public int RewardGradeWeightCommon = 60;
        [Description("카드 보상·상점 등급 비중 (일반 전투·이벤트): 고급")] public int RewardGradeWeightUncommon = 32;
        [Description("카드 보상·상점 등급 비중 (일반 전투·이벤트): 희귀")] public int RewardGradeWeightRare = 8;
        [Description("엘리트 카드 보상 등급 비중: 일반")] public int EliteGradeWeightCommon = 40;
        [Description("엘리트 카드 보상 등급 비중: 고급")] public int EliteGradeWeightUncommon = 45;
        [Description("엘리트 카드 보상 등급 비중: 희귀")] public int EliteGradeWeightRare = 15;
        [Description("엘리트 카드 보상에서 고급 이상으로 보장하는 장수")] public int EliteGuaranteedUncommon = 1;
        [Description("1·2막 보스 카드 보상의 최소 등급 (0 일반, 1 고급, 2 희귀. 그 등급 카드가 없으면 한 단계씩 내린다)")] public int BossRewardMinGrade = 2;
        [Description("쉼터: 최대 정신력의 몇 %를 회복할지")] public int RestHealPercent = 30;
        [Description("쉼터·상점: 굿으로 정화할 때 동티 감소량")] public int PurifyAmount = 20;
        [Description("동티 경고 단계가 시작되는 값")] public int DongtiWarningAt = 50;
        [Description("동티 예고 단계가 시작되는 값 (전투 시작 때 넋이 격앙된다)")] public int DongtiAlertAt = 80;
        [Description("동티 게이지 최대값 (닿으면 발동)")] public int DongtiMax = 100;
        [Description("동티 발동 시 정신력 피해")] public int DongtiTriggerSanityLoss = 10;
        [Description("동티 발동 후 게이지가 돌아가는 값")] public int DongtiResetTo = 50;

        // ---- 엽전·상점 ----
        [Description("런 시작 엽전")] public int StartGold = 50;
        [Description("일반 전투 엽전 최소")] public int GoldNormalMin = 10;
        [Description("일반 전투 엽전 최대")] public int GoldNormalMax = 20;
        [Description("넋 묶음 전투에서 더 받는 엽전")] public int GoldGroupBonus = 10;
        [Description("엘리트 전투 엽전 최소")] public int GoldEliteMin = 25;
        [Description("엘리트 전투 엽전 최대")] public int GoldEliteMax = 35;
        [Description("상점 카드 진열 수")] public int ShopCards = 3;
        [Description("상점 공용 카드 진열 수")] public int ShopCommonCards = 2;
        [Description("상점 유물 진열 수")] public int ShopRelics = 1;
        [Description("상점 카드 가격 (일반 등급)")] public int ShopCardPrice = 50;
        [Description("상점 카드 가격 (고급 등급)")] public int ShopCardPriceUncommon = 75;
        [Description("상점 카드 가격 (희귀 등급)")] public int ShopCardPriceRare = 120;
        [Description("상점 유물 가격")] public int ShopRelicPrice = 110;
        [Description("카드 제거 기본 가격")] public int ShopRemoveBase = 75;
        [Description("카드를 제거할 때마다 오르는 가격")] public int ShopRemoveStep = 25;
        [Description("상점 동티 정화(굿) 가격 (감소량은 PurifyAmount)")] public int ShopPurifyPrice = 60;

        // ---- 막 진행·연출 ----
        [Description("막 보스를 넘으면 최대 정신력의 몇 %를 회복할지")] public int ActClearHealPercent = 50;
        [Description("전투 뒤 푸른 불(엄마 혼의 도움)이 나타날 확률(%)")] public int BlueFireChance = 25;
        [Description("푸른 불이 회복시키는 정신력")] public int BlueFireHeal = 3;
        [Description("이벤트로 불을 밝히면 다음 전투 첫 턴 방어")] public int LitShrineWard = 6;
        [Description("뒷막 상차림을 차리면 최종전 첫 턴 방어")] public int LastTableWard = 8;
        [Description("약값 외상을 다음 상점에서 갚는 금액")] public int ShopOwedRepay = 50;
        [Description("부적 흥정으로 받는 부적 할인율(%)")] public int TalismanDiscountPercent = 30;

        /// <summary>칸 종류 확률을 하나의 수로 (저장 호환 검사용, 0이 나오지 않게)</summary>
        public int MapWeightKey
        {
            get
            {
                unchecked
                {
                    int h = NodeBattleWeight;
                    h = h * 31 + NodeEventWeight;
                    h = h * 31 + NodeRestWeight;
                    h = h * 31 + NodeShopWeight;
                    h = h * 31 + NodeEliteWeight;
                    h = h * 31 + EliteMinFloor;
                    h = h * 31 + MapEarlyFloors;
                    h = h * 31 + MapLateFloors;
                    h = h * 31 + NodeEarlyBattleWeight;
                    h = h * 31 + NodeEarlyEventWeight;
                    h = h * 31 + NodeEarlyRestWeight;
                    h = h * 31 + NodeEarlyShopWeight;
                    h = h * 31 + NodeEarlyEliteWeight;
                    h = h * 31 + NodeLateBattleWeight;
                    h = h * 31 + NodeLateEventWeight;
                    h = h * 31 + NodeLateRestWeight;
                    h = h * 31 + NodeLateShopWeight;
                    h = h * 31 + NodeLateEliteWeight;
                    h = h * 31 + MapForkVariety;
                    h = h * 31 + MapGuaranteeStop;
                    h = h * 31 + MapCandidates;
                    h = h * 31 + MapFloorNodesMin;
                    h = h * 31 + MapFloorNodesMax;
                    h = h * 31 + MapMaxStraight;
                    h = h * 31 + MapForksMin;
                    h = h * 31 + MapWidthMinPercent;
                    h = h * 31 + MapChokeFloor;
                    h = h * 31 + MapChokeWidth;
                    if (NodeGroupPercent != 0) h = h * 31 + NodeGroupPercent;
                    if (MapStartNodes != 0) h = h * 31 + MapStartNodes;   // 0(예전 방식)이면 예전 키와 같게
                    return h == 0 ? 1 : h;
                }
            }
        }

        public RuleSet Clone()
        {
            return (RuleSet)MemberwiseClone();
        }

        /// <summary>막의 지도 값(0이 아닌 칸)을 덮어쓴 복사본. 막에 따로 정한 값이 없으면 같은 값이다.</summary>
        public RuleSet ForAct(ActDef act)
        {
            var r = Clone();
            if (act == null) return r;
            if (act.MapFloors > 0) r.MapFloors = act.MapFloors;
            if (act.MapLanes > 0) r.MapLanes = act.MapLanes;
            if (act.MapPaths > 0) r.MapPaths = act.MapPaths;
            if (act.GroupPercent > 0) r.NodeGroupPercent = act.GroupPercent;
            r.Sanitize();   // 막 값도 같은 범위로 막는다
            return r;
        }

        /// <summary>게임이 깨지는 값만 막는다 (밸런스 판단은 하지 않는다). 고친 항목이 있으면 그 설명을 돌려준다.</summary>
        public string Sanitize()
        {
            var fixes = new System.Collections.Generic.List<string>();
            int Clamp(string name, int value, int min, int max)
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v != value) fixes.Add($"{name} {value}→{v}");
                return v;
            }

            HandSize = Clamp(nameof(HandSize), HandSize, 1, 12);
            MaxHandSize = Clamp(nameof(MaxHandSize), MaxHandSize, HandSize, 20);
            PowerPerTurn = Clamp(nameof(PowerPerTurn), PowerPerTurn, 0, 99);
            StartSanity = Clamp(nameof(StartSanity), StartSanity, 1, 999);
            if (MatchMultiplier < 0) { fixes.Add($"{nameof(MatchMultiplier)} {MatchMultiplier}→0"); MatchMultiplier = 0; }
            EnrageAt = Clamp(nameof(EnrageAt), EnrageAt, 0, 99);
            LowSanityPercent = Clamp(nameof(LowSanityPercent), LowSanityPercent, 0, 100);
            BurdenStartAgitation = Clamp(nameof(BurdenStartAgitation), BurdenStartAgitation, 0, 99);
            if (EnrageMultiplier < 1) { fixes.Add($"{nameof(EnrageMultiplier)} {EnrageMultiplier}→1"); EnrageMultiplier = 1; }
            MapFloors = Clamp(nameof(MapFloors), MapFloors, 4, 30);   // 첫 층 전투 + 쉼터 층 + 보스 + 최소 1층
            MapLanes = Clamp(nameof(MapLanes), MapLanes, 2, 15);
            MapPaths = Clamp(nameof(MapPaths), MapPaths, 2, 20);
            RewardChoices = Clamp(nameof(RewardChoices), RewardChoices, 0, 10);
            BossRelicChoices = Clamp(nameof(BossRelicChoices), BossRelicChoices, 0, 10);
            FamilyRewardBonusPercent = Clamp(nameof(FamilyRewardBonusPercent), FamilyRewardBonusPercent, 0, 1000);
            EliteGuaranteedUncommon = Clamp(nameof(EliteGuaranteedUncommon), EliteGuaranteedUncommon, 0, 10);
            if (StaggerDamageMultiplier < 1) { fixes.Add($"{nameof(StaggerDamageMultiplier)} {StaggerDamageMultiplier}→1"); StaggerDamageMultiplier = 1; }
            BossRewardMinGrade = Clamp(nameof(BossRewardMinGrade), BossRewardMinGrade, 0, (int)CardGrade.Rare);
            RewardGradeWeightCommon = Clamp(nameof(RewardGradeWeightCommon), RewardGradeWeightCommon, 0, 10000);
            RewardGradeWeightUncommon = Clamp(nameof(RewardGradeWeightUncommon), RewardGradeWeightUncommon, 0, 10000);
            RewardGradeWeightRare = Clamp(nameof(RewardGradeWeightRare), RewardGradeWeightRare, 0, 10000);
            EliteGradeWeightCommon = Clamp(nameof(EliteGradeWeightCommon), EliteGradeWeightCommon, 0, 10000);
            EliteGradeWeightUncommon = Clamp(nameof(EliteGradeWeightUncommon), EliteGradeWeightUncommon, 0, 10000);
            EliteGradeWeightRare = Clamp(nameof(EliteGradeWeightRare), EliteGradeWeightRare, 0, 10000);
            ResonanceMax = Clamp(nameof(ResonanceMax), ResonanceMax, 0, 99);
            ResonanceMissLoss = Clamp(nameof(ResonanceMissLoss), ResonanceMissLoss, 0, 99);
            StaggerTurns = Clamp(nameof(StaggerTurns), StaggerTurns, 0, 9);
            TalismanMax = Clamp(nameof(TalismanMax), TalismanMax, 0, 10);
            GoldNormalMax = Clamp(nameof(GoldNormalMax), GoldNormalMax, GoldNormalMin, int.MaxValue);
            GoldEliteMax = Clamp(nameof(GoldEliteMax), GoldEliteMax, GoldEliteMin, int.MaxValue);
            DongtiMax = Clamp(nameof(DongtiMax), DongtiMax, 2, 9999);
            DongtiAlertAt = Clamp(nameof(DongtiAlertAt), DongtiAlertAt, 1, DongtiMax);
            DongtiWarningAt = Clamp(nameof(DongtiWarningAt), DongtiWarningAt, 1, DongtiAlertAt);
            DongtiResetTo = Clamp(nameof(DongtiResetTo), DongtiResetTo, 0, DongtiMax - 1);
            BlueFireChance = Clamp(nameof(BlueFireChance), BlueFireChance, 0, 100);
            TalismanDiscountPercent = Clamp(nameof(TalismanDiscountPercent), TalismanDiscountPercent, 0, 100);
            NodeBattleWeight = Clamp(nameof(NodeBattleWeight), NodeBattleWeight, 0, 1000);
            NodeEventWeight = Clamp(nameof(NodeEventWeight), NodeEventWeight, 0, 1000);
            NodeRestWeight = Clamp(nameof(NodeRestWeight), NodeRestWeight, 0, 1000);
            NodeShopWeight = Clamp(nameof(NodeShopWeight), NodeShopWeight, 0, 1000);
            NodeEliteWeight = Clamp(nameof(NodeEliteWeight), NodeEliteWeight, 0, 1000);
            if (NodeBattleWeight + NodeEventWeight + NodeRestWeight + NodeShopWeight + NodeEliteWeight == 0)
            {
                fixes.Add("칸 종류 확률이 모두 0 → 전투 1");
                NodeBattleWeight = 1;
            }
            MapEarlyFloors = Clamp(nameof(MapEarlyFloors), MapEarlyFloors, 0, 30);
            MapLateFloors = Clamp(nameof(MapLateFloors), MapLateFloors, 0, 30);
            NodeEarlyBattleWeight = Clamp(nameof(NodeEarlyBattleWeight), NodeEarlyBattleWeight, 0, 1000);
            NodeEarlyEventWeight = Clamp(nameof(NodeEarlyEventWeight), NodeEarlyEventWeight, 0, 1000);
            NodeEarlyRestWeight = Clamp(nameof(NodeEarlyRestWeight), NodeEarlyRestWeight, 0, 1000);
            NodeEarlyShopWeight = Clamp(nameof(NodeEarlyShopWeight), NodeEarlyShopWeight, 0, 1000);
            NodeEarlyEliteWeight = Clamp(nameof(NodeEarlyEliteWeight), NodeEarlyEliteWeight, 0, 1000);
            NodeLateBattleWeight = Clamp(nameof(NodeLateBattleWeight), NodeLateBattleWeight, 0, 1000);
            NodeLateEventWeight = Clamp(nameof(NodeLateEventWeight), NodeLateEventWeight, 0, 1000);
            NodeLateRestWeight = Clamp(nameof(NodeLateRestWeight), NodeLateRestWeight, 0, 1000);
            NodeLateShopWeight = Clamp(nameof(NodeLateShopWeight), NodeLateShopWeight, 0, 1000);
            NodeLateEliteWeight = Clamp(nameof(NodeLateEliteWeight), NodeLateEliteWeight, 0, 1000);
            MapForkVariety = Clamp(nameof(MapForkVariety), MapForkVariety, 0, 1);
            MapGuaranteeStop = Clamp(nameof(MapGuaranteeStop), MapGuaranteeStop, 0, 1);
            NodeGroupPercent = Clamp(nameof(NodeGroupPercent), NodeGroupPercent, 0, 100);
            GoldGroupBonus = Clamp(nameof(GoldGroupBonus), GoldGroupBonus, 0, 9999);
            MapCandidates = Clamp(nameof(MapCandidates), MapCandidates, 1, 200);
            MapFloorNodesMin = Clamp(nameof(MapFloorNodesMin), MapFloorNodesMin, 1, 15);
            MapFloorNodesMax = Clamp(nameof(MapFloorNodesMax), MapFloorNodesMax, MapFloorNodesMin, 15);
            MapMaxStraight = Clamp(nameof(MapMaxStraight), MapMaxStraight, 0, 30);
            MapForksMin = Clamp(nameof(MapForksMin), MapForksMin, 0, 100);
            MapWidthMinPercent = Clamp(nameof(MapWidthMinPercent), MapWidthMinPercent, 0, 100);
            MapChokeFloor = Clamp(nameof(MapChokeFloor), MapChokeFloor, 0, 30);
            MapChokeWidth = Clamp(nameof(MapChokeWidth), MapChokeWidth, 1, 2);
            MapStartNodes = Clamp(nameof(MapStartNodes), MapStartNodes, 0, 15);
            return fixes.Count > 0 ? string.Join(", ", fixes) : null;
        }
    }
}
