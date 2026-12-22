# 지도

[← 홈](Home.md)

**파일**: [MapGenerator.cs](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs) (Core), 화면은 [MapScreen.cs](../../Test/Assets/Scripts/Game/UI/RunView/MapScreen.cs#L90)

막마다 갈림길 지도를 하나 만들어요. **같은 랜덤이면 항상 같은 지도**라서 저장에는 지도를 넣지 않고, 시드로 다시 만들어요.

## 모양을 정하는 값

| 값 | 기본 | 뜻 |
|---|---|---|
| `MapFloors` | 8 | 층 수. 마지막 층은 보스, 그 앞 층은 모두 쉼터 |
| `MapLanes` | 7 | 가로 칸 수 |
| `MapPaths` | 6 | 아래에서 위로 긋는 길 수 |
| `Node*Weight` | 40/18/12/12/18 | 중반 전투/이벤트/쉼터/상점/엘리트 비율 |
| `EliteMinFloor` | 2 | 엘리트가 나올 수 있는 가장 낮은 층 (0부터) |
| `MapEarlyFloors` | 2 | 초반 구간 층 수 (1층부터) |
| `MapLateFloors` | 2 | 후반 구간 층 수 (쉼터 층 바로 앞까지) |
| `NodeEarly*Weight` | 50/30/5/15/0 | 초반 비율 (모두 0이면 중반 비율) |
| `NodeLate*Weight` | 30/15/15/10/30 | 후반 비율 (모두 0이면 중반 비율) |
| `MapForkVariety` | 1 | 갈림길 형제 칸을 되도록 다른 종류로 |
| `MapGuaranteeStop` | 1 | 이벤트·상점 없는 길을 없앤다 |
| `MapStartNodes` | 0 | 시작 층(0층) 칸 수. 0이면 길마다 무작위 (적어도 2곳) |
| `MapCandidates` | 16 | 모양 후보 수 (아래 조건을 가장 잘 맞춘 것을 씀) |
| `MapFloorNodesMin` / `Max` | 2 / 5 | 고르는 층의 층별 칸 수 범위 |
| `MapMaxStraight` | 3 | 고를 것 없이 이어지는 칸 수 최대 (0이면 제한 없음) |
| `MapForksMin` | 3 | 갈림길 최소 수 |
| `MapWidthMinPercent` | 50 | 가로 폭 사용 최소 % (고개 층 제외) |
| `MapChokeFloor` / `Width` | 0 / 1 | 고개: 모든 길이 모이는 층 (0이면 없음)과 그 층의 칸 수 (1~2) |

막 에셋(`ActDataSO`)의 `mapFloors`·`mapLanes`·`mapPaths`와 `groupPercent`(넋 묶음 확률)가 0이 아니면 그 막만 다르게 만들어요 ([`RuleSet.ForAct`](../../Test/Assets/Scripts/Core/Run/Rules.cs#L168)). 화면은 `RunController.MapRules`를 읽어요.

## 만드는 순서

[`Generate`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L46)

```mermaid
flowchart TD
    A["모양 후보 × MapCandidates<br/>(DrawShape: 길 긋기 → 층별 정리 → 보스 잇기)"] --> B["모양 조건 점수 (ShapePenalty)<br/>가장 잘 맞춘 후보를 고름"]
    B --> D["칸 종류 정하기 (PickType)"]
    D --> G["경로 보장 (GuaranteeStops)"]
    G --> E["전투·엘리트 칸에 넋 넣기 (PickEnemy)"]
```

아래 설명은 기본값(8층, 가로 7칸, 길 6개) 기준이에요.

### 0. 언제, 무엇으로 만드나

- 막에 들어설 때 `RunController`가 [`BuildActMap`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L66)으로 `MapGenerator.Generate`를 불러요. 지도 미리보기 창도 같은 함수를 써요.
- 랜덤은 `SeedRandom(시드, RngMap, 막 번호, 0)`. **시드와 막이 같으면 지도도 항상 같아요.**
- 보스는 그보다 먼저 [`PlanBoss()`](../../Test/Assets/Scripts/Core/Run/RunController.Nodes.cs#L13)로 정해 넘겨요. 첫 클리어 전에는 막의 `StoryBossIndex` 보스로 고정, 그 뒤에는 막별 랜덤으로 후보 중 하나예요.
- 규칙은 `RuleSet.ForAct(막)`. 막 에셋에 층·가로 칸·길 수가 있으면 그 막만 모양이 달라져요.

층의 역할 (0부터 셈, 구간은 [`BandOf`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L284)):

```
7층  보스 (1칸)
6층  쉼터 층 (모두 쉼터)
5층  후반 ┐
4층  후반 ┘ MapLateFloors=2
3층  중반
2층  초반 ┐
1층  초반 ┘ MapEarlyFloors=2
0층  첫 층 (모두 전투, 초반 넋)
```

### 1. 모양 후보 고르기

[`Generate`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L55)는 모양을 한 번에 정하지 않고 **후보를 `MapCandidates`(16)장** 만들어요. 후보마다 지도 랜덤에서 뽑은 시드로 따로 만들어서, 시드가 같으면 같은 후보·같은 선택이 나와요.

각 후보는 `DrawShape`(아래 1-1~1-2)로 만들고 `ShapePenalty`로 조건을 못 맞춘 정도를 매겨요. 점수가 가장 낮은 후보(같으면 가로 폭이 넓은 것)를 써요. 0이면 모든 조건을 통과한 거예요. 다 못 맞춰도 가장 나은 후보를 쓰고, 지도 미리보기 창이 못 맞춘 조건을 보여 줘요.

| 조건 | 점수 |
|---|---|
| 고르는 층 칸 수가 `MapFloorNodesMin`~`Max` 밖 | 모자라거나 넘친 칸 × 10 |
| 고를 것 없는 구간 > `MapMaxStraight` | 넘친 칸 × 10 |
| 갈림길 < `MapForksMin` | 모자란 수 × 10 |
| 가로 폭 사용 < `MapWidthMinPercent`% (고개 층 제외) | 모자란 %p |
| 고개 층 칸 > `MapChokeWidth` | 넘친 칸 × 20 |
| 시작 칸 수 ≠ `MapStartNodes` (길 수·가로 칸·고개 때문에 못 만든 경우) | 차이 × 10 |

**고개** (`MapChokeFloor`가 1~쉼터 앞 층이면): 후보마다 고개 칸 위치(`MapChokeWidth`칸)를 정하고, 길의 시작 칸과 걸음을 고개에 닿을 수 있는 쪽으로만 골라요. 그래서 모든 길이 그 층의 1~2칸으로 모였다가 다시 퍼져요.

### 1-1. 길 긋기 (지도 모양)

0~6층을 가로 7칸 격자로 보고 **길을 6번** 그어요. 길 하나는:

1. 0층 시작 칸을 골라요.
   - `MapStartNodes`가 0이면 길마다 무작위, 두 번째 길은 첫 길과 다른 칸에서 시작해요 (시작점이 적어도 두 곳).
   - `MapStartNodes`가 N이면 서로 다른 시작 칸 N개를 먼저 뽑고, 앞의 N개 길이 하나씩 맡은 뒤 남은 길은 그중 아무 곳에서 출발해요. 그래서 0층은 정확히 N칸이에요 (길 수보다 많으면 길을 그만큼 더 긋고, 가로 칸·고개로 닿을 수 있는 칸보다 많으면 그만큼만).
2. 한 층 오를 때마다 왼쪽 위·바로 위·오른쪽 위 중 하나로 가요.
3. 이미 그은 길과 **엇갈리는 방향은 빼요** ([`Crosses`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L345)). 바로 위는 항상 가능해요.
4. 지나는 자리에 칸이 없으면 만들고, 아래 칸과 위 칸을 `Next`/`Prev`로 이어요.

결과:
- 여러 길이 같은 칸을 지나면 **합류**, 한 칸에서 서로 다른 위 칸으로 나가면 **갈림길**.
- 한 번도 안 지난 자리는 칸이 없어서 층마다 칸 수가 달라요 (최대 7칸).

### 1-2. 정리와 보스

- 층마다 칸을 왼쪽부터 늘어놓고 `Index`를 붙여요 (저장에 쓰는 번호).
- 보스 칸 하나를 7층 가운데에 두고 **6층의 모든 칸과 이어요.**

### 3. 칸 종류 정하기

[`PickType`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L361) — 아래층부터 위로, 같은 층은 왼쪽부터 정해요.

- 0층은 전투, 6층은 쉼터로 고정.
- 나머지는 **구간별 비율**로 굴려요 ([`RollType`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L388)).

| 구간 | 전투 | 이벤트 | 쉼터 | 상점 | 엘리트 |
|---|---|---|---|---|---|
| 초반 1~2층 | 50 | 30 | 5 | 15 | 0 |
| 중반 3층 | 40 | 18 | 12 | 12 | 18 |
| 후반 4~5층 | 30 | 15 | 15 | 10 | 30 |

- 보상 풀이 비면 상점 → 전투. 엘리트 목록이 비었거나 `EliteMinFloor`(2층)보다 낮으면 엘리트 → 전투.
- 다시 굴리기 (6번까지):
  - **반드시 피함**: 쉼터·상점·엘리트가 바로 아래 칸과 같은 종류로 이어짐. 5층의 쉼터 (6층이 모두 쉼터라서).
  - **되도록 피함**: 같은 칸에서 갈라진 형제 칸과 같은 종류 (`MapForkVariety`).
  - 6번 안에 못 정하면 "반드시" 조건만 맞은 첫 결과를 쓰고, 그것도 없으면 전투.

### 4. 경로 보장

[`GuaranteeStops`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L304) (`MapGuaranteeStop`)

- 0층에서 6층까지 **이벤트·상점을 한 번도 안 지나는 길**이 있는지 검사해요.
  - "0층에서 쉬지 않고 닿는 칸"과 "6층까지 쉬지 않고 닿는 칸"을 구하고, 둘 다에 속하는 칸이 그런 길 위의 칸이에요.
- 있으면 그 길 위의 칸 하나(전투 우선, 지도 랜덤으로 고름)를 **이벤트로 바꿔요.** 없어질 때까지 반복해요.

### 5. 넋 넣기

[`PickEnemy`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L410), 후보는 [`NormalPool`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L294)

- **전투**: 0~2층은 **초반 넋**(`EnemyDef.Early`, enemies.csv `초반`)만, 3층부터는 초반 넋이 아닌 넋만. 해당 넋이 없으면 전체 목록.
- **엘리트**: 막의 엘리트 목록.
- 바로 아래 칸과 같은 넋이면 3번까지 다시 뽑아요.

### 6. 넋 묶음

[`PlaceGroups`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L109), 데이터는 groups.csv ([데이터](Data.md))

- 초반 구간 뒤(3층부터)의 **일반 전투 칸**을 `NodeGroupPercent`(%) 확률로 넋 2~3명의 묶음으로 바꿔요. 막마다 다르게 하려면 막 에셋의 `groupPercent`를 써요 (지금 2·3막은 40, 1막은 0이라 규칙 값 20). 초반 구간·엘리트·보스·이벤트 전투에는 나오지 않아요.
- 다른 것을 모두 정한 뒤 마지막에 해요. 그래서 확률이나 묶음을 바꿔도 지도 모양·칸 종류·나머지 칸의 넋은 그대로예요.
- 칸의 넋은 [`MapNode.Enemies`](../../Test/Assets/Scripts/Core/Run/MapGenerator.cs#L22)로 읽어요. `MapNode.Enemy`는 가장 왼쪽 넋이에요.
- 지도에서는 칸에 "×2"가 붙고, 감정 색 테두리를 넋 수만큼 나눠 칠해요.

## 이동과 보이는 범위

- `RunController.Choices`: 막의 시작이면 0층 전부, 아니면 서 있는 칸의 `Next`.
- `Path`: 층마다 지나온 칸의 `Index`. 저장은 이것만 남기고, 이어하기 때 시드로 지도를 다시 만든 뒤 `Path`를 따라 위치를 찾아요. 생성 순서·지도 규칙이 바뀌면 지도가 달라지니 저장 버전과 `MapWeightKey`로 막아요.
- [`IsRevealed`](../../Test/Assets/Scripts/Core/Run/RunController.cs#L116): 넋의 **이름·한**이 보이는 칸 = 보스, 지나온 층, 지금 고를 수 있는 칸, 점괘로 비춘 층.
- **점괘** (이벤트 효과 `RevealNext`): `revealedFloor = 지금 층 + 1 + MapRevealFloors`까지 넋을 보여 줘요.
- 그 밖의 전투·엘리트 칸은 넋의 **감정 색 테두리**와 툴팁 "○○의 기운이 느껴진다"만 보여요. 봇의 `NodeScore`도 덱에 가장 많은 감정과 맞는 넋을 조금 더 좋게 봐요.

## 고칠 때 주의

- 지도 항목(층 수·가로 칸·길 수·구간별 칸 비율·`EliteMinFloor`·갈림길 다양성·경로 보장·묶음 확률, `MapWeightKey`에 모음)을 바꾸면 **진행 중인 저장은 이어할 수 없어요.** 저장에 이 값들을 기록해 두고 불러올 때 비교해요 ([저장과 시드](Save.md)).
- 칸 종류를 늘리려면 `NodeType`에 값을 더하고, `RollType`·`ChooseNode`·지도 화면·봇의 `NodeScore`를 함께 고쳐요.
- 지도 생성에서 랜덤을 부르는 순서를 바꾸면 같은 시드라도 지도가 달라져요. 예전 저장의 지나온 길이 맞지 않게 되니 `RunSave.CurrentVersion`을 올려요.
