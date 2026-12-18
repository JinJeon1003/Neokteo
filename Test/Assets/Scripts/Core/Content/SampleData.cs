using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>에셋 없이 바로 테스트하기 위한 샘플 데이터 (1화: 서낭당의 객귀)</summary>
    public static class SampleData
    {
        public static List<CardDef> StarterDeck()
        {
            var soothe = new CardDef { Id = "soothe", Name = "달래기", Type = CardType.Word, Cost = 1, HanDamage = 6,
                Upgraded = new CardDef { Id = "soothe_plus", Name = "달래기+", Type = CardType.Word, Cost = 1, HanDamage = 9 } };
            var empathy = new CardDef { Id = "empathy", Name = "공감", Type = CardType.Word, Cost = 1, HanDamage = 7, MatchEmotion = Emotion.Longing };
            var reassure = new CardDef { Id = "reassure", Name = "안심시키기", Type = CardType.Word, Cost = 1, HanDamage = 7, MatchEmotion = Emotion.Fear };
            var apologize = new CardDef { Id = "apologize", Name = "사과", Type = CardType.Word, Cost = 1, HanDamage = 7, MatchEmotion = Emotion.Resentment };
            var talisman = new CardDef { Id = "talisman", Name = "부적 붙이기", Type = CardType.Talisman, Cost = 1, Ward = 6,
                Upgraded = new CardDef { Id = "talisman_plus", Name = "부적 붙이기+", Type = CardType.Talisman, Cost = 1, Ward = 9 } };
            var breathe = new CardDef { Id = "breathe", Name = "숨 고르기", Type = CardType.Talisman, Cost = 1, Ward = 3, Draw = 1,
                Upgraded = new CardDef { Id = "breathe_plus", Name = "숨 고르기+", Type = CardType.Talisman, Cost = 1, Ward = 5, Draw = 1 } };
            var incense = new CardDef { Id = "incense", Name = "향 피우기", Type = CardType.Offering, Cost = 0, GainPower = 1, Exhaust = true,
                Upgraded = new CardDef { Id = "incense_plus", Name = "향 피우기+", Type = CardType.Offering, Cost = 0, GainPower = 2, Exhaust = true } };
            var guide = new CardDef { Id = "guide", Name = "길 알려 주기", Type = CardType.Word, Cost = 1, HanDamage = 4, ReduceStacks = 3,
                Upgraded = new CardDef { Id = "guide_plus", Name = "길 알려 주기+", Type = CardType.Word, Cost = 1, HanDamage = 6, ReduceStacks = 4 } };
            var oath = new CardDef { Id = "oath", Name = "약속", Type = CardType.Oath, Cost = 1, HanDamage = 14, Debt = 1, Exhaust = true,
                Upgraded = new CardDef { Id = "oath_plus", Name = "약속+", Type = CardType.Oath, Cost = 1, HanDamage = 18, Debt = 1, Exhaust = true } };

            return new List<CardDef>
            {
                soothe, soothe,
                empathy, reassure, apologize,
                talisman, talisman,
                breathe, incense, oath,
                guide
            };
        }

        public static EnemyDef HanSeobang()
        {
            return new EnemyDef
            {
                Id = "han_seobang",
                Name = "한 서방(객귀)",
                MaxHan = 40,
                StartEmotion = Emotion.Longing,
                Pattern = new[]
                {
                    new IntentDef { Type = IntentType.Wail, Value = 6 },
                    new IntentDef { Type = IntentType.Wail, Value = 8 },
                    new IntentDef { Type = IntentType.Shift, NewEmotion = Emotion.Fear },
                    new IntentDef { Type = IntentType.Cling, Value = 1 },
                    new IntentDef { Type = IntentType.Wail, Value = 10 },
                }
            };
        }

        /// <summary>전투 보상으로 나오는 카드 후보</summary>
        public static List<CardDef> RewardPool()
        {
            return new List<CardDef>
            {
                new CardDef { Id = "comfort", Name = "위로", Type = CardType.Word, Cost = 1, HanDamage = 9, MatchEmotion = Emotion.Longing,
                    Upgraded = new CardDef { Id = "comfort_plus", Name = "위로+", Type = CardType.Word, Cost = 1, HanDamage = 13, MatchEmotion = Emotion.Longing } },
                new CardDef { Id = "coax", Name = "어르기", Type = CardType.Word, Cost = 1, HanDamage = 9, MatchEmotion = Emotion.Fear },
                new CardDef { Id = "sincere", Name = "진심 어린 사과", Type = CardType.Word, Cost = 1, HanDamage = 10, MatchEmotion = Emotion.Resentment },
                new CardDef { Id = "big_talisman", Name = "큰 부적", Type = CardType.Talisman, Cost = 2, Ward = 14,
                    Upgraded = new CardDef { Id = "big_talisman_plus", Name = "큰 부적+", Type = CardType.Talisman, Cost = 2, Ward = 20 } },
                new CardDef { Id = "salt", Name = "정화의 소금", Type = CardType.Offering, Cost = 1, Ward = 4, Draw = 2, SanityCost = 2 },
                new CardDef { Id = "resolve", Name = "굳은 다짐", Type = CardType.Oath, Cost = 2, HanDamage = 26, Debt = 2, Exhaust = true,
                    Upgraded = new CardDef { Id = "resolve_plus", Name = "굳은 다짐+", Type = CardType.Oath, Cost = 2, HanDamage = 34, Debt = 2, Exhaust = true } },
                new CardDef { Id = "pat", Name = "어깨 토닥이기", Type = CardType.Talisman, Cost = 1, Ward = 4, ReduceStacks = 2 },
                new CardDef { Id = "incense_bundle", Name = "향 한 줌", Type = CardType.Offering, Cost = 0, GainPower = 2, SanityCost = 3, Exhaust = true },
            };
        }

        /// <summary>일반 전투에 나오는 넋 (1막: 서낭당 길)</summary>
        public static List<EnemyDef> NormalEnemies()
        {
            return new List<EnemyDef>
            {
                new EnemyDef
                {
                    Id = "lost_child", Name = "길 잃은 아이 넋", MaxHan = 28, StartEmotion = Emotion.Fear,
                    Pattern = new[]
                    {
                        new IntentDef { Type = IntentType.Wail, Value = 4 },
                        new IntentDef { Type = IntentType.Cling, Value = 1 },
                        new IntentDef { Type = IntentType.Wail, Value = 6 },
                        new IntentDef { Type = IntentType.Shift, NewEmotion = Emotion.Longing },
                    }
                },
                new EnemyDef
                {
                    Id = "tavern_woman", Name = "주막 아낙 넋", MaxHan = 36, StartEmotion = Emotion.Resentment,
                    Pattern = new[]
                    {
                        new IntentDef { Type = IntentType.Wail, Value = 5 },
                        new IntentDef { Type = IntentType.Shift, NewEmotion = Emotion.Longing },
                        new IntentDef { Type = IntentType.Wail, Value = 7 },
                        new IntentDef { Type = IntentType.Wail, Value = 9 },
                    }
                },
                new EnemyDef
                {
                    Id = "wandering_peddler", Name = "떠도는 장꾼 넋", MaxHan = 32, StartEmotion = Emotion.Longing,
                    Pattern = new[]
                    {
                        new IntentDef { Type = IntentType.Wail, Value = 6 },
                        new IntentDef { Type = IntentType.Wail, Value = 6 },
                        new IntentDef { Type = IntentType.Cling, Value = 1 },
                        new IntentDef { Type = IntentType.Shift, NewEmotion = Emotion.Resentment },
                    }
                },
            };
        }

        /// <summary>1막 보스: 한 서방(객귀)을 더 단단하게</summary>
        public static EnemyDef Boss()
        {
            var e = HanSeobang();
            e.MaxHan = 55;
            return e;
        }

        /// <summary>이벤트 샘플 3종 (구조 시연용. 실제 이벤트는 시나리오 문서 기준으로 교체)</summary>
        public static List<EventDef> Events()
        {
            return new List<EventDef>
            {
                new EventDef
                {
                    Id = "offering_table", Title = "버려진 제물상",
                    Description = "길가에 오래된 제물상이 놓여 있다. 음식은 아직 마르지 않았다.",
                    Options = new[]
                    {
                        new EventOptionDef
                        {
                            Text = "절하고 지나간다 (동티 -10)", ResultText = "조용히 절을 올리고 지나갔다.",
                            Effects = new[] { new EffectDef { Type = EffectType.Dongti, Amount = -10 } }
                        },
                        new EventOptionDef
                        {
                            Text = "제물을 거둔다 (카드 보상, 동티 +15)", ResultText = "제물을 거뒀다. 등 뒤가 서늘하다.",
                            Effects = new[]
                            {
                                new EffectDef { Type = EffectType.Dongti, Amount = 15 },
                                new EffectDef { Type = EffectType.OpenReward },
                            }
                        },
                    }
                },
                new EventDef
                {
                    Id = "weeping_well", Title = "우는 우물",
                    Description = "우물 안에서 누군가 훌쩍이는 소리가 난다.",
                    Options = new[]
                    {
                        new EventOptionDef
                        {
                            Text = "들여다본다 (정신력 -6, 정화의 소금)", ResultText = "물빛 속에서 무언가와 눈이 마주쳤다.",
                            Effects = new[]
                            {
                                new EffectDef { Type = EffectType.Sanity, Amount = -6 },
                                new EffectDef { Type = EffectType.GainCard, Arg = "salt" },
                                new EffectDef { Type = EffectType.SetFlag, Arg = "peeked_well" },
                            }
                        },
                        new EventOptionDef
                        {
                            Text = "못 들은 척 지나간다", ResultText = "발걸음을 서둘렀다.",
                            Effects = new EffectDef[0]
                        },
                    }
                },
                new EventDef
                {
                    Id = "well_echo", Title = "우물가의 메아리", RequireFlag = "peeked_well",
                    Description = "아까 그 우물에서 들었던 울음이 이번엔 이름을 부른다.",
                    Options = new[]
                    {
                        new EventOptionDef
                        {
                            Text = "대답해 준다 (동티 -15)", ResultText = "대답하자 울음이 잦아들었다.",
                            Effects = new[] { new EffectDef { Type = EffectType.Dongti, Amount = -15 } }
                        },
                        new EventOptionDef
                        {
                            Text = "귀를 막는다 (정신력 -4)", ResultText = "귀를 막았지만 소리는 오래 따라왔다.",
                            Effects = new[] { new EffectDef { Type = EffectType.Sanity, Amount = -4 } }
                        },
                    }
                },
                new EventDef
                {
                    Id = "abandoned_bundle", Title = "버려진 보따리",
                    Description = "길가에 묵직한 보따리가 떨어져 있다. 주인은 보이지 않는다.",
                    Options = new[]
                    {
                        new EventOptionDef
                        {
                            Text = "열어 본다 (엽전 +40, 저주 카드 [미련])", ResultText = "엽전이 들어 있었다. 그런데 무언가가 따라붙는다.",
                            Effects = new[]
                            {
                                new EffectDef { Type = EffectType.Gold, Amount = 40 },
                                new EffectDef { Type = EffectType.GainCard, Arg = "regret" },
                            }
                        },
                        new EventOptionDef
                        {
                            Text = "건드리지 않는다", ResultText = "손대지 않고 지나갔다.",
                            Effects = new EffectDef[0]
                        },
                    }
                },
                new EventDef
                {
                    Id = "empty_shrine", Title = "빈 사당",
                    Description = "향 냄새가 남은 작은 사당이다. 누군가 마음의 짐을 내려놓고 간 듯하다.",
                    Options = new[]
                    {
                        new EventOptionDef
                        {
                            Text = "마음을 비운다 (정신력 -5, 카드 1장 없애기)", ResultText = "향을 올리고 오래 앉아 있었다.",
                            Effects = new[]
                            {
                                new EffectDef { Type = EffectType.Sanity, Amount = -5 },
                                new EffectDef { Type = EffectType.RemoveCard },
                            }
                        },
                        new EventOptionDef
                        {
                            Text = "유물을 가져간다 (동티 +20)", ResultText = "사당 한쪽에서 낡은 물건을 집어 들었다.",
                            Effects = new[]
                            {
                                new EffectDef { Type = EffectType.Dongti, Amount = 20 },
                                new EffectDef { Type = EffectType.GainRelic, Arg = "worn_bell" },
                            }
                        },
                        new EventOptionDef
                        {
                            Text = "그냥 나선다", Effects = new EffectDef[0]
                        },
                    }
                },
            };
        }

        /// <summary>보상에는 안 나오지만 이벤트로 얻는 카드 (저주 등)</summary>
        public static List<CardDef> ExtraCards()
        {
            return new List<CardDef>
            {
                new CardDef { Id = "regret", Name = "미련", Type = CardType.Curse, Cost = 0, Unplayable = true },
            };
        }

        /// <summary>엘리트 넋 (샘플)</summary>
        public static List<EnemyDef> Elites()
        {
            return new List<EnemyDef>
            {
                new EnemyDef
                {
                    Id = "hungry_ghost", Name = "굶주린 원귀", MaxHan = 55, StartEmotion = Emotion.Fear,
                    Pattern = new[]
                    {
                        new IntentDef { Type = IntentType.Wail, Value = 7 },
                        new IntentDef { Type = IntentType.Cling, Value = 1 },
                        new IntentDef { Type = IntentType.Wail, Value = 9 },
                        new IntentDef { Type = IntentType.Shift, NewEmotion = Emotion.Resentment },
                        new IntentDef { Type = IntentType.Wail, Value = 12 },
                    }
                },
                new EnemyDef
                {
                    Id = "road_blocker", Name = "길 막는 객귀", MaxHan = 60, StartEmotion = Emotion.Longing,
                    Pattern = new[]
                    {
                        new IntentDef { Type = IntentType.Wail, Value = 8 },
                        new IntentDef { Type = IntentType.Shift, NewEmotion = Emotion.Fear },
                        new IntentDef { Type = IntentType.Wail, Value = 9 },
                        new IntentDef { Type = IntentType.Cling, Value = 1 },
                        new IntentDef { Type = IntentType.Wail, Value = 11 },
                    }
                },
            };
        }

        /// <summary>유물 (샘플)</summary>
        public static List<RelicDef> Relics()
        {
            return new List<RelicDef>
            {
                new RelicDef { Id = "worn_bell", Name = "닳은 방울", Description = "최대 정신력 +10", Effect = RelicEffectType.MaxSanity, Amount = 10 },
                new RelicDef { Id = "red_string", Name = "붉은 끈", Description = "전투 첫 턴 방어 +4", Effect = RelicEffectType.StartWard, Amount = 4 },
                new RelicDef { Id = "small_censer", Name = "작은 향로", Description = "전투 첫 턴 신력 +1", Effect = RelicEffectType.StartPower, Amount = 1 },
                new RelicDef { Id = "honest_scale", Name = "정직한 저울", Description = "빚 1당 동티 증가 -3", Effect = RelicEffectType.DebtDongtiReduction, Amount = 3 },
                new RelicDef { Id = "gold_coin", Name = "금빛 엽전", Description = "전투 골드 보상 +25%", Effect = RelicEffectType.GoldPercent, Amount = 25 },
                // 전투 중에 발동하는 유물 (이름·수치 임시)
                new RelicDef { Id = "cracked_mirror", Name = "깨진 거울", Description = "감정을 맞출 때마다 방어 +2", Effect = RelicEffectType.MatchWard, Amount = 2 },
                new RelicDef { Id = "rotten_knot", Name = "삭은 매듭", Description = "전투마다 처음 감정이 어긋날 때 격앙이 오르지 않는다", Effect = RelicEffectType.MissGuard, Amount = 1 },
                new RelicDef { Id = "bloody_bell", Name = "피 묻은 방울", Description = "정신력이 위기일 때 카드의 한 피해 +3", Effect = RelicEffectType.LowSanityDamage, Amount = 3 },
                new RelicDef { Id = "offering_bowl", Name = "공양 그릇", Description = "공양 비용 -2", Effect = RelicEffectType.OfferingDiscount, Amount = 2 },
                new RelicDef { Id = "heavy_burden", Name = "무거운 짐", Description = "턴마다 신력 +1. 대신 넋이 격앙된 채로 나온다", Effect = RelicEffectType.TurnPowerBurden, Amount = 1 },
            };
        }

        /// <summary>샘플 콘텐츠 전체를 RunData로 묶는다 (에셋 없이 바로 테스트할 때 사용)</summary>
        public static RunData CreateRunData()
        {
            return new RunData
            {
                StarterDeck = StarterDeck(),
                RewardPool = RewardPool(),
                ExtraCards = ExtraCards(),
                NormalEnemies = NormalEnemies(),
                Elites = Elites(),
                Boss = Boss(),
                Events = Events(),
                Relics = Relics(),
            };
        }
    }
}
