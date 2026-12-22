# 배경 음악 (BGM)

곡은 [ACE-Step 1.5](https://github.com/ACE-Step/ACE-Step-1.5)(MIT)로 만들어 `Test/Assets/Audio/Bgm`에 넣어요.
아래 프롬프트는 **임시 초안**이에요. 분위기는 K-오컬트 조선, 국악기 + 어두운 앰비언트.

## 넣는 법

1. 곡을 `Assets/Audio/Bgm`에 **이 이름**으로 넣어요 (wav 또는 ogg, 확장자는 상관없어요).

   | 파일 이름 | 칸 | 쓰는 자리 |
   |---|---|---|
   | `title` | `bgmTitle` | 시작 화면 |
   | `map1`, `map2`, `map3` | `bgmMapByAct` | 막별 지도·보상·쉼터·이벤트·상점 |
   | `combat` | `bgmCombat` | 일반 전투 |
   | `elite` | `bgmElite` | 엘리트 (비면 전투 곡) |
   | `boss` | `bgmBoss` | 보스 (비면 전투 곡) |
   | `victory` | `bgmVictory` | 런 승리 (한 번만) |
   | `defeat` | `bgmDefeat` | 런 패배 (한 번만) |

2. 메뉴 **Neokteo → Create Sound Bank**: 빈 칸에만 이름으로 연결해요 (채운 칸은 그대로).
   이 폴더에 처음 들어온 곡은 자동으로 Vorbis·CompressedInMemory·뒤에서 불러오기로 가져와요 (`AudioImportSettings`).
3. `Assets/Data/SoundBank.asset`에서 곡마다 칸을 맞춰요.

   | 칸 | 뜻 |
   |---|---|
   | `playOnce` | 한 번만 재생 (승리·패배는 기본 켜짐) |
   | `loopStart` / `loopEnd` (초) | 반복 구간. 처음엔 곡 처음부터 듣고, `loopEnd`에 닿으면 `loopStart`로 이어 붙여요. 0이면 곡 처음/끝 |
   | `gainDb` | 음량 보정 (−24~0). 곡마다 크기가 다르면 큰 곡을 줄여요 |
   | `fade` (초) | 이 곡으로 바뀔 때 겹치는 시간. 0이면 1초 |

   반복 구간은 오디오 시계로 샘플 단위로 이어 붙여요 (`AudioService.BgmVoice`). 프레임이 멈춰도 한 바퀴 동안은 끊기지 않아요.

### 반복 구간 잡는 법
- 생성 곡은 끝이 페이드아웃·잔향으로 끝나는 경우가 많아요. `loopEnd`를 페이드 시작 전 **마디 경계**에 둬요.
- 마디 길이 = `60 / BPM × 4`초 (4/4). 예: 80 BPM → 3초. `loopStart`와 `loopEnd`를 둘 다 마디 경계에 두면 박자가 맞아요.
- 앞부분 전주는 첫 재생에만 듣게 하고 싶으면 `loopStart`를 전주 뒤 마디로 둬요.
- Audacity에서 파형을 보고 소리가 비슷한 두 지점(같은 화음·같은 마디 첫 박)을 고르면 이음새가 안 들려요.

## 생성 공통 설정

- **가사**: `[Instrumental]` (노래 없이)
- 칸이 있으면 **BPM·조성·박자·길이**를 아래 값으로 넣어요. 칸 이름은 UI 버전마다 달라요.
- 곡마다 시드를 바꿔 **3~4개씩** 뽑고 고르는 게 빨라요.
- 반복할 곡은 캡션에 `steady tempo, no fade out, loopable`을 넣어 끝이 갑자기 바뀌지 않게 해요.
- 지도 3곡은 같은 악기 구성을 유지하고 막이 갈수록 어둡고 낮게 (같은 게임으로 들리게).

## 곡별 프롬프트 (임시 초안)

### title — 시작 화면
- 길이 120초 · 72 BPM · D minor · 4/4
```
korean traditional, haegeum solo melody, gayageum plucks, soft daegeum breath, dark ambient pad, distant temple bell, melancholic, mysterious, shamanic folklore, cinematic, slow, sparse, steady tempo, loopable, instrumental
```

### map1 — 1막 서낭당 길
- 길이 150초 · 80 BPM · A minor · 4/4
```
korean traditional ambient, gayageum arpeggio, gentle janggu brush rhythm, daegeum melody, wind chimes, forest night, eerie but calm, folk horror, exploration music, steady tempo, no fade out, loopable, instrumental
```

### map2 — 2막 넋터 외곽
- 길이 150초 · 76 BPM · E minor · 4/4
```
korean traditional dark ambient, haegeum drone, low geomungo plucks, slow buk heartbeat drum, misty, otherworldly, spirit realm, unsettling, exploration music, steady tempo, no fade out, loopable, instrumental
```

### map3 — 3막 넋터 깊은 곳
- 길이 150초 · 70 BPM · C minor · 4/4
```
korean shamanic dark ambient, deep geomungo, bowed haegeum dissonance, distant jing gong, low choir pad without words, ominous, deep underworld, heavy atmosphere, steady tempo, no fade out, loopable, instrumental
```

### combat — 일반 전투
- 길이 120초 · 112 BPM · D minor · 12/8 (굿거리 느낌, 칸이 없으면 6/8)
```
korean shamanic ritual battle music, gut ritual rhythm, driving janggu, kkwaenggwari, haegeum melody, gayageum ostinato, tense, energetic, folk horror, game battle music, steady tempo, no fade out, loopable, instrumental
```

### elite — 엘리트 전투
- 길이 120초 · 120 BPM · G minor · 12/8
```
korean shamanic ritual battle music, heavy buk drums, jing gong hits, aggressive janggu, distorted haegeum, dark taepyeongso, ominous, intense, dangerous spirit, game battle music, steady tempo, no fade out, loopable, instrumental
```

### boss — 보스 전투
- 길이 180초 · 132 BPM · C minor · 4/4
```
epic korean shamanic boss battle, gut ritual climax, taepyeongso lead, thunderous buk ensemble, kkwaenggwari and jing, frantic janggu, haegeum and dark orchestral strings, low male chant without words, overwhelming, climactic, steady tempo, no fade out, loopable, instrumental
```

### victory — 런 승리 (한 번만)
- 길이 15초 · 72 BPM · D major
```
korean traditional, daegeum solo, gentle gayageum, warm ambient pad, release, peaceful, healing, souls set free, short ending cue, natural fade out, instrumental
```

### defeat — 런 패배 (한 번만)
- 길이 15초 · 60 BPM · D minor
```
korean traditional, slow haegeum lament, single jing gong decay, dark drone, sorrowful, loss, fading spirit, short ending cue, natural fade out, instrumental
```
