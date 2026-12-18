using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    /// <summary>
    /// 시즌 1 시나리오 문서(1·2·3막)의 몬스터·이벤트·유물을 코드로 옮긴 콘텐츠.
    /// 대사와 선택지 구성은 문서를 따르고, 수치(한, 패턴, 동티·정신력·엽전 증감)와
    /// 문서에 없는 문구는 모두 임시 초안이다. 에셋으로 만든 뒤 에디터에서 고치면 된다.
    /// </summary>
    public static class Season1Data
    {
        public static RunData CreateRunData()
        {
            var relics = SampleData.Relics();
            relics.AddRange(EventRelics());

            var common = CommonEvents();
            var act1Events = Act1Events(); act1Events.AddRange(common);
            var act2Events = Act2Events(); act2Events.AddRange(common);
            var act3Events = Act3Events(); act3Events.AddRange(common);

            return new RunData
            {
                StarterDeck = SampleData.StarterDeck(),
                RewardPool = SampleData.RewardPool(),
                ExtraCards = SampleData.ExtraCards(),
                Relics = relics,
                Acts = new List<ActDef>
                {
                    new ActDef
                    {
                        Name = "1막 서낭당 길",
                        NormalEnemies = Act1Normals(), Elites = Act1Elites(),
                        Bosses = Act1Bosses(), StoryBossIndex = 0,
                        Events = act1Events,
                    },
                    new ActDef
                    {
                        Name = "2막 넋터 외곽",
                        NormalEnemies = Act2Normals(), Elites = Act2Elites(),
                        Bosses = Act2Bosses(), StoryBossIndex = 0,
                        Events = act2Events,
                    },
                    new ActDef
                    {
                        Name = "3막 넋터 깊은 곳",
                        NormalEnemies = Act3Normals(), Elites = Act3Elites(),
                        Bosses = Act3Bosses(), StoryBossIndex = 0,
                        Events = act3Events,
                    },
                },
            };
        }

        // =====================================================================
        // 작성 도우미
        // =====================================================================

        /// <summary>패턴 문자열 (PatternText 참고): W6=호소 6, H18/6=강한 호소(공양), C1=매달림 1, SL/SF/SR=감정 변화.</summary>
        static IntentDef[] P(string pattern)
        {
            return PatternText.Parse(pattern);
        }

        static Emotion ParseEmotion(char c)
        {
            return PatternText.EmotionFromLetter(c);
        }

        static string[] L(params string[] lines) { return lines; }

        // 기믹 도우미: 적에 기믹을 붙이고 그 적을 돌려준다.
        static EnemyDef WithStack(EnemyDef e, string name, int gainPerTurn = 0, int gainOnDamage = 0,
                                  int damagePerStack = 0, int threshold = 0, int burst = 0)
        {
            e.Stack = new StackTraitDef
            {
                Name = name, GainPerTurn = gainPerTurn, GainOnDamage = gainOnDamage,
                DamagePerStack = damagePerStack, Threshold = threshold, BurstDamage = burst,
            };
            return e;
        }

        static EnemyDef WithSummon(EnemyDef e, string minion, int han, int damage, int initial,
                                   int every, int count, int max, int exposedTurns = 0, int exposedPercent = 100)
        {
            e.Summon = new SummonTraitDef
            {
                MinionName = minion, MinionHan = han, MinionDamage = damage, InitialMinions = initial,
                SummonEvery = every, SummonCount = count, MaxMinions = max,
                ExposedTurns = exposedTurns, ExposedPercent = exposedPercent,
            };
            return e;
        }

        static EnemyDef WithWard(EnemyDef e, int wardPerTurn)
        {
            e.WardPerTurn = wardPerTurn;
            return e;
        }

        static EnemyDef E(string id, string name, int han, char emotion, string pattern,
                          string[] intro = null, string[] outro = null, string[] half = null)
        {
            return new EnemyDef
            {
                Id = id, Name = name, MaxHan = han,
                StartEmotion = ParseEmotion(emotion),
                Pattern = P(pattern),
                IntroLines = intro, HalfLines = half, OutroLines = outro,
            };
        }

        // 효과 도우미
        static EffectDef Dg(int amount) { return new EffectDef { Type = EffectType.Dongti, Amount = amount }; }
        static EffectDef Sn(int amount) { return new EffectDef { Type = EffectType.Sanity, Amount = amount }; }
        static EffectDef MaxS(int amount) { return new EffectDef { Type = EffectType.MaxSanity, Amount = amount }; }
        static EffectDef Gd(int amount) { return new EffectDef { Type = EffectType.Gold, Amount = amount }; }
        static EffectDef Card(string id, int copies = 1) { return new EffectDef { Type = EffectType.GainCard, Arg = id, Amount = copies }; }
        static EffectDef Relic(string id) { return new EffectDef { Type = EffectType.GainRelic, Arg = id }; }
        static EffectDef Flag(string flag) { return new EffectDef { Type = EffectType.SetFlag, Arg = flag }; }
        static EffectDef Reward() { return new EffectDef { Type = EffectType.OpenReward }; }
        static EffectDef Remove() { return new EffectDef { Type = EffectType.RemoveCard }; }
        static EffectDef Upgrade() { return new EffectDef { Type = EffectType.UpgradeCard }; }
        static EffectDef Dup() { return new EffectDef { Type = EffectType.DuplicateCard }; }
        static EffectDef Reveal() { return new EffectDef { Type = EffectType.RevealNext }; }
        static EffectDef Combat(string kind, bool relicAfter = false)
        {
            return new EffectDef { Type = EffectType.StartCombat, Arg = kind, Amount = relicAfter ? 1 : 0 };
        }
        static EffectDef Chance(EffectDef e, int percent) { e.Chance = percent; return e; }
        static EffectDef Fail(EffectDef e) { e.OnFail = true; return e; }

        static EventOptionDef O(string text, string result, params EffectDef[] effects)
        {
            return new EventOptionDef { Text = text, ResultText = result, Effects = effects };
        }
        static EventOptionDef Safe(EventOptionDef o) { o.Safe = true; return o; }
        static EventOptionDef Cost(EventOptionDef o, int gold) { o.GoldCost = gold; return o; }

        static EventDef Ev(string id, string title, string description, params EventOptionDef[] options)
        {
            return new EventDef { Id = id, Title = title, Description = description, Options = options };
        }

        // =====================================================================
        // 유물 (이벤트 전용, 효과는 임시)
        // =====================================================================

        static List<RelicDef> EventRelics()
        {
            return new List<RelicDef>
            {
                new RelicDef { Id = "traveler_keepsake", Name = "나그네의 유품", Description = "전투 첫 턴 방어 +3", Effect = RelicEffectType.StartWard, Amount = 3, EventOnly = true },
                new RelicDef { Id = "rope_charm", Name = "끊어진 금줄", Description = "최대 정신력 +15", Effect = RelicEffectType.MaxSanity, Amount = 15, EventOnly = true },
                new RelicDef { Id = "master_charm", Name = "스승의 부적", Description = "전투 첫 턴 방어 +5", Effect = RelicEffectType.StartWard, Amount = 5, EventOnly = true },
                new RelicDef { Id = "pooled_han", Name = "고인 한", Description = "전투 첫 턴 신력 +1", Effect = RelicEffectType.StartPower, Amount = 1, EventOnly = true },
                new RelicDef { Id = "cradle_trace", Name = "요람의 흔적", Description = "최대 정신력 +8", Effect = RelicEffectType.MaxSanity, Amount = 8, EventOnly = true },
            };
        }

        // =====================================================================
        // 1막 서낭당 길
        // =====================================================================

        static List<EnemyDef> Act1Normals()
        {
            return new List<EnemyDef>
            {
                E("wisp", "도깨비불", 26, 'F', "W4 W4 SL W6",
                    L("도깨비불: 따라와… 조금만 더…"), L("도깨비불: 이제 불 끄고 가도 되겠다.")),
                E("hungry_wraith", "허기귀", 32, 'R', "W5 C1 W7 W5",
                    L("허기귀: 한 술만… 밥 한 술만…"), L("허기귀: 따뜻하다… 배가 부르네.")),
                E("lost_soul", "길 잃은 혼", 28, 'L', "W3 SF W5 C1 W6",
                    L("길 잃은 혼: 한양이 어느 쪽이오?"), L("길 잃은 혼: 아, 저쪽이구려…")),
                E("jangseung_ghost", "장승귀", 36, 'R', "W6 W6 SF W8",
                    L("장승귀: 못 지나가… 못 지나가…"), L("장승귀: 이제 비켜 주마.")),
            };
        }

        static List<EnemyDef> Act1Elites()
        {
            var woman = E("waiting_woman", "기다리는 여인", 52, 'L', "W6 SR W8 C1 W10",
                L("기다리는 여인: 그이가 오기로 했는데… 오늘도 안 오네."),
                L("기다리는 여인: …이제 기다리지 않을래요."));
            woman.SetFlagOnVictory = "met_waiting_woman";   // 객귀의 아내. 만나면 보스전 대사가 달라진다.

            return new List<EnemyDef>
            {
                E("coffin_bearer", "상여꾼 혼", 55, 'R', "W7 C1 W9 SL W11",
                    L("상여꾼 혼: 무거워… 이 짐 좀 내려 주오."), L("상여꾼 혼: 이제야 어깨가 가볍소.")),
                woman,
            };
        }

        static List<EnemyDef> Act1Bosses()
        {
            // 0번이 스토리 보스(첫 클리어 런에서 고정)
            // 기믹: 매 턴 '길 잃음'이 쌓여 호소가 세지고, '길 알려 주기' 같은 카드로 풀어 준다.
            var guest = WithStack(E("gaekgwi", "객귀", 60, 'L', "W5 C1 SF W6 W6 C1 W7",
                L("객귀: 집에… 가야 하는데… 길이 없어…"),
                L("객귀: 길이 보이는구나. 고맙소, 무당 아이.", "달래: 편히 가세요. 집까지 제가 모셔다 드릴게요."),
                L("객귀: 아내가… 기다리는데…")), "길 잃음", gainPerTurn: 1, damagePerStack: 1);
            // 복선 반영 (초안): 처마 밑 나그네, 길 위의 유품, 기다리는 여인을 거쳤다면 대사가 달라진다.
            guest.AltFlags = new[] { "met_traveler", "took_keepsake", "met_waiting_woman" };
            guest.AltIntroLines = L("객귀: 어디서 본 듯한 얼굴인데… 집에 가는 길이 어째 이리 멀까…");
            guest.AltHalfLines = L("객귀: 아내가… 그 사람이 아직도 문 앞에 서 있을 텐데…");

            return new List<EnemyDef>
            {
                guest,
                // 아래 두 보스의 대사는 문서에 없어 임시 초안이다.
                // 기믹: 도깨비불을 계속 소환한다. 불을 다 끄면 잠깐 약점이 드러난다.
                WithSummon(E("dokkaebi_chief", "도깨비 대장", 45, 'F', "W5 W6 SL W6 W7",
                    L("도깨비 대장: 얼씨구, 손님이 왔네! 불 다 꺼 보시든가!"),
                    L("도깨비 대장: 혼자 노는 것도 이제 지겨웠어. 고맙다."),
                    L("도깨비 대장: …어째 불이 하나둘 꺼지네.")),
                    "도깨비불", han: 5, damage: 2, initial: 2, every: 3, count: 2, max: 4, exposedTurns: 2, exposedPercent: 200),
                // 기믹: 매 턴 방어를 쌓는 장기전. 방어가 쌓이기 전에 몰아쳐야 한다.
                WithWard(E("old_jangseung", "늙은 장승", 70, 'R', "W4 W5 W5 C1 W6 W7",
                    L("늙은 장승: 아무도… 안 오더라…"),
                    L("늙은 장승: 이제 쉬어도 되겠구나."),
                    L("늙은 장승: 오래 서 있었지…")), 6),
            };
        }

        static List<EventDef> Act1Events()
        {
            return new List<EventDef>
            {
                Ev("a1_ruined_shrine", "무너진 서낭당", "돌탑이 무너져 흩어져 있다. 한 줌 온기도 없는 자리다.",
                    Safe(O("돌탑에 돌을 얹는다 (동티 -10)", "돌 하나를 올리자 바람이 잦아들었다.", Dg(-10))),
                    O("그냥 지나친다 (엽전 +25, 동티 +10)", "무너진 틈에서 엽전 몇 닢이 굴러 나왔다.", Gd(25), Dg(10))),

                Ev("a1_market_gossip", "장터 수군거림", "장터 한구석에서 사람들이 목소리를 낮추고 수군댄다.",
                    O("소문을 듣는다 (다음 길 윤곽)", "이 길 끝에 오래 기다린 이가 있다는 말이 귀에 남는다.", Reveal(), Flag("heard_rumor")),
                    Safe(O("무시하고 지나간다", ""))),

                Ev("a1_arrange_table", "굿상 차리기", "누가 쓰다 만 굿상이 있다. 마저 차려 줄 수 있을 것 같다.",
                    O("굿상을 차린다 (성공하면 카드 강화, 실수하면 저주 카드)", "조심스럽게 상을 차렸다…",
                        Chance(Upgrade(), 60), Fail(Card("regret"))),
                    Safe(O("손대지 않는다", ""))),

                Ev("a1_night_steps", "한밤의 발소리", "한밤중, 문밖에서 누군가 천천히 걷는 소리가 난다.",
                    O("문을 연다 (전투, 이긴 뒤 보상)", "문을 열자 그림자가 우뚝 멈춰 섰다.", Combat("normal")),
                    O("열지 않고 쉰다 (정신력 +9, 동티 +10)", "이불을 끌어안고 날이 밝길 기다렸다.", Sn(9), Dg(10))),

                Ev("a1_keepsake", "길 위의 유품", "길가에 나그네의 유품이 놓여 있다. 낡은 보퉁이가 아직 온기를 품은 듯하다.",
                    O("유품을 줍는다 (유물, 동티 +10)", "보퉁이를 품에 넣자 어디선가 한숨이 들렸다.", Relic("traveler_keepsake"), Dg(10), Flag("took_keepsake")),
                    Safe(O("그냥 지나간다", ""))),

                Ev("a1_dry_well", "마른 우물", "물이 마른 우물에서 희미한 물소리가 난다.",
                    O("두레박을 내린다 (정신력 +9, 저주 카드)", "퍼 올린 물은 차갑고 짰다.", Sn(9), Card("regret")),
                    O("돌을 던져 본다 (엽전 +20)", "바닥에서 쨍그랑 소리가 났다. 엽전이 몇 닢 튀어 올랐다.", Gd(20)),
                    Safe(O("그냥 지나간다", ""))),

                Ev("a1_peddler", "떠돌이 약장수", "약상자를 짊어진 약장수가 길을 막고 앉아 있다. 이마엔 땀이 맺혔다.",
                    Cost(O("약을 사 먹는다 (엽전 -40, 최대 정신력 +5)", "쓴 약을 삼켰다. 몸이 가벼워졌다.", MaxS(5)), 40),
                    O("외상으로 먹는다 (최대 정신력 +5, 다음 상점에서 외상을 갚는다)", "약값은 다음 장에서 갚기로 했다.", MaxS(5), Flag("owes_medicine")),
                    Cost(O("부적을 흥정한다 (엽전 -15, 다음 상점 부적 할인)", "약장수가 웃으며 값을 깎아 주겠다고 했다.", Flag("talisman_discount")), 15)),

                Ev("a1_lost_child", "길 잃은 아이의 혼", "작은 혼이 길 한복판에서 훌쩍이고 있다.",
                    O("집까지 데려다준다 (전투, 이긴 뒤 유물)", "달래: 무서우면 내 옷자락 잡아. / 아이: 고마워요, 형!",
                        Combat("normal", true), Flag("child_escorted")),
                    O("무시한다 (동티 +10)", "발걸음을 돌렸다. 울음이 오래 따라왔다.", Dg(10))),

                Ev("a1_eaves_rain", "처마 밑 비 긋기", "갑자기 쏟아진 비를 피해 처마 밑에 들어서니, 먼저 와 있던 나그네가 고개를 든다.",
                    O("나그네와 합석한다 (정신력 +9)", "나그네: 집에… 가는 길인데, 길이 어째 자꾸…", Sn(9), Flag("met_traveler")),
                    O("혼자 쉰다 (정신력 +4)", "처마 끝에서 비가 그치길 기다렸다.", Sn(4))),

                Ev("a1_rope_wish", "금줄 소원", "서낭나무에 금줄이 둘러져 있고, 소원지가 바람에 흔들린다.",
                    O("소원을 쓴다 (카드 1장 제거, 약한 저주 1장)", "소원을 적자 종이가 저절로 접혔다.", Remove(), Card("regret")),
                    Safe(O("그냥 매어 둔다 (동티 -10)", "금줄을 단단히 묶어 두었다.", Dg(-10))),
                    O("금줄을 끊는다 (강한 유물, 동티 +25)", "툭 하고 끊어지자 서늘한 기운이 번졌다.", Relic("rope_charm"), Dg(25))),
            };
        }

        // =====================================================================
        // 2막 넋터 외곽
        // =====================================================================

        static List<EnemyDef> Act2Normals()
        {
            return new List<EnemyDef>
            {
                E("drowned_ghost", "물귀신", 38, 'F', "W7 C1 W8 SR W9",
                    L("물귀신: 같이 가자… 혼자는 차가워…"), L("물귀신: 이제 안 춥다… 고마워.")),
                // 울음으로 방어도를 쌓는 기믹은 아직 없어 패턴으로만 근사한다.
                WithWard(E("weeping_soul", "곡하는 혼", 44, 'L', "W5 W6 C1 W8 W6",
                    L("곡하는 혼: 아이고, 아이고…"), L("곡하는 혼: 실컷 울었네. 이제 가볼게.")), 4),
                E("scarecrow_ghost", "허수아비귀", 40, 'R', "W8 SF W8 W10",
                    L("허수아비귀: 누가 날 세워 뒀지…?"), L("허수아비귀: 이제 쓰러져도 되는구나.")),
                // 한을 먹을수록 강해지는 기믹은 점점 세지는 패턴으로 근사한다. 퇴장 대사는 없다.
                WithStack(E("han_crow", "한 먹은 까마귀", 34, 'F', "W5 W5 W6 W6",
                    L("한 먹은 까마귀: 까악… 맛있다, 네 한도…")), "물어 간 한", gainPerTurn: 1, damagePerStack: 1),
            };
        }

        static List<EnemyDef> Act2Elites()
        {
            return new List<EnemyDef>
            {
                E("ruined_shaman", "폐당 무녀의 혼", 75, 'R', "W8 C1 SF W10 W12 W9",
                    L("폐당 무녀의 혼: 굿을 하다 말았어… 마저 해야 해."),
                    L("폐당 무녀의 혼: 이 부적… 낯익지 않니? 네 스승이 남겼단다.")),
                // 여러 혼이 함께 나오는 군집 전투는 아직 없어 한 개체로 근사한다.
                // 군집 전투: 상복 입은 혼 셋이 먼저 앞을 막는다. 모두 달래야 본체에 닿는다.
                WithSummon(E("funeral_procession", "상복 입은 행렬", 55, 'L', "W7 W8 C1 SR W9 W10",
                    L("상복 입은 행렬: 누구 장례냐고? 아무도 모르지."),
                    L("상복 입은 행렬: 이제 상주가 없어도 되겠구나.")),
                    "상복 입은 혼", han: 10, damage: 3, initial: 3, every: 0, count: 0, max: 3),
            };
        }

        static List<EnemyDef> Act2Bosses()
        {
            return new List<EnemyDef>
            {
                // 스토리 보스. 한이 쌓일수록 강해지는 기믹은 점점 세지는 패턴으로 근사한다.
                // 기믹: 호소로 정신력을 깎을 때마다 '한 쌓임'이 쌓여 점점 강해진다. 방어로 다 막으면 쌓이지 않는다.
                WithStack(E("shadow_collector", "한을 모으는 자의 그림자", 85, 'F', "W8 C1 SF W9 W10 SR W11",
                    L("한을 모으는 자의 그림자: 네가 풀어 준 한, 내가 다 거둬 갔단다."),
                    L("한을 모으는 자의 그림자: …그 아이가 이렇게 컸구나.", "달래: …저를 아세요?"),
                    L("한을 모으는 자의 그림자: 왜 막지? 이게 그 사람이 바란 일인데.")),
                    "한 쌓임", gainOnDamage: 1, damagePerStack: 1),
                // 아래 두 보스의 대사는 문서에 없어 임시 초안이다. 소환·대가 기믹은 미구현.
                // 기믹: 물귀신을 소환하고, 강한 호소는 정신력을 치르고(공양) 막을 수 있다.
                WithSummon(E("ferryman", "뱃사공 혼", 80, 'F', "W7 SL H18/6 W8 C1 H18/6",
                    L("뱃사공 혼: 건너 줄 사람이… 아직 남았나."),
                    L("뱃사공 혼: 이제야 건너는구나."),
                    L("뱃사공 혼: 값은… 치르셔야지.")),
                    "물귀신", han: 6, damage: 3, initial: 0, every: 4, count: 1, max: 2),
                // 곡 소리가 쌓이다 대폭발하는 기믹은 큰 한 방(W20)이 들어간 패턴으로 근사한다.
                // 기믹: '곡 소리'가 쌓이다가 가득 차면 대폭발한다. 카드로 풀어 주거나 방어로 버틴다.
                WithStack(E("chief_mourner", "상주의 혼", 85, 'L', "W5 W6 W6 W7 SR W6",
                    L("상주의 혼: 곡을… 곡을 해 줘."),
                    L("상주의 혼: …이제 장례를 치렀구나."),
                    L("상주의 혼: 아직 멀었어… 더 울어야 해.")),
                    "곡 소리", gainPerTurn: 1, threshold: 5, burst: 18),
            };
        }

        static List<EventDef> Act2Events()
        {
            return new List<EventDef>
            {
                Ev("a2_master_charm", "스승의 부적", "당집 기둥에 낡은 부적이 붙어 있다. 스승의 필체다.",
                    O("부적을 가져간다 (유물, 복선 조각, 동티 +10)", "부적이 손에 닿자 푸른 기운이 아주 잠깐 스쳤다.",
                        Relic("master_charm"), Flag("truth_charm"), Dg(10)),
                    Safe(O("그대로 둔다", ""))),

                Ev("a2_river_cross", "강 건너기", "물안개 낀 강가. 뱃사공 혼이 말없이 노를 쥐고 있다.",
                    O("뱃사공에게 정신력을 치르고 건넌다 (정신력 -6, 카드 보상)", "뱃사공이 고개를 끄덕이고 배를 밀었다.", Sn(-6), Reward()),
                    O("걸어서 건넌다 (전투)", "얕은 곳을 찾아 발을 디뎠다. 물속에서 손이 올라왔다.", Combat("normal"))),

                Ev("a2_empty_dojo", "빈 굿당", "굿을 하다 만 자리다. 상 위에 놓인 향이 아직 타고 있다.",
                    O("굿을 이어서 한다 (강한 카드, 저주 카드)", "멈춘 장단을 이어받았다. 무언가가 어깨에 내려앉았다.", Card("resolve"), Card("regret")),
                    Safe(O("향만 올리고 간다 (동티 -5)", "짧게 향을 올리고 물러났다.", Dg(-5)))),

                Ev("a2_footprints", "먼저 지나간 발자국", "젖은 땅 위에 발자국이 이어져 있다. 그리 오래되지 않았다.",
                    O("발자국을 따라간다 (엘리트 전투, 보상)", "발자국은 낯익은 걸음걸이로 이어졌다.", Combat("elite"), Flag("truth_footprints")),
                    Safe(O("돌아간다", ""))),

                Ev("a2_han_pond", "한이 고인 연못", "연못에 검은 물이 고여 있다. 들여다보면 얼굴들이 어른거린다.",
                    O("한을 퍼 간다 (유물, 저주 카드)", "손에 묻은 한이 좀처럼 마르지 않는다.", Relic("pooled_han"), Card("regret")),
                    Safe(O("정화한다 (정신력 +9)", "손을 모으고 물을 맑게 비웠다.", Sn(9)))),

                Ev("a2_dark_shrine", "불 꺼진 당집", "불이 꺼진 당집에 초만 덩그러니 놓여 있다.",
                    O("불을 켠다 (다음 전투 첫 턴 방어 +6, 동티 +10)", "심지에 불이 옮겨붙자 그림자가 길게 늘어졌다.", Flag("lit_shrine"), Dg(10)),
                    Safe(O("그냥 지나간다", ""))),
            };
        }

        // =====================================================================
        // 3막 넋터 깊은 곳
        // =====================================================================

        static List<EnemyDef> Act3Normals()
        {
            return new List<EnemyDef>
            {
                E("wisp_fed", "한 먹은 도깨비불", 48, 'F', "W9 SL W11 W9 C1 W12",
                    L("한 먹은 도깨비불: 또 왔네… 이번엔 놓치지 않아."), L("한 먹은 도깨비불: 이제야 꺼지네.")),
                E("starving_wraith", "굶주린 허기귀", 52, 'R', "W10 C1 W12 W10 W14",
                    L("굶주린 허기귀: 아직도 배고파… 한도 같이 먹을래."), L("굶주린 허기귀: 이번엔 배부르다.")),
                E("warped_jangseung", "뒤틀린 장승귀", 58, 'R', "W10 W10 SF W13 W12",
                    L("뒤틀린 장승귀: 여긴 못 지나가… 다 사라졌잖아."), L("뒤틀린 장승귀: 이제 가도 되나 보다.")),
                WithWard(E("restless_mourner", "쉬지 못한 곡하는 혼", 50, 'L', "W9 W10 C1 SR W13",
                    L("쉬지 못한 곡하는 혼: 울어도 울어도 끝이 없어…"), L("쉬지 못한 곡하는 혼: 이제 그만 울어도 되겠네.")), 6),
            };
        }

        static List<EnemyDef> Act3Elites()
        {
            return new List<EnemyDef>
            {
                E("janggu_ghost", "장구잡이 혼", 95, 'F', "W10 C1 SL W12 W14 W11",
                    L("장구잡이 혼: 그날 장단이 틀려서… 다 내 잘못이야."),
                    L("장구잡이 혼: 그 아이가 이렇게 컸구나. 고맙다.")),
                E("jing_ghost", "징 치던 혼", 100, 'L', "W11 W12 SR C1 W15 W12",
                    L("징 치던 혼: 넌… 그날 그 아기? 살아 있었구나."),
                    L("징 치던 혼: 이제야 징 소리가 멎네.")),
            };
        }

        static List<EnemyDef> Act3Bosses()
        {
            // 최종 보스는 고정(후보 1명). 1단계가 끝나면 2단계로 이어진다.
            var phase2 = E("gathered_han", "모인 한", 120, 'R', "W11 C1 SL W13 W15 SF W12 W18",
                L("모인 한: (수많은 혼의 웅성거림) 보내 줘… 아니, 가지 마…",
                  "엄마: 달래야, 이제 알아봤구나.",
                  "달래: …엄마, 계속 옆에 있었죠.",
                  "엄마: 응. 네가 잘 크는 걸 보고 싶어서."));

            var core = E("collector_core", "한을 모으는 자", 110, 'F', "W10 C1 SR W12 W14 SF W16",
                L("한을 모으는 자: 드디어 왔구나. 모든 한이 여기 있다."),
                L("한을 모으는 자: …이제 내려놓아도 될까."),
                L("한을 모으는 자: 이게 다 그날 시작된 거야. 너도 알잖아."));
            core.NextPhase = phase2;

            // 2단계: 엄마 혼(푸른 불)이 직접 도와준다. 푸른 불을 따라갔다면 도움이 더 크다.
            phase2.AllyWardPerTurn = 3;
            phase2.AllyWardBonusFlag = "truth_bluefire";
            phase2.AllyWardBonus = 4;

            return new List<EnemyDef> { core };
        }

        static List<EventDef> Act3Events()
        {
            return new List<EventDef>
            {
                Ev("a3_master_dojo", "스승의 옛 굿당", "스승이 굿을 하던 자리. 먼지 속에 그날의 장면이 아른거린다.",
                    O("그날의 장면을 본다 (진실 조각, 정신력 -4)", "불길과 비명, 그리고 아이를 밀어내는 한 사람의 손이 보였다.", Flag("truth_dojo"), Sn(-4)),
                    Safe(O("눈을 돌린다 (정신력 +9)", "숨을 고르며 시선을 피했다.", Sn(9)))),

                Ev("a3_cradle", "아기 요람의 흔적", "낡은 요람이 구석에 놓여 있다. 먼지 사이로 작은 손자국이 보인다.",
                    O("요람을 만진다 (유물, 달래의 어린 기억)", "달래: …어릴 때, 이 소리를 들은 것 같아.", Relic("cradle_trace"), Flag("truth_cradle")),
                    Safe(O("지나친다", ""))),

                Ev("a3_blue_fire", "푸른 불의 정체", "푸른 불이 일렁이며 길을 가리킨다. 이번에는 사라지지 않고 기다린다.",
                    O("푸른 불을 따라간다 (정신력 +12, 진엔딩 가산)", "불이 이끄는 곳에서 따뜻한 기운이 번졌다.", Sn(12), Flag("truth_bluefire")),
                    O("외면한다", "")),

                Ev("a3_broken_gong", "깨진 징", "금이 간 징이 바닥에 놓여 있다. 두드리면 갈라진 소리가 날 것 같다.",
                    O("징을 고쳐 준다 (카드 1장 강화)", "금을 따라 천천히 문질렀다. 징이 맑게 울었다.", Upgrade()),
                    Safe(O("두고 간다 (동티 -10)", "징을 제자리에 두고 조용히 물러났다.", Dg(-10)))),

                Ev("a3_last_table", "마지막 굿상", "굿당 한가운데 빈 상이 놓여 있다. 마지막 굿을 앞둔 자리다.",
                    O("정성껏 차린다 (최종전 첫 턴 방어 +8)", "하나하나 정성을 들여 상을 차렸다.", Flag("last_table_prepared")),
                    O("서둘러 넘긴다", "")),
            };
        }

        // =====================================================================
        // 공용 이벤트 (어느 막에서나)
        // =====================================================================

        static List<EventDef> CommonEvents()
        {
            return new List<EventDef>
            {
                Ev("c_fortune_teller", "떠돌이 점쟁이", "길목에 앉은 점쟁이가 눈을 감은 채 손짓한다.",
                    Cost(O("점괘를 본다 (엽전 -30, 다음 길 윤곽)", "점쟁이: 길이 보이는 사람은 좋겠수. 난 이제 뒷모습만 보여.", Reveal()), 30),
                    Safe(O("점괘를 거절한다", ""))),

                Ev("c_offering_table", "누가 차려 둔 제사상", "길 한가운데 제사상이 차려져 있다. 향이 아직 따뜻하다.",
                    O("음식을 먹는다 (정신력 +9, 동티 +10)", "허기를 달랬지만 뒤통수가 서늘하다.", Sn(9), Dg(10)),
                    Safe(O("절하고 지나간다 (동티 -10)", "달래: 누구를 위해 차린 상일까…", Dg(-10))),
                    O("몰래 가져간다 (카드 보상, 동티 +25)", "상 위의 것을 슬며시 소매에 넣었다.", Reward(), Dg(25))),

                Ev("c_brass_mirror", "오래된 놋거울", "먼지 쌓인 놋거울이 길가에 놓여 있다.",
                    O("들여다본다 (카드 1장 복제, 저주 카드 1장)", "거울 속의 내가 먼저 웃었다.", Dup(), Card("regret")),
                    Safe(O("천으로 덮어 둔다 (동티 -10)", "천을 덮자 서늘한 기운이 가라앉았다.", Dg(-10))),
                    O("깨뜨린다 (엽전 +50, 약한 저주)", "쨍 하고 갈라진 틈에서 엽전이 쏟아졌다.", Gd(50), Card("regret"))),

                Ev("c_unsent_letter", "부치지 못한 편지", "돌 틈에 빛바랜 편지가 끼어 있다. 받는 이의 이름은 지워졌다.",
                    O("소리 내어 읽어 준다 (카드 1장 강화)", "읽는 동안 어딘가에서 안도의 숨이 들렸다.", Upgrade()),
                    Safe(O("불에 태워 보낸다 (동티 -10)", "재가 바람을 타고 올라갔다.", Dg(-10))),
                    O("그냥 지나간다", "")),
            };
        }
    }
}
