# 카드 효과와 부적

[← 홈](Home.md)

**파일**: [AbilityText.cs](../../Test/Assets/Scripts/Core/Combat/AbilityText.cs) (글 ↔ 효과), [Abilities.cs](../../Test/Assets/Scripts/Core/Data/Abilities.cs) (효과 자료형), [CardDefs.cs](../../Test/Assets/Scripts/Core/Data/CardDefs.cs#L38) (카드)

카드를 내면 일어나는 일은 모두 `CardDef.Abilities`(`Ability[]`) **목록 하나**에 있어요. 게임 규칙의 효과는 `Ability`, 화면 연출은 `Fx`라고 불러요. [유물](DongtiRelicsRewards.md#유물)과 [넋 카드](Enemies.md#넋-카드와-행동-패턴)도 같은 `Ability`를 써요 (카드는 `Trigger`가 늘 `Play`).

시트에서는 두 군데에 적고, `CardDataSO.ToDef`가 하나로 합쳐요 (수치 칸이 앞).

1. **수치 칸**: 한피해·방어·신력·드로우·빚·쌓임풀기. `방어` 칸의 5와 효과 글 `방어5`는 같은 효과가 돼요.
2. **효과 글**: cards.csv `효과` 칸의 짧은 글을 [`AbilityText.Parse`](../../Test/Assets/Scripts/Core/Combat/AbilityText.cs#L99)가 `Ability[]`로 바꿔요.

비용·감정·정신력대가·소멸·사용불가는 효과가 아니라 카드를 내는 조건이라 `CardDef` 필드로 남아요. 카드의 기본 수치(조건·비례 없는 값)가 필요하면 `CardDef.Base(AbilityStat.Ward)`처럼 읽고, 공격은 `AttackAmount`로 읽어요.

## 효과 글 문법

공백으로 구분해요. 한 칸이 효과 하나예요.

| 글 | 뜻 | 종류 |
|---|---|---|
| `한6` | 공격: 넋의 한 6 풀기 | `Attack` |
| `방어5` `뽑기1` `신력1` | 값 더하기 | `Gain` |
| `빚1` `쌓임풀기2` | 빚 지기 / 넋의 쌓임 풀기 | `Gain` |
| `공명+1` `공명-1` `격앙+1` | 공명·격앙 바꾸기 (부호 필수) | `Gain` |
| `공명당한2` `격앙당한6` `부적당방어3` | 낸 순간의 공명·격앙·부적 수 1당 | `Attack`/`Gain` + `Per` |
| `폭주시키기` | 넋을 바로 폭주 | `ForceEnrage` |
| `탈진시키기` | 넋을 탈진 | `StaggerEnemy` |
| `공명비우기` | 공명을 모두 쓴다 (0으로). 같은 카드의 `공명당…`은 쓰기 전 공명으로 계산 | `SpendResonance` |
| `전체` | 이 카드의 한 피해를 남은 넋 모두에게. 감정 판정·격앙·나머지 효과는 고른 넋에게만 | `HitAll` |
| `연타2` | 이 카드의 공격을 2번 때린다. `연타2 맞춤:연타3`처럼 여럿이면 조건이 맞는 가장 큰 것 하나만 ([연타](Combat.md#연타)) | `MultiHit` |
| `감정=원망` | 넋의 감정 바꾸기 | `SetEmotion` |
| `부적[방어3]` | 내 턴마다 방어 3 | `Status` (부적) |
| `부적[호소-3,3턴]` | 3턴 동안 호소 −3 | `Status` (부적) |
| `부적[한2]` | 내 턴마다 한 2 | `Status` (부적) |
| `나[턴방어4,3턴]` `넋[받는피해+3,2턴]` | [버프·디버프](Combat.md#버프--디버프) 붙이기. 손패감소·턴방어·턴피해·주는피해±·받는피해±. 턴이 없으면 전투 내내. `넋[…]`은 고른 넋에게만 | `Status` |
| `맞춤:` `어긋남:` `폭주:` `탈진:` | 앞에 붙이면 조건 (예: `맞춤:뽑기1`) | `Condition` |

**막아 둔 것** (파서가 오류로 알려 줘요)
- 0이나, 한·방어·뽑기·신력·빚·쌓임풀기의 음수.
- `공명당공명1`처럼 비례로 공명·격앙을 바꾸는 것 (되먹임 방지).
- `넋[손패감소…]`(넋은 손패가 없어요), 손패감소·턴방어·턴피해의 음수, 0턴.
- 넋 카드의 공격인 `호소5`·`상대[…]`·`자신[…]` (넋 카드 쪽은 `ParseEnemy`가 읽고, 거기서는 거꾸로 `한6`·`나[…]`·`넋[…]`을 막아요).
- 알 수 없는 단어. 오류 메시지에 어느 칸인지 담겨요.

## 계산 방식

카드를 내는 순서는 [전투 › 카드 한 장을 내면](Combat.md#카드-한-장을-내면)에 있어요. 조건과 비례는 [`CardPlayState`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L51)가 판단해요.

- **조건** (`ConditionMet`): 맞춤/어긋남은 이 카드의 감정 판정, 폭주/탈진은 **낸 순간** 넋의 상태.
- **비례** (`ScaledAmount`, 합은 `Sum`, 공격은 `AttackSum`): `Amount × 낸 순간의 값`. 카드가 바꾸는 공명·격앙은 계산 **뒤에** 반영돼요.
- **공격** (`Attack`): 달래와 넋이 같은 종류를 써요. 맞는 쪽은 **카드를 쓴 쪽**으로 정해져요. 달래의 카드(`한6`)는 넋의 한을, 넋의 카드(`호소6`)는 정신력을 깎아요. 보정은 서로 달라서 계산은 따로예요 (`HanFor` / `EnemyAttackDamage`).
- **한 피해**: 카드의 `Attack`을 모두 합쳐 한 번 때려요 (`연타`면 그 힘으로 여러 번). 합친 뒤 감정 배율을 **한 번** 곱해요. 그래서 효과의 한도 감정 1.5배를 받아요.
- 방어·신력·뽑기·쌓임 풀기·빚도 같은 것끼리 더해 한 번에 처리해요.
- 상태 효과는 넋의 한이 이미 0이면 넋에게 걸리지 않아요 (격앙·폭주·감정·탈진·`넋[…]`).

## 지속 부적

부적은 **자리를 차지하는 버프**예요. 버프·디버프와 같은 `StatusEffect`이고, 놓은 카드 이름(`TalismanName`)이 있으면 부적이에요. `CombatUnit.Statuses`에 함께 들어 있고, `Player.Talismans`는 그중 부적만 골라 보여 줘요.

[`PlaceTalisman`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L201), [`TriggerTalismans`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L232), 턴은 버프와 함께 [`CountDown`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L155) 한곳에서 줄어요.

| 시트 글 | 버프 종류 (`StatusKind`) | 언제 | 효과 |
|---|---|---|---|
| `방어N` | `TurnWard` | 내 턴 시작 | 방어 +N |
| `한N` | `TurnHan` (부적만) | 내 턴 시작 | 가장 왼쪽 넋에게 한 피해 N (감정 배율 없음, 탈진·약점 배율은 받음) |
| `호소-N` | `DamageTaken` −N | 넋이 호소할 때 | 호소 피해 −N. 버프 `받는피해-N`과 같은 계산이에요 |

- 최대 `TalismanMax`(3)개. 넘치면 **턴 수가 있는 부적**부터, 없으면 **가장 오래된 부적**이 사라져요.
- 턴 수가 있으면 **적힌 횟수만큼** 일하고 사라져요. 방어·한 부적은 발동할 때, 호소 감소 부적은 넋의 차례 끝에 1씩 줄어요. 없으면 전투 내내 남아요.
- 버프는 자리를 차지하지 않아요. 턴방어 버프는 한꺼번에, 방어 부적은 하나씩 발동해요 (부적마다 이벤트가 나가요).
- 단계가 바뀌어도 부적은 남아요.
- 놓기·발동·사라짐마다 `TalismanPlaced` · `TalismanTriggered` · `TalismanExpired` 이벤트가 나가요. `Index`는 그 순간의 자리라서, 화면은 이름으로 다시 맞춰 봐요 (`TalismanSlot`).

## 카드 설명

- `CardDef.Description`이 비어 있으면 화면이 효과 목록으로 설명을 만들어요 (`UiText.CardDesc`).
- 한 줄씩은 [`AbilityText.Describe`](../../Test/Assets/Scripts/Core/Combat/AbilityText.cs#L237)가 써요 (예: "감정이 맞으면 카드 1장 뽑기"). 조건·비례가 없는 기본 수치는 굵게 나와요.

## 계열

`CardDef.Family`(cards.csv `계열` 칸)는 **보상 가중치용 표시**일 뿐, 전투 규칙에는 쓰이지 않아요.

- 덱에 같은 계열 카드가 있으면 보상에 그 계열이 `FamilyRewardBonusPercent`% 더 잘 나와요 ([동티·유물·보상](DongtiRelicsRewards.md)).
- 지금 계열은 공명 · 쏟아내기 · 부적 진이에요.

## 새 효과를 더하려면

1. `AbilityKind` / `AbilityStat` / `AbilityScale` / `AbilityCondition` / `StatusKind` 중 맞는 곳에 값을 늘려요.
2. `AbilityText`의 파서(`ParseBody`), `Format`, `Describe`를 고쳐요. 버프·디버프·부적은 `StatusModuleText`예요.
3. 전투에 처리를 넣고, 필요하면 전투 이벤트를 늘려요.
   - 조건·비례 기준: [`CardPlayState`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L51)의 `ConditionMet`·`ScaledAmount` (낸 순간의 값이 더 필요하면 생성자에서 기억)
   - 더하는 값: 한 피해는 [`HanFor`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L207) (여기만 고치면 화면 표시와 봇도 함께 바뀌어요), 나머지는 [`GainFromCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L252)
   - 상태 바꾸기: [`ExecuteAbility`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L24). 달래 카드와 넋 카드가 함께 쓰는 곳이라 한 번만 넣으면 돼요
   - 넋도 쓰게 하려면: [`AbilityText.EnemyCanUse`](../../Test/Assets/Scripts/Core/Combat/AbilityText.cs#L54)에서 허용하고, 짧은 패턴 글(`PatternText.Format`)과 예고 표시(`UiText`)를 늘려요
   - 버프·디버프 종류: `StatusKind`와 `StatusModuleText`의 표에 더하고, 엔진의 발동하는 자리에서 `StatusSum`으로 읽어요. 카드와 넋이 함께 쓰게 돼요. 화면 글은 `StatusModuleText.IsBuff`와 `UiText.StatusHelp`에 더해요
   - 부적 종류: 버프 종류를 골라 `StatusModuleText`의 `TalismanKinds` 표에 한 줄 더해요. 주는피해·받는피해는 엔진이 이미 부적까지 더해 읽어요. 턴마다 발동하는 새 종류만 `TriggerTalismans`에 처리를 더해요
4. 봇(`AutoPlayer`)의 `AbilityValueInDeck`·`StateAbilityScore`가 새 효과의 값을 알게 해요. 안 그러면 봇이 그 카드를 무시해요. 버프·디버프 종류는 `StatusValue`(덱에 넣을 때)와 `StatusPlayValue`(낼 때)예요.
5. 카드 에디터의 효과 글 실험 칸으로 파싱을 확인해요.
