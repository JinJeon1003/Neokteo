# 동티 · 유물 · 보상

[← 홈](Home.md)

## 동티

**파일**: [DongtiGauge.cs](../../Test/Assets/Scripts/Core/Run/DongtiGauge.cs#L11) (Core)

런 단위 재앙 게이지예요. 전투 규칙과 떨어져 있고 `RunController.Dongti`가 들고 있어요.

```mermaid
flowchart LR
    D["약속 카드의 빚"] -->|"빚 1당 DongtiPerDebt(10)<br/>− 유물 DebtDongti"| G["동티 게이지 (0~100)"]
    E["이벤트 효과 Dongti ±"] --> G
    P["정화: 쉼터 · 상점 (−PurifyAmount)"] --> G
    G -->|"50 이상"| W["경고 (화면 표시)"]
    G -->|"80 이상"| A["예고: 전투 시작 때 넋 격앙 +1"]
    G -->|"100"| T["발동: 정신력 −10, 50으로"]
```

- 단계(`DongtiStage`)가 바뀌면 `OnStageChanged`가 나가요 (화면 로그).
- **발동은 즉시 일어나지 않아요.** 전투를 이긴 뒤나 이벤트 선택 뒤에 [`SettleDongti`](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L225)가 정산해요. 그래서 전투 중에 100이 돼도 그 전투는 끝까지 해요.
- 정산으로 정신력이 0이 되면 런이 끝나요.
- **마지막 막 보스를 이기면 정산하지 않고 바로 완주**예요.

## 유물

**파일**: [RelicDefs.cs](../../Test/Assets/Scripts/Core/Data/RelicDefs.cs#L6)

| 종류 | 효과 | 처리하는 곳 |
|---|---|---|
| `MaxSanity` | 최대 정신력 +N (얻을 때 같은 만큼 회복) | `RunController.AddRelic` |
| `StartWard` / `StartPower` | 전투 첫 턴 방어 / 신력 | `StartCombat` → `CombatEngine.Begin` |
| `DebtDongtiReduction` | 빚 1당 동티 −N | `StartCombat`의 빚 처리 |
| `GoldPercent` | 전투 엽전 +N% | `AddGold` |
| `MatchWard` | 감정을 맞출 때마다 방어 +N | [`JudgeEmotion`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L148) |
| `MissGuard` | 전투마다 처음 N번 어긋나도 격앙 안 오름 | [`JudgeEmotion`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L148) |
| `LowSanityDamage` | 위기(정신력 `LowSanityPercent`% 이하)일 때 카드 한 피해 +N | [`DealCardDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L188) |
| `AppeaseDiscount` | 공양 비용 −N | `CombatEngine.AppeaseCost` |
| `TurnPowerBurden` | 턴마다 신력 +N, 대신 넋이 격앙으로 시작 | `PowerPerTurn`, `StartCombat` |

- 유물이 하는 일도 카드와 같은 [`Ability`](CardEffects.md) 목록(`RelicDef.Abilities`)이에요. 두 갈래예요.
  - **발동형** (`Gain` + `Trigger`): `FightStart`(전투 시작) · `TurnStart`(턴마다) · `EmotionMatched`(감정 맞을 때)에 방어·신력·격앙을 줘요.
  - **보정형** (`Modify` + `ModifierKind`): 최대 정신력·엽전·빚 동티·공양 비용·격앙 막기·위기 피해. 일어나는 일이 아니라 계산할 때 읽어요.
- 시트의 `효과`·`수치` 칸은 `RelicPresets.Build`가 `Ability`로 바꿔요. 무거운 짐은 효과 둘(턴마다 신력, 전투 시작 격앙)이 돼요.
- 값은 `RelicDef.Sum(…)`으로 읽고, 같은 효과는 유물끼리 더해져요.
- 전투 발동형은 `CombatEngine.Relics`로 넘어가고, 발동할 때 `RelicTriggered` 이벤트(유물 이름)가 나가요. 화면은 위 상태 줄의 유물 칩을 반짝여요.
- **얻는 곳**: 엘리트 승리, 이벤트 전투(`StartCombat` Amount 1), 1·2막 보스 뒤 `BossRelicChoices`개 중 하나, 상점, 이벤트 `GainRelic`.
- `EventOnly` 유물은 이벤트로만 얻어요 (상점·엘리트·보스 후보에서 빠짐).
- 새 효과는 `RelicPreset` **끝에** 더하고 `RelicPresets.Build`와 `DataSheets.cs`의 효과 이름 표(`RelicWords`)도 늘려요. 새 `AbilityTrigger`·`ModifierKind`는 엔진이나 `RunController`에서 읽는 자리도 만들어요. 중간에 넣으면 에셋에 저장된 번호가 밀려요.

## 카드 보상

**파일**: [RunController.Reward.cs](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L16) `BeginReward`

보상 `RewardChoices`(3)장은 한 장씩 이렇게 골라요.

```mermaid
flowchart TD
    A["후보 = 보상 풀 (이미 뽑은 카드 제외)"] --> B["최소 등급 이상만 남김<br/>없으면 한 단계씩 내림"]
    B --> C{"남은 후보의<br/>등급이 2종 이상?"}
    C -- 예 --> D["등급 비중으로 등급 굴림"]
    C -- 아니오 --> E["그대로"]
    D --> F["그 등급 카드 중 하나<br/>(덱에 같은 계열이 있으면 +50% 비중)"]
    E --> F
```

- [`PickGradedIndex`](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L90) → [`PickRewardIndex`](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L125)

| 상황 | 등급 비중 | 최소 등급 |
|---|---|---|
| 일반 전투·이벤트·상점 | `RewardGradeWeight*` (60/32/8) | 없음 |
| 엘리트 | `EliteGradeWeight*` (40/45/15) | 처음 `EliteGuaranteedUncommon`장은 고급 이상 |
| 1·2막 보스 | — | `BossRewardMinGrade` (희귀) |
| 이벤트 보상 열기 | 보통 | 효과의 Amount |
| 이벤트 공용 고르기 (`PickCommonCard`) | 보통 | 공용 카드만. 지금은 "누가 차려 둔 제사상"의 카드 보상 |
| 이벤트 계열 고르기 | 보통 | 그 계열 카드만 ([`BeginFamilyReward`](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L36)) |

- 후보의 등급이 하나뿐이거나 계열 보너스를 받을 카드가 없으면, 예전처럼 `rng.Next(개수)` 한 번으로 골라요. 그래서 등급·계열이 없는 데이터에서는 같은 시드의 결과가 예전과 같아요.
- 상점 카드도 같은 함수로 고르고, 값은 등급별이에요.

## 엽전

- 일반 전투 `GoldNormalMin~Max`, 엘리트 `GoldEliteMin~Max`, 유물 `GoldPercent` 반영. 넋 묶음 칸은 일반 전투 값에 `GoldGroupBonus`를 더해요.
- 쓰는 곳: 상점 카드·유물·제거·정화, 이벤트 선택지의 `GoldCost`.
