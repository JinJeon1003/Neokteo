# 데이터 파이프라인

[← 홈](Home.md)

**파일**: [DataSheets.cs](../../Test/Assets/Scripts/Editor/DataSheets/DataSheets.cs) (CSV ↔ 에셋), [Csv.cs](../../Test/Assets/Scripts/Editor/DataSheets/Csv.cs), [GoogleSheetWindow.cs](../../Test/Assets/Scripts/Editor/DataSheets/GoogleSheetWindow.cs), [GameDatabaseSO.cs](../../Test/Assets/Scripts/Game/Data/GameDatabaseSO.cs#L78), [Rules.cs](../../Test/Assets/Scripts/Core/Run/Rules.cs)

## 흐름

```mermaid
flowchart LR
    GS["구글 시트<br/>(cards · enemies · relics · rules · characters · groups · enemy_cards 탭)"] -->|"구글 시트에서 받아 가져오기"| CSV["DataSheets/*.csv<br/>(UTF-8)"]
    CSV -->|"가져오기 (CSV → 에셋)"| SO["Assets/Data/*.asset<br/>CardDataSO · EnemyDataSO · RelicDataSO · RulesSO"]
    SO -->|"내보내기 (에셋 → CSV)"| CSV
    SO --> DB["Season1Database<br/>(GameDatabaseSO)"]
    DB -->|"BuildRunData()<br/>*DataSO.ToDef()"| RD["RunData (Core)"]
    RD --> RC["RunController"]
    S1["Season1Data.CreateRunData()<br/>(코드 속 비상용)"] -.->|"Database가 비었을 때"| RD
```

## 무엇을 어디서 고치나

| 내용 | 기준 | 고치는 곳 |
|---|---|---|
| 카드·넋·유물 수치, 카드 효과 글·계열·등급, 넋 패턴 | **시트** | cards / enemies / relics.csv (또는 구글 시트) |
| 시작 덱·보상 풀·이벤트 카드 구성 | **시트** | cards.csv `캐릭터`(비면 공용)·`시작덱`·`보상`·`이벤트카드` 칸 |
| 캐릭터 시작 정신력·엽전·시작 유물 | **시트** | characters.csv (빈칸=규칙 값, 시작유물은 유물 id를 띄어쓰기로) |
| 넋 카드 (이름 있는 넋의 행동) | **시트** | enemy_cards.csv: `이름`, `효과`, `공양`. enemies.csv `패턴`에서 `#id`로 불러요 ([넋 기믹](Enemies.md#이름-있는-넋-카드)) |
| 넋 묶음 (한 칸에 함께 나오는 넋) | **시트** | groups.csv: `막`, `넋`(id 2~3개를 왼쪽부터 띄어쓰기로), `한%`·`호소%`(빈칸=100) |
| 캐릭터 그림(자세 4개) | **에셋** | `CharacterDataSO` |
| 밸런스 규칙 (`RuleSet`) | **시트** | rules.csv |
| 그림(Art)·대사·이벤트·막 구성·유물 아이콘 글자 | **에셋** | 인스펙터, 카드 에디터(그림) |

시트가 기준인 값을 인스펙터에서 고치면 **다음 가져오기 때 시트 값으로 덮여요.**

## 가져오기

[`DataSheets.Import`](../../Test/Assets/Scripts/Editor/DataSheets/DataSheets.cs#L635)

1. **모두 읽고 검사**만 해요 (아직 아무것도 안 바꿈). 칸 정의(`CardCols`·`EnemyCols`·`RelicCols`)가 글을 검사하고 적용할 동작을 만들어요. 효과 글·패턴 글도 이때 파싱해요.
2. 한 칸이라도 틀리면 **아무것도 바꾸지 않고** 파일·줄·칸을 알려 줘요.
3. 통과하면 적용해요:
   - id로 에셋을 찾아 시트에 있는 칸만 덮어써요. 없는 id는 `Assets/Data/<종류>/`에 새 에셋을 만들어요.
   - 강화(카드)·다음단계(넋) 연결을 이어요.
   - characters.csv로 `Assets/Data/Characters/*.asset`을 만들거나 고치고, Database의 `characters`를 시트 순서로 채워요.
   - enemy_cards.csv로 `Assets/Data/EnemyCards/*.asset`을 만들거나 고친 뒤 넋의 패턴에 연결해요. 파일이 없으면 넋 카드는 건드리지 않아요.
   - groups.csv로 `Assets/Data/EnemyGroups/*.asset`을 만들거나 고치고, Database의 `enemyGroups`를 시트와 똑같이 맞춰요. 시트에서 뺀 묶음은 나오지 않아요.
   - 시작 덱·보상 풀을 `캐릭터` 칸으로 나눠요: 빈칸은 Database의 **공용** 목록(보상 칸이면 상점·이벤트에서만 나옴), 캐릭터 id면 그 캐릭터 에셋의 `starterDeck`·`cardPool`. 이벤트 카드도 시트대로 다시 채워요. 새 유물은 Database 유물 목록 끝에 넣어요.
   - 검사: 캐릭터마다 공용 + 자기 시작 덱이 비면 안 되고, 시작유물 id는 relics.csv에 있어야 해요. 묶음의 넋 id는 enemies.csv에 있어야 하고 2~3명이어야 해요.
   - 규칙은 `Rules.asset`에 써요 (없으면 만들어 연결).
4. 마지막에 `AssetDatabase.SaveAssets()`.

- **메뉴**(`ImportMenu`)는 결과를 창으로 보여 줘요.
- **카드 에디터의 [가져오기]** 는 창 없이 Console에만 남겨요 (MCP 등 자동화가 창에 막히지 않게).
- 새로 만든 넋은 **막 에셋 목록에 직접 넣어야** 등장해요.

## 내보내기

[`DataSheets.Export`](../../Test/Assets/Scripts/Editor/DataSheets/DataSheets.cs#L522): 지금 에셋 값으로 CSV를 다시 만들어요 (UTF-8 BOM, 엑셀에서 바로 열림). 덮어쓰기 전에 확인해요.

카드 한 줄 만들기(`CardHeaders`·`CardRow`)는 카드 에디터도 같이 써요.

## 구글 시트

[`GoogleSheetWindow.Pull`](../../Test/Assets/Scripts/Editor/DataSheets/GoogleSheetWindow.cs#L143)

- 탭(cards/enemies/relics/rules/characters/groups/enemy_cards)마다 CSV 내보내기 주소로 받아요. 시트는 "링크가 있는 모든 사용자: 뷰어"여야 해요.
- **하나라도 받기에 실패하면 아무것도 쓰지 않아요.** 다 받으면 `DataSheets/*.csv`에 쓰고 바로 가져오기를 해요.
- 시트 주소·탭 gid는 이 PC의 EditorPrefs에만 저장해요 (git에 안 올라감).
- 방향은 구글 시트 → 로컬뿐이에요. 구글 시트가 기준이면 로컬 CSV를 직접 고치지 마세요 (다음 받기 때 덮임).

## 에셋 → Core

[`GameDatabaseSO.BuildRunData`](../../Test/Assets/Scripts/Game/Data/GameDatabaseSO.cs#L78)

- 각 `*DataSO.ToDef()`가 Core의 `*Def`를 새로 만들어요. 카드 효과 글은 여기서 다시 파싱돼요 (틀리면 에러 로그 후 효과 없음).
- 강화형·다음 단계는 깊이 3까지만 따라가요.
- `acts`가 있으면 막 단위, 비었으면 낱개 목록으로 1막짜리 런.
- `enemyGroups`는 적어 둔 막의 `ActDef.Groups`로 나눠 넣어요. `한%`·`호소%`는 이때 `EnemyDef.Scaled`로 곱해요. 막 단위 구성에서만 써요.
- `BuildRunData(characterId)`: 공용 목록과 캐릭터 목록을 채운 뒤 `RunData.ForCharacter(id)`로 그 캐릭터의 런 데이터를 돌려줘요 (id가 비거나 없으면 첫 캐릭터).
- 검사: 시작 덱(공용 + 캐릭터)이 비었거나, 막에 일반 넋·보스가 없으면 null → 화면은 코드 속 `Season1Data`를 써요.

## 밸런스 규칙 (RuleSet)

[`RuleSet`](../../Test/Assets/Scripts/Core/Run/Rules.cs)

- 필드의 초기값이 **기본값**이에요. `Rules.asset`(`RulesSO`)이 있으면 그 값을 써요.
- 각 필드의 `[Description]`이 rules.csv의 설명 칸이 돼요. **새 필드에는 꼭 붙여요.**
- 런을 시작할 때 `Clone()`해서 쓰므로 런 도중에는 바뀌지 않아요. Core는 `RunController.Rules` / `CombatEngine.Rules`로 읽어요.
- [`Sanitize`](../../Test/Assets/Scripts/Core/Run/Rules.cs#L182)는 게임이 깨지는 값만 막아요 (손패 0, 최대치 역전 등). 고친 내용은 화면 로그에 경고로 나와요.

## 새 칸을 더하려면

1. Core `*Def`에 필드 → `*DataSO`에 필드와 `ToDef` → `DataSheets.cs`의 칸 정의.
2. 내보내기를 한 번 돌려 CSV에 새 칸을 만들고, 구글 시트에도 칸을 더해요.
3. SO 필드를 바꾸면 기존 에셋에 기본값이 들어가요. 다시 생성이 필요하면 알려요.
