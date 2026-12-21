# 카드 효과와 부적

[← 홈](Home.md)

**파일**: [CardEffectText.cs](../../Test/Assets/Scripts/Core/Combat/CardEffectText.cs) (글 ↔ 효과), [CardEffects.cs](../../Test/Assets/Scripts/Core/Data/CardEffects.cs) (효과 자료형), [CardDefs.cs](../../Test/Assets/Scripts/Core/Data/CardDefs.cs#L4) (카드)

카드는 두 부분으로 효과를 가져요.

1. **고정 칸**: 비용·한피해·감정·방어·신력·뽑기·빚·정신력대가·소멸·쌓임풀기 (`CardDef` 필드).
2. **효과 글**: cards.csv `효과` 칸의 짧은 글을 [`CardEffectText.Parse`](../../Test/Assets/Scripts/Core/Combat/CardEffectText.cs#L44)가 `CardEffect[]`로 바꿔요. 고정 칸에 **덧붙어요**.

## 효과 글 문법

공백으로 구분해요. 한 칸이 효과 하나예요.

| 글 | 뜻 | 종류 |
|---|---|---|
| `한6` `방어5` `뽑기1` `신력1` | 값 더하기 | `Gain` |
| `공명+1` `공명-1` `격앙+1` | 공명·격앙 바꾸기 (부호 필수) | `Gain` |
| `공명당한2` `격앙당한6` `부적당방어3` | 낸 순간의 공명·격앙·부적 수 1당 | `Gain` + `Per` |
| `폭주시키기` | 넋을 바로 폭주 | `ForceEnrage` |
| `탈진시키기` | 넋을 탈진 | `ExhaustEnemy` |
| `전체` | 이 카드의 한 피해를 남은 넋 모두에게. 감정 판정·격앙·나머지 효과는 고른 넋에게만 | `HitAll` |
| `감정=원망` | 넋의 감정 바꾸기 | `SetEmotion` |
| `부적[방어3]` | 내 턴마다 방어 3 | `Talisman` |
| `부적[호소-3,3턴]` | 3턴 동안 호소 −3 | `Talisman` |
| `부적[한2]` | 내 턴마다 한 2 | `Talisman` |
| `맞춤:` `어긋남:` `폭주:` `탈진:` | 앞에 붙이면 조건 (예: `맞춤:뽑기1`) | `Condition` |

**막아 둔 것** (파서가 오류로 알려 줘요)
- 0이나, 한·방어·뽑기·신력의 음수.
- `공명당공명1`처럼 비례로 공명·격앙을 바꾸는 것 (되먹임 방지).
- 알 수 없는 단어. 오류 메시지에 어느 칸인지 담겨요.

## 계산 방식

카드를 내는 순서는 [전투 › 카드 한 장을 내면](Combat.md#카드-한-장을-내면)에 있어요. 조건과 비례는 [`PlayContext`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L45)가 판단해요.

- **조건** (`Active`): 맞춤/어긋남은 이 카드의 감정 판정, 폭주/탈진은 **낸 순간** 넋의 상태.
- **비례** (`Scaled`, 합은 `Sum`): `Amount × 낸 순간의 값`. 카드가 바꾸는 공명·격앙은 계산 **뒤에** 반영돼요.
- **한 피해**: 고정 칸 + `한` 효과를 합친 뒤 감정 배율을 **한 번** 곱해요. 그래서 효과의 한도 감정 1.5배를 받아요.
- 방어·신력·뽑기도 고정 칸과 효과를 더해 한 번에 줘요.
- 상태 효과는 넋의 한이 이미 0이면 넋에게 걸리지 않아요 (격앙·폭주·감정·탈진).

## 지속 부적

[`PlaceTalisman`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L87), [`TriggerTalismans`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L103), [`TickTalismans`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L127)

| 종류 | 언제 | 효과 |
|---|---|---|
| `TurnWard` (`방어N`) | 내 턴 시작 | 방어 +N |
| `TurnHan` (`한N`) | 내 턴 시작 | 한 피해 N (감정 배율 없음, 탈진·약점 배율은 받음) |
| `WailReduce` (`호소-N`) | 넋이 호소할 때 | 호소 피해 −N |

- 최대 `TalismanMax`(3)개. 넘치면 **가장 오래된 부적**이 사라져요.
- 턴 수가 있으면 넋의 차례 끝마다 1씩 줄고, 0이 되면 사라져요. 없으면 전투 내내 남아요.
- 단계가 바뀌어도 부적은 남아요.
- 놓기·발동·사라짐마다 `TalismanPlaced` · `TalismanTriggered` · `TalismanExpired` 이벤트가 나가요. `Index`는 그 순간의 자리라서, 화면은 이름으로 다시 맞춰 봐요 (`TalismanSlot`).

## 카드 설명

- `CardDef.Description`이 비어 있으면 화면이 고정 칸과 효과로 설명을 만들어요.
- 효과 부분은 [`CardEffectText.Describe`](../../Test/Assets/Scripts/Core/Combat/CardEffectText.cs#L183)가 써요 (예: "감정이 맞으면 카드 1장 뽑기").

## 계열

`CardDef.Family`(cards.csv `계열` 칸)는 **보상 가중치용 표시**일 뿐, 전투 규칙에는 쓰이지 않아요.

- 덱에 같은 계열 카드가 있으면 보상에 그 계열이 `FamilyRewardBonusPercent`% 더 잘 나와요 ([동티·유물·보상](DongtiRelicsRewards.md)).
- 지금 계열은 공명 · 쏟아내기 · 부적 진이에요.

## 새 효과를 더하려면

1. `CardEffectKind` / `EffectStat` / `EffectScale` / `EffectCondition` / `TalismanKind` 중 맞는 곳에 값을 늘려요.
2. `CardEffectText`의 파서(`ParseBody`·`ParseTalisman`), `Format`, `Describe`를 고쳐요.
3. 전투에 처리를 넣고, 필요하면 전투 이벤트를 늘려요.
   - 조건·비례 기준: [`PlayContext`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L45)의 `Active`·`Scaled` (낸 순간의 값이 더 필요하면 생성자에서 기억)
   - 더하는 값: [`DealCardDamage`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L161) 또는 [`GainFromCard`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.PlayCard.cs#L182)
   - 상태 바꾸기: [`ApplyStateEffects`](../../Test/Assets/Scripts/Core/Combat/CombatEngine.States.cs#L9)
   - 부적 종류: 발동하는 자리 (`TriggerTalismans`, 호소 감소는 `WailDamage`)
4. 봇(`AutoPlayer`)의 `EffectValueInDeck`·`StateEffectScore`가 새 효과의 값을 알게 해요. 안 그러면 봇이 그 카드를 무시해요.
5. 카드 에디터의 효과 글 실험 칸으로 파싱을 확인해요.
