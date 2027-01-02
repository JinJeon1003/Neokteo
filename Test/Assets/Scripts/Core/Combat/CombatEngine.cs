using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    public enum CombatPhase { PlayerTurn, Victory, Defeat }

    /// <summary>
    /// 한풀이 대치(전투) 규칙. Unity에 의존하지 않는 순수 C#.
    /// 적 HP = 한 게이지, 내 HP = 정신력, 에너지 = 신력.
    ///
    /// 기능별로 파일을 나눈다 (모두 CombatEngine):
    ///   CombatEngine.cs           상태, 턴 흐름, 유물·대사·이벤트 도우미
    ///   CombatEngine.PlayCard.cs  카드 사용과 내 피해
    ///   CombatEngine.Enemy.cs     넋의 행동과 넋의 피해, 공양
    ///   CombatEngine.States.cs    공명·격앙·폭주·탈진·버프/디버프·지속 부적
    ///   CombatEngine.Gimmicks.cs  쌓임·소환수·단계 전환
    /// 주인공의 상태는 PlayerUnit, 넋 하나의 상태(한·감정·격앙·기믹)는 EnemyUnit에 있고 (공통은 CombatUnit), 엔진의 함수가 바꾼다.
    /// </summary>
    public sealed partial class CombatEngine
    {
        // ================================================================ 상태

        public CombatPhase Phase { get; private set; }
        public int Turn { get; private set; }
        public Deck Deck { get; }

        // ---- 나 ----
        /// <summary>주인공의 상태 (정신력·신력·방어·공명·부적)</summary>
        public PlayerUnit Player { get; }
        public int DebtGained { get; private set; }

        // ---- 넋 ----
        /// <summary>한 전투에 나올 수 있는 넋의 최대 수 (화면에 세울 수 있는 자리 수)</summary>
        public const int MaxEnemies = 3;

        /// <summary>마주한 넋들 (왼쪽부터). 떠난 넋(Down)도 자리에 남는다.</summary>
        public IReadOnlyList<EnemyUnit> Enemies => enemies;
        readonly List<EnemyUnit> enemies = new List<EnemyUnit>();
        readonly Random rng;   // 덱과 함께 쓴다 (넋이 카드를 섞을 때)

        /// <summary>대상을 고르지 않았을 때 향하는 넋: 남은 넋 중 가장 왼쪽 (모두 떠났으면 첫 넋)</summary>
        public EnemyUnit Target
        {
            get
            {
                foreach (var enemy in enemies) if (!enemy.Down) return enemy;
                return enemies[0];
            }
        }

        /// <summary>남은 넋의 수</summary>
        public int EnemiesLeft
        {
            get
            {
                int left = 0;
                foreach (var enemy in enemies) if (!enemy.Down) left++;
                return left;
            }
        }

        /// <summary>카드나 공양의 대상으로 고를 수 있는 넋인가 (이 전투에 있고 아직 떠나지 않았다)</summary>
        public bool CanTarget(EnemyUnit enemy) => enemy != null && !enemy.Down && enemies.Contains(enemy);

        /// <summary>턴마다 받는 신력 (유물 반영)</summary>
        public int PowerPerTurn => Rules.PowerPerTurn + RelicSum(r => r.Sum(AbilityTrigger.TurnStart, AbilityStat.Power));

        // ================================================================ 설정 (Begin 호출 전에 넣는다)

        /// <summary>이 전투의 밸런스 수치</summary>
        public RuleSet Rules { get; }

        /// <summary>유물 효과: 전투 첫 턴 시작 방어 / 신력</summary>
        public int BonusStartWard { get; set; }
        public int BonusStartPower { get; set; }

        /// <summary>가진 유물 (전투 중에 발동하는 효과용)</summary>
        public IReadOnlyList<RelicDef> Relics { get; set; } = new RelicDef[0];

        /// <summary>복선 플래그 확인용 (적의 Alt 대사 선택). 설정하지 않으면 Alt 대사는 쓰이지 않는다.</summary>
        public Func<string, bool> HasFlag { get; set; }

        // ================================================================ 밖으로 알리기

        public event Action<string> OnLog;
        public event Action<int> OnDebtGained;

        /// <summary>전투에서 일어난 일 (연출·대사용). 일어난 순서대로 나온다.</summary>
        public event Action<CombatEvent> OnEvent;

        // ================================================================ 턴 흐름

        /// <summary>넋 하나와 마주하는 전투. 아래 생성자에 넋 하나짜리 목록으로 넘긴다.</summary>
        public CombatEngine(IEnumerable<CardDef> deckCards, EnemyDef enemy, int sanity, int maxSanity, Random rng,
                            int startAgitation = 0, RuleSet rules = null, string playerName = "달래")
            : this(deckCards, new[] { enemy }, sanity, maxSanity, rng, startAgitation, rules, playerName) { }

        /// <summary>넋 여럿과 마주하는 전투 (왼쪽부터, 최대 MaxEnemies). startAgitation은 모든 넋에게 똑같이 준다.</summary>
        public CombatEngine(IEnumerable<CardDef> deckCards, IReadOnlyList<EnemyDef> enemyDefs, int sanity, int maxSanity, Random rng,
                            int startAgitation = 0, RuleSet rules = null, string playerName = "달래")
        {
            if (enemyDefs == null || enemyDefs.Count == 0) throw new ArgumentException("전투에 넋이 하나도 없다.", nameof(enemyDefs));
            if (enemyDefs.Count > MaxEnemies)
                CoreLog.Warn($"[전투] 넋이 {enemyDefs.Count}이라 앞의 {MaxEnemies}만 나온다.");

            Rules = rules ?? new RuleSet();
            this.rng = rng;
            Deck = new Deck(deckCards, rng);
            for (int i = 0; i < Math.Min(enemyDefs.Count, MaxEnemies); i++)
            {
                enemies.Add(new EnemyUnit(i, enemyDefs[i], Rules, startAgitation));
                enemies[i].StartPattern(rng);
            }
            Player = new PlayerUnit(playerName, sanity, maxSanity, Rules);
        }

        /// <summary>구독을 마친 뒤 호출해 전투를 시작한다.</summary>
        public void Begin()
        {
            Turn = 1;
            Player.missGuardsLeft = RelicSum(r => r.Sum(ModifierKind.MissGuard));
            foreach (var enemy in enemies)
            {
                Say($"{enemy.Def.Name}와(과) 마주한다.");
                SayLines(enemy, PickLines(enemy, enemy.Def.IntroLines, enemy.Def.AltIntroLines));
                SetupTraits(enemy);
            }
            StartTurn();
            if (BonusStartWard > 0)
            {
                Player.Ward += BonusStartWard;
                Say($"유물의 힘으로 방어 +{BonusStartWard}");
                Emit(CombatEventType.WardGained, amount: BonusStartWard);
            }
            if (BonusStartPower > 0)
            {
                Player.Power += BonusStartPower;
                Say($"유물의 힘으로 신력 +{BonusStartPower}");
                Emit(CombatEventType.PowerGained, amount: BonusStartPower);
            }
        }

        /// <summary>
        /// 내 턴 시작: 신력을 채우고(남은 신력은 이월되지 않는다) 손패를 뽑은 뒤, 푸른 불의 방어, 턴방어, 지속 부적이 차례로 발동한다.
        /// 손패감소(매달림)는 뽑을 때마다 한 턴씩 줄어든다. 부적이 마지막 넋을 보내면 여기서 승리할 수도 있다.
        /// </summary>
        void StartTurn()
        {
            Player.Power = PowerPerTurn;
            int count = Math.Max(0, Rules.HandSize - Player.StatusSum(StatusKind.DrawDown));
            SpendStatus(Player, StatusKind.DrawDown);
            Deck.Draw(count, Rules.MaxHandSize);
            Phase = CombatPhase.PlayerTurn;
            Emit(CombatEventType.TurnStarted, remaining: Turn);

            foreach (var enemy in enemies)
                if (!enemy.Down) GainAllyWard(enemy);

            TriggerPlayerTurnWard();
            TriggerTalismans();
        }

        /// <summary>이 넋과 마주한 동안 엄마의 푸른 불이 턴마다 주는 방어</summary>
        void GainAllyWard(EnemyUnit enemy)
        {
            int ally = enemy.Def.AllyWardPerTurn;
            if (ally <= 0) return;
            if (!string.IsNullOrEmpty(enemy.Def.AllyWardBonusFlag) && HasFlag != null && HasFlag(enemy.Def.AllyWardBonusFlag))
                ally += enemy.Def.AllyWardBonus;
            Player.Ward += ally;
            Say($"푸른 불이 {Player.Name}{Josa.EulReul(Player.Name)} 감싼다. 방어 +{ally}");
            Emit(CombatEventType.WardGained, amount: ally);
        }

        /// <summary>내 턴을 끝낸다: 턴피해를 받고, 남은 넋이 왼쪽부터 차례로 행동하고 다음 턴이 시작된다. 내 방어는 모든 넋의 공격을 함께 막는다.</summary>
        public void EndTurn()
        {
            if (Phase != CombatPhase.PlayerTurn) return;

            Deck.DiscardHand();
            foreach (var enemy in enemies) enemy.Ward = 0;   // 넋의 방어는 행동할 때 새로 쌓는다
            TriggerPlayerTurnDamage();
            if (CheckDefeat()) return;
            Emit(CombatEventType.EnemyTurn);
            foreach (var enemy in enemies)
            {
                if (enemy.Down) continue;
                EnemyAct(enemy);
                if (Phase != CombatPhase.PlayerTurn) return;
            }
            TickStatuses(Player);
            foreach (var enemy in enemies) TickStatuses(enemy);

            Player.Ward = 0;
            Turn++;
            StartTurn();
        }

        /// <summary>넋 하나의 차례: 예고한 행동 → 소환수 → 쌓임 → 소환 → 방어 쌓기 → 턴피해 받기. 도중에 내가 쓰러지면 멈춘다.</summary>
        void EnemyAct(EnemyUnit enemy)
        {
            if (enemy.StaggeredTurnsLeft > 0)
            {
                // 탈진한 넋은 이번 차례에 아무것도 하지 않는다 (예고된 행동은 지나간다)
                Say(enemy, "넋이 탈진해 아무것도 하지 못한다.");
                Emit(CombatEventType.EnemyIdle, enemy: enemy);
                enemy.StaggeredTurnsLeft--;
                if (enemy.StaggeredTurnsLeft == 0)
                {
                    Say(enemy, "넋이 기운을 되찾는다.");
                    Emit(CombatEventType.EnemyRecovered, enemy: enemy);
                }
            }
            else
            {
                Emit(CombatEventType.EnemyActing, enemy: enemy);
                ExecuteIntent(enemy);
            }
            if (Phase != CombatPhase.PlayerTurn) return;

            MinionsAct(enemy);
            if (Phase != CombatPhase.PlayerTurn) return;

            TickStacks(enemy);
            if (Phase != CombatPhase.PlayerTurn) return;

            TickSummon(enemy);
            int ward = enemy.Def.WardPerTurn + enemy.StatusSum(StatusKind.TurnWard);
            SpendStatus(enemy, StatusKind.TurnWard);
            if (ward > 0)
            {
                enemy.Ward += ward;
                Say(enemy, $"넋이 방어를 쌓는다. (방어 {enemy.Ward})");
                Emit(CombatEventType.EnemyWardGained, amount: ward, remaining: enemy.Ward, enemy: enemy);
            }
            if (enemy.ExposedTurnsLeft > 0) enemy.ExposedTurnsLeft--;

            enemy.intentAppeased = false;
            enemy.NextIntent(rng);

            TriggerEnemyTurnDamage(enemy);   // 맨 끝: 단계가 바뀌면 새 모습이 첫 행동부터 시작한다
        }

        // ================================================================ 유물

        /// <summary>가진 유물마다 amount를 구해 모두 더한다 (같은 효과는 겹친다). 없으면 0.</summary>
        int RelicSum(Func<RelicDef, int> amount)
        {
            int sum = 0;
            foreach (var r in Relics) sum += amount(r);
            return sum;
        }

        /// <summary>유물이 발동했음을 알린다 (amount가 0이 아닌 첫 유물의 이름으로)</summary>
        void RelicTriggered(Func<RelicDef, int> amount, string message)
        {
            string name = null;
            foreach (var r in Relics) if (amount(r) != 0) { name = r.Name; break; }
            Say($"[{name}] {message}");
            Emit(CombatEventType.RelicTriggered, text: name);
        }

        // ================================================================ 손패

        /// <summary>손패가 가득 차서 더 뽑지 못했다</summary>
        void HandFull()
        {
            Say($"손패가 가득 찼다. (최대 {Rules.MaxHandSize}장)");
            Emit(CombatEventType.HandFull, amount: Rules.MaxHandSize);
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

        // ================================================================ 대사와 이벤트

        /// <summary>복선 플래그가 있으면 Alt 대사, 아니면 기본 대사</summary>
        string[] PickLines(EnemyUnit enemy, string[] normal, string[] alt)
        {
            if (alt != null && alt.Length > 0 && enemy.Def.AltFlags != null && HasFlag != null)
            {
                foreach (var flag in enemy.Def.AltFlags)
                    if (HasFlag(flag)) return alt;
            }
            return normal;
        }

        /// <summary>넋의 대사를 차례로 내보낸다: 기록에는 글 그대로, 화면에는 화자를 나눈 Speech 이벤트로.</summary>
        void SayLines(EnemyUnit enemy, string[] lines)
        {
            if (lines == null) return;
            foreach (var line in lines)
            {
                Say(line);
                OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.Speech, Line = DialogueLine.Parse(line), EnemyIndex = enemy.Index });
            }
        }

        /// <summary>전투 기록에 한 줄 적는다 (OnLog). 연출에는 쓰지 않는다. 연출은 Emit으로 알린다.</summary>
        void Say(string message)
        {
            OnLog?.Invoke(message);
        }

        /// <summary>넋 하나에게 일어난 일을 적는다. 넋이 여럿이면 누구인지 앞에 붙인다.</summary>
        void Say(EnemyUnit enemy, string message)
        {
            Say(enemies.Count > 1 ? $"({enemy.Index + 1}번 {enemy.Def.Name}) {message}" : message);
        }

        /// <summary>
        /// 일어난 일을 화면에 알린다 (OnEvent). 종류마다 채우는 칸은 CombatEventType 주석을 따른다.
        /// enemy를 비우면 넋과 상관없는 일(EnemyIndex = -1)이 된다.
        /// </summary>
        void Emit(CombatEventType type, int amount = 0, int absorbed = 0, int remaining = 0, int max = 0,
                  HitSource source = HitSource.Enemy, int index = 0, string text = null, int before = 0, EnemyUnit enemy = null)
        {
            OnEvent?.Invoke(new CombatEvent
            {
                Type = type, Amount = amount, Absorbed = absorbed, Remaining = remaining, Max = max,
                Source = source, Index = index, Text = text, Before = before, EnemyIndex = enemy != null ? enemy.Index : -1,
            });
        }
    }
}
