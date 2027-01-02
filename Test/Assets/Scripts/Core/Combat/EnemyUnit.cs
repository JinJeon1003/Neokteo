using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>
    /// 전투에 나온 넋 하나의 상태. 규칙은 CombatEngine이 갖고, 여기 값도 CombatEngine만 바꾼다.
    /// 단계가 바뀌어도(NextPhase) 같은 EnemyUnit이고 Def만 바뀐다.
    /// </summary>
    public sealed class EnemyUnit : CombatUnit
    {
        readonly RuleSet rules;

        /// <summary>선 자리 (왼쪽부터 0). 전투 내내 바뀌지 않는다. CombatEvent.EnemyIndex가 이 값이다.</summary>
        public int Index { get; }

        /// <summary>한이 다 풀려 떠난 넋인가 (다음 단계가 남았으면 아직 아니다). 떠난 넋은 행동하지 않고 고를 수 없다.</summary>
        public bool Down { get; internal set; }

        public EnemyDef Def { get; internal set; }
        public override string Name => Def.Name;
        public override int MaxHp => Def.MaxHan;
        /// <summary>한 = 넋의 체력 (Hp)</summary>
        public int Han { get => Hp; internal set => Hp = value; }
        public Emotion Emotion { get; internal set; }
        public int Agitation { get; internal set; }
        /// <summary>탈진한 남은 턴 (0이면 아님). 탈진한 넋은 행동하지 않고 한 피해를 더 받는다.</summary>
        public int StaggeredTurnsLeft { get; internal set; }

        // ---- 기믹 ----
        public int Stacks { get; internal set; }
        public int ExposedTurnsLeft { get; internal set; }
        public IReadOnlyList<int> Minions => minions;
        internal readonly List<int> minions = new List<int>();   // 소환수마다 남은 한

        int[] order = new int[0];      // 이번 바퀴에 카드를 쓰는 순서 (Def.Pattern의 자리)
        int step;                      // order에서 지금 예고한 자리
        internal bool intentAppeased;   // 공양으로 이번 호소를 막았다
        internal bool halfSaid;        // 절반 대사를 이미 했다

        /// <summary>전투 시작 때 엔진이 만든다. 소환수 같은 기믹 상태는 CombatEngine.SetupTraits가 채운다.</summary>
        internal EnemyUnit(int index, EnemyDef def, RuleSet rules, int startAgitation)
        {
            Index = index;
            this.rules = rules;
            Def = def;
            Han = def.MaxHan;
            Emotion = def.StartEmotion;
            Agitation = startAgitation;
        }

        /// <summary>격앙이 차서 폭주 중인가. 다음 호소에 배율이 붙고, 호소를 하면(공양으로 막혀도) 격앙이 0이 된다.</summary>
        public bool Enraged => rules.EnrageAt > 0 && Agitation >= rules.EnrageAt;

        /// <summary>이번 턴 끝에 할 행동 (플레이어에게 예고됨)</summary>
        public EnemyCardDef CurrentIntent => order.Length > 0 ? Def.Pattern[order[step]] : EmptyIntent;

        /// <summary>패턴이 빈 넋이 대신 하는 행동: 아무것도 하지 않는다</summary>
        static readonly EnemyCardDef EmptyIntent = new EnemyCardDef();

        /// <summary>패턴을 처음부터 시작한다 (전투 시작·단계 전환). 첫 행동은 언제나 패턴의 첫 카드다.</summary>
        internal void StartPattern(Random rng)
        {
            step = 0;
            order = new int[Def.Pattern?.Length ?? 0];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            if (Def.Shuffle) Deck.Shuffle(order, 1, rng);
        }

        /// <summary>다음 카드를 예고한다. 한 바퀴를 다 쓰면 처음부터, 섞는 넋이면 다시 섞는다 (방금 쓴 카드가 바로 또 나오지는 않게).</summary>
        internal void NextIntent(Random rng)
        {
            if (order.Length == 0 || ++step < order.Length) return;
            step = 0;
            if (!Def.Shuffle || order.Length < 2) return;
            int last = order[order.Length - 1];
            Deck.Shuffle(order, 0, rng);
            if (order[0] != last) return;
            int other = rng.Next(1, order.Length);
            order[0] = order[other];
            order[other] = last;
        }

        /// <summary>화면에 보여 줄 상태 한 줄 (방어, 쌓임, 소환수, 약점, 탈진, 버프·디버프)</summary>
        public string StatusText
        {
            get
            {
                var parts = new List<string>();
                if (Ward > 0) parts.Add($"넋의 방어 {Ward}");

                var st = Def.Stack;
                if (st != null)
                {
                    string text = $"{st.Name} {Stacks}";
                    if (st.Threshold > 0) text += $"/{st.Threshold}";
                    if (st.DamagePerStack > 0) text += $" (호소 +{Stacks * st.DamagePerStack})";
                    parts.Add(text);
                }

                if (minions.Count > 0 && Def.Summon != null)
                    parts.Add($"{Def.Summon.MinionName} {minions.Count}기 (한 {string.Join(",", minions)})");
                if (ExposedTurnsLeft > 0) parts.Add($"약점 노출 {ExposedTurnsLeft}턴");
                if (StaggeredTurnsLeft > 0) parts.Add($"탈진 {StaggeredTurnsLeft}턴");
                foreach (var s in Statuses) parts.Add(StatusModuleText.Describe(s.Kind, s.Amount, s.TurnsLeft));
                return string.Join("  |  ", parts);
            }
        }
    }
}
