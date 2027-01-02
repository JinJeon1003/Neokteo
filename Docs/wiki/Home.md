# 넋터 코드 위키

코드가 **기능별로 어떻게 돌아가는지** 설명하는 문서예요. 작업 규칙(무엇을 지킬지)은 [CLAUDE.md](../../CLAUDE.md)에 있고, 여기는 "어떤 순서로, 어디서 무엇이 일어나는지"를 적어요.

> 코드 링크의 줄 번호는 2026-12-10 기준이에요. 코드가 바뀌면 조금씩 어긋날 수 있으니, 메서드 이름으로 찾아 주세요.

## 전체 구조

```mermaid
flowchart LR
    subgraph Editor["Editor (에디터 전용)"]
        Sheets["데이터 시트<br/>CSV · 구글 시트"]
        Tools["카드 에디터<br/>밸런스 시뮬레이션"]
    end
    subgraph Game["Game (Unity)"]
        SO["*DataSO 에셋<br/>GameDatabaseSO"]
        View["RunView<br/>화면 · 연출 · 소리"]
        Save["SaveService<br/>run.json · profile.json"]
    end
    subgraph Core["Core (순수 C#, UnityEngine 없음)"]
        Run["RunController<br/>런 상태 머신"]
        Map["MapGenerator"]
        Combat["CombatEngine"]
        Sim["AutoPlayer · BalanceSim"]
    end
    Sheets -->|가져오기| SO
    SO -->|BuildRunData → RunData| Run
    Run --> Map
    Run -->|칸에 들어가면| Combat
    View -->|"입력: Do(...)"| Run
    Run -->|"OnLog · OnCombatEvent · OnSpeech"| View
    Run -->|Checkpoint| Save
    Save -->|Restore| Run
    Sim -->|입력 메서드만 사용| Run
    Tools --> SO
    Tools --> Sim
```

- **Core**는 게임 규칙만 가져요. Unity를 모르므로 봇이 화면 없이 수천 판을 돌릴 수 있어요.
- **Game**은 에셋을 Core 데이터로 바꿔 넘기고, Core가 낸 이벤트를 화면과 소리로 보여 줘요.
- **Editor**는 데이터를 넣고 검사하는 도구예요. 빌드에는 들어가지 않아요.

## 한 판의 흐름 (요약)

1. 시작 화면에서 새 런 → 캐릭터 고르기(`CharacterScreen`) → `RunView.NewRunAt`이 고른 캐릭터의 `RunData`로 `RunController`를 만들어요. 시드 하나가 지도·보스·칸 안의 랜덤을 모두 정해요.
2. 지도에서 칸을 고르면 `ChooseNode` → 전투·이벤트·쉼터·상점 중 하나가 펼쳐져요.
3. 전투는 `CombatEngine`이 돌리고, 끝나면 `Sync()`가 보상 → 다음 층으로 넘겨요.
4. 막의 마지막 층은 보스예요. 1·2막 보스를 이기면 유물 고르기와 카드 보상 뒤 다음 막, 3막 보스를 이기면 완주예요.
5. 층·칸에 들어설 때마다 저장 지점이 갱신되고 `run.json`에 써져요.

## 페이지

| 페이지 | 내용 |
|---|---|
| [런 진행](Run.md) | `RunController` 상태 머신, 칸 들어가기 → 보상 → 다음 층, 쉼터·상점·이벤트 |
| [지도](Map.md) | `MapGenerator`의 길 긋기, 구간별 칸 종류·갈림길 다양성·경로 보장, 초반 넋, 점괘 |
| [전투 코드 흐름 (처음 보는 사람용)](CombatFlow.md) | 전투가 시작부터 끝까지 도는 순서, 숫자 예시, 어느 파일을 열지 |
| [전투](Combat.md) | 한 턴의 순서, 감정 상성·격앙·폭주·탈진·공명, 전투 이벤트 |
| [카드 효과와 부적](CardEffects.md) | 효과 글 문법, 조건·비례 계산, 지속 부적 |
| [넋 기믹](Enemies.md) | 행동 패턴 글, 쌓임·소환·공양·넋 방어·엄마의 도움·2단계 |
| [동티·유물·보상](DongtiRelicsRewards.md) | 빚 → 동티, 유물 발동, 등급 보상, 계열 가중치 |
| [저장과 시드](Save.md) | 체크포인트, 막·층·칸별 랜덤, 불러오기 |
| [데이터 파이프라인](Data.md) | CSV·구글 시트 → 에셋 → Core Def, `RuleSet` |
| [화면](Screen.md) | `RunView` 다시 그리기, `Do()`, 전투 이벤트 → 연출, 소리 |
| [배경 음악](Bgm.md) | 곡 넣는 법, 반복 구간·한 번 재생·음량 칸, ACE-Step 프롬프트 |
| [에디터 도구](EditorTools.md) | 카드 에디터, 밸런스 시뮬레이션, 봇의 판단 방식 |
| [빌드와 Jenkins](Build.md) | 빌드 메뉴, 배치모드 명령, Jenkins 설치·작업 설정 |

## 용어

| 게임 용어 | 코드 이름 | 뜻 |
|---|---|---|
| 한 | `Han` | 넋의 체력. 0이 되면 한이 풀림(승리) |
| 캐릭터 | `CharacterDef` | 주인공 (기본: 달래). 시작 정신력·엽전·유물·덱·카드 풀을 가짐 |
| 정신력 | `Sanity` | 주인공의 체력 |
| 신력 | `Power` | 턴마다 받는 에너지 (기본 3) |
| 호소 | `AbilityKind.Attack` (넋의 카드) | 넋의 공격. 달래의 공격도 같은 `Attack` |
| 매달림 | `EnemyCardDef.IsCling` | 다음 턴 손패 감소 (손패감소 1턴) |
| 방어 | `Ward` | 이번 턴 호소를 막는 값 (턴이 끝나면 0) |
| 격앙 / 폭주 | `Agitation` / `Enraged` | 감정이 어긋나면 쌓이고, 3에 닿으면 폭주 |
| 탈진 | `StaggeredTurnsLeft` | 폭주한 호소를 다 막으면 넋이 한 턴 쉼 |
| 공명 | `Resonance` | 감정을 맞출수록 쌓이는 값 |
| 동티 | `DongtiGauge` | 빚으로 차는 런 단위 재앙 게이지 |
| 엽전 | `Gold` | 돈 |
| 계열 | `CardDef.Family` | 빌드 방향 (공명·쏟아내기·부적 진) |
