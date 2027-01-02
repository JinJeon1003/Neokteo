# 화면

[← 홈](Home.md)

**파일**: [Game/UI/RunView/](../../Test/Assets/Scripts/Game/UI/RunView/) (`RunView` partial 클래스), [Widgets/](../../Test/Assets/Scripts/Game/UI/Widgets/), [Kit/](../../Test/Assets/Scripts/Game/UI/Kit/), [Audio/](../../Test/Assets/Scripts/Game/Audio/)

화면의 **모양은 uGUI 프리팹**, 값 채우기는 코드예요. 씬에는 `RunView` 컴포넌트 하나만 있고, 실행 중에 프리팹을 꺼내 써요.

## 프리팹과 코드

| 어디 | 무엇 |
|---|---|
| `Assets/Prefabs/UI/Screens/` | 화면별 프리팹. 루트에 `○○View` 컴포넌트([Screens/](../../Test/Assets/Scripts/Game/UI/Screens/))가 붙어 글자·버튼·칸을 연결해 둬요 |
| `Assets/Prefabs/UI/Widgets/` | 카드·버튼·게이지·유물·감정 표시·배경 분위기 |
| `Assets/Prefabs/Figures/` | 달래, 넋 뼈대, `Looks/`의 도형 넋 |
| `Assets/Resources/UiLibrary.asset` | 코드가 꺼내 쓰는 프리팹 목록 ([`UiLibrarySO`](../../Test/Assets/Scripts/Game/UI/Kit/UiLibrarySO.cs)) |

- **위치·크기·색·그림은 프리팹에서** 고쳐요. 코드는 `Instantiate(UiLibrarySO.Instance.○○, …)` 뒤 `View`의 칸에 값만 넣어요.
- 프리팹을 열면 **UI 편집용 씬**(`Assets/Scenes/UiEditEnvironment.unity`) 위에 놓여요. 게임 창 크기와 상관없이 1920×1080 기준이고, 위 상태 줄 84를 뺀 영역(1920×996)이에요. Project Settings → Editor → Prefab Mode의 UI Environment에 연결돼 있고 빌드에는 안 들어가요. 시작 화면·캐릭터 고르기·덱 보기·치트 창은 게임에서 1080 전체를 써서 세로가 84만큼 달라요.
- 개수가 변하는 것(보상 카드·상점 칸·지도 칸)은 프리팹 안의 **꺼 둔 견본**을 `UiKit.Clone`으로 복사해요.
- 버튼은 `UiButton.OnClick(동작, 누를 수 있는지)`으로 이어요.
- 코드에 남은 것: 손패 부채꼴 배치, 시드로 만드는 지도 배치·길 점선, 흔들림·배너 같은 연출.
- 프리팹에 붙는 컴포넌트는 **클래스 이름과 파일 이름이 같아야** 해요. 다르면 프리팹에서 스크립트 연결이 끊겨요.

## 화면 그림

그림 시트는 `Assets/Resources/Image/Common_UI_Type_○.png`이고, 조각 이름으로 프리팹의 `Image`에 연결해요. **판은 Type_1**(어두운 남색에 얇은 테두리), **카드 종이와 틀은 Type_2**, **버튼·게이지는 Type_4**, 아이콘은 Type_4·5, 유물 고리는 Type_3이에요.

| 조각 (Type_1) | 쓰는 곳 |
|---|---|
| `Slot_Square_Dark` | 이벤트·쉼터·유물 판, 소리 창, 툴팁, 고른 넋 표시, 빈 부적 칸 |
| `Slot_Square_Light` | 행동 예고, 부적, 소환수 (밝은 그림이라 색을 곱해 써요) |
| `Button_Paper` | 꼬리표 (버프·디버프·감정 색을 곱해요) |
| `Panel_Dark_Long` | 넋의 대사 띠 |
| `Orb_Blue` · `Slot_Round` · `Divider_Long` | 신력 구슬 · 쉼터 아이콘 · 쉼터와 상점의 제목 아래 선 |

- **큰 판은 테두리만 그림을 써요.** 작은 그림을 크게 늘리면 얼룩져 보여서, 바탕은 단색 `Rounded`로 깔고 그 안의 `Frame`(Fill Center 끔)이 테두리를 그려요. 새 판도 이렇게 만들어요.
- 늘려 쓰는 조각의 테두리 폭(9-slice)은 시트의 Sprite Editor에서 정해요. `Slot_Square_Dark`는 17이고, 넓히면 안쪽 무늬가 띠처럼 보여요.
- 코드가 색을 곱하는 자리(꼬리표·행동 예고)에는 밝은 조각을 써요. 어두운 조각은 색이 죽어요.
- **이벤트 창**의 높이는 설명 길이와 선택지 수로 정해요 (`EventView.Fit`). 최소 설명 높이와 간격은 `Event.prefab`의 `EventView` 칸에서 바꿔요.
- **툴팁**은 대상 위나 아래에 놓고, 화면 밖으로 나간 만큼 안쪽으로 밀어요 (`KeepTooltipInside`).

## 핵심 원칙: 상태가 바뀌면 통째로 다시 그린다

```mermaid
sequenceDiagram
    participant U as 플레이어 클릭
    participant V as RunView.Do
    participant R as RunController
    participant L as LateUpdate
    U->>V: Do(() => run.ChooseNode(i))
    V->>V: 전 상태 스냅숏, 이벤트·대사 목록 비우기
    V->>R: action() (전투 입력이면 안에서 Sync)
    R-->>V: OnCombatEvent / OnSpeech / OnLog (쌓임)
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

- **모든 입력은 [`Do(...)`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L205)를 거쳐요.** 버튼에서 `run`을 바로 부르지 마세요. 저장·연출이 빠져요. 전투 입력은 `run.PlayCard`·`run.EndTurn`·`run.Appease`를 쓰고, 엔진(`run.Combat`)은 읽기만 해요.
- [`Rebuild`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs#L403)는 위 상태 줄·화면·오버레이를 지우고, `run.Phase`에 따라 `BuildMap`·`BuildCombat`·`BuildReward`… 중 하나를 불러요. 다시 그리기는 `LateUpdate`에서 한 프레임에 한 번만 해요.
- 단계(`Phase`)가 바뀌면 `FadeInScreen`이 화면을 0.3초 동안 밝혀요. 그동안은 `screenGroup.blocksRaycasts`를 꺼서 호버·클릭을 받지 않아요 (전환 중 잘못 누르기 방지).
- 화면 사이 상태(호버, 손패 위치 등)는 다시 그려도 이어지게 `RunView` 필드에 둬요 (`lastHand`, `showDeck`, `cheatOpen` 등).

## 파일 나누기

`RunView`는 partial 클래스이고, 파일 이름이 기능 이름이에요.

| 파일 | 맡은 일 |
|---|---|
| [`RunView.cs`](../../Test/Assets/Scripts/Game/UI/RunView/RunView.cs) | 런 시작·이어하기·저장, `Do`, 뼈대, `Rebuild`, 위 상태 줄(시작 화면으로 버튼 포함), 툴팁 |
| `TitleScreen` | 시작 화면 (새 런 / 이어하기 / 막 바로 가기 / 종료) |
| `CharacterScreen` | 새 런의 캐릭터 고르기 (정신력·엽전·시작 덱·시작 유물·캐릭터별 기록). 막 바로 가기도 여기를 거친다 |
| `MapScreen` | 지도 두루마리, 칸 클릭, 전투·엘리트 칸의 감정 색 테두리·툴팁 |
| `CombatScreen` | 무대: 넋·달래·게이지·행동 예고·부적·턴 종료·공양 버튼 |
| `HandView` | 손패 배치·호버·카드 내기, 더미로 보내는 애니메이션 |
| `CombatPlayback` | 전투 이벤트 → 연출, 전투 끝 마무리 |
| `RewardScreen` · `RelicPickScreen` · `RestScreen` · `EventScreen` · `ShopScreen` | 각 단계 화면 |
| `DeckScreen` | 카드 고르기, 덱 보기 |
| `EndScreen` | 완주 / 패배 |
| `CheatScreen` | 테스트용 카드·유물 얻기, 지금 전투를 넋 2명·3명과 다시 시작, 기록 팝업 (에디터·Development Build 전용). "기록"·"치트" 버튼은 상태 줄 오른쪽 아래 (`RunFrame.prefab`) |
| `ScreenFx` | 흔들기·돌진·떠오르는 글·배너·번쩍임 같은 연출 도구 |
| `RunAudio` | 효과음·배경 음악 연결, 소리 조절 창 |

### 넋의 자리

[`BuildEnemies`](../../Test/Assets/Scripts/Game/UI/RunView/CombatScreen.cs#L106), [`EnemySlotView`](../../Test/Assets/Scripts/Game/UI/Screens/EnemySlotView.cs#L11)

- 넋 하나의 표시(이름·모습·한 막대·격앙·예고·꼬리표·소환수)는 `EnemySlotView` 프리팹 하나예요. 넋 수만큼 세워요.
- **인물 크기**: 넋은 `EnemySlot`·`EnemySlotCompact`의 `Figure Scale`(지금 0.85·1), 달래는 `Dallae.prefab` 맨 위의 Scale(0.85)로 바꿔요. 둘 다 발밑 기준이에요. 칸(`Enemy`·`Player`)의 Scale은 돌진 연출이 1로 되돌려요.
- **세로 기준선**: 달래와 넋은 넋 수와 상관없이 발밑 약 -316, 막대 약 -326(전투 화면 위쪽 끝에서)에 맞춰요. 달래는 `Combat.prefab`, 넋 하나는 `Enemies1`의 `Spot1`(Y -30)과 `EnemySlot`이에요. 둘·셋은 `Enemies2`·`Enemies3`의 `Spot`이 자리 전체를 0.85배로 줄이고 Y -49로 높이를 맞춰요. Scale을 바꾸면 Y도 `-326 × (1 - Scale)`로 같이 바꿔요.
- **달래 쪽은 `Combat.prefab`의 `PlayerGroup`을 옮겨요.** 이름·모습·정신력 막대·꼬리표·부적이 함께 움직여요. `Player`는 돌진·흔들림이 움직이는 칸이라, 연출을 따라가면 안 되는 것은 그 안에 넣지 않아요. 꼬리표·부적 줄은 막대 왼쪽 끝에서 시작해요.
- 하나면 `EnemySlot`, 둘·셋이면 좁은 `EnemySlotCompact`를 써요. `EnemySlotCompact`는 `EnemySlot`의 변형 프리팹이라, 원본에서 고친 것이 변형에서 따로 바꾸지 않은 값에는 함께 적용돼요.
- 서는 자리는 `Combat.prefab`의 `Enemies1`·`Enemies2`·`Enemies3` 아래 `Spot`이에요. 위치는 여기서 고쳐요.
- **대상 고르기**: 여럿이면 넋을 눌러 고정하고([`CardTarget`](../../Test/Assets/Scripts/Game/UI/RunView/CombatScreen.cs#L101)), 카드는 그 넋에게 나가요. 고른 넋이 떠나면 남은 넋 중 가장 왼쪽으로 넘어가요.
- 공양 버튼은 여럿이면 넋마다, 하나면 턴 종료 버튼 위에 있어요. "막지 못하면 쓰러진다" 경고는 모든 넋의 피해를 합친 값이에요.

### 대사

[`PickSpeech`](../../Test/Assets/Scripts/Game/UI/RunView/CombatScreen.cs#L52) · `BuildSpeech` · `SpeechFadeRoutine`

- 넋의 대사 띠는 잠깐 보인 뒤 서서히 사라져요: 한 줄 2.5초(`SpeechHold`), 한 줄 늘 때마다 1초(`SpeechHoldLine`), 사라지는 데 0.6초(`SpeechFade`).
- 대사 중에 카드를 내거나 대상을 바꿔도 남은 시간을 이어 가요 (`speechShownAt`). 새 대사가 나오면 바꾸고 처음부터 다시 재요.
- **여럿이 한꺼번에 말해도 한 넋의 대사만** 띄워요. 조우 때는 층마다 돌아가며 한 넋, 그 밖에는 마지막에 말한 넋이에요. 안 보인 대사도 기록에는 남아요. 이야기에 꼭 필요한 대사는 묶음으로 나오는 넋보다 엘리트·보스에 두세요.
- 한 넋의 대사는 마지막 3줄(`SpeechMaxLines`)까지예요. 이벤트에서 바로 이어진 전투면 이벤트의 대사가 넋의 대사 앞에 함께 나와요.
- 전투를 끝낸 입력에서 나온 대사(마지막 넋의 퇴장 대사)는 화면에 안 떠요. 다음 화면으로 넘어가기 때문이에요.

### 버프·디버프 표시

- **꼬리표**: 종류마다 하나로 합쳐 `받는 피해 +5`처럼 보여요. 초록은 버프, 자주는 디버프예요. 하나씩의 남은 턴과 설명은 툴팁에 있어요. (`AddStatusChips`, 글은 `UiText.StatusTip`)
- 종류가 많으면 `버프 2`·`디버프 1`로 묶어요. 달래와 혼자 나온 넋은 4종류부터, 넋이 여럿이면 2종류부터예요. 그래도 넘치면 줄 전체를 줄여요 (`FitChips`).
- **행동 예고**: 이어지는 모듈을 행동 아래에 한 줄씩 적어요. 넋이 여럿이면 `호소 5 + 디버프`처럼 낱말만 붙이고, 자세한 것은 툴팁에 있어요. (`ShowIntentModules`) 연타는 모두 더한 피해와 횟수를 `호소 14 (3연타)`로 적어요.
- **연출**: `StatusApplied` 이벤트 때 붙은 쪽에서 기운이 번지고 글이 떠올라요. 넋의 턴피해는 넋이 행동한 뒤에 한이 줄어요.

새 화면은 프리팹 + `○○View`를 만들어 `UiLibrary`에 연결하고, 값을 채우는 `○○Screen.cs` partial을 `Rebuild`의 switch에 넣어요.

## 전투 연출

[`QueueEffects`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L139) → [`PlayCombatFx`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L197)

- **전투 안의 일**: 이번 입력 동안 모인 `CombatEvent`를 **순서대로** 재생해요. 다시 그린 화면은 이미 결과 값이라서, 한·정신력 막대를 맞기 전 값(`Before`)으로 되돌려 놓고 맞는 순간마다 줄여요.
- **전투 밖의 일** (동티·엽전·정신력): 입력 전후 스냅숏을 비교해 떠오르는 글로 보여 줘요.
- **턴을 끝내면** [`EnemyTurnRoutine`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L87): 다시 그리지 않고 입력을 막은 채, 손패를 버리는 것과 함께 넋들이 한 명씩 움직이고 → 한숨(`DealPause`) 돌린 뒤 새 턴을 그리면서 카드를 돌려요. 그래서 넋이 움직이는 동안에는 방금 예고한 행동·신력·턴 숫자가 그대로 보여요. 다음 턴 시작 뒤의 일(부적 등)은 새 화면에서 재생해요.
- **전투가 끝나면** [`CombatEndRoutine`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L28): 다시 그리지 않고(`holdingScreen`) 입력을 막은 채, 지금 전투 화면 위에서 마지막 일격과 넋이 풀려 사라지는 모습·배너를 보여 준 뒤 다음 화면을 그려요.
- **넋의 일은 그 넋의 자리에서** 재생해요. [`SlotAt`](../../Test/Assets/Scripts/Game/UI/RunView/CombatScreen.cs#L104)`(e.EnemyIndex)`로 자리를 찾아요. 타격마다의 시각은 [`HitTimes`](../../Test/Assets/Scripts/Game/UI/RunView/CombatPlayback.cs#L462)가 정해요. 넋의 차례에는 왼쪽부터 한 명씩 움직이고(`EnemyActing` 이벤트), 앞 넋의 일이 끝난 뒤 `EnemyInterval`(0.6초)을 쉬고 다음 넋이 움직여요. 때리지 않는 넋도 자기 차례가 있어요.
- **[연타](Combat.md#연타)**는 `ComboInterval`(0.2초)씩 띄워 한 대마다 숫자·소리·막대를 따로 보여 줘요. 숫자는 좌우로 번갈아 뜨고, 흔들림은 짧게(`ComboShakeTime`), 화면 번쩍임은 옅게 해요. 탈진·떠남 같은 뒷일은 마지막 대 뒤에 나와요 (`SettledAt`).
- 넋이 떠나고 다른 넋이 남으면, 떠난 넋의 자리를 한 번 더 그려 두고 서서히 사라지게 해요 (`leavingEnemies`).
- 연출을 더할 때는 `PlayCombatFx`의 switch에 이벤트 종류별로 넣어요. **상태를 비교해 짐작하지 않아요.** 필요한 정보가 없으면 Core에 이벤트를 늘려요.

## 손패

[`BuildHand`](../../Test/Assets/Scripts/Game/UI/RunView/HandView.cs#L18)

- 카드 그림은 마우스를 받지 않고, 쉬는 자리에 고정된 투명 칸이 호버와 클릭을 받아요 (카드가 뜨고 내려올 때 떨림 방지).
- 새로 돌리는 카드의 칸은 꺼 두었다가, 그 카드의 대기 시간(`UiMotion.Delay`)이 끝나고 `DealArrive`(0.15초) 동안 날아온 뒤 켜요 (`EnableHitAfterDeal`). 아직 오지 않은 카드가 먼저 들리거나 눌리지 않아요.
- 카드에 마우스를 올리면 설명 속 피해가 실제 값으로 바뀌어요 ([카드](#카드)의 피해 표시).
- 다시 그릴 때 전과 같은 카드는 그 자리에서 이어 움직이고, 새 카드는 뽑을 더미에서 나와요. 낸 카드는 넋 쪽으로, 나머지는 버린 더미로 날아가요.

## 위젯

| 위젯 | 하는 일 |
|---|---|
| `CardWidget.Build` | 카드 한 장 (`Card.prefab` + `CardView`). 크기만 주면 글자·배치를 비율로 맞춰요. 카드 에디터 미리보기도 이걸 써요 |
| `DallaeFigure` / `EnemyFigure` | 인물. 자세(기본·공격·기운·맞음)별 그림(`PoseArt`), 없으면 도형 |
| `EnemyLookView` | 그림 없는 넋의 도형 프리팹 (`EnemyDataSO.lookPrefab`) |
| `Sway` · `Drip` | 도형 인물의 흔들림, 떨어지는 물방울·눈물 |
| `RelicIcon` | 유물 패 (그림 또는 한자 한 글자, 테두리 색은 종류별) |
| `Atmosphere` | 막별 배경 분위기 |
| `DangerVignette` | 정신력이 낮을 때 붉게 맥박 치는 가장자리 |
| `UiText` | 카드 설명 등 글 만들기 |
| `UiButton` · `GaugeView` · `UiChip` · `EmotionBadgeView` | 프리팹에 붙는 공용 조각 |
| `UiKit` · `Palette` · `UiHover` · `UiMotion` | 견본 복사·배치·연출용 도형 도우미, 색, 호버, 부드러운 이동 |

### 카드

- **층**은 아래부터 종이(`Paper`, `Card_Paper`) → 카드 그림(`Art`) → 꽃 틀(`Frame`) → 이름 띠·설명·글자예요. 틀은 가운데가 비어 있어서 꽃이 그림 가장자리를 살짝 덮어요. 그림이 없는 카드는 종이 위에 종류 한자만 보여요.
- **틀**은 `Card.prefab`의 `CardView`에 있는 `Frames` 칸에서 종류별로 연결해요 (Type_2의 `Frame_Card_Flower_○○`): 말 청록, 부적 금, 제물 빨강, 공수 보라, 약속·저주 검정. 약속과 저주는 이름 띠 색과 한자로 구분돼요.
- 이름 띠와 종류 한자의 색은 `Palette`의 `Card○○`예요. 틀을 바꾸면 이 색도 맞춰요.
- 종류 줄과 설명 칸 바탕(`DescBack`)은 반투명이라 종이의 산과 틀의 꽃이 비쳐요. 글이 안 읽히면 불투명도를 올려요.
- 네 모서리 보석은 등급이에요 (고급 은빛, 희귀 금빛).

**피해 표시**: 손패의 카드에 마우스를 올리면 설명 속 피해 숫자가 지금 고른 넋에게 줄 실제 값으로 바뀌고, 떼면 적힌 값으로 돌아와요 ([`ShowCardDamage`](../../Test/Assets/Scripts/Game/UI/RunView/HandView.cs#L146) → [`UiText.CardDescNow`](../../Test/Assets/Scripts/Game/UI/Widgets/UiText.cs#L82), 값은 `CombatEngine.CardDamage`).

- 적힌 값보다 크면 초록, 작으면 빨강이에요. 연타는 한 대의 값을 적어요. 감정이 맞으면 "맞으면 1.5배"가 "맞아 1.5배"로 바뀌어요.
- 피해가 여러 줄이거나 비례·조건 피해인 카드는 숫자 하나로 바꿀 수 없어서, 글을 그대로 두고 맨 아래에 `(지금 한 N 풀기)`를 더해요.
- 평소에 적힌 값만 보이는 것은 넋의 감정을 보고 먼저 스스로 고르게 하려는 거예요.

**호버 규칙** ([`UiHover`](../../Test/Assets/Scripts/Game/UI/Kit/UiHover.cs)): 손패·지도 칸·툴팁의 호버는 모두 `UiKit.Hover`로 붙여요. 마우스가 **움직여서** 들어왔을 때만 바로 `Enter`를 불러요. 가만히 있는 커서 밑에 새로 나타났으면(화면 전환·카드 도착) 그 위에서 처음 움직일 때(`IPointerMoveHandler`) 불러요. `Exit`는 `Enter`를 부른 때만 짝 맞춰 불러요.

### 인물 그림

- **달래**: 캐릭터 에셋(`CharacterDataSO`)의 그림 → `RunView`의 `playerArt`·`playerArtAttack`·`playerArtCast`·`playerArtHit` → 도형 실루엣 순으로 써요. 캐릭터마다 프리팹을 따로 쓰려면 `CharacterDataSO.figurePrefab`이에요.
- **넋**: [넋 기믹 › 겉모습](Enemies.md#겉모습-game)에 있어요. 새 임시 모습은 프리팹을 만들어 `lookPrefab`에 넣고, 코드에서 넋 id로 나누지 않아요.
- 비어 있는 자세(`FigurePose`)는 기본 그림을 써요.
- 카드는 `CardDataSO`의 **Art**가 비면 임시 그림이 나와요.

### 유물 아이콘

- `RelicDataSO`의 **Art**가 있으면 그 그림, 없으면 **Glyph**(한자 한 글자, 비면 효과 종류별 기본 글자)를 동그란 패에 넣어요. 둘 다 시트에 없고 에셋에서 관리해요.
- 테두리 색: 시작 보너스형 금빛, 전투 발동형 붉은빛, 이벤트 전용 푸른 불.

### 글꼴

모두 `Assets/Resources/Fonts/`에 있고 SIL OFL이라 **라이선스 파일을 함께 배포**해요.

| 쓰는 곳 | 파일 | 라이선스 |
|---|---|---|
| 본문 | `MainFont.otf` (Noto Sans KR Regular). 없으면 OS 글꼴 | `OFL.txt` |
| 제목·막 이름·넋 이름 (`UiKit.Brush()`) | `TitleFont.ttf` (나눔붓글씨) | `OFL-NanumBrushScript.txt` |

## 소리

- **이름 규칙**: 시스템은 Audio(`AudioService`, `Assets/Audio`), 칸 모음·조절 창은 Sound(`SoundBankSO`, `SoundPanelView`), 종류는 Bgm/Sfx(`BgmId`·`BgmTrack`·`PlayBgm`, `SfxId`·`PlaySfx`)예요.
- **새 효과음**: `SfxId` 끝에 더하고, `SoundBankSO`의 `sfx○○` 칸과 `SynthSfx`도 함께 늘려요.

- [`AudioService`](../../Test/Assets/Scripts/Game/Audio/AudioService.cs): 배경 음악은 두 줄로 겹쳐 바꾸고(곡별 페이드), 곡마다 반복 구간·한 번 재생·음량 보정을 따라요 ([배경 음악](Bgm.md)). 효과음은 소스 10개를 돌려 써요. 같은 소리가 너무 빨리 겹치면 건너뛰고 음높이를 살짝 흔들어요. 볼륨은 PlayerPrefs에 남아요.
- 효과음: `Sfx(SfxId, delay)`를 전투 연출과 같은 자리에서 불러요. `SoundBankSO`의 `sfx○○` 칸이 비면 `SynthSfx` 임시 합성음.
  소리 파일은 `Assets/Audio/Sfx/`에 `SfxId`를 snake_case로 쓴 이름(click, node_choose, han_hit…)으로 넣으면 Create Sound Bank가 연결해요 (출처는 `Sources.txt`).
- 배경 음악: [`UpdateBgm`](../../Test/Assets/Scripts/Game/UI/RunView/RunAudio.cs#L37)이 다시 그릴 때마다 단계·칸 종류로 골라요 (같은 곡이면 이어져요).

## 입력 방식

새 Input System과 예전 입력을 모두 지원해요. EventSystem 모듈을 리플렉션으로 붙여서, 한쪽 패키지가 없어도 컴파일돼요 (`EnsureEventSystem`).

## 예전 글자 화면

`Game/Debug/`의 `RunDebugView`·`CombatDebugView`(OnGUI)는 디버그용으로 남아 있어요. 같은 `RunController`를 쓰므로 규칙 확인에 쓸 수 있어요. 넋이 여럿이면 넋마다 한 줄씩 보이고 `RunDebugView`에서는 대상을 고를 수 있어요.
