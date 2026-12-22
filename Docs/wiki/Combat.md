# 전투

[← 홈](Home.md)

**파일**: [CombatEngine.cs](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs), [Deck.cs](../../Test/Assets/Scripts/Core/Combat/Deck.cs), [CombatEvents.cs](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs) (Core)

`CombatEngine` 하나가 전투 하나예요. `RunController.StartCombat`이 덱·넋·정신력·유물·규칙을 넣어 만들고, 입력은 세 가지뿐이에요.

| 입력 | 하는 일 |
|---|---|
| `PlayCard(handIndex, 넋)` | 고른 넋에게 카드 한 장 내기 (`CanPlay`·`CanTarget`이 true일 때만) |
| `PayBlock(넋)` | 공양: 정신력을 치르고 고른 넋의 이번 강한 호소를 막기 |
| `EndTurn()` | 남은 넋이 차례로 행동하고 다음 내 턴 시작 |

코드는 partial 파일 다섯 개예요 (클래스는 모두 `CombatEngine`).

| 파일 | 맡은 일 |
|---|---|
| [`CombatEngine.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs) | 상태, 턴 흐름, 유물·대사·이벤트 도우미 |
| [`CombatEngine.PlayCard.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs) | 카드 사용의 단계와 내 피해 |
| [`CombatEngine.Enemy.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs) | 넋의 행동과 넋의 피해, 공양 |
| [`CombatEngine.States.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs) | 공명·격앙·폭주·탈진·지속 부적 |
| [`CombatEngine.Gimmicks.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs) | 쌓임·소환수·단계 전환 |

넋 하나의 상태(한·감정·방어·격앙·탈진·쌓임·소환수·예고)는 [`EnemyUnit`](../../Test/Assets/Scripts/Core/Combat/EnemyUnit.cs#L9)에 있어요. 엔진은 `Enemies` 목록을 갖고, 넋을 바꾸는 함수는 모두 `EnemyUnit`을 받아요.

- 규칙은 넋 **셋까지**(`MaxEnemies`) 돼요. 화면도 셋까지 그려요 ([화면](Screen.md)). 지도의 일반 전투 칸 일부에 넋 묶음이 나와요 ([지도](Map.md)). 이벤트 전투는 아직 **하나만** 나와요. 치트 창의 "넋 2명/3명과 싸우기"로 바로 시험할 수도 있어요.
- 대상을 비우면 [`Target`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L51), 곧 남은 넋 중 가장 왼쪽으로 가요.
- 한·감정·격앙·예고는 엔진이 아니라 `EnemyUnit`에서 읽어요. 엔진에 넋 하나만 보는 속성은 없어요.
- 정신력·내 방어·신력·공명·부적은 넋과 상관없이 엔진에 하나씩 있어요.

### 넋이 여럿일 때

| 규칙 | 내용 |
|---|---|
| 넋마다 따로 | 한, 감정, 격앙·폭주, 탈진, 쌓임, 소환수, 예고 |
| 함께 | 내 방어. 왼쪽 넋의 공격부터 차례로 깎여요 |
| 공명 | 하나뿐이고, 고른 넋과 감정이 맞는지로 오르내려요 |
| 공양 | 고른 넋의 호소만 막아요 |
| 지속 부적 | 턴마다 한 풀기는 `Target`에게, 호소 줄이기는 모든 넋의 호소에 |
| 시작 격앙 | 동티·무거운 짐으로 받는 격앙은 모든 넋이 똑같이 받아요 |
| 승리 | 넋이 모두 떠나야(`Down`) 이겨요. 떠난 넋은 `Enemies`에 자리만 남고, 행동하지 않고 고를 수 없어요 |

화면과 봇은 엔진 대신 `RunController`의 `PlayCard`·`EndTurn`·`PayBlock`을 불러요. 그 안에서 `Sync()`가 전투 종료를 런에 반영해요 ([런 진행](Run.md#전투-시작과-끝)).

## 한 턴의 순서

```mermaid
flowchart TD
    S["StartTurn<br/>신력 = PowerPerTurn<br/>HandSize − 매달림 만큼 뽑기<br/>엄마의 도움 방어<br/>부적 발동 (방어·한)"] --> P["내 턴: PlayCard · PayBlock"]
    P --> E["EndTurn<br/>손패 버리기, 모든 넋의 방어 0"]
    E --> X{"EnemyAct (왼쪽 넋부터)<br/>넋이 탈진?"}
    X -- 예 --> I["아무것도 안 함<br/>탈진 턴 −1"]
    X -- 아니오 --> A["ExecuteIntent<br/>호소 · 매달림 · 감정 변화"]
    I --> M["소환수 공격"]
    A --> M
    M --> T["쌓임 (+턴당, 한계면 폭발)"]
    T --> U["소환 (주기마다)"]
    U --> W["넋의 방어 쌓기<br/>약점 노출 −1<br/>다음 행동으로"]
    W -- 다음 넋 --> X
    W -- 모두 끝 --> N["부적 남은 턴 −1<br/>내 방어 0, Turn+1"]
    N --> S
```

- [`StartTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L154), [`EndTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L182), [`EnemyAct`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L203), [`ExecuteIntent`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L66)
- 각 단계 뒤에 정신력이 0이면 바로 `Defeat`로 끝나요 ([`CheckDefeat`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L134)).
- **방어는 넋의 차례가 끝나면 0**이 돼요. 그다음 내 턴 시작에 엄마의 도움·부적 방어가 새로 붙어요.
- 넋의 행동은 `Pattern`을 순서대로 반복해요 (`EnemyUnit.CurrentIntent = Pattern[intentIndex % 길이]`). 탈진으로 건너뛴 행동도 지나가요.

## 카드 한 장을 내면

[`PlayCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L19)

모든 카드가 같은 단계를 같은 순서로 거쳐요. 단계마다 함수가 하나씩 있어요.

| 순서 | 함수 | 하는 일 |
|---|---|---|
| 1 | [`PayCost`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L103) | 신력·정신력 대가를 치르고 손패에서 버림(또는 소멸) 더미로. `CardPlayed` 이벤트 |
| 2 | [`PlayContext`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L45) | **낸 순간의 값**을 기억: 공명·격앙·부적 수·폭주·탈진 |
| 3 | [`JudgeEmotion`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L118) | 감정 상성 (카드에 감정이 있을 때만) |
| 4 | [`DealCardDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L161) | 한 피해 = (카드의 한피해 + 효과의 `한` 합) → 맞으면 ×1.5 → 위기 유물 보너스 → `DealHanDamage` |
| 5 | [`GainFromCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L182) | 방어 → 신력 → 뽑기 |
| 6 | [`ApplyStateEffects`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L9) | 공명·격앙·폭주시키기·감정 바꾸기·탈진시키기·부적 |
| 7 | [`ReduceEnemyStacks`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L102), [`TakeDebt`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L208) | 쌓임 풀기, 빚 (`OnDebtGained` → 런이 동티를 올림) |
| 8 | [`AfterHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L265) | 한이 처음 절반 아래면 절반 대사, 0이면 [`ResolveEnemyDown`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L28) |

- **비례·조건은 2번의 값으로 계산해요.** 예: 공명 3에서 감정이 맞는 `공명당한2` 카드를 내면, 공명이 4가 되기 **전** 값 3으로 계산해요. 위기(`LowSanity`)는 정신력 대가를 치른 **뒤** 값으로 봐요.
- **감정이 맞으면**: 한 피해 ×`MatchMultiplier`(1.5, 올림), 유물 `MatchWard` 방어, 공명 +1.
- **어긋나면**: 공명 −`ResonanceMissLoss`, 격앙 +1. 격앙이 `AgitationBurstAt`(3)에 닿으면 폭주. 유물 `MissGuard`가 남아 있으면 격앙을 막아 줘요.
- 한이 0이 돼도 5~7번은 그대로 하고, 승리와 단계 전환은 마지막 8번에서 정해요.

### 한 피해가 들어가는 순서

[`DealHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L219)

1. 소환수가 있으면 **첫 소환수가 다 받아요** (본체는 안 깎여요). 모두 사라지면 약점 노출.
2. 약점 노출 중이면 ×`ExposedPercent`%.
3. 탈진 중이면 ×`ExhaustDamageMultiplier`(2, 올림).
4. 넋의 방어가 먼저 막고, 나머지가 한을 깎아요. `EnemyDamaged` 이벤트.

## 넋의 호소

[`WailDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L14)

```
피해 = 패턴 값 + 격앙 × AgitationAttackBonus(2) + 쌓임 × 쌓임당 피해
폭주 중이면 × AgitationBurstMultiplier(2), 올림
그 뒤 부적의 '호소 −N'만큼 뺌
```

[`HitPlayer`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L121)에서 내 방어가 먼저 막고 나머지가 정신력을 깎아요.

## 격앙 · 폭주 · 탈진

```mermaid
stateDiagram-v2
    direction LR
    보통 --> 격앙: 감정 어긋남 (+1)
    격앙 --> 폭주: 격앙 ≥ 3, 또는 '폭주시키기'
    폭주 --> 보통: 호소를 쏟으면 격앙 0 (공양으로 막아도)
    폭주 --> 탈진: 폭주한 호소를 방어로 다 막음
    탈진 --> 보통: ExhaustTurns 지나면
```

- **폭주** (`Enraged`): 격앙 ≥ `AgitationBurstAt`. 다음 호소가 2배예요.
- **탈진**: 폭주한 호소를 방어로 **전부** 막으면 `ExhaustTurns`(1)턴 동안 넋이 행동하지 않고, 받는 한 피해가 2배예요. 카드 효과 `탈진시키기`로도 걸 수 있어요.
- **단계가 바뀌면** (2단계 보스) 쌓인 격앙은 0이 돼요.
- 공명은 전투마다 0에서 시작하고 `ResonanceMax`(10)까지 올라가요.

## 공양

넋 패턴의 `H18/6`(강한 호소 18, 공양 비용 6)처럼 `BlockCost`가 있는 호소만 막을 수 있어요.

- [`CanBlock`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L149): 지금 행동이 공양 가능한 호소이고, 아직 안 막았고, 넋이 탈진하지 않았고, 정신력이 비용보다 많을 때.
- [`PayBlock`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L157): 정신력을 치르고 `intentBlocked`를 켜요. 유물 `OfferingDiscount`가 비용을 깎아요.
- 막은 호소가 폭주 중이었으면 격앙은 0이 돼요 (탈진은 안 걸려요).

## 전투 끝

- **이김**: 한 0 → 다음 단계(`NextPhase`)가 있으면 그 넋으로 바뀌어 이어가고 (`EnemyPhaseChanged`), 없으면 `Victory`.
- **짐**: 정신력 0 → `Defeat`.
- 덱은 전투를 시작할 때 섞고, 뽑을 더미가 비면 버림 더미를 섞어 채워요 ([`Deck.Draw`](../../Test/Assets/Scripts/Core/Combat/Deck.cs#L29)). 손패는 `MaxHandSize`(10)까지예요.

## 전투 이벤트

전투에서 일어난 일은 **일어난 순서대로** `OnEvent`(`CombatEvent`)로 나가요. 화면은 이 목록을 그대로 재생해 연출해요. 종류와 칸의 뜻은 [`CombatEventType`](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs#L4) 주석에 있어요.

- 연출을 추가할 때는 **상태를 비교해 짐작하지 말고 이벤트를 늘려요.** (예: 넋이 탈진했다 → `EnemyExhausted`)
- 어느 넋의 일인지는 `EnemyIndex`(`EnemyUnit.Index`)에 있어요. 넋과 상관없는 일이면 −1이에요. `CardPlayed`는 카드가 향한 넋, `PlayerHit`은 친 넋이에요.
- `EnemyDefeated`는 넋이 떠날 때마다 나가요. `Remaining`(남은 넋 수)이 0이면 승리예요.
- 대사는 `Speech` 이벤트(`DialogueLine`: 화자·글)로 나가고, 런이 `OnSpeech`로 다시 내보내요.
- 글 로그는 `OnLog`로 따로 나가요 (디버그 화면·로그 팝업용).

## 미리 계산용 API

| 이름 | 쓰는 곳 |
|---|---|
| `EnemyUnit.CurrentIntent`, `WailDamage(넋)` | 화면의 넋 행동 예고 |
| [`IncomingSanityLoss()`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L28) | 턴을 끝내면 잃을 정신력. `EndTurn`의 순서(왼쪽 넋부터 호소 → 소환수 → 쌓임 폭발)를 상태를 바꾸지 않고 따라 계산해요. 도중에 쓰러지더라도 끝까지 더해요. 넋을 넘기면 그 넋은 없다고 치고 계산해서, 보내거나 막으면 얼마나 덜 잃는지 알 수 있어요. 봇과 화면 경고가 써요 |
| `BlockCost(넋)`, `CanBlock(넋)` | 공양 버튼 |
| `EnemyUnit.StatusText` | 넋 상태 한 줄 |

## 고칠 때 주의

- `EndTurn`·`EnemyAct`의 순서를 바꾸면 `IncomingSanityLoss()`도 같이 고쳐요. 봇 판단과 화면 경고가 어긋나요.
- `PlayCard` 단계의 순서를 바꾸면 이벤트 순서가 바뀌어 연출도 달라져요. 봇의 점수 계산(`AutoPlayer`의 `EffectSum`)도 같은 규칙인지 봐요.
- 넋마다 따로여야 하는 상태는 `CombatEngine`이 아니라 `EnemyUnit`에 넣어요.
- 새 상태를 만들면 `SetupTraits()`에서 단계가 바뀔 때 초기화할지 정해요.
- 전투 안의 랜덤은 생성자로 받은 `rng`(런의 칸 랜덤)만 써요.
