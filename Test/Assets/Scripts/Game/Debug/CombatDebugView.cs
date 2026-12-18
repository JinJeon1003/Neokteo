using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>
    /// 임시 디버그 화면(OnGUI). 빈 GameObject에 붙이고 플레이하면 바로 전투 테스트가 된다.
    /// 프리팹, UI 설정이 필요 없다.
    /// </summary>
    public sealed class CombatDebugView : MonoBehaviour
    {
        [SerializeField] int seed = 0;   // 0이면 매번 랜덤

        CombatEngine engine;
        DongtiGauge dongti;
        readonly List<string> log = new List<string>();
        Vector2 logScroll;

        int pendingPlay = -1;
        bool pendingEnd;
        bool pendingRestart;

        void Start()
        {
            NewCombat();
        }

        void Update()
        {
            // OnGUI 레이아웃 중에 상태를 바꾸면 오류가 나므로, 입력은 여기서 처리한다.
            if (pendingRestart) { pendingRestart = false; NewCombat(); return; }
            if (engine == null) return;
            if (pendingPlay >= 0) { engine.PlayCard(pendingPlay); pendingPlay = -1; }
            if (pendingEnd) { pendingEnd = false; engine.EndTurn(); }
        }

        void NewCombat()
        {
            log.Clear();
            var rng = seed == 0 ? new System.Random() : new System.Random(seed);

            dongti = new DongtiGauge();
            dongti.OnStageChanged += stage => AddLog($"[동티] 단계 변화: {stage}");

            var rules = new RuleSet();   // 이 디버그 화면은 기본 규칙만 쓴다
            engine = new CombatEngine(SampleData.StarterDeck(), SampleData.HanSeobang(),
                                      rules.StartSanity, rules.StartSanity, rng, 0, rules);
            engine.OnLog += AddLog;
            engine.OnDebtGained += debt =>
            {
                dongti.Add(engine.Rules.DongtiPerDebt * debt);
                AddLog($"[동티] +{engine.Rules.DongtiPerDebt * debt} (빚)");
            };
            engine.Begin();
        }

        void AddLog(string message)
        {
            log.Add(message);
            if (log.Count > 40) log.RemoveAt(0);
            logScroll.y = float.MaxValue;
        }

        void OnGUI()
        {
            if (engine == null) return;

            float s = Screen.height / 600f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;

            GUILayout.BeginArea(new Rect(10, 10, w - 20, 580));

            GUILayout.Label($"턴 {engine.Turn}  |  {engine.Enemy.Name}  한 {engine.Han}/{engine.Enemy.MaxHan}  " +
                            $"감정: {EmotionName(engine.EnemyEmotion)}  격앙 {engine.Agitation}");
            GUILayout.Label($"예고: {IntentText(engine.CurrentIntent)}");
            GUILayout.Label($"정신력 {engine.Sanity}/{engine.MaxSanity}  방어 {engine.Ward}  " +
                            $"신력 {engine.Power}/{engine.Rules.PowerPerTurn}  빚 {engine.DebtGained}  " +
                            $"동티 {dongti.Value}/{dongti.Max} ({dongti.Stage})");
            GUILayout.Label($"뽑을 더미 {engine.Deck.DrawCount} / 버림 {engine.Deck.DiscardCount} / 소멸 {engine.Deck.ExhaustCount}");

            if (engine.Phase == CombatPhase.PlayerTurn)
            {
                GUILayout.BeginHorizontal();
                var hand = engine.Deck.Hand;
                for (int i = 0; i < hand.Count; i++)
                {
                    var c = hand[i];
                    GUI.enabled = engine.CanPlay(i);
                    if (GUILayout.Button($"{c.Name}\n신력 {c.Cost}\n{CardText(c)}", GUILayout.Width(130), GUILayout.Height(90)))
                        pendingPlay = i;
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();

                if (GUILayout.Button("턴 종료", GUILayout.Width(120), GUILayout.Height(36)))
                    pendingEnd = true;
            }
            else
            {
                GUILayout.Label(engine.Phase == CombatPhase.Victory ? "== 한풀이 성공 ==" : "== 퇴각 ==");
                if (GUILayout.Button("다시 시작", GUILayout.Width(120), GUILayout.Height(36)))
                    pendingRestart = true;
            }

            logScroll = GUILayout.BeginScrollView(logScroll, GUILayout.Height(220));
            foreach (var line in log) GUILayout.Label(line);
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        static string EmotionName(Emotion e)
        {
            switch (e)
            {
                case Emotion.Longing: return "그리움";
                case Emotion.Fear: return "두려움";
                default: return "원망";
            }
        }

        static string IntentText(IntentDef intent)
        {
            switch (intent.Type)
            {
                case IntentType.Wail: return $"호소 (정신력 {intent.Value}+격앙 보정)";
                case IntentType.Cling: return $"매달림 (다음 턴 손패 -{intent.Value})";
                default:
                    return intent.NewEmotion.HasValue
                        ? $"감정 변화 → {EmotionName(intent.NewEmotion.Value)}"
                        : "감정 변화";
            }
        }

        static string CardText(CardDef c)
        {
            var sb = new StringBuilder();
            if (c.HanDamage > 0) sb.Append($"한 -{c.HanDamage} ");
            if (c.MatchEmotion.HasValue) sb.Append($"({EmotionName(c.MatchEmotion.Value)}) ");
            if (c.Ward > 0) sb.Append($"방어 {c.Ward} ");
            if (c.GainPower > 0) sb.Append($"신력 +{c.GainPower} ");
            if (c.Draw > 0) sb.Append($"드로 {c.Draw} ");
            if (c.Debt > 0) sb.Append($"빚 +{c.Debt} ");
            if (c.SanityCost > 0) sb.Append($"정신력 -{c.SanityCost} ");
            if (c.Exhaust) sb.Append("소멸");
            return sb.ToString();
        }
    }
}
