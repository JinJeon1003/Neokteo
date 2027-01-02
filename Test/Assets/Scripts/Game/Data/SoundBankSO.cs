using UnityEngine;
using UnityEngine.Serialization;

namespace Neokteo.Game
{
    /// <summary>효과음 종류. 새 소리는 끝에 추가한다 (SoundBankSO의 sfx○○ 칸, Sfx(), SynthSfx도 함께 늘린다).</summary>
    public enum SfxId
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
    /// 배경 음악 한 곡과 재생 방식. 숫자 칸은 0이면 기본값이라, 인스펙터에서 새로 늘린 칸도 그대로 쓸 수 있다.
    /// </summary>
    [System.Serializable]
    public sealed class BgmTrack
    {
        public AudioClip clip;
        [Tooltip("켜면 한 번만 재생하고 끝난다 (승리·패배처럼 짧은 곡)")]
        public bool playOnce;
        [Tooltip("반복 구간 시작(초). 첫 재생은 곡 처음부터, 끝에 닿으면 여기로 돌아온다. 0이면 곡 처음")]
        [Min(0f)] public float loopStart;
        [Tooltip("반복 구간 끝(초). 끝의 페이드아웃·잔향을 잘라 낼 때 쓴다. 0이면 곡 끝")]
        [Min(0f)] public float loopEnd;
        [Tooltip("음량 보정(dB). 곡마다 크기가 다를 때 줄인다. 0이면 그대로")]
        [Range(-24f, 0f)] public float gainDb;
        [Tooltip("이 곡으로 바뀔 때 겹치는 시간(초). 0이면 기본 1초")]
        [Min(0f)] public float fade;

        public float Gain => Mathf.Pow(10f, gainDb / 20f);
    }

    /// <summary>
    /// 소리 칸 모음. Create → Neokteo → Sound Bank, GameDatabase의 Sounds 칸에 연결한다.
    /// 효과음 칸이 비면 코드로 만든 임시 합성음, 배경 음악 칸이 비면 조용하다.
    /// </summary>
    [CreateAssetMenu(menuName = "Neokteo/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBankSO : ScriptableObject
    {
        [Header("배경 음악 (비우면 조용, 곡 파일은 Assets/Audio/Bgm)")]
        public BgmTrack bgmTitle = new BgmTrack();
        [Tooltip("막마다 지도·보상·쉼터·이벤트·상점 음악. 막 수보다 적으면 마지막 것을 쓴다")]
        public BgmTrack[] bgmMapByAct = new BgmTrack[0];
        public BgmTrack bgmCombat = new BgmTrack();
        [Tooltip("비우면 일반 전투 음악")]
        public BgmTrack bgmElite = new BgmTrack();
        [Tooltip("비우면 일반 전투 음악")]
        public BgmTrack bgmBoss = new BgmTrack();
        public BgmTrack bgmVictory = new BgmTrack { playOnce = true };
        public BgmTrack bgmDefeat = new BgmTrack { playOnce = true };

        [Header("효과음 (비우면 임시 합성음, 소리 파일은 Assets/Audio/Sfx)")]
        [FormerlySerializedAs("click")] public AudioClip sfxClick;
        [FormerlySerializedAs("nodeChoose")] public AudioClip sfxNodeChoose;
        [FormerlySerializedAs("cardPlay")] public AudioClip sfxCardPlay;
        [FormerlySerializedAs("hanHit")] public AudioClip sfxHanHit;
        [FormerlySerializedAs("matchHit")] public AudioClip sfxMatchHit;
        [FormerlySerializedAs("playerHit")] public AudioClip sfxPlayerHit;
        [FormerlySerializedAs("ward")] public AudioClip sfxWard;
        [FormerlySerializedAs("enraged")] public AudioClip sfxEnraged;
        [FormerlySerializedAs("relic")] public AudioClip sfxRelic;
        [FormerlySerializedAs("coin")] public AudioClip sfxCoin;
        [FormerlySerializedAs("victory")] public AudioClip sfxVictory;
        [FormerlySerializedAs("defeat")] public AudioClip sfxDefeat;

        public AudioClip Sfx(SfxId id)
        {
            switch (id)
            {
                case SfxId.Click: return sfxClick;
                case SfxId.NodeChoose: return sfxNodeChoose;
                case SfxId.CardPlay: return sfxCardPlay;
                case SfxId.HanHit: return sfxHanHit;
                case SfxId.MatchHit: return sfxMatchHit;
                case SfxId.PlayerHit: return sfxPlayerHit;
                case SfxId.Ward: return sfxWard;
                case SfxId.Enraged: return sfxEnraged;
                case SfxId.Relic: return sfxRelic;
                case SfxId.Coin: return sfxCoin;
                case SfxId.Victory: return sfxVictory;
                case SfxId.Defeat: return sfxDefeat;
                default: return null;
            }
        }

        /// <summary>그 자리의 곡. 곡 파일이 없으면 null (조용).</summary>
        public BgmTrack Bgm(BgmId id, int act)
        {
            switch (id)
            {
                case BgmId.Title: return Has(bgmTitle);
                case BgmId.Map:
                    if (bgmMapByAct == null || bgmMapByAct.Length == 0) return null;
                    return Has(bgmMapByAct[Mathf.Clamp(act, 0, bgmMapByAct.Length - 1)]);
                case BgmId.Combat: return Has(bgmCombat);
                case BgmId.Elite: return Has(bgmElite) ?? Has(bgmCombat);
                case BgmId.Boss: return Has(bgmBoss) ?? Has(bgmCombat);
                case BgmId.Victory: return Has(bgmVictory);
                case BgmId.Defeat: return Has(bgmDefeat);
                default: return null;
            }
        }

        static BgmTrack Has(BgmTrack t) => t != null && t.clip != null ? t : null;
    }
}
