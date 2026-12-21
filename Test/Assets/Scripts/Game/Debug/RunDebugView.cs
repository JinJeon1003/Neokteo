using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>
    /// 런 전체(맵 → 전투/엘리트/이벤트/쉼터/상점 → 보상 → 보스)를 테스트하는 임시 화면(OnGUI).
    /// 빈 GameObject에 붙이고 Play하면 된다. CombatDebugView 대신 이걸 붙인다.
    /// </summary>
    public sealed class RunDebugView : MonoBehaviour
    {
        [SerializeField] int seed = 0;   // 0이면 매번 랜덤
        [SerializeField] GameDatabaseSO database;   // 비워 두면 코드 속 시즌 1 데이터 사용
        [SerializeField] bool firstClear = true;    // 켜면 각 막의 스토리 보스가 고정으로 나옴 (끄면 후보 중 무작위)

        RunController run;
        readonly List<string> log = new List<string>();
        Vector2 logScroll;
        Vector2 listScroll;
        Action pending;
        int targetIndex;   // 카드를 낼 넋의 자리 (떠났으면 가장 왼쪽 넋)

        void Start()
        {
            NewRun();
        }

        void Update()
        {
            // OnGUI 레이아웃 중에 상태를 바꾸면 오류가 나므로, 입력은 여기서 처리한다.
            if (pending == null) return;
            var action = pending;
            pending = null;
            action();
            if (run != null) run.Sync();
        }

        void NewRun()
        {
            log.Clear();
            int runSeed = seed != 0 ? seed : new System.Random().Next(1, int.MaxValue);
            run = database != null ? database.CreateRun(runSeed, firstClear) : null;
            if (run == null)
                run = new RunController(Season1Data.CreateRunData(), runSeed, firstClear);
            run.OnLog += AddLog;
            run.Dongti.OnStageChanged += stage => AddLog($"[동티] 단계 변화: {stage}");
            AddLog("런 시작");
        }

        void AddLog(string message)
        {
            log.Add(message);
            if (log.Count > 60) log.RemoveAt(0);
            logScroll.y = float.MaxValue;
        }

        void OnGUI()
        {
            if (run == null) return;

            float s = Screen.height / 600f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;

            GUILayout.BeginArea(new Rect(10, 10, w - 20, 580));

            GUILayout.Label($"{run.CurrentAct.Name}  |  층 {Math.Min(run.Floor + 1, run.MapRules.MapFloors)}/{run.MapRules.MapFloors}  |  " +
                            $"정신력 {run.Sanity}/{run.MaxSanity}  |  " +
                            $"동티 {run.Dongti.Value}/{run.Dongti.Max} ({run.Dongti.Stage})  |  " +
                            $"엽전 {run.Gold}  |  덱 {run.Deck.Count}장");
            if (run.Relics.Count > 0)
                GUILayout.Label("유물: " + string.Join(", ", run.Relics.Select(r => $"{r.Name}({r.Description})")));

            switch (run.Phase)
            {
                case RunPhase.Map: DrawMap(); break;
                case RunPhase.Combat: DrawCombat(); break;
                case RunPhase.Reward: DrawReward(); break;
                case RunPhase.RelicPick: DrawRelicPick(); break;
                case RunPhase.Rest: DrawOptions("굿판 쉼터", run.RestOptions, i => run.RestChoose(i)); break;
                case RunPhase.Event: DrawEvent(); break;
                case RunPhase.Shop: DrawShop(); break;
                case RunPhase.CardPick: DrawCardPick(); break;
                case RunPhase.Victory: DrawEnd("== 1막 클리어 =="); break;
                case RunPhase.Defeat: DrawEnd("== 런 종료 =="); break;
            }

            logScroll = GUILayout.BeginScrollView(logScroll, GUILayout.Height(160));
            foreach (var line in log) GUILayout.Label(line);
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        void DrawMap()
        {
            string boss = run.PlannedBoss != null ? run.PlannedBoss.Name : "-";
            GUILayout.Label($"다음 길을 고른다   (이번 막 보스: {boss})");
            // 지도 요약: 위층(보스)부터 한 줄씩, 지나온 칸은 [ ], 고를 수 있는 칸은 * 표시
            for (int f = run.Map.Count - 1; f >= 0; f--)
            {
                var row = run.Map[f].Select(n =>
                {
                    string k = NodeKind(n.Type);
                    if (run.IsVisited(n)) return $"[{k}]";
                    return run.Choices.Contains(n) ? $"*{k}" : k;
                });
                GUILayout.Label($"{f + 1}층: " + string.Join("  ", row));
            }
            GUILayout.BeginHorizontal();
            for (int i = 0; i < run.Choices.Count; i++)
            {
                int index = i;
                if (GUILayout.Button(DebugText.NodeText(run.Choices[i]), GUILayout.Width(170), GUILayout.Height(110)))
                    pending = () => run.ChooseNode(index);
            }
            GUILayout.EndHorizontal();
        }

        void DrawCombat()
        {
            var engine = run.Combat;
            if (engine == null) return;

            var target = targetIndex < engine.Enemies.Count && engine.CanTarget(engine.Enemies[targetIndex]) ? engine.Enemies[targetIndex] : engine.Target;
            GUILayout.Label($"턴 {engine.Turn}");
            foreach (var e in engine.Enemies)
            {
                GUILayout.BeginHorizontal();
                if (engine.Enemies.Count > 1)
                {
                    GUI.enabled = engine.CanTarget(e);
                    if (GUILayout.Button(e == target ? "대상" : "고르기", GUILayout.Width(60))) pending = () => targetIndex = e.Index;
                    GUI.enabled = true;
                }
                GUILayout.Label(DebugText.UnitLine(engine, e));
                if (engine.CanBlock(e) && GUILayout.Button($"공양: 정신력 -{engine.BlockCost(e)}로 막기", GUILayout.Width(220)))
                    pending = () => engine.PayBlock(e);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label($"전투 정신력 {engine.Sanity}/{engine.MaxSanity}  방어 {engine.Ward}  " +
                            $"신력 {engine.Power}  빚 {engine.DebtGained}");
            GUILayout.Label($"뽑을 더미 {engine.Deck.DrawCount} / 버림 {engine.Deck.DiscardCount} / 소멸 {engine.Deck.ExhaustCount}");

            GUILayout.BeginHorizontal();
            var hand = engine.Deck.Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = hand[i];
                int index = i;
                GUI.enabled = engine.CanPlay(i);
                if (GUILayout.Button($"{c.Name}\n신력 {c.Cost}\n{DebugText.CardText(c)}", GUILayout.Width(130), GUILayout.Height(90)))
                    pending = () => engine.PlayCard(index, target);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("턴 종료", GUILayout.Width(120), GUILayout.Height(36)))
                pending = () => engine.EndTurn();
            GUILayout.EndHorizontal();
        }

        void DrawReward()
        {
            string gold = run.LastGold > 0 ? $"  (엽전 +{run.LastGold} 획득)" : "";
            GUILayout.Label("카드 보상 (하나를 고르거나 건너뛴다)" + gold);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < run.RewardChoices.Count; i++)
            {
                var c = run.RewardChoices[i];
                int index = i;
                if (GUILayout.Button($"{c.Name}\n신력 {c.Cost}\n{DebugText.CardText(c)}", GUILayout.Width(150), GUILayout.Height(100)))
                    pending = () => run.PickReward(index);
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("건너뛰기", GUILayout.Width(120), GUILayout.Height(36)))
                pending = () => run.SkipReward();
        }

        void DrawRelicPick()
        {
            string gold = run.LastGold > 0 ? $"  (엽전 +{run.LastGold} 획득)" : "";
            GUILayout.Label("보스의 유물 (하나를 고르거나 건너뛴다)" + gold);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < run.RelicChoices.Count; i++)
            {
                var r = run.RelicChoices[i];
                int index = i;
                if (GUILayout.Button($"{r.Name}\n{r.Description}", GUILayout.Width(180), GUILayout.Height(100)))
                    pending = () => run.PickRelic(index);
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("받지 않기", GUILayout.Width(120), GUILayout.Height(36)))
                pending = () => run.SkipRelic();
        }

        void DrawShop()
        {
            GUILayout.Label($"장꾼의 짐 (엽전 {run.Gold})");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < run.ShopItems.Count; i++)
            {
                var item = run.ShopItems[i];
                int index = i;
                string label = item.Card != null
                    ? $"{item.Card.Name}\n신력 {item.Card.Cost}\n{DebugText.CardText(item.Card)}"
                    : $"[유물] {item.Relic.Name}\n{item.Relic.Description}";
                label += item.Sold ? "\n(품절)" : $"\n{item.Price}냥";
                GUI.enabled = !item.Sold && run.Gold >= item.Price;
                if (GUILayout.Button(label, GUILayout.Width(150), GUILayout.Height(110)))
                    pending = () => run.BuyItem(index);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUI.enabled = run.Gold >= run.RemovePrice;
            if (GUILayout.Button($"카드 제거 ({run.RemovePrice}냥)", GUILayout.Width(180), GUILayout.Height(36)))
                pending = () => run.BuyRemove();
            GUI.enabled = run.PurifyAvailable && run.Gold >= run.PurifyPrice;
            if (GUILayout.Button($"굿값 치르기: 동티 -{run.Rules.PurifyAmount} ({run.PurifyPrice}냥)", GUILayout.Width(260), GUILayout.Height(36)))
                pending = () => run.BuyPurify();
            GUI.enabled = true;
            if (GUILayout.Button("떠나기", GUILayout.Width(100), GUILayout.Height(36)))
                pending = () => run.LeaveShop();
            GUILayout.EndHorizontal();
        }

        void DrawCardPick()
        {
            string title = run.PickMode == PickMode.Remove ? "없앨 카드를 고른다"
                : run.PickMode == PickMode.Upgrade ? "강화할 카드를 고른다"
                : run.PickMode == PickMode.Transform ? "바꿀 카드를 고른다 (같은 등급의 다른 카드로)" : "복제할 카드를 고른다";
            GUILayout.Label(title);

            listScroll = GUILayout.BeginScrollView(listScroll, GUILayout.Height(220));
            for (int i = 0; i < run.Deck.Count; i++)
            {
                var c = run.Deck[i];
                int index = i;
                string label = $"{c.Name}  (신력 {c.Cost})  {DebugText.CardText(c)}";
                if (run.PickMode == PickMode.Upgrade && c.Upgraded != null)
                    label += $"   →  {c.Upgraded.Name}  {DebugText.CardText(c.Upgraded)}";
                GUI.enabled = run.IsPickable(c);
                if (GUILayout.Button(label, GUILayout.Height(26)))
                    pending = () => run.PickDeckCard(index);
            }
            GUI.enabled = true;
            GUILayout.EndScrollView();

            if (run.PickCancelable && GUILayout.Button("취소", GUILayout.Width(100), GUILayout.Height(30)))
                pending = () => run.CancelPick();
        }

        void DrawEvent()
        {
            var e = run.CurrentEvent;
            if (e == null) return;
            GUILayout.Label(e.Title);
            GUILayout.Label(e.Description);
            for (int i = 0; i < run.EventOptions.Count; i++)
            {
                int index = i;
                var option = run.EventOptions[i];
                // 1막에서는 엄마 혼의 푸른 불이 안전한 선택지를 비춰 준다.
                string mark = (run.ActIndex == 0 && option.Safe) ? "[푸른 불] " : "";
                GUI.enabled = run.CanChooseEventOption(i);
                if (GUILayout.Button(mark + option.Text, GUILayout.Width(560), GUILayout.Height(40)))
                    pending = () => run.EventChoose(index);
            }
            GUI.enabled = true;
        }

        static string NodeKind(NodeType type)
        {
            switch (type)
            {
                case NodeType.Battle: return "전투";
                case NodeType.Elite: return "엘리트";
                case NodeType.Boss: return "보스";
                case NodeType.Rest: return "쉼터";
                case NodeType.Shop: return "상점";
                default: return "이벤트";
            }
        }

        void DrawOptions(string title, string[] options, Action<int> choose)
        {
            GUILayout.Label(title);
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                if (GUILayout.Button(options[i], GUILayout.Width(320), GUILayout.Height(40)))
                    pending = () => choose(index);
            }
        }

        void DrawEnd(string title)
        {
            GUILayout.Label(title);
            if (GUILayout.Button("새 런 시작", GUILayout.Width(120), GUILayout.Height(36)))
                pending = NewRun;
        }
    }
}
