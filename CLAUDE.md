# 넋터 (Neokteo) — Claude Code 작업 안내

Steam 출시를 목표로 하는 1인 개발 **로그라이크 덱빌딩** 게임.
K-오컬트 조선 배경: 무당 견습생 **달래**가 이승과 저승 사이 **넋터**에서 넋들의 한(恨)을 풀어 준다.
엄마의 혼이 **푸른 불**로 돕는다. 시즌 1은 3막 구성이다.

이 파일에는 **지킬 규칙**만 적는다. 어떻게 돌아가는지는 `Docs/wiki`에 있다. 자세한 설명은 위키에 쓰고 여기에 다시 적지 않는다.

## 대화 규칙
- 한국어로, **쉽고 짧게 핵심만** 답한다. 이유는 한두 줄로 덧붙인다.
- 개발자는 16년 차 게임 프로그래머라서 기초 설명은 필요 없다. 결정과 근거 위주로 말한다.
- 시나리오·스토리는 claude.ai의 다른 대화에서 정한다. 대사나 설정을 새로 지어 넣을 때는 **"임시 초안"이라고 알린다**.
- 수치는 지금 전부 임시값이다. 밸런스를 바꾸면 무엇을 왜 바꿨는지 알린다.

## 작업 전에 읽을 위키
해당하는 작업이면 고치기 전에 그 페이지를 먼저 읽는다. 코드를 바꿔 내용이 달라지면 위키도 고칠지 묻는다.

| 작업 | 페이지 (`Docs/wiki/`) |
|---|---|
| 전투 규칙·턴 순서·버프·연타 | `Combat.md` (처음이면 `CombatFlow.md`) |
| 카드 효과 글, 부적, 새 효과 | `CardEffects.md` |
| 넋 패턴·넋 카드·보스 기믹·묶음 | `Enemies.md` |
| 런 진행, 캐릭터, 쉼터·상점·이벤트 | `Run.md` |
| 동티·유물·카드 등급과 보상 | `DongtiRelicsRewards.md` |
| 지도 생성·칸 비율 | `Map.md` |
| 저장·시드 | `Save.md` |
| 화면·프리팹·연출·그림·글꼴·효과음 | `Screen.md` |
| 배경 음악 | `Bgm.md` |
| 시트·에셋·규칙 값, 새 칸 | `Data.md` |
| 에디터 메뉴, 시뮬레이션, 봇 | `EditorTools.md` |
| 빌드·Jenkins | `Build.md` |

## 환경
- **Unity 6.3 LTS** (Universal 2D 템플릿), Windows. 유니티 프로젝트는 `Test/`.
- 빌드 씬은 `RunPrototype` 하나. "막 바로 가기"·"기록"·"치트"는 에디터·Development Build에서만 보인다.
- 빌드는 메뉴 Neokteo → 빌드와 Jenkins(이 PC, http://localhost:8090, 수동 실행, GitHub main 기준)가 같은 `Editor/BuildCommands`를 쓴다. 8080은 Unity MCP.
- Windows 빌드는 지금 Mono, 출시 때 IL2CPP 예정(VS C++ 빌드 도구 + Windows SDK 필요). 리플렉션으로만 쓰는 타입은 `Assets/link.xml`에 보존한다.
- 회사·제품 이름은 JoyfireGames / Neokteo. 세이브 경로가 되므로 출시 후 바꾸지 않는다.
- 입력은 새 Input System과 예전 입력 방식을 모두 지원한다 (EventSystem 모듈을 리플렉션으로 붙인다).
- 대사 스크립트는 나중에 **Ink**를 쓸 예정이다 (아직 미도입).

## 폴더 구조 (`Test/`)
```
Assets/Scripts/
  Core/          순수 C# 게임 로직 (asmdef: Neokteo.Core, noEngineReferences = true)
    Combat/      전투 규칙 (CombatEngine partial, CombatUnit, 효과 글 파서)
    Run/         런 진행 (RunController partial, MapGenerator, DongtiGauge, Rules)
    Data/        정의·저장 형식 (○○Defs, Abilities, StatusEffects, RunData, SaveData)
    Content/     코드 속 콘텐츠 (Season1Data: 에셋이 없을 때 비상용)
    Sim/         자동 플레이 봇과 집계 (AutoPlayer, BalanceSim)
  Game/          Unity 쪽 코드 (asmdef: Neokteo.Game → Core)
    Data/        ScriptableObject 정의 (*DataSO, GameDatabaseSO, RulesSO)
    Save/ Audio/ 저장, 소리
    Debug/       예전 글자 화면 (OnGUI, 디버그용)
    UI/RunView/  런 화면 (RunView partial, 파일 이름 = 기능)
    UI/Screens/  화면 프리팹에 붙는 ○○View (칸 연결만, 로직 없음)
    UI/Widgets/  화면 조각 (카드·인물·유물·게이지)
    UI/Kit/      UGUI 도우미 (UiLibrarySO, UiKit, Palette, UiHover, UiMotion)
  Editor/        에디터 메뉴 (데이터 시트, 카드 에디터, 지도 미리보기, 빌드)
Assets/Tests/Core/  전투 자동 테스트 (asmdef: Neokteo.Core.Tests, 빌드 제외)
Assets/Data/        ScriptableObject 에셋
Assets/Prefabs/     UI/Screens · UI/Widgets · Figures
Assets/Resources/   UiLibrary.asset(코드가 꺼내 쓰는 프리팹), Image(UI 그림 시트), Fonts
DataSheets/         수치 시트 (cards / enemies / enemy_cards / groups / relics / characters / rules .csv, UTF-8)
```

## 꼭 지킬 것

### 코드
- **Core에는 UnityEngine을 쓰지 않는다.** 로직은 Core에, 표시와 에셋은 Game에 둔다.
- 랜덤은 `System.Random`을 주입해서 쓰고, 시드를 고정하면 재현돼야 한다. 칸 안 랜덤은 반드시 `rng` 필드(칸별)를 쓴다.
- Core에서 데이터 실수 등으로 넘어간 문제는 `CoreLog.Warn(...)`으로 남긴다.
- 콘텐츠(카드·넋·이벤트·유물)는 **데이터로** 추가한다. 특정 넋만을 위한 `if`문 대신 Def의 기능 칸(기믹)을 늘린다.
- 이름: 게임 규칙의 효과는 `Ability`, 화면 연출은 `Fx`. 새 이름에 `Effect`를 쓰지 않는다 (이벤트의 `EffectDef`·`EffectType`은 아이템을 만들 때 합칠 예정).
- 주석과 화면 글자는 한국어로 쓴다. 이름 뒤 조사는 `Josa`를 쓴다.

### 수치와 데이터
- **수치는 시트(`DataSheets/*.csv`)에서만 고친다.** 메뉴 Neokteo → 데이터 시트 → 가져오기로 에셋에 반영한다 (인스펙터에서 고치면 다음 가져오기 때 덮인다). 그림·대사·이벤트·막 구성은 에셋에서 관리한다.
- 구글 시트가 기준이면 로컬 CSV를 직접 고치지 않는다 (다음 받기 때 덮인다). 에셋 → 구글 시트 방향은 없다.
- 밸런스 수치는 `Core/Run/Rules.cs`의 `RuleSet` 한 곳에 기본값으로 두고 코드에 숫자를 박지 않는다. 읽을 때는 `RunController.Rules` / `CombatEngine.Rules`. 새 규칙 필드에는 `[Description("…")]`을 붙인다.
- 카드·넋에 새 필드를 추가하면 `Editor/DataSheets/DataSheets.cs`의 칸 정의도 함께 늘린다.
- 새 효과는 `AbilityKind`/`AbilityStat`/`StatusKind` 등에 값을 늘리고 파서·`Describe`·`CombatEngine`·`AutoPlayer`를 함께 고친다. 에셋에 번호로 저장되는 enum(`RelicPreset`, `EffectType`, `SfxId` 등)은 **끝에** 더한다.

### 전투와 런
- 화면·봇의 전투 입력은 **`RunController`의 `PlayCard`·`EndTurn`·`Appease`로** 한다. `run.Combat`은 읽기만 한다 (런 없는 `CombatDebugView`만 예외).
- 카드가 줄 한 피해는 `CardDamage(카드, 넋)` 한곳에서 계산하고 엔진·봇·화면이 함께 쓴다. 따로 계산하지 않는다.
- 상태는 `CombatUnit`(공통) / `PlayerUnit` / `EnemyUnit`에 둔다. 상속은 이 한 단계까지만 하고 넋의 종류는 `EnemyDef` 데이터로 나눈다.
- 연출은 상태 비교로 짐작하지 말고 전투 이벤트(`CombatEvent`)를 늘린다. 어느 넋인지는 `EnemyIndex`로 찾는다.
- 저장 구조나 지도 생성의 랜덤 순서를 바꾸면 `RunSave.CurrentVersion`을 올린다. 지도 규칙 값을 바꾸면 진행 중인 저장은 이어할 수 없다.

### 화면
- UI는 uGUI **프리팹 + 연결 코드**다. 위치·크기·색·그림은 프리팹에서 고치고, 코드는 `○○View`의 칸에 값만 채운다.
- 새 화면은 프리팹 + `○○View`를 `UiLibrary`에 연결하고 `○○Screen.cs` partial에서 값을 채운다. 개수가 변하는 것은 꺼 둔 견본을 `UiKit.Clone`으로 복사한다.
- 프리팹에 붙는 컴포넌트는 클래스 이름과 파일 이름을 같게 둔다.
- 상태가 바뀌면 화면을 통째로 다시 그린다. 모든 입력은 `Do(...)`를 거친다.
- 글꼴은 SIL OFL이라 `Resources/Fonts`의 라이선스 파일을 함께 배포한다.

## 게임 용어와 규칙
- 넋의 체력은 **한**, 플레이어 체력은 **정신력**, 에너지는 **신력**(턴당 3), 손패는 5장. 넋의 공격은 **호소**.
- **감정**(그리움·두려움·원망): 맞으면 한 피해 x1.5와 **공명** +1, 틀리면 공명이 줄고 넋의 **격앙**이 오른다.
- 격앙이 3에 닿으면 **폭주**(다음 호소 x2). 폭주한 호소를 방어로 다 막으면 넋이 **탈진**(행동 안 함, 받는 한 피해 증가).
- **공양**: 정신력을 치르고 강한 호소를 막는다. **부적**: 자리를 차지하는 버프, 최대 3개.
- **약속** 카드는 빚을 남기고, 빚 1당 **동티** +10. 동티는 런 단위로 50 경고, 80 위험, 100이면 정신력 -10 후 50으로 돌아간다.
- **연타** 기준: 달래는 2번까지(희귀·조건부만 3번), 많은 연타는 넋이 쓰고 한 대는 4 이상.
- 한 전투에 넋은 최대 3. 모두 떠나야 이긴다.
- **공용 카드**는 상점의 공용 칸과 이벤트에서만 나온다. 전투 보상은 그 캐릭터의 카드만.
- 지도는 갈림길이고 마지막 층이 보스, 바로 앞 층은 쉼터. 층 수는 1막 15층, 2·3막은 규칙 기본값(8층). 첫 클리어 런은 스토리 보스가 고정이다.

## 작업 방식
- 코드를 고친 뒤에는 **컴파일 에러를 확인**한다. 에디터가 열려 있으면 로그 파일
  `%LOCALAPPDATA%\Unity\Editor\Editor.log`의 끝부분에서 `error CS`를 찾는다.
- 전투 코드(`Core/Combat`)를 고친 뒤에는 **전투 테스트**를 돌린다 (Test Runner → EditMode → `Neokteo.Core.Tests`, 몇 초). 새 효과·규칙에는 테스트도 함께 넣고, 새 효과는 `IncomingDamageTests`의 카드·패턴 목록에도 더한다.
  테스트는 시트 대신 `Fight`에서 효과·패턴 글로 카드와 넋을 만들고 규칙 수치도 고정한다.
- 데이터 항목(SO 필드)을 바꾸면 기존 `Assets/Data` 에셋과 맞지 않을 수 있다. 다시 생성해야 하면 알린다.
- 큰 작업은 단계로 나누고, 끝나면 무엇이 바뀌었는지 짧게 정리한다.
- 커밋은 요청할 때만 한다.

## 진행 상황
M20까지 끝났다 (전투·런·지도·저장·시트·프리팹 UI·여러 넋 전투·버프·넋 카드·전투 테스트). 그 뒤의 일은 git 기록을 본다.

## 남은 일 (후보)
- 실제 플레이 테스트와 밸런스 조정
- 엔딩 분기와 진엔딩 조건
- Ink 대사 연동 (Ink 상태도 `RunSave`에 넣어야 함), 진짜 아트와 사운드, Steam 빌드 (Steam Cloud는 Auto-Cloud에 저장 경로 등록)
