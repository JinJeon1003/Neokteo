using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Neokteo.Core
{
    /// <summary>
    /// 밸런스 시뮬레이션: AutoPlayer로 시드를 바꿔 가며 런을 여러 번 돌리고 통계를 모아 JSON으로 낸다.
    /// 엔진 없이 돈다 (에디터 메뉴·콘솔 어디서든). 시드 범위가 같으면 결과도 같다.
    /// </summary>
    public sealed class BalanceSim
    {
        // ---------------------------------------------------------------- 모으는 값

        sealed class EnemyStat
        {
            public string Id, Name, Kind;
            public int Act, Fights, Wins, Deaths, Turns, Loss, MaxLoss, LossPctSum;
        }

        sealed class CardStat
        {
            public CardDef Card;
            public int Offered, Picked, Bought, Plays, InWinDecks, InDecks;
        }

        sealed class RelicStat
        {
            public string Id, Name;
            public int Owned, WinsWith, Triggers;
        }

        sealed class FloorStat
        {
            public int Act, Floor, Visits;
            public readonly List<float> Sanity = new List<float>();
            public int DongtiSum;
            public readonly Dictionary<string, int> Types = new Dictionary<string, int>();
        }

        readonly RunData data;
        readonly bool firstClear;
        readonly Dictionary<string, EnemyStat> enemies = new Dictionary<string, EnemyStat>();
        readonly Dictionary<string, CardStat> cards = new Dictionary<string, CardStat>();
        readonly Dictionary<string, RelicStat> relics = new Dictionary<string, RelicStat>();
        readonly Dictionary<string, FloorStat> floors = new Dictionary<string, FloorStat>();
        readonly Dictionary<string, int> deaths = new Dictionary<string, int>();
        readonly Dictionary<string, int> nodeTypes = new Dictionary<string, int>();
        readonly List<string> aborted = new List<string>();
        readonly int[] actReached, actCleared;
        int runs, wins, dongtiTriggers, totalFloors, finalDeckSum, startSeed;
        readonly List<int> maxDongti = new List<int>();

        /// <summary>봇이 노리는 계열 (null이면 자유롭게 고른다)</summary>
        readonly string targetFamily;

        public BalanceSim(RunData data, bool firstClear = false, string targetFamily = null)
        {
            this.data = data;
            this.firstClear = firstClear;
            this.targetFamily = targetFamily;
            int n = data.ResolveActs().Count;
            actReached = new int[n];
            actCleared = new int[n];
            foreach (var c in data.StarterDeck.Concat(data.RewardPool).Concat(data.CommonRewardPool).Concat(data.ExtraCards)) Card(c);
            foreach (var r in data.Relics) Relic(r.Id, r.Name);
        }

        CardStat Card(CardDef c)
        {
            if (!cards.TryGetValue(c.Id, out var s)) cards[c.Id] = s = new CardStat { Card = c };
            return s;
        }

        RelicStat Relic(string id, string name)
        {
            if (!relics.TryGetValue(id, out var s)) relics[id] = s = new RelicStat { Id = id, Name = name };
            return s;
        }

        static void Inc(Dictionary<string, int> d, string key, int by = 1)
        {
            d.TryGetValue(key, out int v);
            d[key] = v + by;
        }

        // ---------------------------------------------------------------- 실행

        /// <summary>시드 startSeed부터 count번 돌린다. progress(끝낸 수)가 false를 돌려주면 멈춘다.</summary>
        public void Run(int startSeed, int count, Func<int, bool> progress = null)
        {
            this.startSeed = startSeed;
            for (int i = 0; i < count; i++)
            {
                RunOne(startSeed + i);
                if (progress != null && !progress(i + 1)) break;
            }
        }

        void RunOne(int seed)
        {
            var run = new RunController(data, seed, firstClear);
            var bot = new AutoPlayer(run) { TargetFamily = targetFamily };
            runs++;

            int peakDongti = 0;
            EnemyStat fight = null;
            int fightStart = 0;
            NodeType lastNode = NodeType.Battle;
            string deathCause = null;
            bool dongtiThisNode = false;   // 이번 칸에서 동티가 터졌는가 (쓰러진 원인 판단용)

            run.Dongti.OnStageChanged += _ => peakDongti = Math.Max(peakDongti, run.Dongti.Value);
            run.OnLog += line =>
            {
                if (line.StartsWith("[동티 발동]")) { dongtiTriggers++; dongtiThisNode = true; }
                if (line == "런이 끝났다." && deathCause == null && dongtiThisNode) deathCause = "동티 발동";
                peakDongti = Math.Max(peakDongti, run.Dongti.Value);
            };
            run.OnCombatEvent += e =>
            {
                var cb = run.Combat;
                switch (e.Type)
                {
                    case CombatEventType.TurnStarted:
                        if (e.Remaining == 1 && cb != null && fight == null)
                        {
                            string id = string.Join("+", cb.Enemies.Select(x => x.Def.Id));   // 묶음은 넋 id를 이어 하나로 센다
                            string name = string.Join(" + ", cb.Enemies.Select(x => x.Def.Name));
                            string kind = lastNode.ToString();   // 이벤트에서 시작한 전투는 Event
                            string key = id + "|" + kind;
                            if (!enemies.TryGetValue(key, out fight))
                                enemies[key] = fight = new EnemyStat { Id = id, Name = name, Kind = kind, Act = run.ActIndex };
                            fight.Fights++;
                            fightStart = cb.Player.Sanity;
                        }
                        break;
                    case CombatEventType.CardPlayed:
                        if (e.Card != null) Card(e.Card).Plays++;
                        break;
                    case CombatEventType.RelicTriggered:
                        var owned = run.Relics.FirstOrDefault(r => r.Name == e.Text);
                        if (owned != null) Relic(owned.Id, owned.Name).Triggers++;
                        break;
                    case CombatEventType.EnemyDefeated:
                    case CombatEventType.PlayerDefeated:
                        if (e.Type == CombatEventType.EnemyDefeated && e.Remaining > 0) break;   // 아직 남은 넋이 있다
                        if (fight != null && cb != null)
                        {
                            bool won = e.Type == CombatEventType.EnemyDefeated;
                            int loss = Math.Max(0, fightStart - (won ? cb.Player.Sanity : 0));
                            if (won) fight.Wins++; else { fight.Deaths++; deathCause = fight.Name; }
                            fight.Turns += cb.Turn;
                            fight.Loss += loss;
                            fight.MaxLoss = Math.Max(fight.MaxLoss, loss);
                            fight.LossPctSum += cb.Player.MaxSanity > 0 ? loss * 100 / cb.Player.MaxSanity : 0;
                        }
                        fight = null;
                        break;
                }
            };

            bot.OnEnterNode = node =>
            {
                lastNode = node.Type;
                dongtiThisNode = false;
                Inc(nodeTypes, node.Type.ToString());
                string key = run.ActIndex + "-" + run.Floor;
                if (!floors.TryGetValue(key, out var f)) floors[key] = f = new FloorStat { Act = run.ActIndex, Floor = run.Floor };
                f.Visits++;
                f.Sanity.Add(run.MaxSanity > 0 ? run.Sanity * 100f / run.MaxSanity : 0f);
                f.DongtiSum += run.Dongti.Value;
                Inc(f.Types, node.Type.ToString());
                totalFloors++;
            };
            bot.OnReward = (offered, picked) =>
            {
                foreach (var c in offered) Card(c).Offered++;
                if (picked != null) Card(picked).Picked++;
            };
            bot.OnBuyCard = c => Card(c).Bought++;

            var actsSeen = new HashSet<int>();
            bot.OnEnterNode += _ => actsSeen.Add(run.ActIndex);

            bot.PlayToEnd();

            foreach (int a in actsSeen) actReached[a]++;
            bool win = run.Phase == RunPhase.Victory;
            int lastAct = actsSeen.Count > 0 ? actsSeen.Max() : 0;
            for (int a = 0; a < actCleared.Length; a++)
                if (actsSeen.Contains(a) && (a < lastAct || win)) actCleared[a]++;

            if (bot.Aborted != null) aborted.Add($"시드 {seed}: {bot.Aborted}");
            if (win) wins++;
            else if (run.Phase == RunPhase.Defeat) Inc(deaths, deathCause ?? "그 밖 (이벤트 등)");
            else Inc(deaths, "멈춤 (봇 오류)");

            maxDongti.Add(peakDongti);
            finalDeckSum += run.Deck.Count;
            foreach (var id in run.Deck.Select(c => c.Id).Distinct())
            {
                if (!cards.TryGetValue(id, out var cs)) continue;
                cs.InDecks++;
                if (win) cs.InWinDecks++;
            }
            foreach (var r in run.Relics)
            {
                var rs = Relic(r.Id, r.Name);
                rs.Owned++;
                if (win) rs.WinsWith++;
            }
        }

        // ---------------------------------------------------------------- JSON

        public string ToJson()
        {
            var acts = data.ResolveActs();
            var w = new Json();
            w.Open('{');
            w.Key("meta").Open('{');
            w.Key("runs").Num(runs).Key("startSeed").Num(startSeed).Key("firstClear").Bool(firstClear);
            w.Key("targetFamily").Str(targetFamily ?? "");
            w.Key("generated").Str(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            w.Key("aborted").Open('[');
            foreach (var a in aborted.Take(30)) w.Str(a);
            w.Close(']').Close('}');

            w.Key("summary").Open('{');
            w.Key("wins").Num(wins).Key("winRate").Num(runs > 0 ? wins * 100f / runs : 0f);
            w.Key("avgNodes").Num(runs > 0 ? (float)totalFloors / runs : 0f);
            w.Key("avgDongtiTriggers").Num(runs > 0 ? (float)dongtiTriggers / runs : 0f);
            w.Key("avgPeakDongti").Num(maxDongti.Count > 0 ? (float)maxDongti.Average() : 0f);
            w.Key("avgFinalDeck").Num(runs > 0 ? (float)finalDeckSum / runs : 0f);
            w.Key("startSanity").Num(data.Rules != null ? data.Rules.StartSanity : 0);
            w.Close('}');

            w.Key("acts").Open('[');
            for (int i = 0; i < acts.Count; i++)
            {
                w.Open('{').Key("index").Num(i).Key("name").Str(acts[i].Name)
                 .Key("reached").Num(actReached[i]).Key("cleared").Num(actCleared[i]).Close('}');
            }
            w.Close(']');

            w.Key("deaths").Open('[');
            foreach (var kv in deaths.OrderByDescending(k => k.Value))
                w.Open('{').Key("cause").Str(kv.Key).Key("count").Num(kv.Value).Close('}');
            w.Close(']');

            w.Key("nodeTypes").Open('{');
            foreach (var kv in nodeTypes) w.Key(kv.Key).Num(kv.Value);
            w.Close('}');

            w.Key("floors").Open('[');
            foreach (var f in floors.Values.OrderBy(x => x.Act).ThenBy(x => x.Floor))
            {
                var s = f.Sanity.OrderBy(x => x).ToList();
                w.Open('{').Key("act").Num(f.Act).Key("floor").Num(f.Floor).Key("visits").Num(f.Visits)
                 .Key("sanityAvg").Num(s.Average()).Key("sanityP25").Num(Pct(s, 0.25f)).Key("sanityP75").Num(Pct(s, 0.75f))
                 .Key("dongtiAvg").Num((float)f.DongtiSum / f.Visits);
                w.Key("types").Open('{');
                foreach (var kv in f.Types) w.Key(kv.Key).Num(kv.Value);
                w.Close('}').Close('}');
            }
            w.Close(']');

            w.Key("enemies").Open('[');
            foreach (var e in enemies.Values.OrderBy(x => x.Act).ThenBy(x => x.Kind).ThenBy(x => x.Name))
            {
                w.Open('{').Key("id").Str(e.Id).Key("name").Str(e.Name).Key("act").Num(e.Act).Key("kind").Str(e.Kind)
                 .Key("fights").Num(e.Fights).Key("wins").Num(e.Wins).Key("deaths").Num(e.Deaths)
                 .Key("avgTurns").Num(e.Fights > 0 ? (float)e.Turns / e.Fights : 0f)
                 .Key("avgLoss").Num(e.Fights > 0 ? (float)e.Loss / e.Fights : 0f)
                 .Key("avgLossPct").Num(e.Fights > 0 ? (float)e.LossPctSum / e.Fights : 0f)
                 .Key("maxLoss").Num(e.MaxLoss).Close('}');
            }
            w.Close(']');

            var starter = new HashSet<string>(data.StarterDeck.Select(c => c.Id));
            w.Key("cards").Open('[');
            foreach (var c in cards.Values.OrderBy(x => x.Card.Type).ThenBy(x => x.Card.Name))
            {
                w.Open('{').Key("id").Str(c.Card.Id).Key("name").Str(c.Card.Name).Key("type").Str(c.Card.Type.ToString())
                 .Key("cost").Num(c.Card.Cost).Key("starter").Bool(starter.Contains(c.Card.Id))
                 .Key("upgrade").Bool(c.Card.Upgraded == null && cards.Values.Any(o => o.Card.Upgraded == c.Card))
                 .Key("offered").Num(c.Offered).Key("picked").Num(c.Picked).Key("bought").Num(c.Bought)
                 .Key("plays").Num(c.Plays).Key("inDecks").Num(c.InDecks).Key("inWinDecks").Num(c.InWinDecks)
                 .Key("value").Num(AutoPlayer.StaticValue(c.Card)).Close('}');
            }
            w.Close(']');

            w.Key("relics").Open('[');
            foreach (var r in relics.Values.OrderByDescending(x => x.Owned))
            {
                w.Open('{').Key("id").Str(r.Id).Key("name").Str(r.Name).Key("owned").Num(r.Owned)
                 .Key("winsWith").Num(r.WinsWith).Key("triggers").Num(r.Triggers).Close('}');
            }
            w.Close(']');

            w.Close('}');
            return w.ToString();
        }

        static float Pct(List<float> sorted, float p)
        {
            if (sorted.Count == 0) return 0f;
            int i = (int)Math.Round((sorted.Count - 1) * p);
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, i))];
        }

        /// <summary>아주 작은 JSON 쓰개 (쉼표를 알아서 넣는다)</summary>
        sealed class Json
        {
            readonly StringBuilder sb = new StringBuilder();
            readonly Stack<bool> first = new Stack<bool>();
            bool afterKey;

            void Sep()
            {
                if (afterKey) { afterKey = false; return; }
                if (first.Count > 0)
                {
                    if (!first.Peek()) sb.Append(',');
                    first.Pop();
                    first.Push(false);
                }
            }

            public Json Open(char c) { Sep(); sb.Append(c); first.Push(true); return this; }
            public Json Close(char c) { sb.Append(c); first.Pop(); return this; }
            public Json Key(string k) { Sep(); Quote(k); sb.Append(':'); afterKey = true; return this; }
            public Json Str(string s) { Sep(); Quote(s ?? ""); return this; }
            public Json Num(float v) { Sep(); sb.Append(Math.Round(v, 2).ToString(CultureInfo.InvariantCulture)); return this; }
            public Json Num(int v) { Sep(); sb.Append(v.ToString(CultureInfo.InvariantCulture)); return this; }
            public Json Bool(bool b) { Sep(); sb.Append(b ? "true" : "false"); return this; }

            void Quote(string s)
            {
                sb.Append('"');
                foreach (char ch in s)
                {
                    if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch);
                    else if (ch == '\n') sb.Append("\\n");
                    else if (ch < ' ') sb.Append(' ');
                    else sb.Append(ch);
                }
                sb.Append('"');
            }

            public override string ToString() => sb.ToString();
        }
    }
}
