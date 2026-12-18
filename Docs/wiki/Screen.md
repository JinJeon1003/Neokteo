# 화면

[← 홈](Home.md)

**파일**: [Game/UI/RunView/](../../Test/Assets/Scripts/Game/UI/RunView/) (`RunView` partial 클래스), [Widgets/](../../Test/Assets/Scripts/Game/UI/Widgets/), [Kit/](../../Test/Assets/Scripts/Game/UI/Kit/), [Audio/](../../Test/Assets/Scripts/Game/Audio/)

화면은 uGUI를 **코드로** 만들어요. 씬에는 `RunView` 컴포넌트 하나만 있고, 나머지는 실행 중에 생겨요.

## 핵심 원칙: 상태가 바뀌면 통째로 다시 그린다

```mermaid
sequenceDiagram
    participant U as 플레이어 클릭
    participant V as RunView.Do
    participant R as RunController
    participant L as LateUpdate
    U->>V: Do(() => run.ChooseNode(i))
    V->>V: 전 상태 스냅숏, 이벤트·대사 목록 비우기
    V->>R: action()
    R-->>V: OnCombatEvent / OnSpeech / OnLog (쌓임)
    V->>R: run.Sync()
    V->>V: PersistRun (저장)
    V->>V: QueueEffects: 연출을 afterBuild에 예약
    alt 전투가 끝남
        V->>V: CombatEndRoutine (화면을 붙잡고 마무리 연출)
    else
        V->>V: dirty = true
    end
    L->>L: Rebuild(): 화면 전부 지우고 Phase에 맞게 다시 만들기
    L->>L: afterBuild 실행 (연출 재생)
```

- **모든 입력은 [`Do(...)`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L211)를 거쳐요.** 버튼에서 `run`이나 `Combat`을 바로 부르지 마세요. 저장·연출·`Sync()`가 빠져요.
- [`Rebuild`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L436)는 위 상태 줄·화면·오버레이를 지우고, `run.Phase`에 따라 `BuildMap`·`BuildCombat`·`BuildReward`… 중 하나를 불러요. 다시 그리기는 `LateUpdate`에서 한 프레임에 한 번만 해요.
- 단계(`Phase`)가 바뀌면 `FadeInScreen`이 화면을 0.3초 동안 밝혀요. 그동안은 `screenGroup.blocksRaycasts`를 꺼서 호버·클릭을 받지 않아요 (전환 중 잘못 누르기 방지).
- 화면 사이 상태(호버, 손패 위치 등)는 다시 그려도 이어지게 `RunView` 필드에 둬요 (`lastHand`, `showDeck`, `cheatOpen` 등).

## 파일 나누기

`RunView`는 partial 클래스이고, 파일 이름이 기능 이름이에요.

| 파일 | 맡은 일 |
|---|---|
| [`RunView.cs`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs) | 런 시작·이어하기·저장, `Do`, 뼈대, `Rebuild`, 위 상태 줄, 툴팁 |
| `TitleScreen` | 시작 화면 (새 런 / 이어하기 / 막 바로 가기 / 종료) |
| `CharacterScreen` | 새 런의 캐릭터 고르기 (정신력·엽전·시작 덱·시작 유물·캐릭터별 기록). 막 바로 가기도 여기를 거친다 |
| `MapScreen` | 지도 두루마리, 칸 클릭, 전투·엘리트 칸의 감정 색 테두리·툴팁 |
| `CombatScreen` | 무대: 넋·달래·게이지·행동 예고·부적·턴 종료·공양 버튼 |
| `HandView` | 손패 배치·호버·카드 내기, 더미로 보내는 애니메이션 |
| `CombatPlayback` | 전투 이벤트 → 연출, 전투 끝 마무리 |
| `RewardScreen` · `RelicPickScreen` · `RestScreen` · `EventScreen` · `ShopScreen` | 각 단계 화면 |
| `DeckScreen` | 카드 고르기, 덱 보기 |
| `EndScreen` | 완주 / 패배 |
| `CheatScreen` | 테스트용 카드·유물 얻기, 기록 팝업 (에디터·Development Build 전용). "기록"·"치트" 버튼은 오른쪽 위, 지도의 "시작 화면으로" 버튼 아래 (`DebugButtonsY`) |
| `ScreenFx` | 흔들기·돌진·떠오르는 글·배너·번쩍임 같은 연출 도구 |
| `RunAudio` | 효과음·배경 음악 연결, 소리 조절 창 |

새 화면은 `○○Screen.cs` partial로 만들고 `Rebuild`의 switch에 넣어요.

## 전투 연출

[`QueueEffects`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L87) → [`PlayCombatFx`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L139)

- **전투 안의 일**: 이번 입력 동안 모인 `CombatEvent`를 **순서대로** 재생해요. 다시 그린 화면은 이미 결과 값이라서, 한·정신력 막대를 맞기 전 값(`Before`)으로 되돌려 놓고 맞는 순간마다 줄여요.
- **전투 밖의 일** (동티·엽전·정신력): 입력 전후 스냅숏을 비교해 떠오르는 글로 보여 줘요.
- **전투가 끝나면** [`CombatEndRoutine`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L28): 다시 그리지 않고(`holdingScreen`) 입력을 막은 채, 지금 전투 화면 위에서 마지막 일격과 넋이 풀려 사라지는 모습·배너를 보여 준 뒤 다음 화면을 그려요.
- 연출을 더할 때는 `PlayCombatFx`의 switch에 이벤트 종류별로 넣어요. **상태를 비교해 짐작하지 않아요.** 필요한 정보가 없으면 Core에 이벤트를 늘려요.

## 손패

[`BuildHand`](../../Test/Assets/Scripts/Game/UI/RunView/HandView.cs#L17)

- 카드 그림은 마우스를 받지 않고, 쉬는 자리에 고정된 투명 칸이 호버와 클릭을 받아요 (카드가 뜨고 내려올 때 떨림 방지).
- 새로 돌리는 카드의 칸은 꺼 두었다가, 그 카드의 대기 시간(`UiMotion.Delay`)이 끝나고 `DealArrive`(0.15초) 동안 날아온 뒤 켜요 (`EnableHitAfterDeal`). 아직 오지 않은 카드가 먼저 들리거나 눌리지 않아요.
- 다시 그릴 때 전과 같은 카드는 그 자리에서 이어 움직이고, 새 카드는 뽑을 더미에서 나와요. 낸 카드는 넋 쪽으로, 나머지는 버린 더미로 날아가요.

## 위젯

| 위젯 | 하는 일 |
|---|---|
| `CardWidget.Build` | 카드 한 장. 크기만 주면 글자·배치를 비율로 맞춰요. 카드 에디터 미리보기도 이걸 써요 |
| `DallaeFigure` / `EnemyFigure` | 인물. 자세(기본·공격·기운·맞음)별 그림(`PoseArt`), 없으면 도형 |
| `EnemyLooks` | 그림 없는 넋의 임시 도형 모습 |
| `RelicIcon` | 유물 패 (그림 또는 한자 한 글자, 테두리 색은 종류별) |
| `Atmosphere` | 막별 배경 분위기 |
| `DangerVignette` | 정신력이 낮을 때 붉게 맥박 치는 가장자리 |
| `UiText` | 카드 설명 등 글 만들기 |
| `UiKit` · `Palette` · `UiHover` · `UiMotion` | 패널·버튼·배치 도우미, 색, 호버, 부드러운 이동 |

**호버 규칙** ([`UiHover`](../../Test/Assets/Scripts/Game/UI/Kit/UiHover.cs)): 손패·지도 칸·툴팁의 호버는 모두 `UiKit.Hover`로 붙여요. 마우스가 **움직여서** 들어왔을 때만 바로 `Enter`를 불러요. 가만히 있는 커서 밑에 새로 나타났으면(화면 전환·카드 도착) 그 위에서 처음 움직일 때(`IPointerMoveHandler`) 불러요. `Exit`는 `Enter`를 부른 때만 짝 맞춰 불러요.

글꼴은 `Resources/Fonts/MainFont.otf`(본문), 제목·막 이름·넋 이름은 `UiKit.Brush()`(붓글씨)예요.

## 소리

- [`AudioService`](../../Test/Assets/Scripts/Game/Audio/AudioService.cs): 배경 음악은 소스 두 개로 겹쳐 바꾸고(페이드), 효과음은 소스 10개를 돌려 써요. 같은 소리가 너무 빨리 겹치면 건너뛰고 음높이를 살짝 흔들어요. 볼륨은 PlayerPrefs에 남아요.
- 효과음: `Sfx(SoundId, delay)`를 전투 연출과 같은 자리에서 불러요. `SoundBankSO` 칸이 비면 `SynthSounds` 임시 합성음.
- 배경 음악: [`UpdateBgm`](../../Test/Assets/Scripts/Game/UI/RunView/RunAudio.cs#L36)이 다시 그릴 때마다 단계·칸 종류로 골라요 (같은 곡이면 이어져요).

## 입력 방식

새 Input System과 예전 입력을 모두 지원해요. EventSystem 모듈을 리플렉션으로 붙여서, 한쪽 패키지가 없어도 컴파일돼요 (`EnsureEventSystem`).

## 예전 글자 화면

`Game/Debug/`의 `RunDebugView`·`CombatDebugView`(OnGUI)는 디버그용으로 남아 있어요. 같은 `RunController`를 쓰므로 규칙 확인에 쓸 수 있어요.
