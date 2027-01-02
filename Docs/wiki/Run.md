# 런 진행

[← 홈](Home.md)

**파일** (Core, `partial class RunController`):
- [RunController.cs](../../Test/Assets/Scripts/Core/Run/RunController.cs): 상태, 생성, 랜덤, 저장·불러오기, 유물·엽전 도우미
- [RunController.Nodes.cs](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs): 막 이동, 지도와 칸 고르기·들어가기, 쉼터·상점·이벤트
- [RunController.Combat.cs](../../Test/Assets/Scripts/Core/Run/RunController.Combat.cs): 전투 시작·끝(`Sync`), 전투 입력, 테스트용 치트
- [RunController.Reward.cs](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs): 전투 보상, 보스 유물 고르기, 덱에서 카드 고르기

한 판(런)의 모든 상태를 들고 있는 순수 C# 클래스예요. 덱·정신력·엽전·동티·유물·플래그가 칸 사이에 이어지고, 화면과 봇은 **공개 입력 메서드만** 불러 런을 진행해요.

## 상태 머신

`RunController.Phase`(`RunPhase`)가 지금 무엇을 기다리는지 나타내요.

```mermaid
stateDiagram-v2
    [*] --> Map
    Map --> Combat: ChooseNode (전투·엘리트·보스)
    Map --> Event: ChooseNode (이벤트)
    Map --> Rest: ChooseNode (쉼터)
    Map --> Shop: ChooseNode (상점)
    Combat --> Reward: Sync (이김)
    Combat --> RelicPick: Sync (1·2막 보스를 이김)
    Combat --> Defeat: Sync (짐)
    Combat --> Victory: Sync (3막 보스를 이김)
    RelicPick --> Reward: PickRelic / SkipRelic
    Reward --> Map: PickReward / SkipReward → 다음 층
    Rest --> Map: 숨 돌리기 / 정화
    Rest --> CardPick: 단련
    Shop --> CardPick: 카드 제거
    CardPick --> Rest: 취소
    CardPick --> Shop: 고름 · 취소
    CardPick --> Map: 단련 완료
    Shop --> Map: LeaveShop
    Event --> Map: EventChoose
    Event --> Combat: 이벤트 전투
    Event --> Reward: 보상 열기 · 계열 고르기
    Event --> CardPick: 제거·강화·복제·변환
```

| 단계 | 입력 메서드 |
|---|---|
| Map | `ChooseNode(index)` — index는 `Choices` 기준 |
| Combat | `PlayCard(손패, 넋)`, `EndTurn()`, `Appease(넋)` — 엔진에 넘긴 뒤 안에서 `Sync()`까지 부른다 (엔진을 직접 부르지 않는다) |
| Reward | `PickReward`, `SkipReward` |
| RelicPick | `PickRelic`, `SkipRelic` |
| Rest | `RestChoose(0 숨 돌리기 / 1 정화 / 2 단련)` |
| Event | `EventChoose(index)` — index는 `EventOptions`(보이는 선택지) 기준 |
| Shop | `BuyItem`, `BuyRemove`, `BuyPurify`, `LeaveShop` |
| CardPick | `PickDeckCard(index)` — index는 `Deck` 기준, `CancelPick` |

잘못된 단계에서 부르면 아무 일도 하지 않고 돌아가요. 그래서 화면이 늦게 다시 그려져도 상태가 깨지지 않아요.

## 런 시작

[생성자](../../Test/Assets/Scripts/Core/Run/RunController.cs#L158)

1. `RunData.Rules`를 **복사**하고 `Sanitize()`로 깨지는 값만 막아요. 런 도중에 에셋을 바꿔도 이 런에는 영향이 없어요.
2. 시작 덱·보상 풀·이벤트 카드와 그 강화형을 `cardsById`에 등록해요 (저장의 id → 카드 찾기용).
3. 정신력·엽전을 **캐릭터** 값으로 채워요 (`Character.StartSanity`/`StartGold`, 비면 `RuleSet` 값). 캐릭터의 시작 유물을 `AddRelic`으로 얻어요 (최대 정신력 같은 시작 보너스도 이때 적용).
4. `PlanBoss()` → `BuildMap()` → `EnterMap()`.

### 캐릭터

[`RunData.ForCharacter`](../../Test/Assets/Scripts/Core/Data/RunData.cs#L57)가 런 데이터를 캐릭터에 맞춰요. `RunController`는 결과만 받아요 (`Character` = `data.CharacterOrDefault`).

- 시작 덱 = 공용 + 그 캐릭터의 시작 덱, 보상 풀 = 그 캐릭터의 카드 풀.
- 공용 카드(`CommonRewardPool`)는 상점의 공용 칸과 이벤트 `PickCommonCard`에서만 나와요. 전투 보상과 변환에는 안 나와서 계열을 맞추기 쉬워요. 캐릭터에게 자기 카드가 하나도 없으면 공용이 보상을 대신해요.
- 유물: **다른 캐릭터의 시작 유물은 빼요** (보상·상점에 안 나옴). 자기 시작 유물은 항상 들어가요.
- 캐릭터가 하나도 없는 데이터는 그대로 쓰고, 주인공은 `CharacterDef.Default()`(달래)예요.
- 전투의 주인공 이름은 `CombatEngine` 생성자의 `playerName`으로 넘기고 `Combat.Player.Name`으로 읽어요 (대사 조사는 `Josa`).

`startAct`를 주면 그 막에서 바로 시작하는 테스트 런이에요 (덱·정신력은 처음 상태). 완주해도 프로필에 기록하지 않아요.

## 칸 하나의 흐름

```mermaid
sequenceDiagram
    participant V as RunView / 봇
    participant R as RunController
    participant C as CombatEngine
    V->>R: ChooseNode(i)
    R->>R: checkpoint.EnteredNode = i, rng = 칸별 랜덤
    R->>C: StartCombat → new CombatEngine, Begin()
    loop 내 턴
        V->>R: PlayCard / EndTurn / Appease
        R->>C: 같은 입력
        R->>R: Sync()
    end
    R->>R: Sync: 이김 → 동티 정산 → 플래그 → 엽전·유물 → 푸른 불
    R-->>V: Phase = Reward (또는 RelicPick)
    V->>R: PickReward / SkipReward
    R->>R: EndNode → Floor++ → EnterMap (새 저장 지점)
```

- [`ChooseNode`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L85): 저장 지점에 들어간 칸 번호를 적고, **칸 전용 랜덤**(`MakeRng(RngNode, 막*100+층, 칸)`)을 만든 뒤 칸 종류에 따라 갈라져요.
- [`EndNode`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L133): 막 보스를 넘었으면 `StartNextAct`, 아니면 다음 층으로.
- [`StartNextAct`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L28): 최대 정신력의 `ActClearHealPercent`%를 회복하고, 이번 막에 쓴 이벤트 기록을 비운 뒤 새 보스·지도를 만들어요.

## 전투 시작과 끝

[`StartCombat`](../../Test/Assets/Scripts/Core/Run/RunController.Combat.cs#L12)이 전투 밖 상태를 전투로 넘겨요.

- **시작 격앙**: 동티가 `DongtiAlertAt`(80) 이상이면 +1, `무거운 짐` 유물이 있으면 +`BurdenStartAgitation`.
- **첫 턴 방어·신력**: 유물(StartWard/StartPower) + 이벤트 플래그 `lit_shrine`(한 번 쓰면 사라짐), 보스전이면 `last_table_prepared`.
- 전투의 `OnLog`·`OnEvent`를 런의 `OnLog`·`OnCombatEvent`로 그대로 넘기고, 빚이 생기면 동티를 올려요.

[`Sync`](../../Test/Assets/Scripts/Core/Run/RunController.Combat.cs#L88)가 전투 결과를 런에 반영해요. `private`이라 밖에서 부를 수 없고, [전투 입력 함수](../../Test/Assets/Scripts/Core/Run/RunController.Combat.cs#L58)가 입력마다 불러요.

1. 졌으면 `Defeat`.
2. 이겼으면 정신력을 가져오고, **마지막 막 보스가 아니면** `SettleDongti()`(동티 100이면 발동, 정신력 0이면 패배).
3. 넋의 `SetFlagOnVictory` 플래그를 남겨요.
4. 3막 보스면 `Victory`. 1·2막 보스면 `actClearedPending`을 켜요.
5. 엽전(엘리트·이벤트 전투면 유물도), 보스가 아니면 `BlueFireChance`% 확률로 푸른 불 회복.
6. 막 보스면 유물 고르기, 아니면 카드 보상.

## 쉼터

[`RestChoose`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L147)

| 선택 | 효과 |
|---|---|
| 0 숨 돌리기 | 최대 정신력의 `RestHealPercent`% 회복 |
| 1 굿으로 정화 | 동티 −`PurifyAmount` |
| 2 단련 | `CardPick(Upgrade)`로 카드 1장 강화. 취소하면 쉼터로 돌아옴 |

## 상점

[`BeginShop`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L174)

- 이벤트 플래그를 먼저 정산해요: `owes_medicine`(외상 갚기), `talisman_discount`(이번 상점 부적 할인).
- 카드 `ShopCards`장을 **등급을 굴려** 고르고, 값은 등급별(`ShopCardPrice*`)이에요. 유물은 `ShopRelics`개, 그 뒤에 공용 카드 `ShopCommonCards`장을 같은 방식·같은 값으로 놓아요.
- 카드 제거는 `ShopRemoveBase + 제거한 횟수 × ShopRemoveStep`, 정화는 상점마다 한 번.

## 이벤트

[`BeginEvent`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L287) → [`EventChoose`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L341) → [`ApplyEffect`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L425)

1. **고르기** ([`PickEvent`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L317)): 이번 막의 이벤트 중 `RequireFlag`가 맞고 아직 안 나온 것. 다 나왔으면 나온 것 중에서.
2. **선택지 거르기**: `RequireFlag`가 없거나 `HideIfFlag`가 있는 선택지는 숨겨요. 하나도 안 남으면 그냥 지나가요.
3. **고르면**: 엽전을 치르고, 결과 글이 "화자: 대사" 꼴이면 `OnSpeech`로 내보내요.
4. **효과 적용**: 효과를 차례로 적용해요.
   - `Chance`가 있으면 확률로 굴리고, `OnFail` 효과는 바로 앞 굴림이 실패했을 때만 적용해요 (성공/실패 갈림).
   - 덱 고르기·보상·전투처럼 **다음 화면이 필요한 효과는 바로 실행하지 않고** `pending…`에 모아요.
5. **정산**: 정신력 0이면 패배, 동티를 정산해요.
6. **다음 화면**: 카드 고르기(제거·강화·복제·변환)를 먼저 하고, 그다음 전투 > 계열 고르기 > 공용 카드 고르기 > 보상 열기 > 다음 층 순으로 하나만 열어요.

이벤트 효과 종류는 [`EffectType`](../../Test/Assets/Scripts/Core/Data/EventDefs.cs#L4)에 있어요. 새 효과는 enum 끝에 더하고 `ApplyEffect`에 처리를 넣어요. 카드와 관련된 것은 이래요.

| 효과 | 하는 일 | 칸 |
|---|---|---|
| `OpenReward` | 카드 보상 화면 열기 | Amount = 최소 등급 (0 일반, 1 고급, 2 희귀) |
| `TransformCard` | 덱의 카드 1장을 같은 등급의 다른 보상 카드로 | — |
| `PickFamilyCard` | 한 계열의 카드 중 하나 고르기 | Arg = 계열 (비면 덱에 가장 많은 계열) |
| `PickCommonCard` | 공용 카드 중 하나 고르기 | — |
| `RemoveCard` · `UpgradeCard` · `DuplicateCard` | 덱의 카드 1장 없애기 · 강화 · 복제 | — |

## 카드 고르기 화면 (CardPick)

[`BeginPick`](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L265)은 쉼터·상점·이벤트가 같이 써요. 끝났을 때(`onDone`)와 취소했을 때(`onCancel`) 할 일을 넘겨받아요.

- 고를 수 있는 카드가 없으면 화면을 열지 않고 바로 다음으로 넘어가요.
- 용도별 조건 (`IsPickable`): 강화는 강화형이 있는 카드만, 복제는 저주 제외, 제거·변환은 모두.
- 변환 ([`TransformTarget`](../../Test/Assets/Scripts/Core/Run/RunController.Reward.cs#L245)): 같은 등급의 다른 보상 카드. 없으면 아무 보상 카드.

## 고칠 때 주의

- **칸 안의 랜덤은 반드시 `rng` 필드**를 써요. 다른 랜덤을 쓰면 불러오기 뒤 결과가 달라져요 ([저장과 시드](Save.md)).
- 새 입력 메서드를 만들면 `Phase` 검사로 시작하고, 화면에서는 `Do(...)`로 감싸요 ([화면](Screen.md)).
- 이벤트·플래그로 다음 전투에 무언가를 넘길 때는 지금처럼 **플래그**를 써요. 플래그는 저장에 들어가요.
