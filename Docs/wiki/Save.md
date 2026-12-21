# 저장과 시드

[← 홈](Home.md)

**파일**: [RunController.cs](../../Test/Assets/Scripts/Core/Run/RunController.cs) (저장 지점·복원), [SaveData.cs](../../Test/Assets/Scripts/Core/Data/SaveData.cs#L12) (저장 형식), [SaveService.cs](../../Test/Assets/Scripts/Game/Save/SaveService.cs) (파일), [RunView.cs](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L170) (언제 쓰나)

## 생각의 바탕

런 전체를 저장하지 않아요. **"칸에 들어가는 순간"의 상태와 시드만** 남기고, 나머지는 시드로 다시 만들어요.

- 지도·보스·칸 안의 랜덤이 모두 시드에서 나오므로, 불러오면 **같은 칸이 같은 결과로** 다시 펼쳐져요.
- 그래서 불러오기로 결과를 바꿀 수 없어요 (전투 중에 껐다 켜도 같은 손패).
- 콘텐츠는 id로만 저장해요. 카드 수치를 고쳐도 저장은 그대로 쓸 수 있어요.

## 랜덤 나누기

[`MakeRng(kind, a, b)`](../../Test/Assets/Scripts/Core/Run/RunController.cs#L194)는 런 시드와 용도 번호를 섞어(FNV 해시) `System.Random`을 만들어요. 런 밖의 도구(지도 미리보기)는 같은 계산의 공개판 `RunController.SeedRandom(seed, kind, a, b)`를 써요.

| 용도 | 입력 | 쓰는 곳 |
|---|---|---|
| `RngMap` | 막 | 막의 지도 (`BuildMap`) |
| `RngBoss` | 막 | 막의 보스 후보 고르기 (`PlanBoss`) |
| `RngNode` | 막×100+층, 칸 번호 | 그 칸 안의 모든 랜덤: 전투 덱 섞기, 보상, 상점, 이벤트, 엽전, 푸른 불 |

규칙: **칸 안의 랜덤은 반드시 `rng` 필드**를 써요. `new Random()`이나 다른 랜덤을 쓰면 재현이 깨져요.

## 저장 지점 (Checkpoint)

```mermaid
sequenceDiagram
    participant R as RunController
    participant V as RunView
    participant F as run.json
    R->>R: EnterMap (층에 들어섬) → checkpoint = BuildSnapshot(), Version++
    V->>F: PersistRun: 버전이 바뀌었으면 쓰기
    R->>R: ChooseNode(i) → checkpoint.EnteredNode = i, Version++
    V->>F: 쓰기 (칸 안에 있는 동안은 이 상태)
    Note over R: 전투·보상·상점... (저장 안 함)
    R->>R: EndNode → 다음 층 EnterMap → 새 checkpoint
    V->>F: 쓰기
```

- [`EnterMap`](../../Test/Assets/Scripts/Core/Run/RunController.cs#L218) / [`BuildSnapshot`](../../Test/Assets/Scripts/Core/Run/RunController.cs#L226): 층에 들어설 때의 정신력·엽전·동티·덱·유물·플래그·쓴 이벤트·지나온 길을 담아요.
- `ChooseNode`는 들어간 칸 번호(`EnteredNode`)만 덧붙여요.
- 화면의 [`PersistRun`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L170)이 입력마다 `CheckpointVersion`을 보고 바뀌었을 때만 써요.
- 치트로 카드·유물을 얻으면 저장 지점에도 넣어요 (이어하기 뒤에도 남게).

## 불러오기

[`Restore`](../../Test/Assets/Scripts/Core/Run/RunController.cs#L261) → [`ResumePendingNode`](../../Test/Assets/Scripts/Core/Run/RunController.cs#L365)

1. `Version`이 `RunSave.CurrentVersion`과 다르면 거부해요 (예전 저장은 안내 후 지움).
2. 막·층이 지금 데이터 범위 안인지, 저장의 `CharacterId`가 지금 런 데이터의 캐릭터와 같은지 봐요 (빈 id는 달래). 이어하기는 저장을 먼저 읽고 그 캐릭터로 `RunData`를 만들어요.
3. 저장된 **지도 규칙**(층 수·가로 칸·길 수·칸 비율 키 `MapWeightKey` — 구간별 비율·갈림길 다양성·경로 보장 포함)이 지금 규칙과 다르면 거부해요. 지도가 달라져 지나온 길이 맞지 않기 때문이에요.
4. 값과 id 목록을 채워요. 찾지 못한 카드·유물은 빼고 경고로 알려요.
5. 보스·지도를 시드로 다시 만들고, `Path`를 따라 한 층씩 `Choices`에서 칸을 찾아 위치를 되찾아요.
6. 저장 때 칸 안에 있었으면 `resumeNode`를 기억했다가, 화면이 구독을 마친 뒤 `ResumePendingNode()`가 같은 칸에 다시 들어가요.

## 파일

[`SaveService`](../../Test/Assets/Scripts/Game/Save/SaveService.cs)가 `Application.persistentDataPath`(`AppData/LocalLow/JoyfireGames/Neokteo`)에 JsonUtility로 써요.

| 파일 | 내용 | 지우는 때 |
|---|---|---|
| `run.json` | 진행 중인 런 (`RunSave`) | 런이 끝나면 |
| `profile.json` | 첫 클리어 여부, 판 수, 승리 수, 영구 플래그, 캐릭터별 런·완주 (`ProfileSave.Characters`) | 지우지 않음 |

- **쓰기**: `.tmp`에 쓴 뒤 바꿔 끼우고, 직전 파일을 `.bak`으로 남겨요 ([`Write`](../../Test/Assets/Scripts/Game/Save/SaveService.cs#L63)).
- **읽기**: 깨져 있으면 `.bak`을 읽어요.
- `profile.SeasonCleared`가 false면 새 런의 `firstClear`가 true라서 스토리 보스가 고정으로 나와요.
- 막 바로 가기 테스트 런은 완주해도 프로필에 기록하지 않아요.

## 고칠 때 주의

- **저장 구조를 바꾸면 `RunSave.CurrentVersion`을 올려요.** 지도 생성의 랜덤 순서를 바꿔도 올려요.
  - 버전 기록: 2 = 갈림길 지도(지나온 길 저장), 3 = 지도 구간 비율·갈림길 다양성·경로 보장·초반 넋, 4 = 모양 후보 고르기·고개, 5 = 시작 칸 수, 6 = 캐릭터 id `CharacterId`, 7 = 넋 묶음 (같은 시드라도 지도가 달라짐).
- 런 상태에 새 값을 더하면 `BuildSnapshot`과 `Restore` 둘 다 고쳐요. 칸 안에서만 바뀌는 값은 저장할 필요 없어요 (칸에 다시 들어가면 같은 값이 나와요).
- Ink를 넣으면 Ink 상태도 `RunSave`에 넣어야 해요.
