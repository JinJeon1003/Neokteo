using UnityEngine;

namespace Neokteo.Game
{
    /// <summary>효과음 종류. 새 소리는 끝에 추가한다 (SoundBankSO 칸과 SynthSounds도 함께 늘린다).</summary>
    public enum SoundId
    {
        Click,        // 버튼
        NodeChoose,   // 지도에서 칸 고르기
        CardPlay,     // 카드 냄
        HanHit,       // 한을 깎음
        MatchHit,     // 감정이 맞아 한을 크게 깎음
        PlayerHit,    // 달래가 맞음
        Ward,         // 방어를 얻음
        Enraged,      // 넋이 폭주
        Relic,        // 유물 발동
        Coin,         // 엽전을 얻음
        Victory,      // 한이 풀렸다 (전투 승리)
        Defeat,       // 정신을 잃었다
    }

    /// <summary>배경 음악이 바뀌는 자리</summary>
    public enum BgmId { Title, Map, Combat, Elite, Boss, Victory, Defeat }

    /// <summary>
    /// 소리 칸 모음. Create → Neokteo → Sound Bank, GameDatabase의 Sounds 칸에 연결한다.
    /// 효과음 칸이 비면 코드로 만든 임시 합성음, 배경 음악 칸이 비면 조용하다.
    /// </summary>
    [CreateAssetMenu(menuName = "Neokteo/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBankSO : ScriptableObject
    {
        [Header("배경 음악 (비우면 조용)")]
        public AudioClip bgmTitle;
        [Tooltip("막마다 지도·보상·쉼터·이벤트·상점 음악. 막 수보다 적으면 마지막 것을 쓴다")]
        public AudioClip[] bgmMapByAct;
        public AudioClip bgmCombat;
        [Tooltip("비우면 일반 전투 음악")]
        public AudioClip bgmElite;
        [Tooltip("비우면 일반 전투 음악")]
        public AudioClip bgmBoss;
        public AudioClip bgmVictory;
        public AudioClip bgmDefeat;

        [Header("효과음 (비우면 임시 합성음)")]
        public AudioClip click;
        public AudioClip nodeChoose;
        public AudioClip cardPlay;
        public AudioClip hanHit;
        public AudioClip matchHit;
        public AudioClip playerHit;
        public AudioClip ward;
        public AudioClip enraged;
        public AudioClip relic;
        public AudioClip coin;
        public AudioClip victory;
        public AudioClip defeat;

        public AudioClip Sfx(SoundId id)
        {
            switch (id)
            {
                case SoundId.Click: return click;
                case SoundId.NodeChoose: return nodeChoose;
                case SoundId.CardPlay: return cardPlay;
                case SoundId.HanHit: return hanHit;
                case SoundId.MatchHit: return matchHit;
                case SoundId.PlayerHit: return playerHit;
                case SoundId.Ward: return ward;
                case SoundId.Enraged: return enraged;
                case SoundId.Relic: return relic;
                case SoundId.Coin: return coin;
                case SoundId.Victory: return victory;
                case SoundId.Defeat: return defeat;
                default: return null;
            }
        }

        public AudioClip Bgm(BgmId id, int act)
        {
            switch (id)
            {
                case BgmId.Title: return bgmTitle;
                case BgmId.Map:
                    if (bgmMapByAct == null || bgmMapByAct.Length == 0) return null;
                    return bgmMapByAct[Mathf.Clamp(act, 0, bgmMapByAct.Length - 1)];
                case BgmId.Combat: return bgmCombat;
                case BgmId.Elite: return bgmElite != null ? bgmElite : bgmCombat;
                case BgmId.Boss: return bgmBoss != null ? bgmBoss : bgmCombat;
                case BgmId.Victory: return bgmVictory;
                case BgmId.Defeat: return bgmDefeat;
                default: return null;
            }
        }
    }
}
