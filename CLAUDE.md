# 넋터 (Neokteo) — Claude Code 작업 안내

Steam 출시를 목표로 하는 1인 개발 **로그라이크 덱빌딩** 게임.
K-오컬트 조선 배경: 무당 견습생 **달래**가 이승과 저승 사이 **넋터**에서 넋들의 한(恨)을 풀어 준다.
엄마의 혼이 **푸른 불**로 돕는다. 시즌 1은 3막 구성이다.

## 대화 규칙
- 한국어로, **쉽고 짧게 핵심만** 답한다. 이유는 한두 줄로 덧붙인다.
- 개발자는 16년 차 게임 프로그래머라서 기초 설명은 필요 없다. 결정과 근거 위주로 말한다.
- 시나리오·스토리는 claude.ai의 다른 대화에서 정한다. 대사나 설정을 새로 지어 넣을 때는 **"임시 초안"이라고 알린다**.
- 수치는 지금 전부 임시값이다. 밸런스를 바꾸면 무엇을 왜 바꿨는지 알린다.

## 환경
- **Unity 6.3 LTS** (Universal 2D 템플릿), Windows
- 대사 스크립트는 나중에 **Ink**를 쓸 예정이다 (아직 미도입).
- UI는 uGUI **프리팹 + 연결 코드**다. 위치·크기·색·그림은 프리팹(`Assets/Prefabs`)에서 고치고, 코드는 `○○View`의 칸에 값만 채운다. 코드가 꺼내 쓰는 프리팹은 `Assets/Resources/UiLibrary.asset`(`UiLibrarySO`)에 연결한다. 개수가 변하는 것은 프리팹 안의 꺼 둔 견본을 `UiKit.Clone`으로 복사한다. 프리팹에 붙는 컴포넌트는 클래스 이름과 파일 이름을 같게 둔다. 글꼴은 게임에 넣은 `Assets/Resources/Fonts/MainFont.otf`(Noto Sans KR Regular, SIL OFL — 같은 폴더 `OFL.txt`를 함께 배포)를 쓰고, 없으면 OS 글꼴로 대신한다. 제목·막 이름·넋 이름은 `TitleFont.ttf`(나눔붓글씨, SIL OFL — `OFL-NanumBrushScript.txt`)를 `UiKit.Brush()`로 쓴다.
- 빌드 씬은 `RunPrototype` 하나. "막 바로 가기"는 에디터·Development Build에서만 보인다. Windows 빌드는 지금 Mono (출시 때 IL2CPP 예정: VS C++ 빌드 도구 + Windows SDK 필요, 리플렉션으로만 쓰는 타입은 `Assets/link.xml`에 보존). 회사·제품 이름은 JoyfireGames / Neokteo (세이브 경로 `AppData/LocalLow/JoyfireGames/Neokteo`, 출시 후 바꾸지 않는다).
- 빌드: 메뉴 Neokteo → 빌드(Windows·Android APK 개발용)와 Jenkins가 같은 `Editor/BuildCommands`를 쓴다 (`-executeMethod …BuildWindowsCI/BuildAndroidCI`, 결과 `Test/Builds/`). Jenkins는 이 PC에서 수동 실행(http://localhost:8090 — 8080은 Unity MCP), GitHub main 기준. 작업 `Neokteo-Windows`·`Neokteo-Android`(이름 끝으로 대상 결정)·`Neokteo`(TARGET 매개변수)가 작업 폴더 `D:\JenkinsWork\Neokteo` 하나를 같이 쓰고, 실행기 1개로 동시 실행을 막는다 (`Jenkinsfile`, 설치는 `Docs/wiki/Build.md`).
- 입력은 새 Input System과 예전 입력 방식을 모두 지원한다 (EventSystem 모듈을 리플렉션으로 붙인다).

## 폴더 구조
```
Assets/Scripts/
  Core/          순수 C# 게임 로직 (asmdef: Neokteo.Core, noEngineReferences = true)
    Combat/      전투 규칙 (CombatEngine, CombatEvents, Deck, PatternText, CardEffectText)
    Run/         런 진행 (RunController, MapGenerator, DongtiGauge, Rules)
    Data/        정의·저장 형식 (CardDefs, CharacterDefs, EnemyDefs, EventDefs, RelicDefs, Enums, RunData, SaveData)
    Content/     코드 속 콘텐츠 (Season1Data: 에셋이 없을 때 비상용, SampleData: 구조 시연)
  Game/          Unity 쪽 코드 (asmdef: Neokteo.Game → Core, UnityEngine.UI 참조)
    Data/        ScriptableObject 정의 (*DataSO, GameDatabaseSO, RulesSO)
    Save/        SaveService
    Audio/       AudioService(배경 음악 페이드·반복 구간·효과음·볼륨), SynthSfx(빈 칸용 임시 합성음)
    Debug/       예전 글자 화면 (RunDebugView, CombatDebugView, DebugText)
    UI/RunView/  런 화면 (RunView partial: ○○Screen, HandView, CombatPlayback, ScreenFx)
    UI/Widgets/  화면 조각 (CardWidget, UiText, DallaeFigure, EnemyFigure, EnemyLookView, RelicIcon, PoseArt, Sway, Drip, SpiritShimmer, 프리팹 조각 CardView·RelicView·UiButton·GaugeView·UiChip·EmotionBadgeView, Atmosphere, DangerVignette)
    UI/Screens/  화면 프리팹에 붙는 ○○View (글자·버튼·칸 연결만, 로직 없음)
    UI/Kit/      UGUI 도우미 (UiLibrarySO, UiKit, Palette, UiHover, UiMotion)
  Editor/        에디터 메뉴 (Assembly-CSharp-Editor, #if UNITY_EDITOR)
    DataSheets/  CSV·구글 시트 가져오기/내보내기
    CardEditor/  카드 에디터 창 (미리보기 렌더러, 시뮬레이션 보고서 읽기)
Assets/Data/    에디터 메뉴로 생성한 ScriptableObject 에셋
Assets/Prefabs/ UI/Screens(화면)·UI/Widgets(카드·버튼·게이지·유물)·Figures(달래·넋·Looks 도형 넋)
Assets/Art/UI/Shapes/ 도형 그림 (흰색, Image.color로 칠함)
Assets/Scenes/  RunPrototype.unity (테스트 씬)
DataSheets/     엑셀로 고치는 수치 시트 (cards / enemies / groups / relics / characters / rules .csv, UTF-8)
```

### 꼭 지킬 것
- **Core에는 UnityEngine을 쓰지 않는다.** (`noEngineReferences`) 로직은 Core에, 표시와 에셋은 Game에 둔다.
- 랜덤은 `System.Random`을 주입해서 쓴다. 시드를 고정하면 재현돼야 한다.
- Core에서 데이터 실수 등으로 넘어간 문제는 `CoreLog.Warn(...)`으로 남긴다 (RunView가 시드·막·층과 함께 `Debug.LogWarning`으로 찍는다).
- 밸런스 수치는 `Core/Run/Rules.cs`의 `RuleSet` 한 곳에 기본값으로 둔다. 코드에 숫자를 직접 박지 않는다.
  Core 코드는 `RunController.Rules` / `CombatEngine.Rules`(런 시작 때 복사한 값)로 읽는다. 정적 `Rules` 상수는 없다.
  실제 값은 `Assets/Data/Rules.asset`(`RulesSO`, GameDatabase의 Rules 칸)에 들어 있다. 비어 있으면 기본값.
  새 규칙 필드에는 `[Description("…")]`을 붙인다 (rules.csv의 설명 칸이 된다).
- **수치는 엑셀 시트(`DataSheets/*.csv`)에서만 고친다.** 메뉴 Neokteo → 데이터 시트 → 가져오기로 에셋에 반영한다.
  카드·넋·유물·캐릭터의 수치와 규칙, 시작 덱·보상 풀 구성은 시트가 기준이다 (cards.csv `캐릭터` 칸: 비면 공용, characters.csv: 캐릭터 정신력·엽전·시작유물) (인스펙터에서 고치면 다음 가져오기 때 덮인다).
  넋 묶음(한 칸에 함께 나오는 2~3명)은 groups.csv(`막`·`넋`·`한%`·`호소%`)가 기준이다. 배율은 `EnemyDef.Scaled`로 곱한다.
  그림(Art)·대사·이벤트·막 구성은 에셋에서 관리한다. 넋 패턴은 `PatternText` 글(W6 H18/6 C1 SL)로 적는다.
  카드의 조건·비례·지속 효과는 cards.csv **효과** 칸에 `CardEffectText` 글(`공명당한2 맞춤:뽑기1 부적[호소-3,3턴]`)로 적는다 (고정 칸에 덧붙는다). **계열** 칸은 보상 가중치용.
  새 효과는 `CardEffectKind`/`EffectStat`/`TalismanKind` 등에 값을 늘리고 파서·`Describe`·`CombatEngine`·`AutoPlayer`를 함께 고친다.
  카드·넋에 새 필드를 추가하면 `Editor/DataSheets/DataSheets.cs`의 칸 정의도 함께 늘린다.
- 콘텐츠(카드·적·이벤트·유물)는 **데이터로** 추가한다. 특정 적만을 위한 `if`문 대신 Def의 기능 칸(기믹)을 늘린다.
- 주석과 화면 글자는 한국어로 쓴다.

## 핵심 구조
- `RunController` (Core): 런 상태 머신.
  `RunPhase` = Map / Combat / Reward / Rest / Event / Shop / CardPick / Victory / Defeat / RelicPick (1·2막 보스 승리 뒤 유물 `BossRelicChoices`개 중 하나 → 카드 보상).
  입력 메서드: `ChooseNode`, `PlayCard`, `EndTurn`, `PayBlock`, `PickReward`, `SkipReward`, `PickRelic`, `SkipRelic`, `RestChoose`, `EventChoose`, `BuyItem`, `BuyRemove`, `BuyPurify`, `LeaveShop`, `PickDeckCard`, `CancelPick`.
  **전투 입력은 `RunController`의 `PlayCard`·`EndTurn`·`PayBlock`으로** 한다 (안에서 `Sync()`로 전투 종료를 반영, `Sync`는 private). 화면·봇은 `run.Combat`을 읽기만 한다 (런 없는 `CombatDebugView`만 엔진을 직접 부른다).
  기능별 partial 파일: `RunController.cs`(상태·생성·랜덤·저장·유물/엽전 도우미), `.Nodes`(막·지도·칸 들어가기·쉼터·상점·이벤트), `.Combat`(전투 시작·끝·입력·치트), `.Reward`(보상·보스 유물·덱 카드 고르기).
- `CombatEngine` (Core): 덱 전투. `PlayCard`, `EndTurn`, `PayBlock`, `CanPlay`.
  기능별 partial 파일: `CombatEngine.cs`(상태·턴 흐름), `.PlayCard`(카드 사용 단계·내 피해), `.Enemy`(넋 행동·호소·공양), `.States`(공명·격앙·탈진·부적), `.Gimmicks`(쌓임·소환·단계 전환). 카드 처리 순서는 모든 카드가 같고 `PlayCard`에 단계로 적혀 있다.
  넋 하나의 상태는 `EnemyUnit`(한·감정·격앙·탈진·기믹·예고), 엔진은 `Enemies` 목록(최대 `MaxEnemies` 3)과 `Target`(남은 넋 중 가장 왼쪽)을 갖는다. `PlayCard(손패, 넋)`·`PayBlock(넋)`은 대상을 비우면 `Target`. 넋은 왼쪽부터 행동하고 모두 떠나야(`Down`) 승리, 이벤트의 `EnemyIndex`가 어느 넋인지 알려 준다. 지도의 일반 전투 칸 일부가 넋 묶음(`MapNode.Group`)이 되고 이벤트 전투는 아직 하나만 나온다(치트 창 "넋 2명/3명과 싸우기"로도 시험), 넋의 상태는 `EnemyUnit`에서 읽는다. 봇(`AutoPlayer`)은 카드와 넋의 짝마다 점수를 매겨 고른다.
  로그는 `OnLog`(글자), 일어난 일은 `OnEvent`(`CombatEvent`: 카드 냄·피해·막음·쓰러짐·대사…)로 순서대로 나온다.
  `RunController.OnCombatEvent`로 전달되고, 대사는 `RunController.OnSpeech`(`DialogueLine`: 화자·글)로 나온다. 데이터의 대사는 "화자: 대사"로 적는다.
  연출을 추가할 때는 상태 비교로 짐작하지 말고 이벤트를 늘린다.
- 데이터 흐름: `*DataSO.ToDef()` → Core의 `*Def`. `GameDatabaseSO.CreateRun()`이 `RunData`를 만든다.
  Database가 비어 있으면 코드 속 `Season1Data.CreateRunData()`를 쓴다.
- 지도: `Core/Run/MapGenerator`가 막마다 갈림길 지도(가로 `MapLanes`칸, 길 `MapPaths`개, 엇갈림 없음)를 만든다.
  `RunController.Map`(층별 `MapNode`, `Next`/`Prev`로 연결), `Position`(서 있는 칸), `Path`(지나온 칸), `Choices`(지금 갈 수 있는 칸).
  막마다 `ActDataSO`의 지도 칸(`mapFloors`·`mapLanes`·`mapPaths`·`groupPercent`, 0이면 Rules 값)으로 모양과 묶음 확률을 바꿀 수 있다 → `RuleSet.ForAct`, 화면은 `RunController.MapRules`를 쓴다.
  첫 층은 전투, 보스 바로 앞 층은 모두 쉼터. 쉼터·상점·엘리트는 바로 이어지지 않는다. 점괘(`RevealNext`)는 앞 층의 넋을 보여 준다.
  칸 비율은 구간별(초반 `MapEarlyFloors`·후반 `MapLateFloors`는 `NodeEarly*`/`NodeLate*`, 나머지는 `Node*Weight`). 갈림길 형제 칸은 되도록 다른 종류(`MapForkVariety`),
  이벤트·상점 없는 길은 전투 칸 하나를 이벤트로 바꾼다(`MapGuaranteeStop`). 모양은 후보 `MapCandidates`장 중 모양 조건(층별 칸 수·고를 것 없는 구간·갈림길 수·가로 폭·고개 `MapChokeFloor`)을 가장 잘 맞춘 것을 쓴다. 시작 칸 수는 `MapStartNodes`(0이면 무작위). 첫 층·초반 구간 전투는 초반 넋(enemies.csv `초반`)만, 나머지는 그 밖의 넋. 지도의 전투·엘리트 칸은 넋의 감정 색 테두리를 보여 준다.
  초반 구간 뒤의 일반 전투 칸은 마지막에 `NodeGroupPercent`(%) 확률로 넋 묶음이 된다(칸에 "×2"). 칸의 넋은 `MapNode.Enemies`로 읽는다. 이기면 엽전 +`GoldGroupBonus`.
- 저장: `RunController`는 `int seed` 하나로 지도(막별)·보스(막별)·칸 안 랜덤(막·층·칸별)을 따로 만든다.
  층에 들어설 때와 칸에 들어갈 때 `Checkpoint`(`RunSave`)가 갱신되고, `RunController.Restore()` 후 `ResumePendingNode()`로 같은 칸이 같은 결과로 다시 펼쳐진다.
  콘텐츠는 id로만 저장하고, 지도는 시드로 다시 만든 뒤 `Path`를 따라 위치를 되찾는다. 칸 안 랜덤은 반드시 `rng` 필드(칸별)를 쓴다.
  저장 구조를 바꾸면 `RunSave.CurrentVersion`을 올린다 (예전 저장은 불러오지 않고 안내한다).
  `Game/Save/SaveService`가 `persistentDataPath`의 `run.json`(진행 중 런)과 `profile.json`(첫 클리어·통계)을 JsonUtility로 쓴다.
- 화면: `Game/UI/RunView/RunView`는 상태가 바뀔 때마다 **화면을 통째로 다시 그린다**. 모든 입력은 `Do(...)`를 거친다.
  전투 연출은 그 입력 동안 모인 전투 이벤트를 `PlayCombatFx`가 차례로 재생한다. 전투 밖(동티·엽전·정신력)은 전후 스냅숏을 비교한다.
  전투가 끝나면 화면을 잠깐 붙잡고(`CombatEndRoutine`) 마무리 연출 뒤 다음 화면을 그린다.
  RunView는 `UI/RunView/` 폴더의 partial 파일로 나뉘고, 파일 이름은 기능 이름이다 (클래스는 모두 `RunView`):
  `RunView.cs`(런 시작·저장·`Do`·뼈대·다시 그리기·위 상태 줄·툴팁), `TitleScreen`, `MapScreen`, `CombatScreen`(무대·넋·달래),
  `HandView`(손패), `CombatPlayback`(입력 결과 → 연출, 전투 끝 마무리), `RewardScreen`, `RelicPickScreen`, `RestScreen`, `EventScreen`, `ShopScreen`,
  `CharacterScreen`(새 런의 캐릭터 고르기), `DeckScreen`(카드 고르기·덱 보기), `EndScreen`, `CheatScreen`(테스트용 카드·유물 얻기, 에디터·Development Build 전용. 상태 줄 아래 "기록"·"치트" 버튼으로 기록 팝업과 치트 창을 연다), `ScreenFx`(흔들림·돌진·배너 같은 연출 도구). 새 화면은 프리팹 + `○○View`를 `UiLibrary`에 연결하고 `○○Screen.cs` partial에서 값을 채운다.
- 전투의 넋 표시는 `EnemySlotView` 프리팹을 넋 수만큼 세운다: 하나면 `EnemySlot`, 둘·셋이면 `EnemySlotCompact`(변형). 설 자리는 `Combat.prefab`의 `Enemies1~3`.
  연출은 `SlotAt(e.EnemyIndex)`로 해당 넋의 자리를 찾는다. 카드는 플레이어가 눌러 고정한 넋(`CardTarget`)에게 나간다.
- 예전 글자 화면 `RunDebugView`와 `CombatDebugView`(OnGUI)도 디버그용으로 남아 있다.

- 캐릭터: 주인공은 `CharacterDef`(Core) / `CharacterDataSO`(Game, GameDatabase의 `characters`). 시작 정신력·엽전(비면 규칙 값)·시작 유물·시작 덱·카드 풀·그림을 가진다.
  GameDatabase의 `starterDeck`·`rewardPool`은 **공용**이고, `RunData.ForCharacter(id)`가 공용 + 그 캐릭터의 것을 합친다 (다른 캐릭터의 시작 유물은 보상에서 뺀다).
  캐릭터가 없으면 기본 주인공 달래(`CharacterDef.Default`)로 공용 목록만 쓴다. 새 런은 시작 화면 → `CharacterScreen`(캐릭터 고르기). 저장은 `RunSave.CharacterId`, 프로필은 캐릭터별 런·완주(`ProfileSave.Characters`).
  화면의 주인공 이름은 `run.Character.Name`, 그림은 캐릭터 에셋 → RunView의 `playerArt*` → 실루엣 순. 이름 뒤 조사는 `Josa`.

## 게임 규칙 요약
- 적 체력은 **한**, 플레이어 체력은 **정신력**, 에너지는 **신력**(턴당 3), 손패는 5장이다.
- 감정 상성(그리움·두려움·원망): 맞으면 한 피해 x1.5, 틀리면 넋의 **격앙**이 오른다. 격앙이 `AgitationBurstAt`(3)에 닿으면 **폭주**: 다음 호소 피해 x`AgitationBurstMultiplier`(2), 호소 뒤(공양으로 막혀도) 격앙 0.
- **약속** 카드는 빚을 남긴다. 빚 1당 **동티** +10이다.
- **공명**: 감정이 맞으면 +1, 어긋나면 −`ResonanceMissLoss`(전투마다 0부터). 카드 효과 `공명당…`이 읽는다.
- **전체** 카드(효과 `전체`): 한 피해를 남은 넋 모두에게 준다. 감정 판정과 나머지 효과는 고른 넋에게만.
- **탈진**: 폭주한 호소를 방어로 다 막으면 넋이 `ExhaustTurns`턴 탈진한다 (행동 안 함, 받는 한 피해 x`ExhaustDamageMultiplier`).
- **지속 부적**: 효과 `부적[…]`으로 놓는다. 최대 `TalismanMax`개(넘치면 가장 오래된 것이 사라짐). 턴마다 방어/한, 또는 호소 감소. 턴 수가 없으면 전투 내내.
- 유물: 시작 보너스형(최대 정신력·첫 턴 방어/신력·엽전)과 전투 발동형(감정 맞춤 방어·격앙 막기·위기 피해·공양 할인·무거운 짐). 전투 발동형은 `CombatEngine.Relics`로 받아 발동 때 `RelicTriggered` 이벤트를 낸다. 새 효과는 `RelicEffectType` 끝에 추가하고 `DataSheets.cs`의 효과 이름 표도 늘린다.
- **동티** 게이지는 런 단위다. 50 경고, 80 위험, 100에 도달하면 정신력 -10 후 50으로 돌아간다.
- 보스 기믹: 쌓임(Stack), 소환(Summon, 약점 노출), 공양(정신력을 치르고 강한 호소를 막음), 넋의 방어, 엄마 혼의 도움(방어), 2단계 보스(`NextPhase`).
  플래그에 따라 대사가 바뀐다 (`AltFlags`).
- **카드 등급**(`CardGrade`: 일반·고급·희귀, cards.csv `등급` 칸, 빈칸=일반): 보상·상점은 등급을 먼저 굴린 뒤 그 등급 카드를 고른다 (`PickGradedIndex`).
  일반 전투·이벤트·상점은 `RewardGradeWeight*`, 엘리트는 `EliteGradeWeight*` + 고급 이상 `EliteGuaranteedUncommon`장, 1·2막 보스는 `BossRewardMinGrade` 이상. 상점 값은 등급별.
  이벤트 효과: `OpenReward`(Amount=최소 등급), `TransformCard`(같은 등급의 다른 카드로), `PickFamilyCard`(Arg 계열, 비면 덱의 주 계열), 제거·강화·복제.
- 지도는 8층 갈림길이고 마지막 층이 보스다. 전체 지도를 보며 이어진 칸으로만 나아간다. 첫 클리어 런에서는 스토리 보스가 고정으로 나온다.

## 에디터 메뉴
- **Neokteo → Generate Season 1 Data**: `Assets/Data`에 시즌 1 에셋(`Season1Database`)을 생성한다. 이미 있는 에셋은 덮어쓰지 않는다.
- **Neokteo → Generate Sample Data**: 구조 시연용 1막짜리 샘플을 만든다.
- **Neokteo → Create Play Scene**: RunView 테스트 씬을 만들고 데이터를 연결한다.
- **Neokteo → 데이터 시트 → 가져오기 (CSV → 에셋)**: 시트를 id로 맞춰 에셋에 반영한다. 없는 id는 새 에셋을 만든다.
  모든 시트를 먼저 검사하고, 한 칸이라도 틀리면 아무것도 바꾸지 않고 줄·칸을 알려 준다.
- **Neokteo → 데이터 시트 → 내보내기 (에셋 → CSV)**: 지금 에셋 값으로 시트를 다시 만든다 (덮어쓰기 전에 확인).
- **Neokteo → 데이터 시트 → 구글 시트에서 받아 가져오기**: 구글 시트(탭 cards/enemies/relics/rules/characters/groups, "링크가 있는 모든 사용자: 뷰어")를
  탭마다 CSV로 받아 `DataSheets/*.csv`에 쓰고 바로 가져오기를 한다. 하나라도 받기에 실패하면 아무것도 쓰지 않는다.
  시트 주소·탭 gid는 **구글 시트 연결 설정…** 창에서 넣고, 이 PC의 EditorPrefs에만 저장한다 (git에 올리지 않는다).
  구글 시트가 기준이면 로컬 CSV는 직접 고치지 않는다 (다음 받기 때 덮인다). 에셋 → 구글 시트 방향은 없다 (내보낸 CSV를 수동 업로드).
- **Neokteo → Create Sound Bank**: `Assets/Data/SoundBank.asset`을 만들고 빈 칸에 소리 파일을 **파일 이름으로** 넣은 뒤 Sounds 칸이 빈 GameDatabase에 연결한다. 채운 칸은 덮어쓰지 않는다.
  효과음 `Assets/Audio/Sfx/<SfxId를 snake_case>`(click, node_choose…, 출처는 같은 폴더 `Sources.txt`) → `sfx○○` 칸, 배경 음악 `Assets/Audio/Bgm/`(title, map1·map2…, combat, elite, boss, victory, defeat) → `bgm○○` 칸. 이름 규칙과 처음 가져올 때 설정은 `Editor/AudioImportSettings`.
- **Neokteo → 카드 에디터**: 카드를 게임과 같은 모양(`CardWidget`을 미리보기 씬에 그림)으로 기본형·강화형을 나란히 보고, 시트 값·효과 해석·시뮬레이션 통계(BalanceReport)를 본다.
  설명이 넘치면 경고. 수치는 읽기 전용이고 그림(Art)만 여기서 바꾼다. "새 카드 줄 만들기" 탭은 칸을 채우면 cards.csv 줄과 구글 시트 줄(탭 구분)을 만들어 복사만 한다 (파일에 쓰지 않음).
- **Neokteo → 지도 미리보기**: 시드·막으로 게임과 같은 지도(`RunController.BuildActMap`·`PickBoss`)를 그려 보고, 지표(`Core/Run/MapMetrics`: 층별 칸 수·가로 폭·길 수·갈림길·고를 것 없는 최장 구간·길별 칸 종류 수·이벤트/상점 없는 길·넋 한 합)를 본다.
  "일괄 통계" 탭은 시드 여러 개로 지도를 만들어 지표의 평균·분포(`MapMetricsBatch`)를 낸다. 에셋은 바꾸지 않는다.
- **Neokteo → 밸런스 시뮬레이션 (빌드별 200런)**: 보상 풀의 계열마다 봇이 그 계열을 노리게(`AutoPlayer.TargetFamily`) 200런씩 돌려 `BalanceReport/report_build_N.json`에 쓴다.
- **Neokteo → 밸런스 시뮬레이션 (200런)**: 지금 에셋 데이터로 자동 플레이 봇(`Core/Sim/AutoPlayer`)을 시드 1000부터 200번 돌려 `Test/BalanceReport/report.json`(git 제외)에 통계(승률·사망 원인·층별 정신력/동티·넋별 피해·카드 집기/내기·유물)를 쓴다. 집계는 `Core/Sim/BalanceSim`. 봇은 단순 규칙이라 상대 비교용이다.
- **Neokteo → Create Rules Asset**: `Assets/Data/Rules.asset`(밸런스 수치)을 만들고 Rules 칸이 빈 GameDatabase에 연결한다. 데이터 생성 메뉴도 함께 연결한다.
  지도 항목(`MapFloors`·`MapLanes`·`MapPaths`·칸 종류 비율·`EliteMinFloor`)을 바꾸면 진행 중인 저장은 이어할 수 없다 (안내 후 거부).
- 소리: `SoundBankSO`(Create → Neokteo → Sound Bank)를 GameDatabase의 Sounds 칸에 연결한다. 효과음 칸이 비면 `SynthSfx` 임시 합성음, 음악 칸이 비면 조용하다.
  이름: 시스템은 Audio(`AudioService`, `Assets/Audio`), 칸 모음·조절 창은 Sound(`SoundBankSO`, `SoundPanelView`), 종류는 Bgm/Sfx(`BgmId`·`BgmTrack`·`PlayBgm`, `SfxId`·`PlaySfx`).
  배경 음악 칸(`BgmTrack`)은 한 번 재생·반복 구간·음량 보정·페이드를 가진다 (곡 넣는 법·ACE-Step 프롬프트는 `Docs/wiki/Bgm.md`).
  효과음은 `SfxId`(끝에 추가, `SoundBankSO`의 `sfx○○` 칸·`SynthSfx`도 함께), RunView에서 `Sfx(id, delay)`로 전투 이벤트 연출과 같은 자리에서 낸다. 배경 음악은 `UpdateBgm`이 단계·칸 종류로 고른다.
- `CardDataSO`와 `EnemyDataSO`의 **Art** 칸에 스프라이트를 넣으면 그 그림이 나오고, 비우면 임시 그림이 나온다.
- 유물 아이콘(`RelicIcon`): `RelicDataSO`의 **Art**가 있으면 그 그림, 없으면 **Glyph**(한자 한 글자, 비면 효과 종류별 기본 글자)를 동그란 패에 넣는다. 테두리 색은 시작 보너스형 금빛·전투 발동형 붉은빛·이벤트 전용 푸른 불. 둘 다 시트에 없고 에셋에서 관리한다.
- 전투 무대의 인물은 자세(`FigurePose`: 기본·공격·기운·맞음)마다 그림을 바꾼다 (`PoseArt`, 빈 자세는 기본 그림).
  달래: RunView의 `playerArt`/`playerArtAttack`/`playerArtCast`/`playerArtHit` → `DallaeFigure` (없으면 도형 실루엣. 캐릭터별 프리팹은 `CharacterDataSO.figurePrefab`).
  넋: `EnemyDataSO`의 `art`/`artAttack`/`artCast`/`artHit` → `EnemyFigure`. 넋은 호소 때 공격, 그 밖의 행동 때 기운, 한을 깎일 때 맞음.
  그림이 없으면 `EnemyDataSO.lookPrefab`의 도형 프리팹(`Prefabs/Figures/Looks`, `EnemyLookView`), 비면 감정 색 넋불(`UiLibrary.defaultEnemyLook`).
  새 임시 모습은 프리팹을 만들어 그 칸에 넣는다 (넋 id로 분기하지 않는다).

## 작업 방식
- 코드를 고친 뒤에는 **컴파일 에러를 확인**한다. 에디터가 열려 있으면 로그 파일
  `%LOCALAPPDATA%\Unity\Editor\Editor.log`의 끝부분에서 `error CS`를 찾는다.
- 데이터 항목(SO 필드)을 바꾸면 기존 `Assets/Data` 에셋과 맞지 않을 수 있다. 다시 생성해야 하면 알린다.
- 큰 작업은 마일스톤 단위(M8, M9…)로 나누고, 끝나면 무엇이 바뀌었는지 짧게 정리한다.
- 커밋은 요청할 때만 한다.

## 진행 상황
- M1~M6: 전투 코어 → 런 구조(맵·보상·쉼터·이벤트·상점·유물·엽전) → 데이터 기반 콘텐츠 → 시즌 1 1~3막 데이터 → 보스 기믹
- M7: 임시 그래픽 화면 (uGUI 코드 생성, 카드·넋·게이지·연출)
- 시작 화면 (새 런 / 이어하기 / 종료)
- M8: 저장/불러오기 (칸 단위 체크포인트, 시드 재현, 프로필의 첫 클리어 기록)
- 전투 화면: 달래 표시, 공격·피격·방어 연출
- M9: 갈림길 지도 (전체 지도 표시, 시드로 생성, 저장 버전 2)
- 시작 화면 막 바로 가기(테스트), 지도에서 시작 화면으로
- M10: 밸런스 수치를 데이터로 (`RuleSet` + `RulesSO` 에셋, 지도 규칙은 저장에 기록)
- M11: 엑셀(CSV) 데이터 시트 가져오기·내보내기 (카드·넋·유물·규칙), 구글 시트에서 받기 (링크 공유 방식)
- M12: 전투 이벤트 방식 (`CombatEvent`로 연출·대사, 상태 비교 추측 제거), 전투 끝 마무리 연출, 달래 실루엣(`DallaeFigure`, 자세별 그림 칸)
- M13: 카드 효과 글(`CardEffectText`, cards.csv 효과·계열 칸), 공명·탈진·지속 부적, 계열 보상 가중치, [시험] 카드
- M14: 카드 등급(일반·고급·희귀)과 보상 차등(엘리트 보장·보스 희귀·상점 등급별 값), 이벤트 변환·계열 카드 고르기·보상 최소 등급
- M15: 빌드 카드 16장(+강화형)을 시트로 추가 — 계열 공명·쏟아내기·부적 진 (이름·수치 임시 초안), [시험] 카드(`TestCards`) 삭제
- M16: 코드로 만들던 UI·인물 도형을 모두 uGUI 프리팹으로 (`UiLibrary`, `○○View`)
- M17: 한 전투에 넋 여럿 (`EnemyUnit`, 대상 고르기, 넋 묶음 `groups.csv`, `전체` 카드, 막별 묶음 확률, 봇의 대상 고르기, 저장 버전 7)

## 남은 일 (후보)
- 실제 플레이 테스트와 밸런스 조정
- 엔딩 분기와 진엔딩 조건
- 복선 처리 (한거둠, 배신자 떡밥)
- "한을 모으는 자" 본체의 고유 기믹 (시나리오에 아직 미정)
- Ink 대사 연동 (Ink 상태도 `RunSave`에 넣어야 함), 진짜 아트와 사운드, Steam 빌드 (Steam Cloud는 Auto-Cloud에 저장 경로 등록)
