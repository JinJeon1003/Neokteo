using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>넋(적) 데이터 에셋. Create → Neokteo → Enemy</summary>
    [CreateAssetMenu(menuName = "Neokteo/Enemy", fileName = "NewEnemy")]
    public sealed class EnemyDataSO : ScriptableObject
    {
        [Serializable]
        public struct StatusEntry
        {
            [Tooltip("Player = 주인공, Enemy = 이 넋 자신")] public StatusTarget target;
            public StatusKind kind;
            [Tooltip("주는피해·받는피해는 음수도 된다")] public int amount;
            [Tooltip("0이면 전투 내내")] public int turns;
        }

        /// <summary>행동의 앞부분 종류. 에셋에 번호로 저장된다</summary>
        public enum IntentType { Attack, Cling, Shift, Status }

        /// <summary>넋 카드 하나를 에셋에 담는 꼴</summary>
        [Serializable]
        public struct IntentEntry
        {
            [Tooltip("넋 카드 에셋. 넣으면 아래 칸 대신 이 카드를 쓴다 (enemies.csv 패턴의 #id)")]
            public EnemyCardDataSO card;
            public IntentType type;
            public int value;
            [Tooltip("호소 전용: 2 이상이면 이 호소를 이만큼 잇따라 한다 (연타)")]
            public int hits;
            public bool hasNewEmotion;
            public Emotion newEmotion;
            [Tooltip("호소 전용: 0보다 크면 정신력을 이만큼 치르고 이 호소를 막을 수 있음 (공양)")]
            [FormerlySerializedAs("blockCost")] public int appeaseCost;
            [Tooltip("행동한 뒤 함께 붙이는 버프·디버프")]
            public StatusEntry[] statuses;

            public EnemyCardDef ToDef()
            {
                if (card != null) return card.ToDef();
                var abilities = new List<Ability>();
                if (type == IntentType.Attack)
                {
                    abilities.Add(Ability.Attack(value));
                    if (hits > 1) abilities.Add(Ability.MultiHit(hits));
                }
                else if (type == IntentType.Cling)
                    abilities.Add(Ability.Attach(new StatusModule { Target = StatusTarget.Player, Kind = StatusKind.DrawDown, Amount = value, Turns = 1 }));
                else if (type == IntentType.Shift && hasNewEmotion) abilities.Add(Ability.ToEmotion(newEmotion));
                foreach (var s in statuses ?? new StatusEntry[0])
                    abilities.Add(Ability.Attach(new StatusModule { Target = s.target, Kind = s.kind, Amount = s.amount, Turns = s.turns }));
                return new EnemyCardDef { Abilities = abilities.ToArray(), AppeaseCost = appeaseCost };
            }

            public static IntentEntry From(EnemyCardDef d)
            {
                return new IntentEntry
                {
                    type = d.IsAttack ? IntentType.Attack : d.IsCling ? IntentType.Cling : d.NewEmotion.HasValue ? IntentType.Shift : IntentType.Status,
                    value = d.IsAttack ? d.AttackAmount : d.IsCling ? d.Abilities[0].Status.Amount : 0,
                    hits = d.HitCount > 1 ? d.HitCount : 0,
                    appeaseCost = d.AppeaseCost,
                    hasNewEmotion = d.NewEmotion.HasValue, newEmotion = d.NewEmotion ?? Emotion.Longing,
                    statuses = Array.ConvertAll(d.Statuses, m => new StatusEntry
                    {
                        target = m.Target, kind = m.Kind, amount = m.Amount, turns = m.Turns,
                    }),
                };
            }
        }

        [Serializable]
        public struct StackEntry
        {
            public string name;
            [Tooltip("넋의 행동이 끝날 때마다 +N")] public int gainPerTurn;
            [Tooltip("호소가 정신력에 피해를 줄 때마다 +N (방어로 다 막으면 안 쌓임)")] public int gainOnDamage;
            [Tooltip("쌓인 수 1당 호소 피해 +N")] public int damagePerStack;
            [Tooltip("0이면 폭발 없음. 이 수에 닿으면 폭발하고 0으로 돌아감")] public int threshold;
            [Tooltip("폭발 피해 (방어로 막을 수 있음)")] public int burstDamage;
        }

        [Serializable]
        public struct SummonEntry
        {
            public string minionName;
            [Tooltip("소환수 한 마리의 한")] public int minionHan;
            [Tooltip("소환수 한 마리가 매 턴 주는 정신력 피해")] public int minionDamage;
            [Tooltip("전투 시작 때 이미 있는 수 (군집 전투용)")] public int initialMinions;
            [Tooltip("N턴마다 소환 (0이면 추가 소환 없음)")] public int summonEvery;
            public int summonCount;
            [Tooltip("동시에 존재할 수 있는 최대 수")] public int maxMinions;
            [Tooltip("소환수를 모두 처치하면 본체가 약점을 드러내는 턴 수 (0이면 없음)")] public int exposedTurns;
            [Tooltip("약점 노출 중 받는 피해 비율(%) 예: 200")] public int exposedPercent;
        }

        public string id;
        public string displayName;
        [Tooltip("넋 그림: 기본 자세 (비우면 임시 넋불로 표시)")]
        public Sprite art;
        [Tooltip("넋 그림: 호소(공격)할 때 (비우면 기본 그림)")]
        public Sprite artAttack;
        [Tooltip("넋 그림: 매달림·감정 변화 등 공격이 아닌 행동 (비우면 기본 그림)")]
        public Sprite artCast;
        [Tooltip("넋 그림: 맞을 때 (비우면 기본 그림)")]
        public Sprite artHit;
        [Tooltip("그림(art)이 없을 때 쓸 모습 프리팹 (Prefabs/Figures/Looks, 비우면 감정 색 넋불)")]
        public Neokteo.Game.UI.EnemyLookView lookPrefab;
        public int maxHan = 40;
        public Emotion startEmotion;
        public IntentEntry[] pattern;
        [Tooltip("첫 행동만 고정하고 그 뒤로는 섞어서 쓴다 (한 바퀴에 한 번씩). enemies.csv 행동방식 칸")]
        public bool shuffle;
        [Tooltip("초반 넋: 지도의 첫 층·초반 구간 전투에만 나온다 (일반 넋 전용, enemies.csv 초반 칸)")]
        public bool early;

        [Header("기믹 (쓰지 않으면 체크 해제)")]
        public bool hasStack;
        public StackEntry stack;
        public bool hasSummon;
        public SummonEntry summon;
        [Tooltip("넋이 매 턴 쌓는 방어 (카드 피해를 먼저 막아 줌)")]
        public int wardPerTurn;
        [Tooltip("매 턴 시작에 플레이어가 얻는 방어 (엄마 혼의 도움)")]
        public int allyWardPerTurn;
        [Tooltip("이 플래그가 있으면 도움이 더 커짐")]
        public string allyWardBonusFlag;
        public int allyWardBonus;

        [Header("대사 (한 줄씩. 화자는 \"달래: ...\" 처럼 글 앞에 적는다)")]
        public string[] introLines;
        public string[] halfLines;
        public string[] outroLines;

        [Header("복선 반영 (아래 플래그 중 하나라도 있으면 Alt 대사를 대신 쓴다)")]
        public string[] altFlags;
        public string[] altIntroLines;
        public string[] altHalfLines;

        [Header("스토리 연결")]
        [Tooltip("이기면 이 플래그를 기록한다 (복선용)")]
        public string setFlagOnVictory;
        [Tooltip("한이 풀린 뒤 이어지는 다음 단계 (2단계 보스)")]
        public EnemyDataSO nextPhase;

        public EnemyDef ToDef()
        {
            return ToDef(0);
        }

        // 다음 단계가 서로 물려 있어도 무한 반복하지 않게 깊이를 제한한다.
        EnemyDef ToDef(int depth)
        {
            return new EnemyDef
            {
                Id = id,
                Name = displayName,
                MaxHan = maxHan,
                StartEmotion = startEmotion,
                Early = early,
                Pattern = (pattern ?? new IntentEntry[0]).Select(p => p.ToDef()).ToArray(),
                Shuffle = shuffle,
                Stack = hasStack ? new StackTraitDef
                {
                    Name = stack.name, GainPerTurn = stack.gainPerTurn, GainOnDamage = stack.gainOnDamage,
                    DamagePerStack = stack.damagePerStack, Threshold = stack.threshold, BurstDamage = stack.burstDamage
                } : null,
                Summon = hasSummon ? new SummonTraitDef
                {
                    MinionName = summon.minionName, MinionHan = summon.minionHan, MinionDamage = summon.minionDamage,
                    InitialMinions = summon.initialMinions, SummonEvery = summon.summonEvery,
                    SummonCount = summon.summonCount, MaxMinions = summon.maxMinions,
                    ExposedTurns = summon.exposedTurns, ExposedPercent = summon.exposedPercent
                } : null,
                WardPerTurn = wardPerTurn,
                AllyWardPerTurn = allyWardPerTurn,
                AllyWardBonusFlag = allyWardBonusFlag,
                AllyWardBonus = allyWardBonus,
                IntroLines = introLines,
                HalfLines = halfLines,
                OutroLines = outroLines,
                AltFlags = altFlags,
                AltIntroLines = altIntroLines,
                AltHalfLines = altHalfLines,
                SetFlagOnVictory = setFlagOnVictory,
                NextPhase = (nextPhase != null && depth < 3) ? nextPhase.ToDef(depth + 1) : null
            };
        }
    }
}
