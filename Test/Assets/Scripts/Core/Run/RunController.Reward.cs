using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    // 전투 보상, 보스 유물 고르기, 덱에서 카드 고르기(제거·강화·복제·변환)
    public sealed partial class RunController
    {
        // ---------------- 보상 ----------------

        /// <summary>
        /// 카드 보상을 펼친다. 보스(1·2막)는 BossRewardMinGrade 이상, 엘리트는 엘리트 비중 + 고급 이상 보장,
        /// 그 밖(일반 전투·이벤트)은 보통 비중. minGrade를 주면 그 등급 이상만 (이벤트의 보상 열기).
        /// </summary>
        void BeginReward(int minGrade = 0)
        {
            rewardChoices.Clear();
            var pool = new List<CardDef>(data.RewardPool);
            bool elite = currentNode == NodeType.Elite;
            if (currentNode == NodeType.Boss) minGrade = Math.Max(minGrade, Rules.BossRewardMinGrade);
            int[] weights = elite ? EliteGradeWeights : RewardGradeWeights;
            int guaranteed = elite ? Rules.EliteGuaranteedUncommon : 0;

            for (int i = 0; i < Rules.RewardChoices && pool.Count > 0; i++)
            {
                int min = i < guaranteed ? Math.Max(minGrade, (int)CardGrade.Uncommon) : minGrade;
                int j = PickGradedIndex(pool, weights, min);
                rewardChoices.Add(pool[j]);
                pool.RemoveAt(j);
            }
            Phase = RunPhase.Reward;
        }

        /// <summary>계열 카드 고르기 (이벤트). family가 비면 덱에 가장 많은 계열. 계열 카드가 없으면 보통 보상.</summary>
        void BeginFamilyReward(string family)
        {
            if (string.IsNullOrEmpty(family)) family = MainFamily();
            var pool = family == null ? new List<CardDef>() : data.RewardPool.Where(c => c.Family == family).ToList();
            if (pool.Count == 0)
            {
                Say(family == null ? "덱에 계열 카드가 없다. 보통 보상을 고른다." : $"[{family}] 계열 카드가 없다. 보통 보상을 고른다.");
                BeginReward();
                return;
            }
            Say($"[{family}] 계열 카드 중에서 고른다.");
            OfferCards(pool);
        }

        /// <summary>공용 카드 (캐릭터 카드와 겹치는 것은 빼고). 상점의 공용 칸과 이벤트에서만 나온다.</summary>
        List<CardDef> CommonCards() => data.CommonRewardPool.Where(c => !data.RewardPool.Contains(c)).ToList();

        /// <summary>공용 카드 고르기 (이벤트). 공용 카드가 없으면 보통 보상.</summary>
        void BeginCommonReward()
        {
            var pool = CommonCards();
            if (pool.Count == 0) BeginReward();
            else OfferCards(pool);
        }

        /// <summary>pool에서 보통 등급 비중으로 RewardChoices장을 뽑아 보상 화면을 연다 (pool은 줄어든다)</summary>
        void OfferCards(List<CardDef> pool)
        {
            rewardChoices.Clear();
            for (int i = 0; i < Rules.RewardChoices && pool.Count > 0; i++)
            {
                int j = PickGradedIndex(pool, RewardGradeWeights, 0);
                rewardChoices.Add(pool[j]);
                pool.RemoveAt(j);
            }
            Phase = RunPhase.Reward;
        }

        /// <summary>덱에 가장 많은 계열 (같으면 이름 순으로 앞). 없으면 null.</summary>
        string MainFamily()
        {
            return deck.Where(c => !string.IsNullOrEmpty(c.Family))
                       .GroupBy(c => c.Family)
                       .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                       .Select(g => g.Key).FirstOrDefault();
        }

        int[] RewardGradeWeights => new[] { Rules.RewardGradeWeightCommon, Rules.RewardGradeWeightUncommon, Rules.RewardGradeWeightRare };
        int[] EliteGradeWeights => new[] { Rules.EliteGradeWeightCommon, Rules.EliteGradeWeightUncommon, Rules.EliteGradeWeightRare };

        /// <summary>
        /// 등급을 먼저 굴리고 그 등급 카드 중 하나를 고른다 (계열 가중치는 그 안에서). minGrade 이상만 보되,
        /// 그런 카드가 없으면 한 단계씩 내린다. 후보의 등급이 하나뿐이면 등급을 굴리지 않아 예전 결과를 지킨다.
        /// </summary>
        int PickGradedIndex(List<CardDef> pool, int[] weights, int minGrade)
        {
            var idx = new List<int>();
            for (int g = Math.Min(minGrade, (int)CardGrade.Rare); g >= 0 && idx.Count == 0; g--)
                for (int i = 0; i < pool.Count; i++)
                    if ((int)pool[i].Grade >= g) idx.Add(i);
            if (idx.Count == 0) return rng.Next(pool.Count);

            var present = idx.Select(i => (int)pool[i].Grade).Distinct().OrderBy(g => g).ToList();
            if (present.Count > 1)
            {
                int total = present.Sum(g => Math.Max(0, weights[g]));
                int chosen;
                if (total <= 0) chosen = present[rng.Next(present.Count)];
                else
                {
                    int roll = rng.Next(total);
                    chosen = present[present.Count - 1];
                    foreach (int g in present)
                    {
                        roll -= Math.Max(0, weights[g]);
                        if (roll < 0) { chosen = g; break; }
                    }
                }
                idx = idx.Where(i => (int)pool[i].Grade == chosen).ToList();
            }

            var sub = idx.Select(i => pool[i]).ToList();
            return idx[PickRewardIndex(sub)];
        }

        /// <summary>
        /// 보상 카드 하나를 고른다. 덱에 같은 계열 카드가 있으면 그 카드의 비중이 FamilyRewardBonusPercent만큼 크다.
        /// 비중이 모두 같으면 예전과 같은 방식(rng.Next(개수))으로 골라 같은 시드의 결과를 지킨다.
        /// </summary>
        int PickRewardIndex(List<CardDef> pool)
        {
            int bonus = Rules.FamilyRewardBonusPercent;
            var families = new HashSet<string>();
            if (bonus > 0)
                foreach (var c in deck)
                    if (!string.IsNullOrEmpty(c.Family)) families.Add(c.Family);

            bool Boosted(CardDef c) => !string.IsNullOrEmpty(c.Family) && families.Contains(c.Family);
            if (families.Count == 0 || !pool.Exists(Boosted)) return rng.Next(pool.Count);

            int total = 0;
            foreach (var c in pool) total += 100 + (Boosted(c) ? bonus : 0);
            int roll = rng.Next(total);
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= 100 + (Boosted(pool[i]) ? bonus : 0);
                if (roll < 0) return i;
            }
            return pool.Count - 1;
        }

        public void PickReward(int index)
        {
            if (Phase != RunPhase.Reward) return;
            if (index < 0 || index >= rewardChoices.Count) return;

            var card = rewardChoices[index];
            deck.Add(card);
            Say($"덱에 [{card.Name}] 추가");
            LastGold = 0;
            EndNode();
        }

        public void SkipReward()
        {
            if (Phase != RunPhase.Reward) return;
            Say("카드를 받지 않고 지나간다.");
            LastGold = 0;
            EndNode();
        }

        // ---------------- 보스 유물 고르기 ----------------

        /// <summary>막 보스를 이긴 뒤 유물 후보를 뽑는다. 고를 것이 없으면 false.</summary>
        bool BeginRelicPick()
        {
            relicChoices.Clear();
            var pool = data.Relics.Where(r => !r.EventOnly && !OwnsRelic(r.Id)).ToList();
            for (int i = 0; i < Rules.BossRelicChoices && pool.Count > 0; i++)
            {
                int j = rng.Next(pool.Count);
                relicChoices.Add(pool[j]);
                pool.RemoveAt(j);
            }
            if (relicChoices.Count == 0) return false;
            Phase = RunPhase.RelicPick;
            return true;
        }

        public void PickRelic(int index)
        {
            if (Phase != RunPhase.RelicPick) return;
            if (index < 0 || index >= relicChoices.Count) return;
            AddRelic(relicChoices[index]);
            relicChoices.Clear();
            BeginReward();
        }

        public void SkipRelic()
        {
            if (Phase != RunPhase.RelicPick) return;
            Say("유물을 받지 않고 지나간다.");
            relicChoices.Clear();
            BeginReward();
        }

        void GrantCombatRewards()
        {
            bool elite = currentNode == NodeType.Elite;
            int baseGold = elite
                ? rng.Next(Rules.GoldEliteMin, Rules.GoldEliteMax + 1)
                : rng.Next(Rules.GoldNormalMin, Rules.GoldNormalMax + 1);
            if (position?.Group != null) baseGold += Rules.GoldGroupBonus;   // 넋 묶음 칸
            LastGold = AddGold(baseGold);
            Say($"엽전 +{LastGold}");
            if (elite || relicAfterCombat) GrantRandomRelic();
            relicAfterCombat = false;
        }

        /// <summary>엄마 혼의 숨은 도움: 전투 뒤 가끔 푸른 불이 정신력을 조금 회복시킨다.</summary>
        void MaybeBlueFire()
        {
            if (currentNode == NodeType.Boss) return;
            if (rng.Next(100) >= Rules.BlueFireChance) return;
            Sanity = Math.Min(MaxSanity, Sanity + Rules.BlueFireHeal);
            Say($"어디선가 푸른 불이 일렁인다. 누가 도와주나 봐요. (정신력 +{Rules.BlueFireHeal})");
        }

        /// <summary>동티가 100이면 발동: 정신력 피해를 입고 게이지가 되돌아간다. 쓰러지면 false.</summary>
        bool SettleDongti()
        {
            if (Dongti.Value < Dongti.Max) return true;

            Sanity = Math.Max(0, Sanity - Rules.DongtiTriggerSanityLoss);
            Dongti.Reduce(Dongti.Value - Rules.DongtiResetTo);
            Say($"[동티 발동] 정신력 -{Rules.DongtiTriggerSanityLoss}, 동티 {Rules.DongtiResetTo}로 되돌아간다.");

            if (Sanity <= 0)
            {
                Phase = RunPhase.Defeat;
                Say("런이 끝났다.");
                return false;
            }
            return true;
        }

        // ---------------- 카드 고르기 (제거 / 강화) ----------------

        /// <summary>변환 결과: 같은 등급의 다른 보상 카드 (강화형·같은 카드 제외). 없으면 다른 보상 카드 아무거나.</summary>
        CardDef TransformTarget(CardDef card)
        {
            bool Same(CardDef c) => c.Id == card.Id || (c.Upgraded != null && c.Upgraded.Id == card.Id);
            var pool = data.RewardPool.Where(c => !Same(c) && c.Grade == card.Grade).ToList();
            if (pool.Count == 0) pool = data.RewardPool.Where(c => !Same(c)).ToList();
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        /// <summary>지금 고르는 용도에서 선택할 수 있는 카드인지</summary>
        public bool IsPickable(CardDef card)
        {
            switch (PickMode)
            {
                case PickMode.Remove: return true;
                case PickMode.Upgrade: return card.Upgraded != null;
                case PickMode.Transform: return true;   // 저주도 바꿀 수 있다
                default: return card.Type != CardType.Curse;   // 복제: 저주는 복제 불가
            }
        }

        void BeginPick(PickMode mode, bool cancelable, int cost, Action onDone, Action onCancel)
        {
            PickMode = mode;
            if (!deck.Any(IsPickable))
            {
                Say(mode == PickMode.Remove ? "없앨 카드가 없다."
                    : mode == PickMode.Upgrade ? "강화할 카드가 없다."
                    : mode == PickMode.Transform ? "바꿀 카드가 없다." : "복제할 카드가 없다.");
                var next = onCancel ?? onDone;
                next?.Invoke();
                return;
            }

            PickCancelable = cancelable;
            pickCost = cost;
            pickDone = onDone;
            pickCancel = onCancel;
            Phase = RunPhase.CardPick;
        }

        /// <summary>index는 Deck 기준</summary>
        public void PickDeckCard(int index)
        {
            if (Phase != RunPhase.CardPick) return;
            if (index < 0 || index >= deck.Count) return;

            var card = deck[index];
            if (!IsPickable(card)) return;

            if (PickMode == PickMode.Remove)
            {
                deck.RemoveAt(index);
                Say($"[{card.Name}]을(를) 덱에서 없앴다.");
            }
            else if (PickMode == PickMode.Upgrade)
            {
                deck[index] = card.Upgraded;
                Say($"[{card.Name}] → [{card.Upgraded.Name}]");
            }
            else if (PickMode == PickMode.Transform)
            {
                var into = TransformTarget(card);
                if (into == null) Say($"[{card.Name}]은(는) 바뀌지 않았다. (바꿀 카드가 없다)");
                else
                {
                    deck[index] = into;
                    Say($"[{card.Name}] → [{into.Name}] (변환)");
                }
            }
            else
            {
                deck.Add(card);
                Say($"[{card.Name}]을(를) 한 장 더 얻었다.");
            }

            Gold -= pickCost;
            var done = pickDone;
            ClearPick();
            done?.Invoke();
        }

        public void CancelPick()
        {
            if (Phase != RunPhase.CardPick || !PickCancelable) return;
            var cancel = pickCancel;
            ClearPick();
            cancel?.Invoke();
        }

        void ClearPick()
        {
            pickCost = 0;
            pickDone = null;
            pickCancel = null;
        }
    }
}
