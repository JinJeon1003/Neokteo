# 넋터 (Neokteo)

> 이승과 저승 사이, 넋들의 한(恨)을 풀어 주는 **K-오컬트 로그라이크 덱빌딩**

조선을 배경으로 한 1인 개발 덱빌딩 게임입니다. Steam 출시를 목표로 개발하고 있습니다.
무당 견습생 **달래**가 이승과 저승 사이의 **넋터**에서 떠도는 넋들을 만나 그 한을 풀어 줍니다.
세상을 떠난 엄마의 혼이 **푸른 불**이 되어 달래를 돕습니다. 시즌 1은 3막으로 이루어집니다.

> 개발 중인 프로토타입입니다. 그래픽은 임시 그림이고, 수치는 모두 임시값입니다.
> 이 저장소에는 **1막까지만** 들어 있습니다. 2·3막 콘텐츠는 출시 전이라 뺐습니다.

**[▶ 1막 데모 내려받기 (Windows)](https://github.com/JinJeon1003/Neokteo/releases)** · 압축을 풀고 `NeokteoDemo.exe`를 실행합니다.

| ![전투](Docs/images/combat.png) | ![갈림길 지도](Docs/images/map.png) |
|---|---|
| ![카드 보상](Docs/images/reward.png) | ![시작 화면](Docs/images/title.png) |

---

## 게임 소개

넋을 쓰러뜨리지 않습니다. 달래는 넋을 **달래서 보냅니다**.

| 개념 | 설명 |
|---|---|
| **한** | 넋의 체력. 0이 되면 한이 풀려 넋이 떠납니다. |
| **정신력** | 달래의 체력. 넋의 **호소**를 받으면 줄어듭니다. |
| **신력** | 턴마다 3씩 차는 에너지. 카드를 내는 데 씁니다. |
| **감정 상성** | 그리움·두려움·원망. 넋의 감정에 맞는 카드는 한 피해가 1.5배이고, 틀리면 넋이 **격앙**합니다. 격앙이 차면 **폭주**합니다. |
| **약속과 동티** | 강한 **약속** 카드는 빚을 남기고, 빚은 런 전체의 **동티** 게이지를 올립니다. 동티가 넘치면 대가를 치릅니다. |
| **공명** | 감정을 계속 맞추면 쌓이는 힘. 공명을 읽는 카드로 빌드를 만듭니다. |
| **부적** | 자리를 차지하는 지속 효과. 최대 3장까지 붙여 두고 턴마다 방어하거나 한을 깎습니다. |
| **버프·디버프** | 주는 피해·받는 피해·턴 방어 등이 몇 턴 동안 바뀝니다. 달래와 넋이 같은 규칙을 씁니다. |

- **갈림길 지도**: 막마다 시드로 지도를 만듭니다. 전투·엘리트·이벤트·쉼터(굿판)·상점(장꾼)·보스 칸이 있습니다.
- **여러 넋**: 한 칸에 넋이 2~3명 함께 나오기도 합니다. 카드마다 대상을 고르고, **전체** 카드는 남은 넋 모두의 한을 깎습니다. 넋은 왼쪽부터 차례로 호소하고, 모두 떠나야 이깁니다.
- **넋 카드**: 넋도 이름 있는 카드로 행동합니다. 정해진 순서대로 쓰는 넋도 있고, 섞어서 쓰는 넋도 있습니다.
- **카드 등급과 계열**: 일반·고급·희귀 등급이 있고, 계열(공명·쏟아내기·부적 진 등)로 빌드 방향을 잡습니다.
- **보스 기믹**: 쌓임, 소환, 공양, 2단계 보스 등. 플래그에 따라 대사가 달라집니다.
- **유물**: 시작 보너스형과 전투 발동형이 있습니다.
- **저장**: 칸 단위로 저장합니다. 같은 시드로 같은 결과가 다시 펼쳐집니다.

---

## 기술 하이라이트

| 주제 | 내용 | 코드 |
|---|---|---|
| **엔진과 분리된 규칙** | 전투·런·지도 규칙은 순수 C#으로 짭니다. asmdef에 `noEngineReferences: true`를 켜서 UnityEngine 참조를 컴파일 단계에서 막습니다. 화면·에셋은 `Neokteo.Game` 어셈블리가 맡습니다. | [Neokteo.Core.asmdef](Test/Assets/Scripts/Core/Neokteo.Core.asmdef) |
| **시드 재현 저장** | 시드 하나에서 용도(지도·보스·칸)와 막·층·칸 번호를 해시해 랜덤을 따로 만듭니다. 저장 파일에는 id와 지나온 길만 남기고, 불러올 때 지도를 다시 만들어 같은 칸을 같은 결과로 펼칩니다. 저장 형식이 바뀌면 버전을 올립니다. | [RunController.cs](Test/Assets/Scripts/Core/Run/RunController.cs) (`SeedRandom`) · [SaveData.cs](Test/Assets/Scripts/Core/Data/SaveData.cs) |
| **이벤트 기반 연출** | 전투 엔진은 상태를 바꾸면서 `CombatEvent`(카드 냄·피해·막음·대사 등)를 순서대로 냅니다. 화면은 입력 한 번에 모인 이벤트를 차례로 재생합니다. 상태를 비교해 짐작하지 않습니다. | [CombatEvents.cs](Test/Assets/Scripts/Core/Combat/CombatEvents.cs) · [CombatPlayback.cs](Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs) |
| **넋 여럿으로 넓힌 전투** | 엔진 필드로 박혀 있던 넋 하나의 상태를 `EnemyUnit`으로 꺼내 목록으로 바꿨습니다. 구조를 바꿀 때마다 같은 시드 런 수백 개의 로그·전투 이벤트를 전후로 비교해 동작이 같은지 확인한 뒤 규칙을 넓혔습니다. 이벤트에는 어느 넋의 일인지 담고, 봇은 카드와 넋의 짝마다 점수를 매깁니다. | [EnemyUnit.cs](Test/Assets/Scripts/Core/Combat/EnemyUnit.cs) · [CombatEngine.cs](Test/Assets/Scripts/Core/Combat/CombatEngine.cs) |
| **효과를 한 가지 데이터로** | 카드·유물·넋의 행동을 모두 `Ability` 목록으로 적습니다. 달래와 넋은 `CombatUnit`을 함께 상속해 체력·방어·버프를 같은 코드로 처리하고, 상태 효과는 `ExecuteAbility` 한곳에서 실행합니다. | [Abilities.cs](Test/Assets/Scripts/Core/Data/Abilities.cs) · [CombatUnit.cs](Test/Assets/Scripts/Core/Combat/CombatUnit.cs) |
| **전투 자동 테스트** | 전투 규칙을 테스트 117개로 확인합니다. 그중 하나는 무작위 전투 400판에서 화면과 봇이 쓰는 예상 피해가 실제 결과와 같은지 봅니다. | [Tests/Core](Test/Assets/Tests/Core) · [IncomingDamageTests.cs](Test/Assets/Tests/Core/IncomingDamageTests.cs) |
| **데이터 파이프라인** | 카드·넋·유물·캐릭터·규칙 수치를 CSV 시트로 관리합니다. 구글 시트에서 탭별 CSV를 받아 올 수도 있습니다. 가져오기는 모든 시트를 먼저 검사하고, 한 칸이라도 틀리면 아무것도 바꾸지 않은 채 줄과 칸을 알려 줍니다. | [DataSheets.cs](Test/Assets/Scripts/Editor/DataSheets/DataSheets.cs) · [GoogleSheetLink.cs](Test/Assets/Scripts/Editor/DataSheets/GoogleSheetLink.cs) |
| **카드 효과 글(DSL)** | 조건·비례·지속 효과를 `공명당한2 맞춤:뽑기1 부적[호소-3,3턴]`처럼 시트 한 칸에 적습니다. 파서가 효과 목록으로 바꾸고, 같은 데이터로 카드 설명 글도 만듭니다. | [AbilityText.cs](Test/Assets/Scripts/Core/Combat/AbilityText.cs) |
| **밸런스 시뮬레이션** | 규칙 기반 자동 플레이 봇이 시드를 바꿔 가며 런을 200번 돌립니다. 승률·사망 원인·층별 정신력·카드 집기/내기를 JSON 보고서로 냅니다. 계열별 빌드를 노리게 해서 빌드끼리 비교할 수도 있습니다. | [AutoPlayer.cs](Test/Assets/Scripts/Core/Sim/AutoPlayer.cs) · [BalanceSim.cs](Test/Assets/Scripts/Core/Sim/BalanceSim.cs) |
| **지도 생성과 지표** | 후보 지도 여러 장을 만든 뒤 모양 조건(층별 칸 수·갈림길·고개 등)에 가장 잘 맞는 것을 고릅니다. 에디터 창에서 시드별 지도와 여러 시드의 지표 분포를 봅니다. | [MapGenerator.cs](Test/Assets/Scripts/Core/Run/MapGenerator.cs) · [MapMetrics.cs](Test/Assets/Scripts/Core/Run/MapMetrics.cs) |
| **빌드 자동화** | 에디터 메뉴와 Jenkins가 같은 빌드 코드(`BuildCommands`)를 씁니다. Windows와 Android APK를 만듭니다. | [BuildCommands.cs](Test/Assets/Scripts/Editor/BuildCommands.cs) · [Build.md](Docs/wiki/Build.md) |

---

## 개발 환경

| 항목 | 내용 |
|---|---|
| 엔진 | Unity 6.3 LTS (Universal 2D) |
| 언어 | C# |
| UI | uGUI 프리팹 + 값만 채우는 연결 코드 |
| 입력 | 새 Input System과 예전 입력 방식 모두 지원 |
| 대상 | Windows (Steam), Android 개발용 빌드 |
| 빌드 | 에디터 메뉴 또는 Jenkins (`Jenkinsfile`) |

### 실행하기

1. Unity Hub에서 `Test/` 폴더를 프로젝트로 엽니다 (Unity 6.3 LTS).
2. `Assets/Scenes/RunPrototype.unity`를 열고 Play를 누릅니다.

### 빌드하기

- 메뉴 **Neokteo → 빌드**에서 Windows나 Android(APK)를 고릅니다. 결과는 `Test/Builds/`에 나옵니다.
- Jenkins로 빌드하는 방법은 [Docs/wiki/Build.md](Docs/wiki/Build.md)에 있습니다.

---

## 구조

게임 규칙과 화면을 나눴습니다. 규칙은 Unity에 의존하지 않는 순수 C#이라 테스트와 시뮬레이션을 엔진 없이 돌릴 수 있습니다.

```
Test/Assets/Scripts/
  Core/      순수 C# 게임 로직 (UnityEngine 참조 없음)
    Combat/    전투 규칙, 전투 이벤트, 카드 효과 글
    Run/       런 진행, 지도 생성, 동티, 밸런스 규칙(RuleSet)
    Data/      정의·저장 형식
    Sim/       자동 플레이 봇과 밸런스 통계
  Game/      Unity 쪽 코드 (ScriptableObject, 저장, 소리, 화면)
  Editor/    에디터 도구 (데이터 시트, 카드 에디터, 지도 미리보기, 빌드)
Test/Assets/Tests/Core/   전투 자동 테스트 (EditMode)
Test/DataSheets/   수치 시트 (cards / enemies / enemy_cards / groups / relics / rules / characters .csv)
Docs/wiki/         설계 문서
```

### 설계 원칙

- **데이터로 만든다**: 카드·넋·유물·이벤트는 데이터로 추가합니다. 특정 적만을 위한 `if`문을 넣지 않고, 정의(Def)의 기능 칸을 늘립니다.
- **수치는 시트에서**: 밸런스 수치는 CSV나 구글 시트에서 고치고, 에디터 메뉴로 에셋에 가져옵니다.
- **카드 효과는 글로**: 조건·비례·지속 효과를 `공명당한2 맞춤:뽑기1 부적[호소-3,3턴]`처럼 글로 적습니다.
- **시드 재현**: 랜덤은 `System.Random`을 주입해서 씁니다. 같은 시드면 같은 런이 나옵니다.
- **이벤트로 연출한다**: 전투가 `CombatEvent`를 순서대로 내보내고, 화면은 그것을 차례로 재생합니다.

### 에디터 도구

| 메뉴 | 하는 일 |
|---|---|
| 데이터 시트 → 가져오기 / 내보내기 | CSV ↔ 에셋. 틀린 칸이 하나라도 있으면 아무것도 바꾸지 않습니다. |
| 데이터 시트 → 구글 시트에서 받아 가져오기 | 구글 시트의 탭을 받아 바로 반영합니다. |
| 카드 에디터 | 게임과 같은 모양으로 카드를 보고, 효과 해석과 시뮬레이션 통계를 함께 봅니다. |
| 지도 미리보기 | 시드별 지도와 지표(갈림길·길 수·칸 종류)를 보고, 여러 시드로 통계를 냅니다. |
| 밸런스 시뮬레이션 | 자동 플레이 봇으로 200런을 돌려 승률·사망 원인·카드 사용 통계를 냅니다. |

자세한 설계는 [Docs/wiki](Docs/wiki/Home.md)에 있습니다. 전투 코드를 처음 본다면 [전투 코드 흐름](Docs/wiki/CombatFlow.md)부터 읽으면 됩니다.

---

## 진행 상황

- [x] 전투 코어, 런 구조(지도·보상·쉼터·이벤트·상점·유물)
- [x] 시즌 1 1~3막 데이터, 보스 기믹
- [x] 임시 그래픽 화면과 전투 연출
- [x] 저장 / 불러오기 (칸 단위, 시드 재현)
- [x] 갈림길 지도
- [x] 데이터 시트(CSV·구글 시트)와 밸런스 시뮬레이션
- [x] 카드 효과 글, 공명·탈진·지속 부적, 카드 등급
- [x] 캐릭터 구조, 공용 UI 그림 적용
- [x] 한 전투에 넋 여럿 (대상 고르기, 넋 묶음, 전체 카드)
- [x] 버프·디버프, 넋 카드, 연타
- [x] 전투 자동 테스트
- [ ] 플레이 테스트와 밸런스 조정
- [ ] 엔딩 분기와 진엔딩
- [ ] Ink 대사 연동
- [ ] 진짜 아트와 사운드
- [ ] Steam 출시

---

## 사용한 리소스

- 글꼴: [Noto Sans KR](https://fonts.google.com/noto/specimen/Noto+Sans+KR), [나눔붓글씨](https://hangeul.naver.com/font) — SIL Open Font License (`Test/Assets/Resources/Fonts`에 라이선스 동봉)
- 효과음: [Kenney](https://kenney.nl/) — CC0
