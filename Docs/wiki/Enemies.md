# 넋 기믹

[← 홈](Home.md)

**파일**: [EnemyDefs.cs](../../Test/Assets/Scripts/Core/Data/EnemyDefs.cs#L92) (정의), [PatternText.cs](../../Test/Assets/Scripts/Core/Combat/PatternText.cs#L24) (행동 패턴 글), [CombatEngine.Gimmicks.cs](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs) (쌓임·소환수·단계 전환), [CombatEngine.Enemy.cs](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Enemy.cs) (행동·호소·공양)

넋은 **데이터로만** 달라져요. 특정 넋 id로 분기하는 코드는 없고, `EnemyDef`의 기능 칸을 채우면 그 기믹이 켜져요.

## 넋 카드와 행동 패턴

넋의 행동 하나는 **넋 카드**(`EnemyCardDef`) 한 장이에요. 달래의 카드(`CardDef`)와 부모(`CardBase`: 이름·설명·효과)가 같고, 하는 일도 같은 [`Ability`](CardEffects.md) 목록이에요. 공양 비용(`AppeaseCost`)만 따로 있어요.

넋 카드가 쓸 수 있는 효과는 넷이고, 적힌 순서대로 일어나요. 공양으로 막히면 뒤의 효과도 일어나지 않아요.
- **호소** (`Attack`, 달래의 공격과 같은 종류): 맨 앞에 하나만
- **연타** (`MultiHit`): 호소 바로 뒤에. 그 호소를 여러 번 해요 ([규칙](Combat.md#연타))
- **감정 바꾸기** (`SetEmotion`): 넋 자신의 감정
- **버프·디버프** (`Status`): 매달림도 손패감소 1턴이에요

enemies.csv `패턴` 칸에 카드를 공백으로 적어요. 넋은 이 순서를 끝까지 돌고 처음부터 반복해요.

| 글 | 행동 | 효과 |
|---|---|---|
| `W6` | 호소 6 | 정신력 피해 (격앙·쌓임·폭주·부적 반영) |
| `W4x3` | 연타: 호소 4를 3번 | 강한 호소도 `H6x3/5`처럼 적어요 |
| `H18/6` | 강한 호소 18 | 정신력 6으로 공양하면 막을 수 있어요 |
| `C1` | 매달림 1 | 다음 턴 손패 −1 |
| `SL` `SF` `SR` | 감정 변화 | 그리움 / 두려움 / 원망으로 |
| `BD3/2` `BT2/2` `BW4/2` | 넋 자신에게 버프 | 주는 피해 +3 / 받는 피해 −2 / 턴방어 4, `/` 뒤는 턴 (없으면 전투 내내) |
| `XD2/2` `XT3/2` `XP3/3` `XC1/2` | 달래에게 디버프 | 주는 피해 −2 / 받는 피해 +3 / 턴피해 3 / 손패감소 1 |
| `W8+XT3/2` | 행동 + 모듈 | 호소한 뒤 디버프도 붙여요. `+`로 여럿을 이을 수 있고, 뒤에는 버프·디버프와 `C1`만 와요 |

버프·디버프의 규칙은 [전투 › 버프 · 디버프](Combat.md#버프--디버프)에 있어요.

### 이름 있는 넋 카드

enemy_cards.csv에 카드를 만들고 패턴 칸에서 `#id`로 불러요 (예: `W5 #hunger W7`). 여러 넋이 같은 카드를 써도 돼요. 예고 상자의 "다음 행동" 자리에 카드 이름이 나와요 (넋이 여럿이면 툴팁에만).

| 칸 | 적는 것 |
|---|---|
| `id` `이름` | 패턴에서 부르는 이름 / 화면에 보이는 이름 |
| `효과` | `호소5 상대[손패감소1,1턴]`, `호소4 연타3`, `자신[주는피해+2,2턴]`, `감정=두려움`. 달래가 **상대**, 넋이 **자신**이에요 (`AbilityText.ParseEnemy`) |
| `공양` | 정신력 비용. 호소하는 카드에만, 빈칸이면 막을 수 없는 호소 |

지금 있는 카드 (이름·수치 모두 임시 초안). 일반 넋 대부분이 저마다 1번 카드로 써요. 뒷막에는 앞 막 카드의 강화판이 나와요.

| 카드 | 쓰는 넋 | 막 |
|---|---|---|
| 도깨비장난 `trick` | 도깨비불 | 1 |
| 허기 `hunger` | 허기귀 | 1 |
| 버티고 서기 `stand_firm` | 장승귀 | 1 |
| 길 묻기 `ask_way` | 길 잃은 혼 | 1 |

에셋은 `EnemyCardDataSO`(`Assets/Data/EnemyCards`)이고, 넋 에셋의 패턴이 직접 가리켜요.

### 섞기

enemies.csv `행동방식` 칸에 `섞기`를 적은 넋(`EnemyDef.Shuffle`)은 카드를 섞어 써요. 빈칸이면 순서대로예요. 지금은 허기귀 등이 섞어요.
- 첫 행동은 언제나 패턴의 첫 카드예요 (단계가 바뀔 때도).
- 한 바퀴에 카드마다 한 번씩 쓰고, 바퀴가 바뀔 때 같은 카드가 바로 이어지지 않아요.
- 덱과 같은 칸 안 랜덤을 써서, 이어하기를 해도 순서가 같아요.

예: `W10 C1 SR W12 W14 SF W16`

## 기능 칸

| 기믹 | 칸 | 동작 |
|---|---|---|
| **쌓임** (`Stack`) | 이름, 턴당, 피해 시, 피해당, 한계, 폭발 | 넋의 차례 끝마다 +턴당, 호소가 방어를 뚫으면 +피해 시. 쌓임 1당 호소 +피해당. 한계에 닿으면 폭발 피해를 주고 0으로. 카드의 `쌓임풀기`로 줄여요 |
| **소환** (`Summon`) | 소환수 이름·한·피해, 처음 수, 주기, 한 번에 수, 최대, 약점 턴, 약점 배율 | 소환수가 있으면 **카드 피해를 소환수가 먼저 받아요.** 소환수는 매 턴 마리당 피해. 모두 달래면 본체가 약점 턴 동안 배율(%)만큼 더 받아요. 주기마다 새로 나오면 약점은 끝나요 |
| **넋의 방어** (`WardPerTurn`) | 넋방어 | 넋의 차례 끝에 쌓여 내 턴 동안 카드 피해를 먼저 막아요. 다음 넋 차례 시작에 0 |
| **엄마의 도움** (`AllyWardPerTurn`) | 아군방어, 아군방어플래그, 아군방어보너스 | 내 턴 시작마다 달래에게 방어. 플래그가 있으면 보너스만큼 더 |
| **공양** | 패턴의 `H값/비용` | [전투 › 공양](Combat.md#공양) |
| **2단계** (`NextPhase`) | 다음단계 (넋 id) | 한이 0이 되면 그 넋으로 바뀌어 이어 싸워요 |
| **초반 넋** (`Early`) | 초반 (O / 빈칸) | 일반 넋 전용. 지도의 첫 층·초반 구간(`MapEarlyFloors`) 전투에만 나오고, 그 뒤 층에는 나오지 않아요. 지금은 막마다 한이 가장 낮은 2마리 ([지도](Map.md#만드는-순서)) |

- 쌓임 처리: [`TickStacks`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L87), [`ReduceEnemyStacks`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L111)
- 소환 처리: [`MinionsAct`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L62), [`TickSummon`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L71), [`DealHanDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L289)

## 2단계 보스

[`ResolveEnemyDown`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L33)

1. 1단계의 끝 대사(`OutroLines`)를 말해요.
2. 같은 `EnemyUnit`의 `Def`를 다음 단계로 바꾸고 한·감정·행동 순서·절반 대사 여부를 새로 시작해요. `EnemyPhaseChanged` 이벤트.
3. [`SetupTraits`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.Gimmicks.cs#L12)로 쌓임·넋 방어·약점·탈진·공양·소환수를 초기화해요.
4. **격앙이 있으면 0으로 가라앉혀요** (`EnemyCalmed`).
5. 2단계 시작 대사.

이어지는 것: 정신력, 덱·손패, 내 방어, 공명, 부적.

2단계는 `EnemyDataSO.ToDef`에서 최대 3단계까지만 따라가요 (서로 물려 있어도 무한 반복하지 않게).

## 대사와 복선

| 칸 | 언제 |
|---|---|
| `IntroLines` | 전투 시작 (2단계는 단계가 바뀔 때) |
| `HalfLines` | 한이 처음으로 절반 아래로 내려갈 때 |
| `OutroLines` | 한이 풀렸을 때 |
| `AltFlags` + `AltIntroLines` / `AltHalfLines` | 플래그 중 하나라도 있으면 시작·절반 대사를 바꿔요 |
| `SetFlagOnVictory` | 이기면 이 플래그를 남겨요 (다음 이벤트·대사 분기용) |

대사는 "화자: 대사"로 적어요. [`DialogueLine.Parse`](../../Test/Assets/Scripts/Core/Combat/CombatEvents.cs)가 화자와 글을 나눠요. 대사는 시트가 아니라 **에셋에서** 관리해요. 화면에는 한 번에 한 넋의 대사만 떠요 ([대사 띠](Screen.md#대사)).

## 막 구성

`ActDataSO`가 막마다 일반 넋·엘리트·보스 후보·이벤트·스토리 보스 번호를 가져요. 시트로 새 넋을 만들면 **막 에셋 목록에 넣어야** 등장해요.

## 넋 묶음

groups.csv 한 줄이 묶음 하나예요 (에셋은 `EnemyGroupDataSO`). 일반 전투 칸에 함께 나와요 ([지도](Map.md)).

- 원래 넋을 [`Scaled`](../../Test/Assets/Scripts/Core/Data/EnemyDefs.cs#L124)로 약하게 만든 복사본을 써요. `한%`는 한·소환수의 한·넋의 방어에, `호소%`는 호소·소환수 피해·폭발 피해에 곱해요.
- 격앙 1당 호소 +N, 쌓임 1당 호소 +N 같은 작은 덧셈은 배율을 받지 않아요. 그래서 격앙이 쌓이면 묶음이 생각보다 아플 수 있어요.
- 이기면 묶음에 있던 넋들의 `SetFlagOnVictory`를 모두 남겨요.

## 겉모습 (Game)

- `EnemyDataSO`의 `art`/`artAttack`/`artCast`/`artHit`이 있으면 그 그림을 자세마다 써요 (`EnemyFigure`). 호소 때 공격, 그 밖의 행동 때 기운, 한이 깎일 때 맞음.
- 그림이 없으면 `lookPrefab`의 도형 프리팹(`Assets/Prefabs/Figures/Looks/`, `EnemyLookView`), 비어 있으면 감정 색 넋불(`UiLibrary`의 `defaultEnemyLook`)이에요.

## 새 기믹을 더하려면

1. `EnemyDef`에 칸을 더하고 (전투 중에 변하는 값은 `EnemyUnit`에), 동작은 `CombatEngine.Gimmicks.cs`에 함수로 만들어 알맞은 자리(`StartTurn`·`EndTurn` 단계·`DealHanDamage`)에서 불러요.
2. 단계가 바뀔 때 초기화가 필요하면 `SetupTraits`에 넣어요.
3. 넋의 차례에 정신력을 깎으면 `IncomingSanityLoss()`에도 같은 순서로 넣어요.
4. `EnemyDataSO`(필드·`ToDef`)와 `DataSheets.cs`의 넋 칸 정의를 늘려요.
5. 화면에 보이려면 전투 이벤트를 늘리고 `EnemyStatusText`·`CombatPlayback`을 고쳐요.
