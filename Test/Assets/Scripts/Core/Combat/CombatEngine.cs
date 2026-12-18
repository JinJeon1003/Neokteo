using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    public enum CombatPhase { PlayerTurn, Victory, Defeat }

    /// <summary>
    /// 한풀이 대치(전투) 규칙. Unity에 의존하지 않는 순수 C#.
    /// 적 HP = 한 게이지, 내 HP = 정신력, 에너지 = 신력.
    /// </summary>
    public sealed class CombatEngine
    {
        public Deck Deck { get; }
        public EnemyDef Enemy { get; private set; }
        public CombatPhase Phase { get; private set; }

        public int Turn { get; private set; }
        public int Han { get; private set; }
        public int Sanity { get; private set; }
        public int MaxSanity { get; }
        public int Power { get; private set; }
        public int Ward { get; private set; }
        public int Agitation { get; private set; }
        public int DebtGained { get; private set; }
        public Emotion EnemyEmotion { get; private set; }

        int intentIndex;
        int drawPenalty;

        /// <summary>유물 효과: 전투 첫 턴 시작 방어 / 신력 (Begin 호출 전에 설정)</summary>
        public int BonusStartWard { get; set; }
        public int BonusStartPower { get; set; }

        /// <summary>가진 유물 (전투 중에 발동하는 효과용. Begin 호출 전에 설정)</summary>
        public IReadOnlyList<RelicDef> Relics { get; set; } = new RelicDef[0];
        int missGuardsLeft;   // MissGuard: 이번 전투에서 격앙을 막아 줄 남은 횟수

        int RelicSum(RelicEffectType type)
        {
            int sum = 0;
            foreach (var r in Relics) if (r.Effect == type) sum += r.Amount;
            return sum;
        }

        /// <summary>[테스트] 카드를 지금 손패에 넣는다 (이번 전투에만). 내 턴이 아니거나 손패가 가득 차면 false.</summary>
        public bool CheatAddToHand(CardDef card)
        {
            if (card == null || Phase != CombatPhase.PlayerTurn) return false;
            if (Deck.Hand.Count >= Rules.MaxHandSize)
            {
                HandFull();
                return false;
            }
            Deck.AddToHand(card);
            Say($"[치트] 손패에 추가: {card.Name}");
            return true;
        }

        /// <summary>손패가 가득 차서 더 뽑지 못했다</summary>
        void HandFull()
        {
            Say($"손패가 가득 찼다. (최대 {Rules.MaxHandSize}장)");
            Emit(CombatEventType.HandFull, amount: Rules.MaxHandSize);
        }

        /// <summary>유물이 발동했음을 알린다 (그 효과를 가진 첫 유물 이름으로)</summary>
        void RelicTriggered(RelicEffectType type, string message)
        {
            string name = null;
            foreach (var r in Relics) if (r.Effect == type) { name = r.Name; break; }
            Say($"[{name}] {message}");
            Emit(CombatEventType.RelicTriggered, text: name);
        }

        /// <summary>턴마다 받는 신력 (유물 반영)</summary>
        public int PowerPerTurn => Rules.PowerPerTurn + RelicSum(RelicEffectType.TurnPowerBurden);

        /// <summary>정신력이 위기인가 (RuleSet.LowSanityPercent 이하)</summary>
        public bool LowSanity => Sanity * 100 <= MaxSanity * Rules.LowSanityPercent;

        /// <summary>지금 예고된 강한 호소를 막는 공양 비용 (유물 반영)</summary>
        public int CurrentBlockCost => Math.Max(0, CurrentIntent.BlockCost - RelicSum(RelicEffectType.OfferingDiscount));

        /// <summary>복선 플래그 확인용 (적의 Alt 대사 선택). 설정하지 않으면 Alt 대사는 쓰이지 않는다.</summary>
        public Func<string, bool> HasFlag { get; set; }

        /// <summary>주인공 이름 (전투 글에 쓴다)</summary>
        public string PlayerName { get; set; } = "달래";

        bool halfSaid;

        // ---- 기믹 상태 ----
        readonly List<int> minions = new List<int>();
        bool intentBlocked;
        public int EnemyWard { get; private set; }
        public int Stacks { get; private set; }
        public int ExposedTurnsLeft { get; private set; }
        public IReadOnlyList<int> Minions => minions;

        // ---- 카드 효과 상태 ----
        readonly List<ActiveTalisman> talismans = new List<ActiveTalisman>();
        /// <summary>공명: 감정이 맞으면 +1, 어긋나면 -ResonanceMissLoss. 전투마다 0에서 시작.</summary>
        public int Resonance { get; private set; }
        /// <summary>넋이 탈진한 남은 턴 (0이면 아님). 탈진한 넋은 행동하지 않고 한 피해를 더 받는다.</summary>
        public int ExhaustedTurnsLeft { get; private set; }
        /// <summary>놓인 지속 부적 (오래된 것부터)</summary>
        public IReadOnlyList<ActiveTalisman> Talismans => talismans;

        public event Action<string> OnLog;
        public event Action<int> OnDebtGained;

        /// <summary>전투에서 일어난 일 (연출·대사용). 일어난 순서대로 나온다.</summary>
        public event Action<CombatEvent> OnEvent;

        /// <summary>이번 턴 끝에 넋이 할 행동 (플레이어에게 예고됨)</summary>
        public IntentDef CurrentIntent =>
            Enemy.Pattern != null && Enemy.Pattern.Length > 0 ? Enemy.Pattern[intentIndex % Enemy.Pattern.Length] : EmptyIntent;

        /// <summary>패턴이 빈 넋이 대신 하는 행동 (데이터 실수로 0으로 나누지 않게). 감정을 그대로 둔다.</summary>
        static readonly IntentDef EmptyIntent = new IntentDef { Type = IntentType.Shift };

        /// <summary>격앙이 차서 폭주 중인가. 다음 호소에 배율이 붙고, 호소를 하면(공양으로 막혀도) 격앙이 0이 된다.</summary>
        public bool Enraged => Rules.AgitationBurstAt > 0 && Agitation >= Rules.AgitationBurstAt;

        /// <summary>지금 예고된 호소의 피해 (격앙·쌓임·폭주 반영, 방어 전). 호소가 아니면 0.</summary>
        public int CurrentWailDamage => CurrentIntent.Type == IntentType.Wail ? WailDamage(Stacks) : 0;

        int WailDamage(int stacks)
        {
            int stackBonus = Enemy.Stack != null ? stacks * Enemy.Stack.DamagePerStack : 0;
            int damage = CurrentIntent.Value + Agitation * Rules.AgitationAttackBonus + stackBonus;
            if (Enraged) damage = (int)Math.Ceiling(damage * Rules.AgitationBurstMultiplier);
            return Math.Max(0, damage - TalismanSum(TalismanKind.WailReduce));
        }

        int TalismanSum(TalismanKind kind)
        {
            int sum = 0;
            foreach (var t in talismans) if (t.Kind == kind) sum += t.Amount;
            return sum;
        }

        /// <summary>이 전투의 밸런스 수치</summary>
        public RuleSet Rules { get; }

        public CombatEngine(IEnumerable<CardDef> deckCards, EnemyDef enemy, int sanity, int maxSanity, Random rng,
                            int startAgitation = 0, RuleSet rules = null)
        {
            Rules = rules ?? new RuleSet();
            Deck = new Deck(deckCards, rng);
            Enemy = enemy;
            Han = enemy.MaxHan;
            EnemyEmotion = enemy.StartEmotion;
            Sanity = sanity;
            MaxSanity = maxSanity;
            Agitation = startAgitation;
        }

        /// <summary>구독을 마친 뒤 호출해 전투를 시작한다.</summary>
        public void Begin()
        {
            Turn = 1;
            missGuardsLeft = RelicSum(RelicEffectType.MissGuard);
            Say($"{Enemy.Name}와(과) 마주한다.");
            SayLines(PickLines(Enemy.IntroLines, Enemy.AltIntroLines));
            SetupTraits();
            StartTurn();
            if (BonusStartWard > 0)
            {
                Ward += BonusStartWard;
                Say($"유물의 힘으로 방어 +{BonusStartWard}");
                Emit(CombatEventType.WardGained, amount: BonusStartWard);
            }
            if (BonusStartPower > 0)
            {
                Power += BonusStartPower;
                Say($"유물의 힘으로 신력 +{BonusStartPower}");
                Emit(CombatEventType.PowerGained, amount: BonusStartPower);
            }
        }

        public bool CanPlay(int handIndex)
        {
            if (Phase != CombatPhase.PlayerTurn) return false;
            if (handIndex < 0 || handIndex >= Deck.Hand.Count) return false;
            var c = Deck.Hand[handIndex];
            if (c.Unplayable) return false;
            return c.Cost <= Power && c.SanityCost < Sanity;
        }

        public bool PlayCard(int handIndex)
        {
            if (!CanPlay(handIndex)) return false;

            var card = Deck.Hand[handIndex];
            Deck.Play(handIndex, card.Exhaust);

            Power -= card.Cost;
            Sanity -= card.SanityCost;
            Say($"[{card.Name}]");
            OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.CardPlayed, Card = card, HandIndex = handIndex });
            if (card.SanityCost > 0)
                Emit(CombatEventType.SanityPaid, amount: card.SanityCost, remaining: Sanity, max: MaxSanity);

            // 효과의 비례·조건은 카드를 낸 순간의 상태로 본다
            int resonance0 = Resonance, agitation0 = Agitation, talismans0 = talismans.Count;
            bool enraged0 = Enraged, exhausted0 = ExhaustedTurnsLeft > 0;
            bool matched = false, missed = false;

            if (card.MatchEmotion.HasValue)
            {
                if (card.MatchEmotion.Value == EnemyEmotion)
                {
                    matched = true;
                    Say("감정이 맞았다. 마음이 닿는다.");
                    Emit(CombatEventType.EmotionMatched);
                    int matchWard = RelicSum(RelicEffectType.MatchWard);
                    if (matchWard > 0)
                    {
                        Ward += matchWard;
                        RelicTriggered(RelicEffectType.MatchWard, $"방어 +{matchWard}");
                        Emit(CombatEventType.WardGained, amount: matchWard);
                    }
                    ChangeResonance(1);
                }
                else if (missGuardsLeft > 0)
                {
                    missed = true;
                    ChangeResonance(-Rules.ResonanceMissLoss);
                    missGuardsLeft--;
                    Say("감정이 어긋났다.");
                    RelicTriggered(RelicEffectType.MissGuard, "넋이 격앙되지 않는다.");
                }
                else
                {
                    missed = true;
                    ChangeResonance(-Rules.ResonanceMissLoss);
                    Agitation++;
                    Say("감정이 어긋났다. 넋이 격앙된다.");
                    Emit(CombatEventType.EmotionMissed, remaining: Agitation);
                    if (Rules.AgitationBurstAt > 0 && Agitation == Rules.AgitationBurstAt)
                    {
                        Say("넋이 폭주한다! 다음 호소가 거세진다.");
                        Emit(CombatEventType.EnemyEnraged, remaining: Agitation);
                    }
                }
            }

            bool Active(CardEffect e)
            {
                switch (e.Condition)
                {
                    case EffectCondition.Matched: return matched;
                    case EffectCondition.Missed: return missed;
                    case EffectCondition.Enraged: return enraged0;
                    case EffectCondition.Exhausted: return exhausted0;
                    default: return true;
                }
            }

            int Scaled(CardEffect e)
            {
                switch (e.Per)
                {
                    case EffectScale.Resonance: return e.Amount * resonance0;
                    case EffectScale.Agitation: return e.Amount * agitation0;
                    case EffectScale.Talismans: return e.Amount * talismans0;
                    default: return e.Amount;
                }
            }

            int StatSum(EffectStat stat)
            {
                int sum = 0;
                foreach (var e in card.Effects)
                    if (e.Kind == CardEffectKind.Gain && e.Stat == stat && Active(e)) sum += Scaled(e);
                return sum;
            }

            int damage = card.HanDamage + StatSum(EffectStat.Han);
            if (matched) damage = (int)Math.Ceiling(damage * Rules.MatchMultiplier);

            int lowBonus = RelicSum(RelicEffectType.LowSanityDamage);
            if (damage > 0 && lowBonus > 0 && LowSanity)
            {
                damage += lowBonus;
                RelicTriggered(RelicEffectType.LowSanityDamage, $"위기의 힘: 한 피해 +{lowBonus}");
            }

            if (damage > 0) DealHanDamage(damage);
            int ward = card.Ward + StatSum(EffectStat.Ward);
            if (ward > 0)
            {
                Ward += ward;
                Emit(CombatEventType.WardGained, amount: ward);
            }
            int power = card.GainPower + StatSum(EffectStat.Power);
            if (power > 0)
            {
                Power += power;
                Emit(CombatEventType.PowerGained, amount: power);
            }
            int draw = card.Draw + StatSum(EffectStat.Draw);
            if (draw > 0)
            {
                int drawn = Deck.Draw(draw, Rules.MaxHandSize);
                if (drawn > 0) Emit(CombatEventType.CardsDrawn, amount: drawn);
                if (drawn < draw && Deck.Hand.Count >= Rules.MaxHandSize) HandFull();
            }
            ApplyStateEffects(card, Active);
            if (card.ReduceStacks > 0) ReduceEnemyStacks(card.ReduceStacks);
            if (card.Debt > 0)
            {
                DebtGained += card.Debt;
                Say($"빚 +{card.Debt}");
                Emit(CombatEventType.DebtGained, amount: card.Debt);
                OnDebtGained?.Invoke(card.Debt);
            }

            AfterHanDamage();
            return true;
        }

        /// <summary>한이 깎인 뒤: 절반 아래로 처음 내려가면 절반 대사, 다 풀렸으면 다음 단계·승리</summary>
        void AfterHanDamage()
        {
            if (Han > 0 && !halfSaid && Han * 2 <= Enemy.MaxHan)
            {
                halfSaid = true;
                SayLines(PickLines(Enemy.HalfLines, Enemy.AltHalfLines));
            }

            if (Han <= 0) ResolveEnemyDown();
        }

        public void EndTurn()
        {
            if (Phase != CombatPhase.PlayerTurn) return;

            Deck.DiscardHand();
            EnemyWard = 0;                       // 넋의 방어는 행동할 때 새로 쌓는다
            Emit(CombatEventType.EnemyTurn);
            if (ExhaustedTurnsLeft > 0)
            {
                // 탈진한 넋은 이번 차례에 아무것도 하지 않는다 (예고된 행동은 지나간다)
                Say("넋이 탈진해 아무것도 하지 못한다.");
                Emit(CombatEventType.EnemyIdle);
                ExhaustedTurnsLeft--;
                if (ExhaustedTurnsLeft == 0)
                {
                    Say("넋이 기운을 되찾는다.");
                    Emit(CombatEventType.EnemyRecovered);
                }
            }
            else
            {
                ExecuteIntent();
            }
            if (Phase != CombatPhase.PlayerTurn) return;

            MinionsAct();
            if (Phase != CombatPhase.PlayerTurn) return;

            TickStacks();
            if (Phase != CombatPhase.PlayerTurn) return;

            TickSummon();
            if (Enemy.WardPerTurn > 0)
            {
                EnemyWard += Enemy.WardPerTurn;
                Say($"넋이 방어를 쌓는다. (방어 {EnemyWard})");
                Emit(CombatEventType.EnemyWardGained, amount: Enemy.WardPerTurn, remaining: EnemyWard);
            }
            if (ExposedTurnsLeft > 0) ExposedTurnsLeft--;
            TickTalismans();

            intentBlocked = false;
            intentIndex++;
            Ward = 0;
            Turn++;
            StartTurn();
        }

        /// <summary>한이 다 풀렸을 때: 다음 단계가 있으면 이어 가고, 없으면 승리.</summary>
        void ResolveEnemyDown()
        {
            Say("한이 풀렸다.");
            SayLines(Enemy.OutroLines);

            if (Enemy.NextPhase == null)
            {
                Phase = CombatPhase.Victory;
                Emit(CombatEventType.EnemyDefeated);
                return;
            }

            Enemy = Enemy.NextPhase;
            Han = Enemy.MaxHan;
            EnemyEmotion = Enemy.StartEmotion;
            intentIndex = 0;
            halfSaid = false;
            Emit(CombatEventType.EnemyPhaseChanged, remaining: Han, max: Enemy.MaxHan, text: Enemy.Name);
            SetupTraits();
            Say($"— {Enemy.Name} —");
            if (Agitation > 0) Calm();   // 앞 단계에서 쌓인 격앙은 새 모습으로 이어지지 않는다
            SayLines(PickLines(Enemy.IntroLines, Enemy.AltIntroLines));
        }

        /// <summary>복선 플래그가 있으면 Alt 대사, 아니면 기본 대사</summary>
        string[] PickLines(string[] normal, string[] alt)
        {
            if (alt != null && alt.Length > 0 && Enemy.AltFlags != null && HasFlag != null)
            {
                foreach (var flag in Enemy.AltFlags)
                    if (HasFlag(flag)) return alt;
            }
            return normal;
        }

        void SayLines(string[] lines)
        {
            if (lines == null) return;
            foreach (var line in lines)
            {
                Say(line);
                OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.Speech, Line = DialogueLine.Parse(line) });
            }
        }

        void Emit(CombatEventType type, int amount = 0, int absorbed = 0, int remaining = 0, int max = 0,
                  HitSource source = HitSource.Enemy, int index = 0, string text = null, int before = 0)
        {
            OnEvent?.Invoke(new CombatEvent
            {
                Type = type, Amount = amount, Absorbed = absorbed, Remaining = remaining, Max = max,
                Source = source, Index = index, Text = text, Before = before,
            });
        }

        void StartTurn()
        {
            Power = PowerPerTurn;
            int count = Math.Max(0, Rules.HandSize - drawPenalty);
            drawPenalty = 0;
            Deck.Draw(count, Rules.MaxHandSize);
            Phase = CombatPhase.PlayerTurn;
            Emit(CombatEventType.TurnStarted, remaining: Turn);

            int ally = Enemy.AllyWardPerTurn;
            if (ally > 0)
            {
                if (!string.IsNullOrEmpty(Enemy.AllyWardBonusFlag) && HasFlag != null && HasFlag(Enemy.AllyWardBonusFlag))
                    ally += Enemy.AllyWardBonus;
                Ward += ally;
                Say($"푸른 불이 {PlayerName}{Josa.EulReul(PlayerName)} 감싼다. 방어 +{ally}");
                Emit(CombatEventType.WardGained, amount: ally);
            }

            TriggerTalismans();
        }

        // ---------------- 카드 효과 상태 (공명·격앙·탈진·지속 부적) ----------------

        /// <summary>카드 효과 중 수치가 아닌 것 (공명·격앙·폭주·감정·탈진·부적)을 적용한다</summary>
        void ApplyStateEffects(CardDef card, Func<CardEffect, bool> active)
        {
            foreach (var e in card.Effects)
            {
                if (!active(e)) continue;
                bool enemyAlive = Han > 0;
                switch (e.Kind)
                {
                    case CardEffectKind.Gain:
                        if (e.Stat == EffectStat.Resonance) ChangeResonance(e.Amount);
                        else if (e.Stat == EffectStat.Agitation && enemyAlive) ChangeAgitation(e.Amount);
                        break;
                    case CardEffectKind.ForceEnrage:
                        if (enemyAlive && Rules.AgitationBurstAt > 0 && !Enraged) ChangeAgitation(Rules.AgitationBurstAt - Agitation);
                        break;
                    case CardEffectKind.SetEmotion:
                        if (!enemyAlive || EnemyEmotion == e.Emotion) break;
                        EnemyEmotion = e.Emotion;
                        Say("넋의 마음을 돌렸다.");
                        OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.EnemyEmotionShifted, Emotion = EnemyEmotion });
                        break;
                    case CardEffectKind.ExhaustEnemy:
                        if (enemyAlive) Exhaust();
                        break;
                    case CardEffectKind.Talisman:
                        PlaceTalisman(card.Name, e);
                        break;
                }
            }
        }

        void ChangeResonance(int delta)
        {
            int before = Resonance;
            Resonance = Math.Max(0, Math.Min(Rules.ResonanceMax, Resonance + delta));
            if (Resonance == before) return;
            Say($"공명 {(Resonance > before ? "+" : "")}{Resonance - before} ({Resonance})");
            Emit(CombatEventType.ResonanceChanged, amount: Resonance - before, remaining: Resonance);
        }

        /// <summary>카드 효과로 격앙을 바꾼다. 폭주 문턱을 넘으면 폭주한다.</summary>
        void ChangeAgitation(int delta)
        {
            int before = Agitation;
            Agitation = Math.Max(0, Agitation + delta);
            if (Agitation == before) return;
            Say($"넋의 격앙 {(Agitation > before ? "+" : "")}{Agitation - before} ({Agitation})");
            Emit(CombatEventType.AgitationChanged, amount: Agitation - before, remaining: Agitation);
            int at = Rules.AgitationBurstAt;
            if (at > 0 && before < at && Agitation >= at)
            {
                Say("넋이 폭주한다! 다음 호소가 거세진다.");
                Emit(CombatEventType.EnemyEnraged, remaining: Agitation);
            }
        }

        /// <summary>넋을 탈진시킨다 (이미 탈진 중이면 남은 턴을 늘리지 않고 다시 채운다)</summary>
        void Exhaust()
        {
            if (Rules.ExhaustTurns <= 0) return;
            ExhaustedTurnsLeft = Math.Max(ExhaustedTurnsLeft, Rules.ExhaustTurns);
            Say($"넋이 탈진했다! ({ExhaustedTurnsLeft}턴 동안 행동하지 못하고, 한이 더 크게 풀린다)");
            Emit(CombatEventType.EnemyExhausted, remaining: ExhaustedTurnsLeft);
        }

        void PlaceTalisman(string name, CardEffect e)
        {
            if (Rules.TalismanMax <= 0) return;
            while (talismans.Count >= Rules.TalismanMax)
            {
                var old = talismans[0];
                talismans.RemoveAt(0);
                Say($"[{old.Name}] 부적이 바래 사라진다.");
                Emit(CombatEventType.TalismanExpired, index: 0, remaining: talismans.Count, text: old.Name);
            }
            talismans.Add(new ActiveTalisman { Name = name, Kind = e.Talisman, Amount = e.Amount, TurnsLeft = e.Turns });
            Say($"[{name}] 부적을 붙였다.");
            Emit(CombatEventType.TalismanPlaced, index: talismans.Count - 1, remaining: talismans.Count, text: name, amount: e.Amount);
        }

        /// <summary>내 턴 시작에 지속 부적이 발동한다 (방어, 한 풀기)</summary>
        void TriggerTalismans()
        {
            for (int i = 0; i < talismans.Count; i++)
            {
                var t = talismans[i];
                if (t.Kind == TalismanKind.TurnWard)
                {
                    Emit(CombatEventType.TalismanTriggered, index: i, amount: t.Amount, text: t.Name);
                    Ward += t.Amount;
                    Say($"[{t.Name}] 방어 +{t.Amount}");
                    Emit(CombatEventType.WardGained, amount: t.Amount);
                }
                else if (t.Kind == TalismanKind.TurnHan && Phase == CombatPhase.PlayerTurn)
                {
                    Emit(CombatEventType.TalismanTriggered, index: i, amount: t.Amount, text: t.Name);
                    Say($"[{t.Name}]");
                    DealHanDamage(t.Amount);
                    AfterHanDamage();
                }
            }
        }

        /// <summary>넋의 차례가 끝날 때 턴 수가 있는 부적의 남은 턴을 줄인다</summary>
        void TickTalismans()
        {
            for (int i = talismans.Count - 1; i >= 0; i--)
            {
                var t = talismans[i];
                if (t.TurnsLeft <= 0) continue;
                t.TurnsLeft--;
                if (t.TurnsLeft > 0) continue;
                talismans.RemoveAt(i);
                Say($"[{t.Name}] 부적의 힘이 다했다.");
                Emit(CombatEventType.TalismanExpired, index: i, remaining: talismans.Count, text: t.Name);
            }
        }

        // ---------------- 기믹 ----------------

        /// <summary>정신력을 치르고 이번 강한 호소를 막을 수 있는가 (공양)</summary>
        public bool CanPayBlock
        {
            get
            {
                if (Phase != CombatPhase.PlayerTurn || intentBlocked || ExhaustedTurnsLeft > 0) return false;
                var intent = CurrentIntent;
                return intent.Type == IntentType.Wail && intent.BlockCost > 0 && Sanity > CurrentBlockCost;
            }
        }

        /// <summary>
        /// 지금 턴을 끝내면 넋의 차례에 잃을 정신력 (방어 반영). 상태는 바꾸지 않는다.
        /// EndTurn의 순서(호소 → 소환수 → 쌓임 폭발)를 그대로 따라 계산한다.
        /// </summary>
        public int IncomingSanityLoss()
        {
            if (Phase != CombatPhase.PlayerTurn) return 0;
            int ward = Ward, loss = 0, stacks = Stacks;

            int Hit(int damage)
            {
                int absorbed = Math.Min(ward, damage);
                ward -= absorbed;
                loss += damage - absorbed;
                return damage - absorbed;
            }

            var intent = CurrentIntent;
            var st = Enemy.Stack;
            if (intent.Type == IntentType.Wail && !intentBlocked && ExhaustedTurnsLeft == 0)
            {
                int through = Hit(WailDamage(stacks));
                if (through > 0 && st != null) stacks += st.GainOnDamage;
            }
            if (loss >= Sanity) return loss;

            var s = Enemy.Summon;
            if (s != null && minions.Count > 0 && s.MinionDamage > 0) Hit(s.MinionDamage * minions.Count);
            if (loss >= Sanity) return loss;

            if (st != null)
            {
                stacks += st.GainPerTurn;
                if (st.Threshold > 0 && stacks >= st.Threshold) Hit(st.BurstDamage);
            }
            return loss;
        }

        public bool PayBlock()
        {
            if (!CanPayBlock) return false;
            int cost = CurrentBlockCost;
            Sanity -= cost;
            intentBlocked = true;
            if (cost < CurrentIntent.BlockCost)
                RelicTriggered(RelicEffectType.OfferingDiscount, $"공양 비용 -{CurrentIntent.BlockCost - cost}");
            Say($"공양: 정신력 -{cost}. 강한 호소를 막는다.");
            if (cost > 0) Emit(CombatEventType.SanityPaid, amount: cost, remaining: Sanity, max: MaxSanity);
            Emit(CombatEventType.IntentBlocked);
            return true;
        }

        /// <summary>화면에 보여 줄 넋의 상태 한 줄 (방어, 쌓임, 소환수, 약점)</summary>
        public string EnemyStatusText
        {
            get
            {
                var parts = new List<string>();
                if (EnemyWard > 0) parts.Add($"넋의 방어 {EnemyWard}");

                var st = Enemy.Stack;
                if (st != null)
                {
                    string text = $"{st.Name} {Stacks}";
                    if (st.Threshold > 0) text += $"/{st.Threshold}";
                    if (st.DamagePerStack > 0) text += $" (호소 +{Stacks * st.DamagePerStack})";
                    parts.Add(text);
                }

                if (minions.Count > 0 && Enemy.Summon != null)
                    parts.Add($"{Enemy.Summon.MinionName} {minions.Count}기 (한 {string.Join(",", minions)})");
                if (ExposedTurnsLeft > 0) parts.Add($"약점 노출 {ExposedTurnsLeft}턴");
                if (ExhaustedTurnsLeft > 0) parts.Add($"탈진 {ExhaustedTurnsLeft}턴");
                return string.Join("  |  ", parts);
            }
        }

        void SetupTraits()
        {
            if (Enemy.Pattern == null || Enemy.Pattern.Length == 0)
                CoreLog.Warn($"[전투] 넋 '{Enemy.Name}'({Enemy.Id})의 패턴이 비어 있다. 아무 행동도 하지 않는다. enemies.csv 패턴 칸을 확인할 것.");
            Stacks = 0;
            EnemyWard = 0;
            ExposedTurnsLeft = 0;
            ExhaustedTurnsLeft = 0;
            intentBlocked = false;
            minions.Clear();

            var s = Enemy.Summon;
            if (s != null && s.InitialMinions > 0)
            {
                for (int i = 0; i < s.InitialMinions; i++) minions.Add(s.MinionHan);
                Say($"{s.MinionName} {s.InitialMinions}기가 앞을 막아선다.");
            }
        }

        /// <summary>카드로 준 한 피해를 처리한다. 소환수가 있으면 소환수가 먼저 받는다.</summary>
        void DealHanDamage(int damage)
        {
            var s = Enemy.Summon;
            if (minions.Count > 0 && s != null)
            {
                int minionBefore = minions[0];
                minions[0] -= damage;
                Emit(CombatEventType.MinionDamaged, amount: damage, remaining: Math.Max(0, minions[0]), max: s.MinionHan, index: 0, before: minionBefore);
                if (minions[0] <= 0)
                {
                    minions.RemoveAt(0);
                    Say($"{s.MinionName} 하나를 달랬다. (남은 {minions.Count}기)");
                    if (minions.Count == 0 && s.ExposedTurns > 0)
                    {
                        ExposedTurnsLeft = s.ExposedTurns;
                        Say($"{s.MinionName}이(가) 모두 사라졌다. 약점이 드러났다!");
                    }
                }
                else
                {
                    Say($"{s.MinionName}에게 {damage} (남은 한 {minions[0]})");
                }
                return;
            }

            if (ExposedTurnsLeft > 0 && s != null && s.ExposedPercent > 0)
            {
                damage = damage * s.ExposedPercent / 100;
                Say("약점을 찔렀다!");
            }
            if (ExhaustedTurnsLeft > 0 && Rules.ExhaustDamageMultiplier != 1.0)
            {
                damage = (int)Math.Ceiling(damage * Rules.ExhaustDamageMultiplier);
                Say("탈진한 넋에게 깊이 닿는다!");
            }

            int absorbed = Math.Min(EnemyWard, damage);
            EnemyWard -= absorbed;
            int through = damage - absorbed;
            int hanBefore = Han;
            Han = Math.Max(0, Han - through);
            Say(absorbed > 0 ? $"한 -{through} (넋의 방어 {absorbed})" : $"한 -{through}");
            Emit(CombatEventType.EnemyDamaged, amount: through, absorbed: absorbed, remaining: Han, max: Enemy.MaxHan, before: hanBefore);
        }

        void ReduceEnemyStacks(int amount)
        {
            var st = Enemy.Stack;
            if (st == null || Stacks <= 0)
            {
                Say("풀어 줄 것이 없다.");
                return;
            }
            int reduced = Math.Min(Stacks, amount);
            Stacks -= reduced;
            Say($"{st.Name} -{reduced} ({Stacks})");
            Emit(CombatEventType.StacksChanged, amount: -reduced, remaining: Stacks);
        }

        /// <summary>정신력 피해를 주고(방어 적용) 쓰러졌는지 확인한다.</summary>
        /// <returns>방어를 뚫고 들어간 피해</returns>
        int HitPlayer(int damage, string label, HitSource source)
        {
            int absorbed = Math.Min(Ward, damage);
            Ward -= absorbed;
            int through = damage - absorbed;
            int sanityBefore = Sanity;
            Sanity = Math.Max(0, Sanity - through);
            Say($"{label} {damage} (방어 {absorbed}) → 정신력 -{through}");
            Emit(CombatEventType.PlayerHit, amount: damage, absorbed: absorbed, remaining: Sanity, max: MaxSanity, source: source, before: sanityBefore);
            return through;
        }

        /// <summary>정신력이 바닥났으면 패배로 끝낸다. 끝났으면 true.</summary>
        bool CheckDefeat()
        {
            if (Sanity > 0 || Phase == CombatPhase.Defeat) return Phase == CombatPhase.Defeat;
            Phase = CombatPhase.Defeat;
            Say("정신력이 바닥났다. 퇴각한다.");
            Emit(CombatEventType.PlayerDefeated);
            return true;
        }

        void MinionsAct()
        {
            var s = Enemy.Summon;
            if (s == null || minions.Count == 0 || s.MinionDamage <= 0) return;
            HitPlayer(s.MinionDamage * minions.Count, $"{s.MinionName} {minions.Count}기의 공격", HitSource.Minion);
            CheckDefeat();
        }

        void TickStacks()
        {
            var st = Enemy.Stack;
            if (st == null) return;

            if (st.GainPerTurn > 0)
            {
                Stacks += st.GainPerTurn;
                Say($"{st.Name}이(가) 쌓인다. ({Stacks})");
                Emit(CombatEventType.StacksChanged, amount: st.GainPerTurn, remaining: Stacks);
            }

            if (st.Threshold > 0 && Stacks >= st.Threshold)
            {
                int burst = Stacks;
                Stacks = 0;
                Say($"{st.Name}이(가) 터진다!");
                Emit(CombatEventType.StacksChanged, amount: -burst, remaining: 0);
                HitPlayer(st.BurstDamage, $"{st.Name} 폭발", HitSource.Stack);
                CheckDefeat();
            }
        }

        void TickSummon()
        {
            var s = Enemy.Summon;
            if (s == null || s.SummonEvery <= 0 || Turn % s.SummonEvery != 0) return;

            int count = Math.Min(s.MaxMinions - minions.Count, s.SummonCount);
            if (count <= 0) return;
            for (int i = 0; i < count; i++) minions.Add(s.MinionHan);
            ExposedTurnsLeft = 0;
            Say($"{s.MinionName} {count}기가 나타난다.");
            Emit(CombatEventType.MinionsSummoned, amount: count, remaining: minions.Count);
        }

        /// <summary>폭주한 호소를 쏟은 뒤 격앙이 가라앉는다.</summary>
        void Calm()
        {
            Agitation = 0;
            Say("넋의 격앙이 가라앉는다.");
            Emit(CombatEventType.EnemyCalmed);
        }

        void ExecuteIntent()
        {
            var intent = CurrentIntent;
            switch (intent.Type)
            {
                case IntentType.Wail:
                {
                    bool enraged = Enraged;
                    if (intentBlocked)
                    {
                        Say("공양을 받은 넋이 호소를 거둔다.");   // 공양 때 IntentBlocked를 이미 냈다
                        if (enraged) Calm();
                        break;
                    }
                    int damage = WailDamage(Stacks);
                    int reduce = TalismanSum(TalismanKind.WailReduce);
                    if (reduce > 0)
                    {
                        for (int i = 0; i < talismans.Count; i++)
                            if (talismans[i].Kind == TalismanKind.WailReduce)
                                Emit(CombatEventType.TalismanTriggered, index: i, amount: talismans[i].Amount, text: talismans[i].Name);
                        Say($"부적이 호소를 누그러뜨린다. (-{reduce})");
                    }
                    int through = HitPlayer(damage, enraged ? "폭주한 넋의 호소" : "넋의 호소", HitSource.Enemy);
                    if (enraged) Calm();
                    // 폭주한 호소를 방어로 다 막아 내면 넋이 지쳐 쓰러진다
                    if (enraged && through == 0 && Phase == CombatPhase.PlayerTurn) Exhaust();
                    if (through > 0 && Enemy.Stack != null && Enemy.Stack.GainOnDamage > 0)
                    {
                        Stacks += Enemy.Stack.GainOnDamage;
                        Say($"{Enemy.Stack.Name}이(가) 쌓인다. ({Stacks})");
                        Emit(CombatEventType.StacksChanged, amount: Enemy.Stack.GainOnDamage, remaining: Stacks);
                    }
                    CheckDefeat();
                    break;
                }
                case IntentType.Cling:
                {
                    drawPenalty += intent.Value;
                    Say("넋이 매달린다. 다음 턴 손패가 줄어든다.");
                    Emit(CombatEventType.EnemyClung, amount: intent.Value);
                    break;
                }
                case IntentType.Shift:
                {
                    if (intent.NewEmotion.HasValue) EnemyEmotion = intent.NewEmotion.Value;
                    Say("넋의 마음이 변했다.");
                    OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.EnemyEmotionShifted, Emotion = EnemyEmotion });
                    break;
                }
            }
        }

        void Say(string message)
        {
            OnLog?.Invoke(message);
        }
    }
}
