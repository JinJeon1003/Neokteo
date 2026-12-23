# 에디터 도구와 밸런스 시뮬레이션

[← 홈](Home.md)

**파일**: [Editor/](../../Test/Assets/Scripts/Editor/), [Core/Sim/](../../Test/Assets/Scripts/Core/Sim/)

에디터 코드는 모두 `#if UNITY_EDITOR` 안에 있어 빌드에 들어가지 않아요. 시뮬레이션의 본체(`AutoPlayer`·`BalanceSim`)는 Core에 있어서 Unity 없이도 돌아요.

## 메뉴 한눈에

| 메뉴 (Neokteo →) | 하는 일 |
|---|---|
| Generate Season 1 Data / Generate Sample Data | `Assets/Data`에 에셋 생성 (있는 건 덮지 않음) |
| Create Play Scene | RunView 테스트 씬 만들고 데이터 연결 |
| Create Rules Asset / Create Sound Bank | 규칙·소리 에셋 만들고 GameDatabase 빈 칸에 연결 |
| 데이터 시트 → 가져오기·내보내기·구글 시트 | [데이터](Data.md) 참고 |
| 카드 에디터 | 아래 |
| 지도 미리보기 | 아래 |
| 밸런스 시뮬레이션 (200런) / (빌드별 200런) | 아래 |

## 카드 에디터

[`CardEditorWindow.Open`](../../Test/Assets/Scripts/Editor/CardEditor/CardEditorWindow.cs#L29)

- **카드 보기 탭**: 카드 목록(검색·계열·등급 필터) → 고른 카드를 기본형·강화형으로 나란히 그려요. 그 아래 시트 값, 효과 글 해석, 시뮬레이션 통계.
- **미리보기**: [`CardPreviewRenderer.Render`](../../Test/Assets/Scripts/Editor/CardEditor/CardPreviewRenderer.cs#L52)가 미리보기 씬에 게임과 같은 `CardWidget`을 만들고 카메라로 찍어 텍스처로 보여 줘요. 손패 크기·보상 크기, 어두운·밝은 배경을 바꿀 수 있어요. 설명이 칸을 넘치면 경고해요.
- **수치는 읽기 전용**이에요. 시트가 원본이라서요. 여기서 바꾸는 건 그림(Art)뿐이에요.
- **새 카드 줄 만들기 탭**: 칸을 채우면 cards.csv 줄과 구글 시트용 줄(탭 구분)을 만들어 복사해 줘요. 파일에는 쓰지 않아요.
- **시뮬레이션 통계**는 `Test/BalanceReport/report.json`(과 빌드별 파일)을 읽어서 보여 줘요. 시뮬레이션을 다시 돌리면 갱신돼요.

## 지도 미리보기

[`MapPreviewWindow`](../../Test/Assets/Scripts/Editor/MapPreview/MapPreviewWindow.cs), 지표는 [`MapMetrics`](../../Test/Assets/Scripts/Core/Run/MapMetrics.cs)

- **미리보기 탭**: 막·시드·첫 클리어 런을 고르면 게임과 똑같은 지도를 그려요. 게임과 같은 함수(`RunController.PickBoss` → `RunController.BuildActMap`)를 쓰니 시드가 같으면 게임 속 지도와 같아요.
  - 그림은 도식이에요 (게임의 두루마리 화면과 모양은 달라요). 칸 색 = 종류, 테두리 = 넋의 감정, "초" = 초반 넋, 왼쪽 글 = 층 구간.
  - 칸에 마우스를 올리면 넋 이름·한·감정, 이어진 칸 수를 보여 주고 그 칸의 길을 밝혀요.
  - 오른쪽 위에 **모양 조건** 결과: 후보 몇 장 중 몇 장이 통과했고 몇 번째를 썼는지, 못 맞춘 조건.
  - 오른쪽에 지표: 층별 칸 수, 가로 폭 사용, 길 수, 갈림길·합류, 같은 종류 섞인 갈림길, 고를 것 없는 최장 구간, 종류별 칸 수와 길 하나가 지나는 수(최소~최대), 이벤트·상점 없는 길, 길 하나의 넋 한 합.
  - 데이터는 지금 에셋(GameDatabase)을 읽어요. 시트를 가져온 뒤에는 "데이터 다시 읽기".
- **일괄 통계 탭**: 시작 시드부터 지도 N장(막별)을 만들어 지표의 평균·분포를 내요 ([`MapMetricsBatch`](../../Test/Assets/Scripts/Core/Run/MapMetrics.cs)). 모양 조건 통과율과 조건별 미달 비율도 보여 줘요. "복사"로 글을 가져갈 수 있어요.
- 지도 생성을 고친 뒤에는 이 창의 일괄 통계로 전후를 비교하고, 그다음 밸런스 시뮬레이션을 돌려요.

## 밸런스 시뮬레이션

```mermaid
flowchart LR
    M[BalanceSimMenu] -->|에셋 → RunData| S[BalanceSim]
    S -->|시드 1000부터 N번| P[AutoPlayer.PlayToEnd]
    P -->|RunController 입력| R[RunController]
    R -->|OnCombatEvent 등| S
    S -->|ToJson| J[report.json]
    J --> E[카드 에디터 통계]
```

- [`RunSim`](../../Test/Assets/Scripts/Editor/BalanceSimMenu.cs#L21): 지금 에셋 데이터로 200런 → `Test/BalanceReport/report.json`.
- [`RunBuildSims`](../../Test/Assets/Scripts/Editor/BalanceSimMenu.cs#L41): 보상 풀의 계열마다 봇이 그 계열을 노리게(`TargetFamily`) 200런씩 → `report_build_N.json`.
- [`BalanceSim.RunOne`](../../Test/Assets/Scripts/Core/Sim/BalanceSim.cs#L102): 한 런을 돌리며 이벤트를 받아 모아요. 층별 정신력·동티, 넋별 피해, 카드 제시·집기·사기·내기, 유물 발동 횟수, 사망 원인.
- [`ToJson`](../../Test/Assets/Scripts/Core/Sim/BalanceSim.cs#L219)이 쓰는 항목: `meta`, `summary`(승률·평균 층·동티 발동·최종 덱 크기), `acts`(도달·클리어), `deaths`, `nodeTypes`, `floors`(정신력 평균·25/75%, 동티 평균), `enemies`(평균 턴·피해·최대 피해), `cards`(제시·집기·구매·내기·덱에 있음·승리 덱에 있음·봇 가치), `relics`.
- 보고서는 돌릴 때마다 **덮어써요**. 비교하려면 미리 복사해 두세요. 폴더는 git에서 빠져 있어요.
- 시드가 같고 데이터가 같으면 결과도 같아요. 데이터 한 칸을 바꾸고 다시 돌리면 그 효과만 비교할 수 있어요.

## 봇 (AutoPlayer)은 어떻게 고르나

[`PlayToEnd`](../../Test/Assets/Scripts/Core/Sim/AutoPlayer.cs#L42)가 `run.Phase`를 보고 단계별 함수를 불러요. 랜덤 없이 점수로만 골라서 결과가 재현돼요.

| 단계 | 규칙 |
|---|---|
| 전투 [`CombatTurn`](../../Test/Assets/Scripts/Core/Sim/AutoPlayer.cs#L239) | 낼 수 있는 카드와 남은 넋의 짝마다 [`PlayScore`](../../Test/Assets/Scripts/Core/Sim/AutoPlayer.cs#L300)를 매겨 가장 높은 것을 내요. 들어올 호소에 맞춘 방어, 감정 맞춤, 막타, 공명·폭주·탈진·부적 같은 상태 효과(`StateEffectScore`)를 따져요. 점수가 0.5 이하면 턴을 끝내요. 넋이 여럿이면 하나를 보내서 덜 맞는 피해(`DownValue`)도 더하고, 점수가 같으면 왼쪽 넋에게 내요. 공양(`AppeaseAll`)은 막지 않으면 위험할 때만, 가장 이득인 넋부터 |
| 지도 [`NodeScore`](../../Test/Assets/Scripts/Core/Sim/AutoPlayer.cs#L547) | 정신력·동티·엽전 상태에 따라 칸 종류 점수 (정신력 낮으면 쉼터, 높으면 엘리트 등). 덱에 가장 많은 감정과 넋의 감정이 맞으면 +1 (`MainDeckEmotion`, 묶음은 모두 맞을 때만) |
| 보상·상점 | [`Profile`](../../Test/Assets/Scripts/Core/Sim/AutoPlayer.cs#L128)로 덱의 계열·감정·방어 비중을 읽고, [`ValueInDeck`](../../Test/Assets/Scripts/Core/Sim/AutoPlayer.cs#L180)이 덱 평균보다 충분히 좋은 카드만 집어요. `TargetFamily`가 있으면 그 계열에 가산점. `전체` 카드는 이번 막 지도에서 평균적으로 함께 나오는 넋 수(`ExtraTargets`)만큼 더 쳐요 |
| 상점 | 동티 60 이상이면 정화, 저주가 있으면 제거, 유물은 살 수 있으면 사기, 카드는 덱 평균×1.2보다 좋을 때만 |
| 쉼터 | 정신력이 낮으면 쉬기, 아니면 강화 |
| 이벤트 | 선택지 점수: 안전 +, 엽전 비용 −, 효과별 가치 (정신력이 40% 아래면 정신력 가중치 2.5배) |

봇은 **단순 규칙**이라 사람보다 못해요. 절대 승률보다는 **데이터를 바꾸기 전후 비교**나 빌드끼리 비교에 써요.

## 새 효과를 넣을 때 봇도 고쳐야 해요

새 `CardEffectKind`·유물 효과를 넣으면 `AutoPlayer`가 그 가치를 모르기 때문에 그 카드를 안 집거나 아무 때나 내요. `StateEffectScore`·`StaticValue`·`ValueInDeck`에 점수를 더해 주세요 ([카드 효과](CardEffects.md#새-효과를-더하려면) 참고).

## 디버그 화면

`Game/Debug/RunDebugView`·`CombatDebugView`는 예전 OnGUI 글자 화면이에요. 그래픽 없이 규칙만 확인할 때 써요. 게임 화면의 치트 창(에디터·Development Build)은 [화면](Screen.md)의 `CheatScreen`이에요.
