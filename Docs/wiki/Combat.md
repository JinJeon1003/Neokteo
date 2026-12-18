# 전투

[← 홈](Home.md)

**파일**: [CombatEngine.cs](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs), [Deck.cs](../../Test/Assets/Scripts/Core/Combat/Deck.cs), [CombatEvents.cs](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs) (Core)

`CombatEngine` 하나가 전투 하나예요. `RunController.StartCombat`이 덱·넋·정신력·유물·규칙을 넣어 만들고, 입력은 세 가지뿐이에요.

| 입력 | 하는 일 |
|---|---|
| `PlayCard(handIndex)` | 카드 한 장 내기 (`CanPlay`가 true일 때만) |
| `PayBlock()` | 공양: 정신력을 치르고 이번 강한 호소를 막기 |
| `EndTurn()` | 넋의 차례를 돌리고 다음 내 턴 시작 |

입력 뒤에는 런 쪽에서 `Sync()`를 불러야 전투 종료가 런에 반영돼요.

## 한 턴의 순서

```mermaid
flowchart TD
    S["StartTurn<br/>신력 = PowerPerTurn<br/>HandSize − 매달림 만큼 뽑기<br/>엄마의 도움 방어<br/>부적 발동 (방어·한)"] --> P["내 턴: PlayCard · PayBlock"]
    P --> E["EndTurn<br/>손패 버리기, 넋의 방어 0"]
    E --> X{"넋이 탈진?"}
    X -- 예 --> I["아무것도 안 함<br/>탈진 턴 −1"]
    X -- 아니오 --> A["ExecuteIntent<br/>호소 · 매달림 · 감정 변화"]
    I --> M["소환수 공격"]
    A --> M
    M --> T["쌓임 (+턴당, 한계면 폭발)"]
    T --> U["소환 (주기마다)"]
    U --> W["넋의 방어 쌓기<br/>약점 노출 −1<br/>부적 남은 턴 −1"]
    W --> N["다음 행동으로, 내 방어 0, Turn+1"]
    N --> S
```

- [`StartTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L437), [`EndTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L333), [`ExecuteIntent`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L823)
- 각 단계 뒤에 정신력이 0이면 바로 `Defeat`로 끝나요 ([`CheckDefeat`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L762)).
- **방어는 넋의 차례가 끝나면 0**이 돼요. 그다음 내 턴 시작에 엄마의 도움·부적 방어가 새로 붙어요.
- 넋의 행동은 `Pattern`을 순서대로 반복해요 (`CurrentIntent = Pattern[intentIndex % 길이]`). 탈진으로 건너뛴 행동도 지나가요.

## 카드 한 장을 내면

[`PlayCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L188)

1. 신력·정신력 대가를 치르고 손패에서 버림(또는 소멸) 더미로 보내요. `CardPlayed` 이벤트.
2. **낸 순간의 값**을 기억해요: 공명·격앙·부적 수·폭주·탈진. 비례·조건 효과는 이 값으로 계산해요.
   - 예: 공명 3에서 감정이 맞는 `공명당한2` 카드를 내면, 공명이 4가 되기 **전** 값 3으로 계산해요.
3. **감정 상성** (카드에 감정이 있을 때만):
   - 맞음: 한 피해 ×`MatchMultiplier`(1.5, 올림), 공명 +1, 유물 `MatchWard` 방어.
   - 어긋남: 공명 −`ResonanceMissLoss`, 격앙 +1. 격앙이 `AgitationBurstAt`(3)에 닿으면 폭주. 유물 `MissGuard`가 남아 있으면 격앙을 막아 줘요.
4. **한 피해** = 카드의 한피해 + 효과의 `한` 합 → 맞으면 ×1.5 → 위기 유물 보너스 → [`DealHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L688).
5. 방어·신력·뽑기를 더하고, 상태 효과(공명·격앙·폭주시키기·감정 바꾸기·탈진시키기·부적)를 적용해요 ([`ApplyStateEffects`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L462)).
6. 쌓임 풀기, 빚(`OnDebtGained` → 런이 동티를 올림).
7. [`AfterHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L322): 한이 절반 아래로 처음 내려가면 절반 대사, 0이면 [`ResolveEnemyDown`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L382).

### 한 피해가 들어가는 순서

[`DealHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L688)

1. 소환수가 있으면 **첫 소환수가 다 받아요** (본체는 안 깎여요). 모두 사라지면 약점 노출.
2. 약점 노출 중이면 ×`ExposedPercent`%.
3. 탈진 중이면 ×`ExhaustDamageMultiplier`(2, 올림).
4. 넋의 방어가 먼저 막고, 나머지가 한을 깎아요. `EnemyDamaged` 이벤트.

## 넋의 호소

[`WailDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L125)

```
피해 = 패턴 값 + 격앙 × AgitationAttackBonus(2) + 쌓임 × 쌓임당 피해
폭주 중이면 × AgitationBurstMultiplier(2), 올림
그 뒤 부적의 '호소 −N'만큼 뺌
```

[`HitPlayer`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L749)에서 내 방어가 먼저 막고 나머지가 정신력을 깎아요.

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

- [`CanPayBlock`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L583): 지금 행동이 공양 가능한 호소이고, 아직 안 막았고, 넋이 탈진하지 않았고, 정신력이 비용보다 많을 때.
- [`PayBlock`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L631): 정신력을 치르고 `intentBlocked`를 켜요. 유물 `OfferingDiscount`가 비용을 깎아요.
- 막은 호소가 폭주 중이었으면 격앙은 0이 돼요 (탈진은 안 걸려요).

## 전투 끝

- **이김**: 한 0 → 다음 단계(`NextPhase`)가 있으면 그 넋으로 바뀌어 이어가고 (`EnemyPhaseChanged`), 없으면 `Victory`.
- **짐**: 정신력 0 → `Defeat`.
- 손패 끝에서 덱은 섞이고, 뽑을 더미가 비면 버림 더미를 섞어 채워요 ([`Deck.Draw`](../../Test/Assets/Scripts/Core/Combat/Deck.cs#L16)). 손패는 `MaxHandSize`(10)까지예요.

## 전투 이벤트

전투에서 일어난 일은 **일어난 순서대로** `OnEvent`(`CombatEvent`)로 나가요. 화면은 이 목록을 그대로 재생해 연출해요. 종류와 칸의 뜻은 [`CombatEventType`](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs#L4) 주석에 있어요.

- 연출을 추가할 때는 **상태를 비교해 짐작하지 말고 이벤트를 늘려요.** (예: 넋이 탈진했다 → `EnemyExhausted`)
- 대사는 `Speech` 이벤트(`DialogueLine`: 화자·글)로 나가고, 런이 `OnSpeech`로 다시 내보내요.
- 글 로그는 `OnLog`로 따로 나가요 (디버그 화면·로그 팝업용).

## 미리 계산용 API

| 이름 | 쓰는 곳 |
|---|---|
| `CurrentIntent`, `CurrentWailDamage` | 화면의 넋 행동 예고 |
| [`IncomingSanityLoss()`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L597) | 턴을 끝내면 잃을 정신력. `EndTurn`의 순서(호소 → 소환수 → 쌓임 폭발)를 상태를 바꾸지 않고 따라 계산해요. 봇과 화면 경고가 써요 |
| `CurrentBlockCost`, `CanPayBlock` | 공양 버튼 |
| `EnemyStatusText` | 넋 상태 한 줄 |

## 고칠 때 주의

- `EndTurn`의 순서를 바꾸면 `IncomingSanityLoss()`도 같이 고쳐요. 봇 판단과 화면 경고가 어긋나요.
- 새 상태를 만들면 `SetupTraits()`에서 단계가 바뀔 때 초기화할지 정해요.
- 전투 안의 랜덤은 생성자로 받은 `rng`(런의 칸 랜덤)만 써요.
