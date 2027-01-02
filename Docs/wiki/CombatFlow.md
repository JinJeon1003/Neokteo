# 전투 코드 흐름 (처음 보는 사람용)

[← 홈](Home.md)

전투 코드를 처음 여는 사람이 **어디서 시작해 어떤 순서로 읽으면 되는지** 알려 주는 문서예요. 세부 규칙은 [전투](Combat.md)에 있으니, 여기서 흐름을 잡고 그쪽을 찾아보면 돼요.

## 1. 먼저 알아 둘 것

**게임은 이래요.** 주인공 달래가 카드를 내서 넋(적)의 한(恨)을 풀어 줘요. 넋의 한이 0이 되면 이기고, 달래의 정신력이 0이 되면 져요. 적 체력을 깎는 다른 덱빌딩 게임과 틀이 같고 이름만 달라요.

| 화면의 말 | 흔히 쓰는 말 | 코드 |
|---|---|---|
| 한 | 적 체력 | `EnemyUnit.Han` |
| 정신력 | 내 체력 | `PlayerUnit.Sanity` |
| 신력 | 에너지 | `PlayerUnit.Power` |
| 방어 | 방어도 | `CombatUnit.Ward` |
| 호소 | 적의 공격 | 넋 카드의 `AbilityKind.Attack` |
| 예고 | 적이 다음에 할 행동 | `EnemyUnit.CurrentIntent` |
| 격앙 | 감정이 어긋날 때 쌓이는 적의 분노 | `EnemyUnit.Agitation` |
| 공명 | 감정을 맞출 때 쌓이는 내 자원 | `PlayerUnit.Resonance` |

**코드의 원칙은 세 가지예요.**

1. **규칙은 `CombatEngine`에만 있어요.** 전투의 값은 엔진만 바꿔요. `PlayerUnit`·`EnemyUnit`은 값을 담는 그릇이에요.
2. **엔진은 화면을 몰라요.** Core는 Unity 없이 돌아가는 순수 C#이에요. 그래서 테스트와 봇이 화면 없이 전투를 돌릴 수 있어요.
3. **계산이 먼저, 연출은 나중이에요.** 엔진은 입력 하나를 그 자리에서 끝까지 계산하고, 일어난 일을 이벤트 목록으로 남겨요. 화면은 그 목록을 받아 천천히 보여 줘요.

## 2. 누가 무엇을 하나

```mermaid
flowchart LR
    V["RunView<br/>화면 · 입력 · 연출"] -->|"PlayCard · EndTurn · Appease"| R["RunController<br/>런 진행"]
    R -->|"같은 이름의 함수"| C["CombatEngine<br/>전투 규칙"]
    C -->|값을 바꾼다| U["PlayerUnit · EnemyUnit · Deck<br/>전투 상태"]
    C -->|"CombatEvent"| R
    R -->|"OnCombatEvent"| V
```

- **`RunView`** (Game): 버튼과 카드 입력을 받고, 이벤트를 연출로 바꿔요.
- **`RunController`** (Core): 전투를 만들고, 끝나면 보상이나 패배로 넘겨요. 전투 규칙은 없어요.
- **`CombatEngine`** (Core): 전투 하나예요. 전투마다 새로 만들고 끝나면 버려요.

화면과 봇은 엔진을 **읽기만** 해요. 입력은 꼭 `RunController`를 거쳐요. 엔진을 직접 부르면 전투가 끝나도 런이 다음 단계로 넘어가지 않아요.

## 3. 전투 전체 흐름

```mermaid
flowchart TD
    A["지도에서 전투 칸 고르기"] --> B["RunController.StartCombat<br/>엔진 만들기 · 이벤트 연결"]
    B --> C["CombatEngine.Begin<br/>등장 대사 · 기믹 준비"]
    C --> D["StartTurn<br/>신력 채우기 · 카드 뽑기"]
    D --> E["내 턴<br/>PlayCard · Appease"]
    E -->|턴 끝내기| F["EndTurn<br/>넋이 왼쪽부터 행동"]
    F --> D
    E -->|"모든 넋이 떠남"| W["Phase = Victory"]
    F -->|"정신력 0"| L["Phase = Defeat"]
    W --> S["RunController.Sync<br/>보상 또는 런 종료"]
    L --> S
```

턴은 `while`로 돌지 않아요. **입력이 올 때만 엔진이 움직여요.** `EndTurn` 한 번이 넋의 차례를 모두 처리하고 다음 `StartTurn`까지 부른 뒤 돌아와요.

그림은 자주 있는 길만 그렸어요. 부적이나 턴피해로 `StartTurn`·`EndTurn` 도중에 이기기도 해요.

### 시작

[`StartCombat`](../../Test/Assets/Scripts/Core/Run/RunController.Combat.cs#L12)이 덱·넋·정신력·유물·규칙을 넣어 엔진을 만들고, 이벤트를 연결한 **다음** [`Begin`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L119)을 불러요. 생성자에서 바로 시작하면 첫 대사와 첫 턴 이벤트를 받을 사람이 없어서 둘로 나눴어요.

### 내 턴 시작

[`StartTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L148)은 신력을 채우고, 카드를 뽑고, 턴마다 생기는 방어와 부적을 차례로 처리해요. 남은 신력은 다음 턴으로 넘어가지 않아요.

## 4. 카드 한 장을 내면

코드를 처음 읽는다면 [`PlayCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L23)부터 열어 보세요. 모든 카드가 이 함수의 같은 단계를 같은 순서로 지나가요.

```mermaid
flowchart TD
    A["CanPlay · CanTarget<br/>낼 수 있나?"] --> B["PayCost<br/>신력을 치르고 손패에서 뺀다"]
    B --> C["CardPlayState<br/>낸 순간의 상태를 찍어 둔다"]
    C --> D["JudgeEmotion<br/>감정이 맞나?"]
    D --> E["DealCardDamage<br/>한 피해"]
    E --> F["GainFromCard<br/>방어 → 신력 → 뽑기"]
    F --> G["ApplyStateAbilities<br/>버프 · 디버프 · 부적 · 공명 · 격앙"]
    G --> H["쌓임 풀기 · 빚"]
    H --> I["AfterHanDamage<br/>절반 대사 · 다음 단계 · 승리"]
```

자주 묻는 것 세 가지예요.

- **`CardPlayState`는 왜 있나요?** "공명 1당 한 2" 같은 효과는 카드를 **낸 순간**의 공명으로 계산해요. 바로 다음 단계인 `JudgeEmotion`이 공명을 바꾸기 때문에 먼저 찍어 둬요.
- **카드마다 클래스가 있나요?** 없어요. 카드는 `Ability` 목록을 가진 데이터예요. 각 단계가 목록에서 자기가 맡은 효과만 꺼내 써요. 그래서 효과를 어떤 순서로 적어도 피해 → 방어·신력·뽑기 → 상태라는 단계의 순서는 늘 같아요.
- **피해는 어디서 계산하나요?** 한 대의 피해는 [`HanFor`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L207) 한 곳이에요. 손패에 보이는 숫자와 봇도 이 함수를 써요 (`CardDamage`). 계산한 피해로 방어와 체력을 깎는 일은 [`TakeDamage`](../../Test/Assets/Scripts/Core/Combat/CombatUnit.cs#L27) 한 곳에서 하고, 내가 맞을 때도 같은 함수를 써요.

## 5. 턴을 끝내면

[`EndTurn`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L177)의 순서예요.

1. 손패를 모두 버리고, 넋들의 방어를 0으로 만들어요.
2. 내게 걸린 턴피해를 받아요.
3. 남은 넋이 왼쪽부터 한 명씩 [`EnemyAct`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs#L201)를 해요.
4. 버프·디버프의 남은 턴을 줄여요.
5. 내 방어를 0으로 만들고 다음 `StartTurn`을 불러요.

넋 한 명의 차례(`EnemyAct`)는 이래요.

1. **예고한 행동**: [`ExecuteIntent`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs#L98)가 넋 카드의 효과를 적힌 순서대로 일으켜요. 감정 바꾸기와 버프·디버프는 달래의 카드와 같은 함수([`ExecuteAbility`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L24))가 처리해요. 탈진한 넋은 건너뛰어요.
2. **기믹**: 소환수 공격 → 쌓임 → 새 소환 → 방어 쌓기. 해당 기능이 없는 넋은 그냥 지나가요.
3. **다음 행동 예고**: `NextIntent`가 다음 넋 카드로 넘겨요.
4. **턴피해**: 넋에게 걸린 턴피해를 받아요.

내 방어는 넋들의 차례가 **모두** 끝나야 사라져요. 넋이 셋이면 방어 하나로 셋의 공격을 이어서 막아요.

## 6. 숫자로 따라가 보기

한 40, 감정이 **그리움**, 매 턴 호소 6을 하는 연습용 넋과 싸워요. 정신력은 50이고, 카드 비용은 모두 1이에요. (설명용으로 지어낸 카드와 넋이고, 결과는 실제 엔진을 돌려 확인했어요.)

| 한 일 | 계산 | 결과 |
|---|---|---|
| 그리움 카드 `한6` | 감정이 맞아 6 × 1.5 = 9 | 한 40 → 31, 공명 1 |
| 두려움 카드 `한7` | 감정이 어긋나 배율 없이 7 | 한 31 → 24, 공명 0, 격앙 1 |
| 감정 없는 카드 `방어5` | | 방어 5 |
| 턴 끝내기 | 호소 6 + 격앙 1 × 2 = 8, 방어가 5를 막음 | 정신력 50 → 47 |

그동안 나온 이벤트예요.

```
그리움 카드   CardPlayed → EmotionMatched → ResonanceChanged → EnemyDamaged
두려움 카드   CardPlayed → ResonanceChanged → EmotionMissed → EnemyDamaged
방어 카드     CardPlayed → WardGained
턴 끝내기     EnemyTurn → EnemyActing → PlayerHit → TurnStarted
```

격앙이 3까지 차면 넋이 **폭주**해서 다음 호소가 2배가 돼요. 그 호소를 방어로 다 막으면 넋이 **탈진**해 한 턴을 쉬어요. 배율 1.5 같은 숫자는 코드가 아니라 `RuleSet`에 있고, [시트](Data.md)에서 고쳐요.

## 7. 화면에는 어떻게 나오나

카드를 눌렀을 때를 예로 들면 이래요.

```mermaid
sequenceDiagram
    participant P as 플레이어
    participant V as RunView
    participant R as RunController
    participant C as CombatEngine
    P->>V: 카드를 낸다
    V->>R: Do 안에서 PlayCard
    R->>C: PlayCard
    C-->>V: CombatEvent 여러 개 (목록에 모아 둔다)
    C-->>R: 계산 끝
    R->>R: Sync (전투가 끝났나?)
    R-->>V: 돌아옴
    V->>V: 저장하고 화면을 다시 그린다
    V->>P: 이벤트를 차례로 재생한다
```

- 입력은 모두 [`Do`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L205)를 거쳐요. 이벤트를 모으고, 예외를 잡고, 저장하는 일을 여기서 해요.
- [`PlayCombatFx`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L197)가 이벤트를 흔들림·숫자·소리로 바꿔요.
- 연출이 시작될 때 **엔진의 값은 이미 결과값**이에요. 그래서 체력 막대는 이벤트의 `Before`(맞기 전 값)로 되돌려 놓고 줄여요.
- 턴을 끝낼 때와 전투가 끝날 때는 화면을 붙잡고 연출을 먼저 보여 준 뒤 다음 화면을 그려요 ([`EnemyTurnRoutine`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L87), [`CombatEndRoutine`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L28)).

## 8. 전투가 끝나면

엔진은 `Phase`를 `Victory`나 `Defeat`로 바꾸기만 해요. 런에 반영하는 일은 [`Sync`](../../Test/Assets/Scripts/Core/Run/RunController.Combat.cs#L88)가 해요.

- **이김**: 남은 정신력을 런으로 가져오고 `Combat`을 `null`로 비워요. 동티(런 단위 벌칙 게이지)를 정산한 뒤 보상으로 넘어가요. 마지막 보스였다면 시즌 완주예요.
- **짐**: 런이 끝나요 (`RunPhase.Defeat`).

이긴 뒤에는 `run.Combat`이 `null`이라, 화면 코드에서 전투를 읽을 때는 먼저 확인해야 해요.

## 9. 어느 파일을 열까

엔진은 클래스 하나를 파일 다섯 개로 나눴어요 (partial).

| 알고 싶은 것 | 파일 |
|---|---|
| 턴의 순서, 전투 시작 | [`CombatEngine.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.cs) |
| 카드를 냈을 때, 한 피해 계산 | [`CombatEngine.PlayCard.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs) |
| 넋의 행동, 내가 맞는 피해, 공양 | [`CombatEngine.Enemy.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs) |
| 공명·격앙·탈진·버프·부적 | [`CombatEngine.States.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs) |
| 쌓임·소환·보스 단계 전환 | [`CombatEngine.Gimmicks.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs) |
| 이벤트의 종류와 뜻 | [`CombatEvents.cs`](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs) |

**하고 싶은 일별로 고칠 곳**이에요.

| 하고 싶은 일 | 방법 |
|---|---|
| 카드나 넋의 수치 바꾸기 | 코드가 아니라 `DataSheets/*.csv` ([데이터](Data.md)) |
| 있는 효과로 새 카드 만들기 | cards.csv의 효과 칸에 글로 적기 ([카드 효과](CardEffects.md)) |
| 없던 효과 만들기 | `AbilityKind` 등에 값 추가 → 파서·설명 글 → 엔진 → 봇 → 테스트 |
| 연출 추가 | 이미 있는 이벤트면 `PlayCombatFx`, 없으면 `CombatEventType`부터 추가 |

## 10. 처음 해 볼 것

1. **중단점**을 `CombatEngine.PlayCard`와 `EndTurn`에 걸고 한 턴을 따라가 봐요. 4번과 5번의 순서가 그대로 보여요.
2. **테스트**를 읽어 봐요. [`EnrageTests`](../../Test/Assets/Tests/Core/EnrageTests.cs)는 격앙 → 폭주 → 탈진을 몇 줄로 보여 줘요. 화면 없이 전투 하나를 이렇게 만들어요.

   ```csharp
   var f = new Fight("W6");               // 매 턴 호소 6을 하는 넋
   f.Play("한6", Emotion.Longing);        // 카드를 만들어 바로 낸다
   f.EndTurn();
   Assert.AreEqual(44, f.Me.Sanity);      // 50 - 6
   ```

3. **기록 창**을 봐요. 에디터에서 플레이하면 상태 줄 아래 "기록" 버튼으로 전투에서 일어난 일을 글로 볼 수 있어요.

**실수하기 쉬운 곳**

- 화면에서 `run.Combat.PlayCard`를 직접 부르지 않아요. `run.PlayCard`를 써요.
- 특정 넋만을 위한 `if (id == …)`를 쓰지 않아요. `EnemyDef`에 기능 칸을 늘려요.
- 연출을 위해 전후 상태를 비교해 짐작하지 않아요. 이벤트를 늘려요.
- `EndTurn`이나 `EnemyAct`의 순서를 바꾸면 피해를 미리 계산하는 `IncomingSanityLoss`도 함께 고쳐요.
- `Core/Combat`을 고쳤으면 [전투 테스트](Combat.md#전투-테스트)를 돌려요.
