using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    // 전투 시작·끝(Sync)과 전투 입력, 테스트용 치트
    public sealed partial class RunController
    {
        // ---------------- 전투 ----------------

        void StartCombat(params EnemyDef[] enemies)
        {
            // 동티가 '예고' 단계 이상이면 넋이 처음부터 격앙된 채로 나온다.
            int startAgitation = Dongti.Value >= Dongti.AlertAt ? 1 : 0;
            // 무거운 짐: 신력을 더 받는 대신 넋이 격앙된 채로 나온다.
            if (RelicSum(RelicEffectType.TurnPowerBurden) > 0) startAgitation += Rules.BurdenStartAgitation;
            currentEnemies = enemies;

            int bonusWard = RelicSum(RelicEffectType.StartWard);
            int bonusPower = RelicSum(RelicEffectType.StartPower);
            // 이벤트로 준비해 둔 유리함 (한 번 쓰면 사라짐)
            if (flags.Remove("lit_shrine"))
            {
                bonusWard += Rules.LitShrineWard;
                Say($"밝힌 불이 지켜 준다. 방어 +{Rules.LitShrineWard}");
            }
            if (currentNode == NodeType.Boss && flags.Contains("last_table_prepared"))
            {
                bonusWard += Rules.LastTableWard;
                Say($"정성껏 차린 굿상이 힘이 된다. 방어 +{Rules.LastTableWard}");
            }

            Combat = new CombatEngine(deck, enemies, Sanity, MaxSanity, rng, startAgitation, Rules)
            {
                BonusStartWard = bonusWard,
                BonusStartPower = bonusPower,
                Relics = relics.ToArray(),
                HasFlag = flag => flags.Contains(flag),
                PlayerName = Character.Name,
            };
            Combat.OnLog += Say;
            Combat.OnEvent += e =>
            {
                OnCombatEvent?.Invoke(e);
                if (e.Type == CombatEventType.Speech && e.Line.HasSpeaker) OnSpeech?.Invoke(e.Line);
            };
            Combat.OnDebtGained += debt =>
            {
                int perDebt = Math.Max(0, Rules.DongtiPerDebt - RelicSum(RelicEffectType.DebtDongtiReduction));
                int amount = perDebt * debt;
                Dongti.Add(amount);
                Say($"[동티] +{amount} (빚)");
            };
            Phase = RunPhase.Combat;
            Combat.Begin();
        }

        // ---------------- 전투 입력 ----------------
        // 화면·봇은 엔진(Combat)을 직접 부르지 않고 이 함수들을 쓴다. 끝나면 Sync로 전투 종료를 런에 반영한다.

        /// <summary>손패의 카드를 넋에게 낸다 (비우면 Target). 낼 수 없으면 false.</summary>
        public bool PlayCard(int handIndex, EnemyUnit enemy = null)
        {
            if (Phase != RunPhase.Combat || Combat == null) return false;
            bool played = Combat.PlayCard(handIndex, enemy);
            Sync();
            return played;
        }

        /// <summary>턴을 마친다. 넋들이 행동한 뒤 다음 내 턴이 온다.</summary>
        public void EndTurn()
        {
            if (Phase != RunPhase.Combat || Combat == null) return;
            Combat.EndTurn();
            Sync();
        }

        /// <summary>넋의 예고된 호소를 공양으로 막는다 (비우면 Target). 막을 수 없으면 false.</summary>
        public bool PayBlock(EnemyUnit enemy = null)
        {
            if (Phase != RunPhase.Combat || Combat == null) return false;
            bool paid = Combat.PayBlock(enemy);
            Sync();
            return paid;
        }

        /// <summary>전투가 끝났으면 다음 단계로 넘긴다. 전투 입력 함수가 부른다.</summary>
        void Sync()
        {
            if (Phase != RunPhase.Combat || Combat == null) return;

            if (Combat.Phase == CombatPhase.Defeat)
            {
                Sanity = 0;
                Phase = RunPhase.Defeat;
                Say("런이 끝났다.");
                return;
            }

            if (Combat.Phase == CombatPhase.Victory)
            {
                Sanity = Combat.Sanity;
                Combat = null;
                // 마지막 보스를 이기면 시즌 완주: 동티가 차 있어도 발동하지 않는다
                bool finalBoss = currentNode == NodeType.Boss && ActIndex >= acts.Count - 1;
                if (!finalBoss && !SettleDongti()) return;

                foreach (var enemy in currentEnemies)
                    if (!string.IsNullOrEmpty(enemy.SetFlagOnVictory)) flags.Add(enemy.SetFlagOnVictory);

                if (currentNode == NodeType.Boss)
                {
                    if (finalBoss)
                    {
                        Phase = RunPhase.Victory;
                        Say($"{CurrentAct.Name}을(를) 마쳤다. 시즌을 완주했다!");
                        return;
                    }
                    // 막 보스: 유물 고르기 → 카드 보상을 받은 뒤 다음 막으로
                    Say($"{CurrentAct.Name}을(를) 마쳤다.");
                    actClearedPending = true;
                }

                GrantCombatRewards();
                MaybeBlueFire();
                if (currentNode == NodeType.Boss && BeginRelicPick()) return;
                BeginReward();
            }
        }

        // ---------------- 테스트용 치트 ----------------

        /// <summary>[테스트] 얻을 수 있는 모든 카드 (강화된 카드 포함)</summary>
        public IEnumerable<CardDef> CheatCards => cardsById.Values;

        /// <summary>[테스트] 모든 유물 (이벤트 전용 포함)</summary>
        public IReadOnlyList<RelicDef> CheatRelics => data.Relics;

        public bool OwnsRelicId(string id) => OwnsRelic(id);

        /// <summary>
        /// [테스트] 카드를 덱에 넣는다. 저장 지점에도 넣어 이어하기 뒤에도 남는다.
        /// 전투 중이면 지금 전투의 덱에는 들어가지 않고 다음 전투부터 나온다.
        /// </summary>
        public bool CheatAddCard(string id)
        {
            if (id == null || !cardsById.TryGetValue(id, out var card)) return false;
            deck.Add(card);
            checkpoint?.Deck.Add(card.Id);
            CheckpointVersion++;
            Say($"[치트] 카드 추가: {card.Name}");
            return true;
        }

        /// <summary>[테스트] 전투 중 내 턴에 카드를 손패에 바로 넣는다. 이번 전투에만 있고 덱에는 남지 않는다.</summary>
        public bool CheatAddCardToHand(string id)
        {
            if (Phase != RunPhase.Combat || Combat == null) return false;
            if (id == null || !cardsById.TryGetValue(id, out var card)) return false;
            return Combat.CheatAddToHand(card);
        }

        /// <summary>
        /// [테스트] 지금 전투를 넋 count명과의 전투로 처음부터 다시 시작한다. 첫 넋은 지금 넋이고, 나머지는 이 막의 일반 넋에서 고른다.
        /// 보상은 지금 칸 그대로다. 저장에는 남지 않아 이어하기를 하면 원래 전투로 돌아간다.
        /// </summary>
        public bool CheatFightGroup(int count)
        {
            var pool = CurrentAct.NormalEnemies;
            if (Phase != RunPhase.Combat || Combat == null || pool.Count == 0) return false;
            var group = new EnemyDef[Math.Max(1, Math.Min(count, CombatEngine.MaxEnemies))];
            group[0] = currentEnemies[0];
            for (int i = 1; i < group.Length; i++) group[i] = pool[rng.Next(pool.Count)];
            Say($"[치트] 넋 {group.Length}명과 다시 마주한다.");
            StartCombat(group);
            return true;
        }

        /// <summary>[테스트] 유물을 얻는다. 저장 지점에도 넣는다. 전투 중이면 지금 전투에도 바로 적용한다.</summary>
        public bool CheatAddRelic(string id)
        {
            var relic = data.Relics.FirstOrDefault(r => r.Id == id);
            if (relic == null || OwnsRelic(id)) return false;
            AddRelic(relic);
            if (checkpoint != null)
            {
                checkpoint.Relics.Add(relic.Id);
                if (relic.Effect == RelicEffectType.MaxSanity)   // 불러올 때 최대 정신력은 저장값을 그대로 쓴다
                {
                    checkpoint.MaxSanity += relic.Amount;
                    checkpoint.Sanity += relic.Amount;
                }
            }
            CheckpointVersion++;
            if (Combat != null && Phase == RunPhase.Combat) Combat.Relics = relics.ToArray();
            Say($"[치트] 유물 추가: {relic.Name}");
            return true;
        }
    }
}
