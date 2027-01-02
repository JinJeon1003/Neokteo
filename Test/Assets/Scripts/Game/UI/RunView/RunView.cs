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
    /// 런 전체를 보여 주는 화면. 빈 씬의 빈 GameObject에 붙이고 Play하면 된다.
    /// 화면 모양은 프리팹(Prefabs/UI, UiLibrary에 연결)에 있고, 여기서는 값을 채우고 입력을 잇는다.
    /// 상태가 바뀔 때마다 화면 프리팹을 새로 만들어 통째로 다시 그린다 (단순 구조).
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

        RunController run;
        ProfileSave profile;
        int savedCheckpoint;       // 마지막으로 파일에 쓴 CheckpointVersion
        bool runEndHandled;        // 승리·패배 처리(저장 삭제, 프로필 기록)를 했는지
        string titleNotice;        // 시작 화면에 띄울 안내 (불러오기 실패 등)
        readonly List<string> log = new List<string>();
        readonly List<string> speech = new List<string>();        // 화면에 띄우는 대사. 잠깐 보인 뒤 스스로 사라진다 (SpeechFadeRoutine)
        readonly List<string> newSpeech = new List<string>();
        readonly List<Action> afterBuild = new List<Action>();     // 다시 그린 뒤 실행할 효과
        readonly Dictionary<string, Sprite> cardArt = new Dictionary<string, Sprite>();
        readonly Dictionary<string, PoseArt> enemyArt = new Dictionary<string, PoseArt>();
        readonly Dictionary<string, EnemyLookView> enemyLook = new Dictionary<string, EnemyLookView>();   // 그림이 없을 때의 모습 프리팹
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
        RectTransform playerRt, sanityRt, dongtiRt, goldRt;
        DallaeFigure dallae;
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
            var combatBefore = run.Combat;
            newSpeech.Clear();
            combatEvents.Clear();

            try
            {
                action();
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

            // 전투 중에는 새 대사가 나올 때만 바꾼다 (카드를 내도 읽던 대사가 남은 시간을 채운다)
            if (newSpeech.Count > 0 || !before.InCombat)
            {
                speech.Clear();
                speechShownAt = -1f;
                PickSpeech(run.Combat != combatBefore);
            }

            var events = new List<CombatEvent>(combatEvents);
            combatEvents.Clear();
            var played = events.Find(e => e.Type == CombatEventType.CardPlayed);
            playedIndex = played != null ? played.HandIndex : -1;
            playedEnemy = played != null ? played.EnemyIndex : -1;
            bool combatEnded = QueueEffects(before, events);

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (combatEnded) StartCoroutine(CombatEndRoutine(events));
            else if (EnemyTurnCount(events) > 0) StartCoroutine(EnemyTurnRoutine(events));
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
            foreach (var g in database.enemyGroups ?? new EnemyGroupDataSO[0])
                if (g != null) AddEnemies(g.enemies);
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
            if (!string.IsNullOrEmpty(e.id)) enemyLook[e.id] = e.lookPrefab;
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

        /// <summary>화면 프리팹에 이미 있는 유물 아이콘을 채운다.</summary>
        void BindRelicIcon(RelicView icon, RelicDef r)
        {
            relicLook.TryGetValue(r.Id ?? "", out var so);
            RelicIcon.Bind(icon, r, so != null ? so.art : null, so != null ? so.glyph : null);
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

        /// <summary>그림이 없을 때 쓸 넋의 모습 프리팹 (없으면 null → 기본 넋불)</summary>
        EnemyLookView LookFor(EnemyDef e)
        {
            EnemyLookView l;
            return e != null && e.Id != null && enemyLook.TryGetValue(e.Id, out l) ? l : null;
        }

        // ================================================================ 뼈대 (한 번만 만든다)

        void BuildFrame()
        {
            EnsureEventSystem();

            var f = Instantiate(UiLibrarySO.Instance.frame, transform, false);
            atmosphere = f.atmosphere;
            atmosphere.SetTheme(0);
            screen = f.screen;
            screenGroup = f.screenGroup;
            top = f.top;
            overlay = f.overlay;
            danger = f.danger;
            titleLayer = f.titleLayer;
            fx = f.fx;
            tooltip = f.tooltip;
            tooltipText = f.tooltipText;
            tooltip.gameObject.SetActive(false);
            BindSoundControls(f.sound);

            // 테스트용 기록 팝업·치트 버튼. 출시 빌드(Development Build 끔)에서는 항상 숨긴다.
            logText = f.logText;
            logPopup = f.logPopup;
            logPopup.SetActive(false);
            bool debugButtons = showDebugButtons && Debug.isDebugBuild;
            f.logButton.gameObject.SetActive(debugButtons);
            f.cheatButton.gameObject.SetActive(debugButtons);
            f.logButton.OnClick(() => logPopup.SetActive(!logPopup.activeSelf));
            f.cheatButton.OnClick(() => { if (run != null) { cheatOpen = !cheatOpen; dirty = true; } });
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
            playerRt = sanityRt = dongtiRt = goldRt = null;
            dallae = null;
            enemySlots = new EnemySlotView[0];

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
            else if (run.Phase == RunPhase.Combat && run.Combat != null) danger.SetSanity(run.Combat.Player.Sanity, run.Combat.Player.MaxSanity, run.Rules.LowSanityPercent);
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

            Canvas.ForceUpdateCanvases();   // 연출이 위치를 읽기 전에 LayoutGroup 배치를 끝낸다
            foreach (var a in afterBuild) a();
            afterBuild.Clear();
        }

        // ---------------------------------------------------------------- 위 상태 줄

        void BuildTop()
        {
            bool inCombat = run.Phase == RunPhase.Combat && run.Combat != null;
            int sanity = inCombat ? run.Combat.Player.Sanity : run.Sanity;
            int maxSanity = inCombat ? run.Combat.Player.MaxSanity : run.MaxSanity;

            var v = Instantiate(UiLibrarySO.Instance.topBar, top, false);
            v.act.text = run.CurrentAct.Name;
            v.floor.text = $"층 {Math.Min(run.Floor + 1, run.MapRules.MapFloors)}/{run.MapRules.MapFloors}";

            sanityRt = (RectTransform)v.sanity.transform;
            v.sanity.Set((float)sanity / Mathf.Max(1, maxSanity), $"{sanity} / {maxSanity}");

            var d = run.Dongti;
            dongtiRt = (RectTransform)v.dongti.transform;
            v.dongti.SetSkin(d.Stage == DongtiStage.Calm || d.Stage == DongtiStage.Warning ? "Purple" : "Red");
            v.dongti.Set((float)d.Value / d.Max, $"{d.Value} / {d.Max}");
            v.PlaceTick(v.warningTick, v.dongti, (float)d.WarningAt / d.Max);
            v.PlaceTick(v.alertTick, v.dongti, (float)d.AlertAt / d.Max);
            AttachTooltip(dongtiRt, $"동티: 빚(약속 카드)과 금기로 오른다.\n{d.WarningAt} 경고 · {d.AlertAt} 위험 · {d.Max}이 되면 정신력 -" +
                                    run.Rules.DongtiTriggerSanityLoss + " 후 " + run.Rules.DongtiResetTo + "으로 돌아간다.", true);

            goldRt = v.gold.rectTransform;
            v.gold.text = $"엽전 {run.Gold}";
            v.deck.Label.text = $"덱 {run.Deck.Count}장";
            v.deck.OnClick(() => { showDeck = !showDeck; dirty = true; });

            // 시작 화면으로: 층·칸에 들어설 때 이미 저장했으므로 "이어하기"로 돌아온다. 끝 화면에는 제 버튼이 따로 있다
            bool ended = run.Phase == RunPhase.Victory || run.Phase == RunPhase.Defeat;
            v.toTitle.gameObject.SetActive(!ended);
            v.toTitle.OnClick(() => { if (!holdingScreen) ShowTitle(); });   // 전투 마무리 연출 중에는 받지 않는다
            if (!useSave) AttachTooltip((RectTransform)v.toTitle.transform, "저장을 끈 상태라 이 런은 이어할 수 없다.", true);
            else if (run.Phase != RunPhase.Map) AttachTooltip((RectTransform)v.toTitle.transform, "이어하기를 누르면 이 칸을 처음부터 다시 한다.", true);

            // 유물: 많아지면 아이콘이 작아지고 여러 줄이 된다
            float size = v.FitRelics(run.Relics.Count);
            foreach (var r in run.Relics)
            {
                var icon = RelicIconFor(v.relics.transform, r, size);
                AttachTooltip(icon, $"<b>{r.Name}</b>\n{r.Description}", true);
                relicChips[r.Name] = icon;
            }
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
            KeepTooltipInside();
        }

        const float TooltipMargin = 8f;   // 툴팁과 화면 끝 사이

        /// <summary>툴팁이 화면 밖으로 나간 만큼 안쪽으로 민다 (화면 끝에 있는 대상용).</summary>
        void KeepTooltipInside()
        {
            var area = ((RectTransform)tooltip.parent).rect;
            var box = tooltip.rect;   // 피벗 기준
            var pos = tooltip.localPosition;
            pos.x = Mathf.Clamp(pos.x, area.xMin + TooltipMargin - box.xMin, area.xMax - TooltipMargin - box.xMax);
            pos.y = Mathf.Clamp(pos.y, area.yMin + TooltipMargin - box.yMin, area.yMax - TooltipMargin - box.yMax);
            tooltip.localPosition = pos;
        }

        void HideTooltip()
        {
            if (tooltip != null) tooltip.gameObject.SetActive(false);
        }
    }
}
