using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    // 막 이동, 지도와 칸 고르기·들어가기, 전투가 아닌 칸(쉼터·상점·이벤트)
    public sealed partial class RunController
    {
        // ---------------- 막 ----------------

        /// <summary>이번 막의 보스를 정한다. 첫 클리어 런은 스토리 보스 고정, 이후는 후보 중 무작위.</summary>
        void PlanBoss()
        {
            var act = CurrentAct;
            PlannedBoss = PickBoss(act, ActIndex, seed, firstClear);
        }

        /// <summary>막의 보스: 첫 클리어 런은 스토리 보스 고정, 이후는 시드로 후보 중 하나. 보스가 없으면 null.</summary>
        public static EnemyDef PickBoss(ActDef act, int actIndex, int seed, bool firstClear)
        {
            if (act.Bosses.Count == 0) return null;
            if (firstClear && act.StoryBossIndex >= 0 && act.StoryBossIndex < act.Bosses.Count)
                return act.Bosses[act.StoryBossIndex];
            return act.Bosses[SeedRandom(seed, RngBoss, actIndex, 0).Next(act.Bosses.Count)];
        }

        void StartNextAct()
        {
            ActIndex++;
            Floor = 0;
            usedEvents.Clear();
            position = null;
            path.Clear();
            revealedFloor = -1;

            int heal = MaxSanity * Rules.ActClearHealPercent / 100;
            Sanity = Math.Min(MaxSanity, Sanity + heal);
            Say($"— {CurrentAct.Name} —  (정신력 +{heal})");

            PlanBoss();
            BuildMap();
            EnterMap();
        }

        /// <summary>카드와 그 강화형들을 id로 찾을 수 있게 등록한다.</summary>
        void Register(CardDef card)
        {
            int guard = 0;
            for (var c = card; c != null && guard < 5; c = c.Upgraded, guard++)
                cardsById[c.Id] = c;
        }

        // ---------------- 맵 ----------------

        /// <summary>이번 막의 지도를 만든다. 막마다 정해진 랜덤을 쓰므로 언제 만들어도 같다.</summary>
        void BuildMap()
        {
            map = BuildActMap(data, Rules, CurrentAct, ActIndex, seed, PlannedBoss, out mapRules);
        }

        /// <summary>
        /// 막의 지도를 게임과 똑같이 만든다 (지도 미리보기 같은 도구도 이것을 쓴다).
        /// rules는 런의 규칙(Sanitize 뒤), mapRules는 막별 지도 값을 덮은 규칙.
        /// </summary>
        public static List<List<MapNode>> BuildActMap(RunData data, RuleSet rules, ActDef act, int actIndex, int seed, EnemyDef boss, out RuleSet mapRules)
        {
            return BuildActMap(data, rules, act, actIndex, seed, boss, out mapRules, out _);
        }

        /// <summary>BuildActMap과 같고, 모양 후보를 고른 결과(shape)도 돌려준다 (지도 미리보기 창용).</summary>
        public static List<List<MapNode>> BuildActMap(RunData data, RuleSet rules, ActDef act, int actIndex, int seed, EnemyDef boss, out RuleSet mapRules, out MapGenerator.ShapeInfo shape)
        {
            mapRules = rules.ForAct(act);
            return MapGenerator.Generate(SeedRandom(seed, RngMap, actIndex, 0), act, boss, data.RewardPool.Count > 0, mapRules, out shape);
        }

        /// <summary>지금 고를 수 있는 칸: 막의 시작이면 첫 층 전부, 아니면 서 있는 칸에서 이어진 칸들</summary>
        void UpdateChoices()
        {
            choices.Clear();
            choices.AddRange(position == null ? map[0] : position.Next);
        }

        public void ChooseNode(int index)
        {
            if (Phase != RunPhase.Map) return;
            if (index < 0 || index >= choices.Count) return;

            var node = choices[index];
            currentNode = node.Type;

            // 저장 지점: 어느 칸에 들어갔는지 남긴다. 칸 안의 랜덤은 막·층·칸 번호로 정해진다.
            checkpoint.EnteredNode = index;
            CheckpointVersion++;
            rng = MakeRng(RngNode, ActIndex * 100 + Floor, index);
            position = node;
            path.Add(node.Index);

            switch (node.Type)
            {
                case NodeType.Battle:
                case NodeType.Elite:
                case NodeType.Boss:
                    if (node.Enemy == null)
                    {
                        CoreLog.Warn($"[지도] {ActIndex + 1}막 {Floor + 1}층 {node.Type} 칸에 넋이 없다 (막의 넋·보스 목록 확인). 칸을 건너뛴다.");
                        Say("[경고] 이 칸에 넋이 없어 건너뛴다.");
                        if (node.Type == NodeType.Boss)
                        {
                            // 보스 칸은 막의 끝이다: 층만 올리면 지도 밖으로 나가 멈추므로 막을 마친 것으로 친다
                            if (ActIndex >= acts.Count - 1) { Phase = RunPhase.Victory; break; }
                            actClearedPending = true;
                        }
                        EndNode();
                        break;
                    }
                    StartCombat(node.Enemies.ToArray());
                    break;
                case NodeType.Rest:
                    Say("굿판 쉼터에 닿았다.");
                    Phase = RunPhase.Rest;
                    break;
                case NodeType.Event:
                    BeginEvent();
                    break;
                case NodeType.Shop:
                    BeginShop();
                    break;
            }
        }

        void EndNode()
        {
            if (actClearedPending)
            {
                actClearedPending = false;
                StartNextAct();
                return;
            }
            Floor++;
            EnterMap();
        }

        // ---------------- 쉼터 ----------------

        public void RestChoose(int index)
        {
            if (Phase != RunPhase.Rest) return;

            if (index == 0)
            {
                int heal = MaxSanity * Rules.RestHealPercent / 100;
                Sanity = Math.Min(MaxSanity, Sanity + heal);
                Say($"숨을 돌렸다. 정신력 +{heal}");
                EndNode();
            }
            else if (index == 1)
            {
                Dongti.Reduce(Rules.PurifyAmount);
                Say($"굿으로 정화했다. 동티 -{Rules.PurifyAmount}");
                EndNode();
            }
            else if (index == 2)
            {
                BeginPick(PickMode.Upgrade, true, 0,
                    onDone: EndNode,
                    onCancel: () => Phase = RunPhase.Rest);
            }
        }

        // ---------------- 상점 ----------------

        void BeginShop()
        {
            shopItems.Clear();
            shopPurifyBought = false;

            // 이벤트에서 만든 외상·할인을 정산한다.
            if (flags.Remove("owes_medicine"))
            {
                int repay = Math.Min(Gold, Rules.ShopOwedRepay);
                Gold -= repay;
                Say($"약값 외상을 갚았다. 엽전 -{repay}");
            }
            bool talismanDiscount = flags.Remove("talisman_discount");

            StockCards(new List<CardDef>(data.RewardPool), Rules.ShopCards, talismanDiscount);

            var relicPool = data.Relics.Where(r => !r.EventOnly && !OwnsRelic(r.Id)).ToList();
            for (int i = 0; i < Rules.ShopRelics && relicPool.Count > 0; i++)
            {
                int j = rng.Next(relicPool.Count);
                shopItems.Add(new ShopItem { Relic = relicPool[j], Price = Rules.ShopRelicPrice });
                relicPool.RemoveAt(j);
            }

            StockCards(CommonCards(), Rules.ShopCommonCards, talismanDiscount);

            Say("장꾼이 짐을 펼친다.");
            Phase = RunPhase.Shop;
        }

        /// <summary>pool에서 보통 등급 비중으로 count장을 뽑아 등급별 값으로 진열한다 (pool은 줄어든다)</summary>
        void StockCards(List<CardDef> pool, int count, bool talismanDiscount)
        {
            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int j = PickGradedIndex(pool, RewardGradeWeights, 0);
                var grade = pool[j].Grade;
                int price = grade == CardGrade.Rare ? Rules.ShopCardPriceRare
                          : grade == CardGrade.Uncommon ? Rules.ShopCardPriceUncommon : Rules.ShopCardPrice;
                if (talismanDiscount && pool[j].Type == CardType.Talisman)
                    price = price * (100 - Rules.TalismanDiscountPercent) / 100;
                shopItems.Add(new ShopItem { Card = pool[j], Price = price });
                pool.RemoveAt(j);
            }
        }

        public bool BuyItem(int index)
        {
            if (Phase != RunPhase.Shop) return false;
            if (index < 0 || index >= shopItems.Count) return false;

            var item = shopItems[index];
            if (item.Sold) return false;
            if (Gold < item.Price)
            {
                Say("엽전이 모자라다.");
                return false;
            }

            Gold -= item.Price;
            item.Sold = true;
            if (item.Card != null)
            {
                deck.Add(item.Card);
                Say($"[{item.Card.Name}]을(를) 샀다. (-{item.Price})");
            }
            else
            {
                AddRelic(item.Relic);
            }
            return true;
        }

        public bool BuyPurify()
        {
            if (Phase != RunPhase.Shop || shopPurifyBought) return false;
            if (Gold < PurifyPrice)
            {
                Say("엽전이 모자라다.");
                return false;
            }

            Gold -= PurifyPrice;
            shopPurifyBought = true;
            Dongti.Reduce(Rules.PurifyAmount);
            Say($"장꾼에게 굿값을 치렀다. 동티 -{Rules.PurifyAmount} (-{PurifyPrice})");
            return true;
        }

        public bool BuyRemove()
        {
            if (Phase != RunPhase.Shop) return false;
            if (Gold < RemovePrice)
            {
                Say("엽전이 모자라다.");
                return false;
            }

            BeginPick(PickMode.Remove, true, RemovePrice,
                onDone: () => { removeCount++; Phase = RunPhase.Shop; },
                onCancel: () => Phase = RunPhase.Shop);
            return true;
        }

        public void LeaveShop()
        {
            if (Phase != RunPhase.Shop) return;
            shopItems.Clear();
            EndNode();
        }

        // ---------------- 이벤트 ----------------

        void BeginEvent()
        {
            CurrentEvent = PickEvent();
            if (CurrentEvent == null)
            {
                Say("아무 일도 일어나지 않았다.");
                EndNode();
                return;
            }

            usedEvents.Add(CurrentEvent.Id);
            eventOptions.Clear();
            foreach (var option in CurrentEvent.Options)
            {
                if (!string.IsNullOrEmpty(option.RequireFlag) && !flags.Contains(option.RequireFlag)) continue;
                if (!string.IsNullOrEmpty(option.HideIfFlag) && flags.Contains(option.HideIfFlag)) continue;
                eventOptions.Add(option);
            }
            if (eventOptions.Count == 0)
            {
                Say($"[이벤트] {CurrentEvent.Title} — 고를 수 있는 선택지가 없다.");
                CurrentEvent = null;
                EndNode();
                return;
            }
            Say($"[이벤트] {CurrentEvent.Title}");
            Phase = RunPhase.Event;
        }

        /// <summary>조건(플래그)에 맞는 이벤트 중 아직 안 나온 것을 무작위로. 다 나왔으면 나온 것 중에서.</summary>
        EventDef PickEvent()
        {
            var fresh = new List<EventDef>();
            var any = new List<EventDef>();
            // 막 단위 런은 막마다 이벤트를 따로 가진다. (1막짜리 런도 ResolveActs가 data.Events를 막에 담아 준다)
            foreach (var e in CurrentAct.Events)
            {
                if (!string.IsNullOrEmpty(e.RequireFlag) && !flags.Contains(e.RequireFlag)) continue;
                any.Add(e);
                if (!usedEvents.Contains(e.Id)) fresh.Add(e);
            }
            var list = fresh.Count > 0 ? fresh : any;
            return list.Count == 0 ? null : list[rng.Next(list.Count)];
        }

        /// <summary>엽전이 모자라면 false (화면에서 버튼을 흐리게 할 때 사용)</summary>
        public bool CanChooseEventOption(int index)
        {
            if (Phase != RunPhase.Event) return false;
            if (index < 0 || index >= eventOptions.Count) return false;
            return Gold >= eventOptions[index].GoldCost;
        }

        /// <summary>index는 EventOptions(지금 보이는 선택지) 기준</summary>
        public void EventChoose(int index)
        {
            if (Phase != RunPhase.Event) return;
            if (index < 0 || index >= eventOptions.Count) return;

            var option = eventOptions[index];
            if (Gold < option.GoldCost)
            {
                Say("엽전이 모자라다.");
                return;
            }
            if (option.GoldCost > 0)
            {
                Gold -= option.GoldCost;
                Say($"[엽전] -{option.GoldCost}");
            }
            if (!string.IsNullOrEmpty(option.ResultText))
            {
                Say(option.ResultText);
                var line = DialogueLine.Parse(option.ResultText);
                if (line.HasSpeaker) OnSpeech?.Invoke(line);
            }

            pendingReward = false;
            pendingRewardGrade = 0;
            pendingFamily = null;
            pendingCommon = false;
            pendingPick = null;
            pendingCombat = null;
            pendingCombatRelic = false;
            lastRollSucceeded = true;
            if (option.Effects != null)
            {
                foreach (var effect in option.Effects) ApplyEffect(effect);
            }

            CurrentEvent = null;
            eventOptions.Clear();

            if (Sanity <= 0)
            {
                Phase = RunPhase.Defeat;
                Say("런이 끝났다.");
                return;
            }
            if (!SettleDongti()) return;

            bool openReward = pendingReward;
            int rewardGrade = pendingRewardGrade;
            string family = pendingFamily;
            bool common = pendingCommon;
            string combat = pendingCombat;
            bool combatRelic = pendingCombatRelic;
            Action finish = () =>
            {
                if (combat != null) StartEventCombat(combat, combatRelic);
                else if (family != null) BeginFamilyReward(family);
                else if (common) BeginCommonReward();
                else if (openReward) BeginReward(rewardGrade);
                else EndNode();
            };

            if (pendingPick.HasValue) BeginPick(pendingPick.Value, false, 0, finish, finish);
            else finish();
        }

        /// <summary>이벤트에서 이어지는 전투. 이기면 보통 전투(또는 엘리트)와 같은 보상 흐름을 탄다.</summary>
        void StartEventCombat(string kind, bool relicAfter)
        {
            var act = CurrentAct;
            bool elite = kind == "elite" && act.Elites.Count > 0;
            currentNode = elite ? NodeType.Elite : NodeType.Battle;
            var pool = elite ? act.Elites : act.NormalEnemies;
            if (pool.Count == 0)
            {
                Say("[경고] 이 막에 싸울 넋이 없어 전투를 건너뛴다.");
                CoreLog.Warn($"[이벤트] {ActIndex + 1}막에 {(elite ? "엘리트" : "일반")} 넋이 없어 이벤트 전투를 건너뛴다.");
                EndNode();
                return;
            }
            relicAfterCombat = relicAfter;
            StartCombat(pool[rng.Next(pool.Count)]);
        }

        void ApplyEffect(EffectDef effect)
        {
            // 성공/실패가 갈리는 효과: Chance로 굴리고, OnFail은 바로 앞 굴림이 실패했을 때만 적용
            if (effect.OnFail && lastRollSucceeded) return;
            if (effect.Chance > 0)
            {
                lastRollSucceeded = rng.Next(100) < effect.Chance;
                if (!lastRollSucceeded) return;
            }

            switch (effect.Type)
            {
                case EffectType.Dongti:
                    if (effect.Amount >= 0) Dongti.Add(effect.Amount); else Dongti.Reduce(-effect.Amount);
                    Say($"[동티] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.Sanity:
                    Sanity = Math.Max(0, Math.Min(MaxSanity, Sanity + effect.Amount));
                    Say($"[정신력] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.MaxSanity:
                    MaxSanity = Math.Max(1, MaxSanity + effect.Amount);
                    Sanity = Math.Min(MaxSanity, Sanity + Math.Max(0, effect.Amount));
                    Say($"[최대 정신력] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.GainCard:
                    if (cardsById.TryGetValue(effect.Arg ?? "", out var card))
                    {
                        int copies = Math.Max(1, effect.Amount);
                        for (int i = 0; i < copies; i++) deck.Add(card);
                        Say($"덱에 [{card.Name}] {copies}장 추가");
                    }
                    else
                    {
                        Say($"[경고] 카드를 찾지 못함: {effect.Arg}");
                        CoreLog.Warn($"[이벤트] {CurrentEvent?.Id}: 카드 id '{effect.Arg}'를 찾지 못했다.");
                    }
                    break;

                case EffectType.SetFlag:
                    flags.Add(effect.Arg ?? "");
                    break;

                case EffectType.OpenReward:
                    pendingReward = true;
                    pendingRewardGrade = Math.Max(pendingRewardGrade, Math.Max(0, Math.Min((int)CardGrade.Rare, effect.Amount)));
                    break;

                case EffectType.Gold:
                    Gold = Math.Max(0, Gold + effect.Amount);
                    Say($"[엽전] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.GainRelic:
                    var relic = data.Relics.FirstOrDefault(r => r.Id == effect.Arg);
                    if (relic == null)
                    {
                        Say($"[경고] 유물을 찾지 못함: {effect.Arg}");
                        CoreLog.Warn($"[이벤트] {CurrentEvent?.Id}: 유물 id '{effect.Arg}'를 찾지 못했다.");
                    }
                    else if (OwnsRelic(relic.Id)) Say($"이미 가진 유물이다: [{relic.Name}]");
                    else AddRelic(relic);
                    break;

                case EffectType.RemoveCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Remove;
                    break;

                case EffectType.UpgradeCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Upgrade;
                    break;

                case EffectType.DuplicateCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Duplicate;
                    break;

                case EffectType.TransformCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Transform;
                    break;

                case EffectType.PickFamilyCard:
                    pendingFamily = (effect.Arg ?? "").Trim();
                    break;

                case EffectType.PickCommonCard:
                    pendingCommon = true;
                    break;

                case EffectType.StartCombat:
                    pendingCombat = effect.Arg == "elite" ? "elite" : "normal";
                    pendingCombatRelic = effect.Amount == 1;
                    break;

                case EffectType.RevealNext:
                    revealedFloor = Math.Max(revealedFloor, Floor + 1 + Rules.MapRevealFloors);
                    Say("점괘가 앞길에 기다리는 넋들을 비춘다.");
                    break;
            }
        }
    }
}
