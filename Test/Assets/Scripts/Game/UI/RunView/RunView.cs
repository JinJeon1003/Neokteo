using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 런 전체를 임시 그래픽(UGUI)으로 보여 주는 화면. 빈 씬의 빈 GameObject에 붙이고 Play하면 된다.
    /// Canvas·EventSystem까지 코드로 만들기 때문에 씬에 따로 준비할 것은 없다.
    /// 상태가 바뀔 때마다 화면을 통째로 다시 그린다 (프로토타입용 단순 구조).
    /// </summary>
    public sealed partial class RunView : MonoBehaviour
    {
        [SerializeField] int seed = 0;                 // 0이면 매번 랜덤
        [SerializeField] GameDatabaseSO database;      // 비워 두면 코드 속 시즌 1 데이터 사용 (그림 없음)
        [SerializeField] bool forceStoryBoss = false;  // 켜면 시즌을 깬 뒤에도 각 막의 스토리 보스가 고정 (테스트용)
        [SerializeField] bool useSave = true;          // 끄면 저장·불러오기를 하지 않는다 (테스트용)
        [SerializeField] Sprite playerArt;             // 주인공 그림 기본값: 기본 자세 (캐릭터 에셋에 그림이 없을 때. 이것도 비우면 도형 실루엣)
        [SerializeField] Sprite playerArtAttack;       // 주인공 그림 기본값: 공격 (비우면 기본 그림)
        [SerializeField] Sprite playerArtCast;         // 주인공 그림 기본값: 기운 모으기 (비우면 기본 그림)
        [SerializeField] Sprite playerArtHit;          // 주인공 그림 기본값: 맞음 (비우면 기본 그림)
        [SerializeField] bool showActSelect = true;    // 시작 화면에 "막 바로 가기" 버튼 (테스트용). 에디터와 Development Build에서만 보인다
        [SerializeField] bool showDebugButtons = true; // 상태 줄 아래 "기록"·"치트" 버튼 (테스트용). 에디터와 Development Build에서만 보인다

        const float LogPopupWidth = 460f;   // 기록 팝업 폭
        const float TopHeight = 84f;
        const float DebugButtonsY = -TopHeight - 70f;   // 테스트 버튼 위치: 지도 화면의 "시작 화면으로" 버튼 아래

        RunController run;
        ProfileSave profile;
        int savedCheckpoint;       // 마지막으로 파일에 쓴 CheckpointVersion
        bool runEndHandled;        // 승리·패배 처리(저장 삭제, 프로필 기록)를 했는지
        string titleNotice;        // 시작 화면에 띄울 안내 (불러오기 실패 등)
        readonly List<string> log = new List<string>();
        readonly List<string> speech = new List<string>();        // 이번 행동에서 나온 대사 (화면에 말풍선으로)
        readonly List<string> newSpeech = new List<string>();
        readonly List<Action> afterBuild = new List<Action>();     // 다시 그린 뒤 실행할 효과
        readonly Dictionary<string, Sprite> cardArt = new Dictionary<string, Sprite>();
        readonly Dictionary<string, PoseArt> enemyArt = new Dictionary<string, PoseArt>();
        readonly Dictionary<string, EnemyLook> enemyLook = new Dictionary<string, EnemyLook>();   // 그림이 없을 때의 임시 모습
        readonly Dictionary<string, RelicDataSO> relicLook = new Dictionary<string, RelicDataSO>();   // 유물 아이콘 (그림·글자)

        RectTransform top, screen, overlay, titleLayer, fx;
        Atmosphere atmosphere;   // 런 화면 뒤 분위기 층
        CanvasGroup screenGroup; // 화면 전환 페이드용
        Coroutine screenFade;
        RunPhase? lastPhase;     // 단계가 바뀔 때만 페이드한다 (null = 시작 화면에서 막 들어옴)

        RectTransform tooltip;
        Text tooltipText;
        Text logText;
        GameObject logPopup;   // 기록 팝업 (테스트용 버튼으로 열고 닫는다)
        bool dirty, logDirty, showDeck;

        // 효과를 띄울 위치 (다시 그릴 때마다 새로 잡힌다)
        RectTransform enemyRt, playerRt, sanityRt, dongtiRt, goldRt;
        DallaeFigure dallae;
        EnemyFigure enemyFigure;
        RectTransform enemyHanRt;   // 넋의 한 막대 (전투 마무리 때 0으로 고친다)
        DangerVignette danger;     // 정신력이 낮을 때 붉게 맥박 치는 화면 가장자리
        readonly Dictionary<string, RectTransform> relicChips = new Dictionary<string, RectTransform>();   // 위 상태 줄의 유물 (이름 → 칩). 발동 연출용


        // ================================================================ 시작

        void Start()
        {
            CoreLog.OnWarning -= LogCoreWarning;   // 정적 이벤트: 두 번 붙지 않게
            CoreLog.OnWarning += LogCoreWarning;
            profile = useSave ? SaveService.LoadProfile() : new ProfileSave();
            InitAudio();
            BuildFrame();
            ShowTitle();
        }

        void LateUpdate()
        {
            if (dirty && !holdingScreen)
            {
                dirty = false;
                try { Rebuild(); }
                catch (Exception e)
                {
                    // 반쯤 그려진 화면으로 남는다. 다음 입력 때 다시 그린다.
                    Debug.LogError("[화면] 다시 그리기 실패. " + RunContext());
                    Debug.LogException(e);
                }
            }
            if (logDirty)
            {
                logDirty = false;
                logText.text = string.Join("\n", log);
            }
        }

        /// <summary>런에 쓸 콘텐츠 (characterId의 캐릭터로, 비면 첫 캐릭터). Database가 비었거나 잘못됐으면 코드 속 시즌 1 데이터.</summary>
        RunData LoadRunData(string characterId = null)
        {
            var data = database != null ? database.BuildRunData(characterId) : null;
            return data ?? Season1Data.CreateRunData().ForCharacter(characterId);
        }

        /// <summary>새 런. startAct가 0보다 크면 그 막에서 바로 시작하는 테스트 런 (완주해도 프로필에 기록하지 않는다).</summary>
        void NewRunAt(int startAct, string characterId = null)
        {
            int runSeed = seed != 0 ? seed : new System.Random().Next(1, int.MaxValue);
            bool storyBoss = forceStoryBoss || !profile.SeasonCleared;
            var newRun = new RunController(LoadRunData(characterId), runSeed, storyBoss, startAct);

            if (startAct == 0)
            {
                profile.Runs++;
                profile.For(newRun.Character.Id).Runs++;
                if (useSave) SaveService.SaveProfile(profile);
            }

            BeginRun(newRun);
            AddLog(newRun.StartAct > 0 ? $"테스트 런: {newRun.CurrentAct.Name}부터 시작 (시드 {runSeed})" : $"런 시작 (시드 {runSeed})");
            PersistRun();
        }

        /// <summary>저장된 런을 불러온다. 실패하면 저장을 지우고 시작 화면에 이유를 띄운다.</summary>
        void ContinueRun()
        {
            var warnings = new List<string>();
            var save = SaveService.LoadRun();
            var loaded = RunController.Restore(LoadRunData(save?.CharacterId), save, warnings);
            if (loaded == null)
            {
                foreach (var w in warnings) Debug.LogWarning("[불러오기] " + w);
                SaveService.DeleteRun();
                titleNotice = "저장된 런을 불러오지 못했다." + (warnings.Count > 0 ? "\n" + warnings[0] : "");
                ShowTitle();
                return;
            }

            HideTitle();
            BeginRun(loaded);
            AddLog($"이어하기 — {loaded.CurrentAct.Name} {loaded.Floor + 1}층");
            foreach (var w in warnings) AddLog("[불러오기] " + w);
            Do(loaded.ResumePendingNode);   // 칸 안에서 저장됐다면 같은 칸에 다시 들어간다
        }

        void BeginRun(RunController next)
        {
            cheatOpen = false;
            log.Clear();
            holdingScreen = false;
            speech.Clear();
            showDeck = false;
            runEndHandled = false;
            lastPhase = null;
            lastHand.Clear();
            playedIndex = -1;
            CollectArt();

            run = next;
            UiText.MatchMultiplier = run.Rules.MatchMultiplier;   // 카드 설명의 "n배"
            run.OnLog += AddLog;
            run.OnCombatEvent += combatEvents.Add;
            run.OnSpeech += line => newSpeech.Add(line.ToString());
            if (run.RulesFixed != null) AddLog("[규칙] 잘못된 값을 고쳐서 쓴다: " + run.RulesFixed);
            run.Dongti.OnStageChanged += stage => AddLog($"[동티] 단계 변화: {stage}");
            savedCheckpoint = -1;   // 시작하면 한 번은 바로 쓴다
            dirty = true;
        }

        /// <summary>
        /// 저장 지점이 바뀌었으면 run.json을 쓴다. 런이 끝났으면 저장을 지우고 프로필에 기록한다.
        /// 입력을 처리할 때마다 부른다.
        /// </summary>
        void PersistRun()
        {
            if (run == null) return;

            if (run.Phase == RunPhase.Victory || run.Phase == RunPhase.Defeat)
            {
                if (runEndHandled) return;
                runEndHandled = true;
                if (run.Phase == RunPhase.Victory && run.StartAct == 0)
                {
                    profile.Wins++;
                    profile.For(run.Character.Id).Wins++;
                    profile.SeasonCleared = true;
                }
                if (useSave)
                {
                    SaveService.SaveProfile(profile);
                    SaveService.DeleteRun();
                }
                return;
            }

            if (!useSave || run.CheckpointVersion == savedCheckpoint) return;
            savedCheckpoint = run.CheckpointVersion;
            SaveService.SaveRun(run.Checkpoint);
        }

        void AddLog(string message)
        {
            log.Add(message);
            if (log.Count > 80) log.RemoveAt(0);
            logDirty = true;
        }

        /// <summary>플레이어 입력은 모두 여기를 거친다. 전후 상태를 비교해 연출을 붙인다.</summary>
        void Do(Action action)
        {
            if (run == null || holdingScreen) return;
            var before = TakeSnapshot();
            newSpeech.Clear();
            combatEvents.Clear();

            try
            {
                action();
                run.Sync();
            }
            catch (Exception e)
            {
                // 상태가 어긋났을 수 있어 저장하지 않는다 (마지막 체크포인트로 이어할 수 있게).
                Debug.LogError("[입력] 처리 중 예외. 이번 상태는 저장하지 않는다. " + RunContext());
                Debug.LogException(e);
                combatEvents.Clear();
                dirty = true;
                return;
            }
            PersistRun();

            speech.Clear();
            int from = Math.Max(0, newSpeech.Count - 3);
            for (int i = from; i < newSpeech.Count; i++) speech.Add(newSpeech[i]);

            var events = new List<CombatEvent>(combatEvents);
            combatEvents.Clear();
            var played = events.Find(e => e.Type == CombatEventType.CardPlayed);
            playedIndex = played != null ? played.HandIndex : -1;
            bool combatEnded = QueueEffects(before, events);

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (combatEnded) StartCoroutine(CombatEndRoutine(events));
            else dirty = true;
        }

        /// <summary>오류를 재현하는 데 필요한 런 정보 (시드·막·층·단계)</summary>
        string RunContext()
        {
            if (run == null) return "(런 없음)";
            return $"시드 {run.Seed}, {run.ActIndex + 1}막 {run.Floor + 1}층, 단계 {run.Phase}, 전투 {(run.Combat != null ? run.Combat.Phase.ToString() : "-")}";
        }

        void LogCoreWarning(string message)
        {
            Debug.LogWarning(message + " — " + RunContext());
        }

        // ================================================================ 그림 연결

        void CollectArt()
        {
            cardArt.Clear();
            enemyArt.Clear();
            enemyLook.Clear();
            relicLook.Clear();
            if (database == null) return;

            if (database.relics != null)
                foreach (var r in database.relics)
                    if (r != null && !string.IsNullOrEmpty(r.id)) relicLook[r.id] = r;

            AddCards(database.starterDeck);
            AddCards(database.rewardPool);
            AddCards(database.extraCards);
            foreach (var ch in database.Characters) { AddCards(ch.starterDeck); AddCards(ch.cardPool); }

            if (database.acts != null)
            {
                foreach (var act in database.acts)
                {
                    if (act == null) continue;
                    AddEnemies(act.normalEnemies);
                    AddEnemies(act.elites);
                    AddEnemies(act.bosses);
                }
            }
            AddEnemies(database.normalEnemies);
            AddEnemies(database.elites);
            AddEnemy(database.boss, 0);
        }

        void AddCards(CardDataSO[] cards)
        {
            if (cards == null) return;
            foreach (var c in cards) AddCard(c, 0);
        }

        void AddCard(CardDataSO c, int depth)
        {
            if (c == null || depth > 3) return;
            if (c.art != null && !string.IsNullOrEmpty(c.id)) cardArt[c.id] = c.art;
            AddCard(c.upgraded, depth + 1);
        }

        void AddEnemies(EnemyDataSO[] enemies)
        {
            if (enemies == null) return;
            foreach (var e in enemies) AddEnemy(e, 0);
        }

        void AddEnemy(EnemyDataSO e, int depth)
        {
            if (e == null || depth > 3) return;
            if (!string.IsNullOrEmpty(e.id)) enemyLook[e.id] = e.look;
            if (e.art != null && !string.IsNullOrEmpty(e.id))
                enemyArt[e.id] = new PoseArt { Idle = e.art, Attack = e.artAttack, Cast = e.artCast, Hit = e.artHit };
            AddEnemy(e.nextPhase, depth + 1);
        }

        /// <summary>유물 아이콘을 만든다 (에셋의 그림·글자를 찾아 RelicIcon에 넘긴다).</summary>
        RectTransform RelicIconFor(Transform parent, RelicDef r, float size)
        {
            relicLook.TryGetValue(r.Id ?? "", out var so);
            return RelicIcon.Build(parent, r, size, so != null ? so.art : null, so != null ? so.glyph : null);
        }

        Sprite ArtFor(CardDef c)
        {
            Sprite s;
            return c != null && c.Id != null && cardArt.TryGetValue(c.Id, out s) ? s : null;
        }

        /// <summary>넋의 자세별 그림 (없으면 빈 PoseArt → 임시 넋불)</summary>
        PoseArt ArtFor(EnemyDef e)
        {
            PoseArt a;
            return e != null && e.Id != null && enemyArt.TryGetValue(e.Id, out a) ? a : default(PoseArt);
        }

        /// <summary>그림이 없을 때 도형으로 그릴 넋의 임시 모습</summary>
        EnemyLook LookFor(EnemyDef e)
        {
            EnemyLook l;
            return e != null && e.Id != null && enemyLook.TryGetValue(e.Id, out l) ? l : EnemyLook.Default;
        }

        // ================================================================ 뼈대 (한 번만 만든다)

        void BuildFrame()
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("RunCanvas", typeof(RectTransform));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            var bg = UiKit.Panel(root, Pal.Bg, "Background", false);
            UiKit.Fill(bg.rectTransform);
            atmosphere = Atmosphere.Create(bg.transform, 0);   // 막마다 색이 바뀌는 하늘·안개·불티

            screen = UiKit.Fill(UiKit.Rect(root, "Screen"), 0, 0, 0, TopHeight);
            screenGroup = screen.gameObject.AddComponent<CanvasGroup>();

            // 위 상태 줄
            var topBar = UiKit.Panel(root, Pal.A(Pal.Panel, 0.88f), "TopBar", false);
            var tb = topBar.rectTransform;
            tb.anchorMin = new Vector2(0f, 1f);
            tb.anchorMax = new Vector2(1f, 1f);
            tb.pivot = new Vector2(0.5f, 1f);
            tb.offsetMin = new Vector2(0f, -TopHeight);
            tb.offsetMax = Vector2.zero;
            top = UiKit.Fill(UiKit.Rect(topBar.transform, "Content"));

            overlay = UiKit.Fill(UiKit.Rect(root, "Overlay"));

            // 기록 팝업 (테스트용). 오른쪽에 떠서 게임 화면을 덮는다. 처음에는 닫혀 있다.
            logPopup = UiKit.Panel(root, Pal.A(Pal.Panel, 0.94f), "LogPopup").gameObject;
            var lrt = (RectTransform)logPopup.transform;
            lrt.anchorMin = new Vector2(1f, 0f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(1f, 0.5f);
            lrt.offsetMin = new Vector2(-LogPopupWidth - 16f, 140f);
            lrt.offsetMax = new Vector2(-16f, DebugButtonsY - 52f);
            var logTitle = UiKit.Label(logPopup.transform, "기록", 24, Pal.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Place(logTitle.rectTransform, UiKit.TopLeft, new Vector2(20, -10), new Vector2(300, 40));
            var logArea = UiKit.Fill(UiKit.Rect(logPopup.transform, "Area"), 20, 16, 16, 56);
            logArea.gameObject.AddComponent<RectMask2D>();
            logText = UiKit.FillLabel(logArea, "", 20, Pal.Text, TextAnchor.LowerLeft);
            logPopup.SetActive(false);

            // 테스트 버튼 (기록·치트). 오른쪽 위, 지도의 "시작 화면으로" 버튼 아래. 출시 빌드(Development Build 끔)에서는 항상 숨긴다.
            if (showDebugButtons && Debug.isDebugBuild)
            {
                var logBtn = UiKit.Btn(root, "기록", Pal.Button, () => logPopup.SetActive(!logPopup.activeSelf), 20);
                UiKit.Place((RectTransform)logBtn.transform, UiKit.TopRight, new Vector2(-16, DebugButtonsY), new Vector2(96, 44));
                var cheat = UiKit.Btn(root, "치트", Pal.Button, () => { if (run != null) { cheatOpen = !cheatOpen; dirty = true; } }, 20);
                UiKit.Place((RectTransform)cheat.transform, UiKit.TopRight, new Vector2(-120, DebugButtonsY), new Vector2(96, 44));
            }
            danger = DangerVignette.Create(root);   // 화면·상태 줄 위, 시작 화면 아래
            titleLayer = UiKit.Fill(UiKit.Rect(root, "Title"));   // 시작 화면 (켜져 있으면 런 화면 전체를 덮는다)
            BuildSoundControls(root);   // 시작 화면 위에도 보인다
            fx =UiKit.Fill(UiKit.Rect(root, "Fx"));

            // 툴팁
            var tip = UiKit.Panel(fx, Pal.A(Color.black, 0.9f), "Tooltip");
            tooltip = tip.rectTransform;
            tooltip.sizeDelta = new Vector2(380, 100);
            tooltipText = UiKit.FillLabel(tip.transform, "", 22, Pal.Text, TextAnchor.UpperLeft, FontStyle.Normal, 14);
            tip.gameObject.SetActive(false);
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            // 새 Input System을 쓰는 프로젝트(유니티 6 기본)와 예전 입력 방식 모두 지원
            var inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null) go.AddComponent(inputSystemModule);
            else go.AddComponent<StandaloneInputModule>();
        }

        // ================================================================ 다시 그리기

        void Rebuild()
        {
            HideTooltip();
            UiKit.Clear(top);
            relicChips.Clear();
            UiKit.Clear(screen);
            UiKit.Clear(overlay);
            enemyRt = playerRt = sanityRt = dongtiRt = goldRt = null;
            dallae = null;
            enemyFigure = null;
            enemyHanRt = null;

            if (run == null) { danger.Clear(); return; }
            UpdateBgm();
            atmosphere.SetTheme(run.ActIndex);
            if (run.Phase != RunPhase.Combat && lastHand.Count > 0)   // 전투가 끝났다: 남은 손패를 날려 보내고 기억을 비운다
            {
                for (int j = 0; j < lastHand.Count; j++) SendOffCard(lastHand[j].Key, lastHand[j].Value, null, j == playedIndex);
                lastHand.Clear();
                playedIndex = -1;
            }
            if (lastPhase != run.Phase)
            {
                lastPhase = run.Phase;
                FadeInScreen();
            }
            BuildTop();
            if (run.Phase == RunPhase.Victory || run.Phase == RunPhase.Defeat) danger.Clear();
            else if (run.Phase == RunPhase.Combat && run.Combat != null) danger.SetSanity(run.Combat.Sanity, run.Combat.MaxSanity, run.Rules.LowSanityPercent);
            else danger.SetSanity(run.Sanity, run.MaxSanity, run.Rules.LowSanityPercent);

            switch (run.Phase)
            {
                case RunPhase.Map: BuildMap(); break;
                case RunPhase.Combat: BuildCombat(); break;
                case RunPhase.Reward: BuildReward(); break;
                case RunPhase.RelicPick: BuildRelicPick(); break;
                case RunPhase.Rest: BuildRest(); break;
                case RunPhase.Event: BuildEvent(); break;
                case RunPhase.Shop: BuildShop(); break;
                case RunPhase.CardPick: BuildCardPick(); break;
                case RunPhase.Victory: BuildEnd(true); break;
                case RunPhase.Defeat: BuildEnd(false); break;
            }

            if (showDeck) BuildDeckOverlay();
            if (cheatOpen) BuildCheatOverlay();

            foreach (var a in afterBuild) a();
            afterBuild.Clear();
        }

        // ---------------------------------------------------------------- 위 상태 줄

        void BuildTop()
        {
            bool inCombat = run.Phase == RunPhase.Combat && run.Combat != null;
            int sanity = inCombat ? run.Combat.Sanity : run.Sanity;
            int maxSanity = inCombat ? run.Combat.MaxSanity : run.MaxSanity;

            var act = UiKit.Label(top, run.CurrentAct.Name, 28, Pal.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Brush(act, 1.1f);   // 상태 줄 칸이 좁아서 조금만 키운다
            UiKit.Place(act.rectTransform, UiKit.TopLeft, new Vector2(24, -18), new Vector2(170, 48));
            var floor = UiKit.Label(top, $"층 {Math.Min(run.Floor + 1, run.MapRules.MapFloors)}/{run.MapRules.MapFloors}", 24, Pal.TextDim, TextAnchor.MiddleLeft);
            UiKit.Place(floor.rectTransform, UiKit.TopLeft, new Vector2(196, -18), new Vector2(110, 48));

            var heart = UiArt.Icon(top, UiArt.HeartIcon, "SanityIcon");   // 정신력: 하트 아이콘, 없으면 글자
            if (heart != null) UiKit.Place(heart.rectTransform, UiKit.TopLeft, new Vector2(344, -22), new Vector2(40, 40));
            else
            {
                var sanLabel = UiKit.Label(top, "정신력", 20, Pal.TextDim, TextAnchor.MiddleRight);
                UiKit.Place(sanLabel.rectTransform, UiKit.TopLeft, new Vector2(300, -18), new Vector2(80, 48));
            }
            sanityRt = UiKit.Bar(top, Pal.Sanity, (float)sanity / Mathf.Max(1, maxSanity), $"{sanity} / {maxSanity}", 22, "Red");
            UiKit.Place(sanityRt, UiKit.TopLeft, new Vector2(390, -19), new Vector2(240, 46));

            var dLabel = UiKit.Label(top, "동티", 20, Pal.TextDim, TextAnchor.MiddleRight);
            UiKit.Place(dLabel.rectTransform, UiKit.TopLeft, new Vector2(650, -18), new Vector2(60, 48));
            var stage = run.Dongti.Stage;
            dongtiRt = UiKit.Bar(top, Pal.Dongti(stage), (float)run.Dongti.Value / run.Dongti.Max,
                                 $"{run.Dongti.Value} / {run.Dongti.Max}", 22, stage == DongtiStage.Calm || stage == DongtiStage.Warning ? "Purple" : "Red");
            UiKit.Place(dongtiRt, UiKit.TopLeft, new Vector2(720, -19), new Vector2(260, 46));
            AddTick(dongtiRt, (float)run.Dongti.WarningAt / run.Dongti.Max);
            AddTick(dongtiRt, (float)run.Dongti.AlertAt / run.Dongti.Max);
            AttachTooltip(dongtiRt, $"동티: 빚(약속 카드)과 금기로 오른다.\n{run.Dongti.WarningAt} 경고 · {run.Dongti.AlertAt} 위험 · {run.Dongti.Max}이 되면 정신력 -" +
                                    run.Rules.DongtiTriggerSanityLoss + " 후 " + run.Rules.DongtiResetTo + "으로 돌아간다.", true);

            var coinArt = UiArt.Icon(top, UiArt.CoinIcon, "Coin");   // 엽전 아이콘, 없으면 금빛 점
            if (coinArt != null) UiKit.Place(coinArt.rectTransform, UiKit.TopLeft, new Vector2(998, -22), new Vector2(40, 40));
            else
            {
                var coin = UiKit.Dot(top, Pal.Gold, "Coin");
                UiKit.Place(coin.rectTransform, UiKit.TopLeft, new Vector2(1004, -28), new Vector2(28, 28));
            }
            var gold = UiKit.Label(top, $"엽전 {run.Gold}", 24, Pal.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            goldRt = gold.rectTransform;
            UiKit.Place(goldRt, UiKit.TopLeft, new Vector2(1040, -18), new Vector2(130, 48));

            var deckBtn = UiKit.Btn(top, $"덱 {run.Deck.Count}장", Pal.Button, () => { showDeck = !showDeck; dirty = true; }, 22);
            UiKit.Place((RectTransform)deckBtn.transform, UiKit.TopLeft, new Vector2(1176, -18), new Vector2(140, 48));

            // 유물
            int count = run.Relics.Count;
            if (count > 0)
            {
                float left = 1336f;
                float space = 1920f - left - 16f - 100f;   // 오른쪽 끝 "소리" 버튼 자리는 비운다
                float w = Mathf.Min(52f, space / count - 6f);   // 많아지면 아이콘이 작아진다
                for (int i = 0; i < count; i++)
                {
                    var r = run.Relics[i];
                    var icon = RelicIconFor(top, r, w);
                    UiKit.Place(icon, UiKit.TopLeft, new Vector2(left + i * (w + 6f), -16 - (52f - w) / 2f), new Vector2(w, w));
                    AttachTooltip(icon, $"<b>{r.Name}</b>\n{r.Description}", true);
                    relicChips[r.Name] = icon;
                }
            }
        }

        static void AddTick(RectTransform bar, float at)
        {
            var tick = UiKit.Panel(bar, Pal.A(Color.white, 0.5f), "Tick", false);
            var rt = tick.rectTransform;
            float x = UiKit.BarAnchor(bar, at);
            bool art = x != at;   // 그림 게이지면 가운데 홈 높이만
            rt.anchorMin = new Vector2(x, art ? 0.22f : 0f);
            rt.anchorMax = new Vector2(x, art ? 0.78f : 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(2f, 0f);
            rt.anchoredPosition = Vector2.zero;
        }


        /// <summary>단계가 바뀌면 화면을 살짝 어둡게 시작해 밝힌다.</summary>
        void FadeInScreen()
        {
            if (screenGroup == null) return;
            if (screenFade != null) StopCoroutine(screenFade);
            screenFade = StartCoroutine(FadeInScreenRoutine());
        }

        IEnumerator FadeInScreenRoutine()
        {
            const float dur = 0.3f;
            screenGroup.blocksRaycasts = false;   // 밝아지는 동안은 호버·클릭을 받지 않는다 (커서 밑 요소가 먼저 반응하지 않게)
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                screenGroup.alpha = k * k * (3f - 2f * k);
                yield return null;
            }
            screenGroup.alpha = 1f;
            screenGroup.blocksRaycasts = true;
            screenFade = null;
        }
        // ================================================================ 툴팁

        void AttachTooltip(RectTransform target, string text, bool below)
        {
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = true;
            UiKit.Hover(target.gameObject, () => ShowTooltip(target, text, below), HideTooltip);
        }

        void ShowTooltip(RectTransform target, string text, bool below)
        {
            if (target == null) return;
            tooltipText.text = text;
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);   // 0 왼아래, 1 왼위, 2 오른위, 3 오른아래
            tooltip.anchorMin = UiKit.Center;
            tooltip.anchorMax = UiKit.Center;
            tooltip.sizeDelta = new Vector2(380, 100);
            float h = tooltipText.preferredHeight + 32f;
            tooltip.sizeDelta = new Vector2(380, Mathf.Max(60f, h));
            if (below)
            {
                tooltip.pivot = new Vector2(0.5f, 1f);
                tooltip.position = (corners[0] + corners[3]) / 2f;
                tooltip.anchoredPosition += new Vector2(0, -8);
            }
            else
            {
                tooltip.pivot = new Vector2(0.5f, 0f);
                tooltip.position = (corners[1] + corners[2]) / 2f;
                tooltip.anchoredPosition += new Vector2(0, 8);
            }
        }

        void HideTooltip()
        {
            if (tooltip != null) tooltip.gameObject.SetActive(false);
        }
    }
}
