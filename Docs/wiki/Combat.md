# 전투

[← 홈](Home.md)

> 전투 코드를 처음 본다면 [전투 코드 흐름](CombatFlow.md)부터 읽어요.

**파일**: [CombatEngine.cs](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs), [Deck.cs](../../Test/Assets/Scripts/Core/Combat/Deck.cs), [CombatEvents.cs](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs) (Core)

`CombatEngine` 하나가 전투 하나예요. `RunController.StartCombat`이 덱·넋·정신력·유물·규칙을 넣어 만들고, 입력은 세 가지뿐이에요.

| 입력 | 하는 일 |
|---|---|
| `PlayCard(handIndex, 넋)` | 고른 넋에게 카드 한 장 내기 (`CanPlay`·`CanTarget`이 true일 때만) |
| `Appease(넋)` | 공양: 정신력을 치르고 고른 넋의 이번 강한 호소를 막기 |
| `EndTurn()` | 남은 넋이 차례로 행동하고 다음 내 턴 시작 |

코드는 partial 파일 다섯 개예요 (클래스는 모두 `CombatEngine`).

| 파일 | 맡은 일 |
|---|---|
| [`CombatEngine.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs) | 상태, 턴 흐름, 유물·대사·이벤트 도우미 |
| [`CombatEngine.PlayCard.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs) | 카드 사용의 단계와 내 피해 |
| [`CombatEngine.Enemy.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs) | 넋의 행동과 넋의 피해, 공양 |
| [`CombatEngine.States.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs) | 공명·격앙·폭주·탈진·버프/디버프·지속 부적 |
| [`CombatEngine.Gimmicks.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs) | 쌓임·소환수·단계 전환 |

상태는 전투에 선 쪽마다 클래스로 나뉘어 있어요. 규칙은 모두 엔진에 있고, 값도 엔진만 바꿔요.

| 클래스 | 가진 것 |
|---|---|
| [`CombatUnit`](../../Test/Assets/Scripts/Core/Combat/CombatUnit.cs#L10) | 공통 부모: 이름, 체력(`Hp`·`MaxHp`), 방어, 버프·디버프 목록, 피해 받기(`TakeDamage`) |
| [`PlayerUnit`](../../Test/Assets/Scripts/Core/Combat/PlayerUnit.cs#L9) | 주인공: 정신력·신력·공명·부적·위기 여부 (`Combat.Player`) |
| [`EnemyUnit`](../../Test/Assets/Scripts/Core/Combat/EnemyUnit.cs#L10) | 넋: 한·감정·격앙·탈진·기믹·예고 (`Combat.Enemies`) |

정신력(`Sanity`)과 한(`Han`)은 둘 다 공통 체력 `Hp`를 가리키는 이름이에요. 값은 하나예요.

상속은 이 한 단계뿐이에요. 보스·엘리트 같은 넋의 종류는 `EnemyDef`의 기능 칸으로 나눠요.

넋 하나의 상태(한·감정·방어·격앙·탈진·쌓임·소환수·예고)는 [`EnemyUnit`](../../Test/Assets/Scripts/Core/Combat/EnemyUnit.cs#L10)에 있어요. 엔진은 `Enemies` 목록을 갖고, 넋을 바꾸는 함수는 모두 `EnemyUnit`을 받아요.

- 규칙은 넋 **셋까지**(`MaxEnemies`) 돼요. 화면도 셋까지 그려요 ([화면](Screen.md)). 지도의 일반 전투 칸 일부에 넋 묶음이 나와요 ([지도](Map.md)). 이벤트 전투는 아직 **하나만** 나와요. 치트 창의 "넋 2명/3명과 싸우기"로 바로 시험할 수도 있어요.
- 대상을 비우면 [`Target`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L43), 곧 남은 넋 중 가장 왼쪽으로 가요.
- 한·감정·격앙·예고는 엔진이 아니라 `EnemyUnit`에서 읽어요. 엔진에 넋 하나만 보는 속성은 없어요.
- 정신력·내 방어·신력·공명·부적은 넋과 상관없이 `Player`(`PlayerUnit`)에 하나씩 있어요. 덱·턴·빚과 턴마다 받는 신력(`PowerPerTurn`)은 엔진에 있어요.

### 넋이 여럿일 때

| 규칙 | 내용 |
|---|---|
| 넋마다 따로 | 한, 감정, 격앙·폭주, 탈진, 버프·디버프, 쌓임, 소환수, 예고 |
| 함께 | 내 방어. 왼쪽 넋의 공격부터 차례로 깎여요 |
| 공명 | 하나뿐이고, 고른 넋과 감정이 맞는지로 오르내려요 |
| 공양 | 고른 넋의 호소만 막아요 |
| 지속 부적 | 턴마다 한 풀기는 `Target`에게, 호소 줄이기는 모든 넋의 호소에 |
| 시작 격앙 | 동티·무거운 짐으로 받는 격앙은 모든 넋이 똑같이 받아요 |
| 승리 | 넋이 모두 떠나야(`Down`) 이겨요. 떠난 넋은 `Enemies`에 자리만 남고, 행동하지 않고 고를 수 없어요 |

화면과 봇은 엔진 대신 `RunController`의 `PlayCard`·`EndTurn`·`Appease`를 불러요. 그 안에서 `Sync()`가 전투 종료를 런에 반영해요 ([런 진행](Run.md#전투-시작과-끝)).

## 한 턴의 순서

```mermaid
flowchart TD
    S["StartTurn<br/>신력 = PowerPerTurn<br/>HandSize − 손패감소(매달림) 만큼 뽑기<br/>엄마의 도움 방어<br/>턴방어<br/>부적 발동 (방어·한)"] --> P["내 턴: PlayCard · Appease"]
    P --> E["EndTurn<br/>손패 버리기, 모든 넋의 방어 0<br/>내 턴피해"]
    E --> X{"EnemyAct (왼쪽 넋부터)<br/>넋이 탈진?"}
    X -- 예 --> I["아무것도 안 함<br/>탈진 턴 −1"]
    X -- 아니오 --> A["ExecuteIntent<br/>넋 카드의 효과를 차례로<br/>호소 · 감정 변화 · 버프·디버프"]
    I --> M["소환수 공격"]
    A --> M
    M --> T["쌓임 (+턴당, 한계면 폭발)"]
    T --> U["소환 (주기마다)"]
    U --> W["넋의 방어 쌓기<br/>약점 노출 −1<br/>다음 행동으로<br/>넋의 턴피해"]
    W -- 다음 넋 --> X
    W -- 모두 끝 --> N["부적 남은 턴 −1<br/>내 방어 0, Turn+1"]
    N --> S
```

- [`StartTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L148), [`EndTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L177), [`EnemyAct`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L201), [`ExecuteIntent`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L98)
- 각 단계 뒤에 정신력이 0이면 바로 `Defeat`로 끝나요 ([`CheckDefeat`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L168)).
- **방어는 넋의 차례가 끝나면 0**이 돼요. 그다음 내 턴 시작에 엄마의 도움·부적 방어가 새로 붙어요.
- 넋의 행동은 `Pattern`의 [넋 카드](Enemies.md#넋-카드와-행동-패턴)를 순서대로 반복해요 (`EnemyUnit.CurrentIntent`, 넘기는 것은 `NextIntent`). 섞는 넋은 [섞기](Enemies.md#섞기) 규칙을 따라요. 탈진으로 건너뛴 행동도 지나가요.

## 카드 한 장을 내면

[`PlayCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L23)

모든 카드가 같은 단계를 같은 순서로 거쳐요. 단계마다 함수가 하나씩 있어요.

| 순서 | 함수 | 하는 일 |
|---|---|---|
| 1 | [`PayCost`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L133) | 신력·정신력 대가를 치르고 손패에서 버림(또는 소멸) 더미로. `CardPlayed` 이벤트 |
| 2 | [`CardPlayState`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L51) | **낸 순간의 값**을 기억: 감정이 맞는지, 공명·격앙·부적 수·폭주·탈진·위기 |
| 3 | [`JudgeEmotion`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L148) | 감정 상성 (카드에 감정이 있을 때만) |
| 4 | [`DealCardDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L188) | 한 피해 = 공격(`Attack`)의 합 → 맞으면 ×1.5 → 위기 유물 보너스 → 주는피해·받는피해 ([`HanFor`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L207)) → `DealHanDamage` |
| 5 | [`GainFromCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L252) | 방어 → 신력 → 뽑기 |
| 6 | [`ApplyStateAbilities`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L10) | 공명·격앙·폭주시키기·감정 바꾸기·탈진시키기·부적·버프/디버프. 조건을 보고 하나씩 `ExecuteAbility`로 넘겨요 |
| 7 | [`ReduceEnemyStacks`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L111), [`TakeDebt`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L278) | 쌓임 풀기, 빚 (`OnDebtGained` → 런이 동티를 올림) |
| 8 | [`AfterHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L337) | 한이 처음 절반 아래면 절반 대사, 0이면 [`ResolveEnemyDown`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L33) |

- **비례·조건은 2번의 값으로 계산해요.** 예: 공명 3에서 감정이 맞는 `공명당한2` 카드를 내면, 공명이 4가 되기 **전** 값 3으로 계산해요. 위기(`LowSanity`)는 정신력 대가를 치른 **뒤** 값으로 봐요.
- **감정이 맞으면**: 한 피해 ×`MatchMultiplier`(1.5, 올림), 유물(`EmotionMatched`) 방어, 공명 +1.
- **어긋나면**: 공명 −`ResonanceMissLoss`, 격앙 +1. 격앙이 `EnrageAt`(3)에 닿으면 폭주. 유물 `MissGuard`가 남아 있으면 격앙을 막아 줘요.
- 한이 0이 돼도 5~7번은 그대로 하고, 승리와 단계 전환은 마지막 8번에서 정해요.

### 달래와 넋이 함께 쓰는 효과

상태를 바꾸는 효과는 누가 쓰든 [`ExecuteAbility`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L24)(효과, 쓴 쪽, 받는 넋) 하나가 처리해요. 달래의 카드는 `ApplyStateAbilities`가, 넋의 카드는 `ExecuteIntent`가 불러요.

- 받는 넋은 달래의 카드면 고른 넋, 넋의 카드면 그 넋 자신이에요.
- 맡지 않는 효과면 `false`를 돌려줘요. 넋의 카드에서 `false`가 나오면 경고(`CoreLog.Warn`)를 남기고 건너뛰어요.
- 공격은 달래와 넋의 계산이 달라서 따로 처리해요 (`DealCardDamage`, `ExecuteEnemyAttack`). 카드의 방어·신력·뽑기·빚·쌓임 풀기도 순서를 지키려고 각 단계에 남아 있어요.
- 감정을 바꿀 때 넋이 이미 그 감정이면 기록도 이벤트도 없어요.
- 넋이 시트에서 쓸 수 있는 효과는 호소·연타·감정 바꾸기·버프/디버프뿐이에요 (`AbilityText.EnemyCanUse`).

### 한 피해가 들어가는 순서

[`DealHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L289)

1. 소환수가 있으면 **첫 소환수가 다 받아요** (본체는 안 깎여요). 모두 사라지면 약점 노출.
2. 약점 노출 중이면 ×`ExposedPercent`%.
3. 탈진 중이면 ×`StaggerDamageMultiplier`(2, 올림). 2·3번은 [`Amplified`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L329)가 곱해요.
4. [`TakeDamage`](../../Test/Assets/Scripts/Core/Combat/CombatUnit.cs#L27)가 넋의 방어로 먼저 막고, 나머지로 한을 깎아요. `EnemyDamaged` 이벤트.

## 넋의 호소

[`EnemyHitDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L33)

```
한 대 = 패턴 값 + 격앙 × AgitationAttackBonus(2) + 쌓임 × 쌓임당 피해
폭주 중이면 × EnrageMultiplier(2), 올림
그 뒤 넋의 주는피해와 내 받는피해를 더함 (부적의 '호소 −N'은 받는피해 −N이라 여기 들어 있음)
```

[`HitPlayer`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L159)가 [`TakeDamage`](../../Test/Assets/Scripts/Core/Combat/CombatUnit.cs#L27)를 불러, 내 방어가 먼저 막고 나머지가 정신력을 깎아요.

## 체력을 깎는 곳

넋이 받는 한 피해(카드·부적), 넋 쪽에서 오는 피해(호소·소환수·쌓임 폭발), 양쪽의 턴피해는 모두 `CombatUnit.TakeDamage(피해, ignoreWard)` 하나로 체력을 깎아요. 턴피해만 `ignoreWard`로 방어를 건너뛰어요.

- `TakeDamage`가 하는 일: 방어로 막기, 체력 깎기(0에서 멈춤), 결과(`DamageResult`: 받기 전 체력·막은 양·뚫은 양) 돌려주기.
- 부르는 쪽(엔진)이 하는 일: 배율과 버프 계산, 기록과 `CombatEvent`, 쓰러짐 판정.
- 카드의 정신력 대가와 공양은 피해가 아니라 **대가**라서 `TakeDamage`를 거치지 않아요.
- 소환수는 `CombatUnit`이 아니라서 체력을 따로 깎아요.

## 연타

카드 효과 `연타N`(넋은 `W4x3`이나 `호소4 연타3`)은 그 카드의 공격을 N번 때려요. 한 대마다 `EnemyDamaged`·`MinionDamaged`·`PlayerHit` 이벤트가 나가요.

| 상황 | 규칙 |
|---|---|
| 감정 판정, 공명·격앙 | 카드 한 장에 한 번 |
| 감정 배율, 주는피해·받는피해, 위기 유물 | 한 대마다 (배율의 올림도 한 대마다) |
| 방어 | 한 대씩 깎아요 |
| 소환수 | 한 대에 하나씩. 다 사라지면 남은 대는 약점이 드러난 본체로 |
| `전체`와 함께 | 맞는 넋마다 N번 |
| 한이나 정신력이 0이 되면 | 남은 대는 멈춰요 |
| 넋의 격앙·쌓임 보너스 | 첫 대에만 |
| 폭주 ×2, 부적 `호소-N` | 한 대마다 |
| 탈진, `GainOnDamage` 쌓임 | 연타를 통틀어 한 번 (탈진은 모두 막았을 때만) |

예상 값(`CardDamage`, `EnemyAttackDamage`, `IncomingSanityLoss`)은 모두 더한 값이에요.

**카드를 만들 때의 기준** (코드로 막지는 않아요)
- 달래는 2번까지, 희귀나 조건부만 3번. `주는피해` 버프가 한 대마다 붙어서 많이 때리면 너무 세져요.
- 많은 연타(3~5번)는 넋이 써요. 한 대는 4 이상으로 해요 (`부적[호소-3]` 하나로 0이 되지 않게). 많이 때리는 넋에게 주는피해 버프나 달래의 받는피해 디버프를 함께 주지 않아요.

## 격앙 · 폭주 · 탈진

```mermaid
stateDiagram-v2
    direction LR
    보통 --> 격앙: 감정 어긋남 (+1)
    격앙 --> 폭주: 격앙 ≥ 3, 또는 '폭주시키기'
    폭주 --> 보통: 호소를 쏟으면 격앙 0 (공양으로 막아도)
    폭주 --> 탈진: 폭주한 호소를 방어로 다 막음
    탈진 --> 보통: StaggerTurns 지나면
```

- **폭주** (`Enraged`): 격앙 ≥ `EnrageAt`. 다음 호소가 2배예요.
- **탈진**: 폭주한 호소를 방어로 **전부** 막으면 `StaggerTurns`(1)턴 동안 넋이 행동하지 않고, 받는 한 피해가 2배예요. 카드 효과 `탈진시키기`로도 걸 수 있어요.
- **단계가 바뀌면** (2단계 보스) 쌓인 격앙은 0이 돼요.
- 공명은 전투마다 0에서 시작하고 `ResonanceMax`(10)까지 올라가요.

## 버프 · 디버프

[`StatusEffect`](../../Test/Assets/Scripts/Core/Data/StatusEffects.cs#L21)(종류·양·남은 턴)가 `CombatUnit.Statuses`에 쌓여요. 달래와 넋이 같은 방식으로 가져요.

| 종류 (`StatusKind`) | 효과 | 1턴 줄어드는 때 |
|---|---|---|
| 손패감소 (`DrawDown`) | 다음에 뽑는 손패 −N. 매달림이 이것을 붙여요. 달래만 | 발동할 때 |
| 턴방어 (`TurnWard`) | 달래는 턴 시작에, 넋은 행동 뒤에 방어 +N | 발동할 때 |
| 턴피해 (`TurnDamage`) | 자기 차례 끝에 정신력/한 −N. 방어·소환수·약점·탈진 배율과 상관없어요 | 발동할 때 |
| 주는피해 (`DamageDealt`) | 카드의 한 피해 / 넋의 호소 ±N | 넋들의 차례가 다 끝날 때 |
| 받는피해 (`DamageTaken`) | 카드 / 호소로 받는 피해 ±N | 넋들의 차례가 다 끝날 때 |

- 붙이는 단위는 [`StatusModule`](../../Test/Assets/Scripts/Core/Data/StatusEffects.cs#L53)(누구에게·종류·양·턴)이에요. **카드 효과와 넋의 행동이 같이 써요** ([카드 글](CardEffects.md), [패턴 글](Enemies.md)). 붙이는 함수는 [`ApplyStatus`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L115) 하나예요.
- 같은 종류가 또 붙어도 합치지 않고 따로 세요. 남은 턴이 서로 다를 수 있어서예요. 턴이 0이면 전투 내내 가요.
- 주는피해·받는피해는 카드의 한 피해와 넋의 호소에만 붙어요. 부적의 한 풀기, 소환수, 쌓임 폭발, 턴피해에는 붙지 않아요. 소환수가 카드 피해를 대신 받을 때는 본체의 받는피해를 더하지 않아요.
- 넋이 붙인 주는피해·받는피해는 그 차례 끝에는 줄지 않아요 (`fresh`).
- 넋이 다음 단계로 바뀌면 넋의 버프·디버프는 모두 사라져요.
- 읽는 함수는 [`StatusSum`](../../Test/Assets/Scripts/Core/Combat/CombatUnit.cs#L44)(부적도 더해요. 빼려면 `talismans: false`), 줄이는 함수는 [`SpendStatus`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L136)(발동형)과 [`TickStatuses`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L143)(유지형)이에요. 언제 부를지는 엔진이 정해요.
- [지속 부적](CardEffects.md#지속-부적)도 자리를 차지하는 버프로, 같은 목록에 있어요.

## 공양

넋 패턴의 `H18/6`(강한 호소 18, 공양 비용 6)처럼 `AppeaseCost`가 있는 호소만 막을 수 있어요.

- [`CanAppease`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L183): 지금 행동이 공양 가능한 호소이고, 아직 안 막았고, 넋이 탈진하지 않았고, 정신력이 비용보다 많을 때.
- [`Appease`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L191): 정신력을 치르고 `intentAppeased`를 켜요. 유물(`AppeaseCost`)이 비용을 깎아요.
- 막으면 그 행동에 이어진 버프·디버프(`H18/6+XT3/2`)도 붙지 않아요.
- 막은 호소가 폭주 중이었으면 격앙은 0이 돼요 (탈진은 안 걸려요).

## 전투 끝

- **이김**: 한 0 → 다음 단계(`NextPhase`)가 있으면 그 넋으로 바뀌어 이어가고 (`EnemyPhaseChanged`), 없으면 `Victory`.
- **짐**: 정신력 0 → `Defeat`.
- 덱은 전투를 시작할 때 섞고, 뽑을 더미가 비면 버림 더미를 섞어 채워요 ([`Deck.Draw`](../../Test/Assets/Scripts/Core/Combat/Deck.cs#L30)). 손패는 `MaxHandSize`(10)까지예요.

## 전투 이벤트

전투에서 일어난 일은 **일어난 순서대로** `OnEvent`(`CombatEvent`)로 나가요. 화면은 이 목록을 그대로 재생해 연출해요. 종류와 칸의 뜻은 [`CombatEventType`](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs#L4) 주석에 있어요.

- 연출을 추가할 때는 **상태를 비교해 짐작하지 말고 이벤트를 늘려요.** (예: 넋이 탈진했다 → `EnemyStaggered`)
- 어느 넋의 일인지는 `EnemyIndex`(`EnemyUnit.Index`)에 있어요. 넋과 상관없는 일이면 −1이에요. `CardPlayed`는 카드가 향한 넋, `PlayerHit`은 친 넋이에요.
- 넋의 차례는 `EnemyTurn` 뒤에 넋마다 `EnemyActing`(탈진했으면 `EnemyIdle`)으로 시작해요. 다음 것이 나올 때까지가 그 넋의 일이에요.
- `EnemyDefeated`는 넋이 떠날 때마다 나가요. `Remaining`(남은 넋 수)이 0이면 승리예요.
- 대사는 `Speech` 이벤트(`DialogueLine`: 화자·글)로 나가고, 런이 `OnSpeech`로 다시 내보내요.
- 글 로그는 `OnLog`로 따로 나가요 (디버그 화면·로그 팝업용).

## 미리 계산용 API

| 이름 | 쓰는 곳 |
|---|---|
| `EnemyUnit.CurrentIntent`, `EnemyAttackDamage(넋)` | 화면의 넋 행동 예고 |
| [`IncomingSanityLoss()`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L49) | 턴을 끝내면 잃을 정신력. `EndTurn`의 순서(내 턴피해 → 왼쪽 넋부터 호소 → 디버프 → 소환수 → 쌓임 폭발)를 상태를 바꾸지 않고 따라 계산해요. 도중에 쓰러지더라도 끝까지 더해요. 넋을 넘기면 그 넋은 없다고 치고 계산해서, 보내거나 막으면 얼마나 덜 잃는지 알 수 있어요. 봇과 화면 경고가 써요 |
| [`CardDamage(카드, 넋)`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L221) | 지금 내면 줄 한 피해 (넋의 방어로 막기 전). 실제로 낼 때와 같은 `HanFor`·`Amplified`를 써요. 손패 카드의 피해 표시와 봇이 써요 |
| `AppeaseCost(넋)`, `CanAppease(넋)` | 공양 버튼 |
| `EnemyUnit.StatusText` | 넋 상태 한 줄 |

## 고칠 때 주의

- `EndTurn`·`EnemyAct`의 순서를 바꾸면 `IncomingSanityLoss()`도 같이 고쳐요. 봇 판단과 화면 경고가 어긋나요.
- `PlayCard` 단계의 순서를 바꾸면 이벤트 순서가 바뀌어 연출도 달라져요. 봇은 피해·방어 같은 수치를 엔진에 물어봐요 (`PreviewPlay`·`CardDamage`). 봇에 계산을 따로 적지 않아요.
- 넋마다 따로여야 하는 상태는 `EnemyUnit`, 주인공 것은 `PlayerUnit`, 양쪽이 똑같이 갖는 것은 `CombatUnit`에 넣어요. `CombatEngine`에는 넣지 않아요.
- 새 상태를 만들면 `SetupTraits()`에서 단계가 바뀔 때 초기화할지 정해요.
- 전투 안의 랜덤은 생성자로 받은 `rng`(런의 칸 랜덤)만 써요.

## 전투 테스트

[`Assets/Tests/Core`](../../Test/Assets/Tests/Core)에 있어요. 유니티 메뉴 Window → General → Test Runner → EditMode에서 `Neokteo.Core.Tests`를 돌려요. 몇 초면 끝나고, 빌드에는 들어가지 않아요.

| 파일 | 지키는 것 |
|---|---|
| `DamageTests` | 방어로 막고 체력 깎기(양쪽 공통), 한 피해의 배율 순서, 공명·격앙·부적 비례, 전체 카드, 유물 |
| `EnrageTests` | 격앙 → 폭주 → 탈진, 공양, 조건(맞춤·어긋남·폭주·탈진) |
| `TalismanTests` | 부적이 적힌 턴 수만큼 일하는지, 자리가 찼을 때 |
| `StatusTests` | 버프·디버프가 일하고 사라지는 때 |
| `EnemyTests` | 넋 여럿, 패턴 순서와 섞기, 쌓임·소환·단계 전환 |
| `IncomingDamageTests` | 무작위 전투 400판에서 `IncomingSanityLoss()`·`CardDamage()`가 실제와 같은지, 같은 시드면 같은 전투인지 |
| `TextFormatTests` | 효과·패턴 글을 읽고 되돌리기, 틀린 글의 오류 |

- 카드와 넋은 시트에서 읽지 않고 [`Fight`](../../Test/Assets/Tests/Core/Fight.cs)에서 글로 만들어요 (`new Fight("W6").Play("한7", Emotion.Longing)`). 규칙 수치도 고정해서 밸런스를 바꿔도 깨지지 않아요.
- 새 효과를 넣으면 테스트를 하나 더하고, `IncomingDamageTests`의 카드·패턴 목록에도 넣어요.
