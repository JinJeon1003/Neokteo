using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Neokteo.Game
{
    /// <summary>
    /// 배경 음악과 효과음. 배경 음악은 소스 두 개로 겹쳐 바꾸고(페이드), 효과음은 소스 여러 개를 돌려 쓴다.
    /// 볼륨(전체·음악·효과음)과 음소거는 PlayerPrefs에 남는다.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        const float FadeTime = 1.0f;          // 배경 음악이 바뀌는 시간
        const int SfxVoices = 10;             // 한꺼번에 날 수 있는 효과음 수
        const float SameSoundGap = 0.04f;     // 같은 효과음이 이보다 빨리 겹치면 건너뛴다
        const float PitchJitter = 0.04f;      // 효과음 음높이를 살짝 흔든다 (같은 소리가 덜 거슬리게)

        const string KeyMaster = "Neokteo.Volume.Master";
        const string KeyBgm = "Neokteo.Volume.Bgm";
        const string KeySfx = "Neokteo.Volume.Sfx";
        const string KeyMute = "Neokteo.Volume.Mute";

        SoundBankSO bank;
        readonly Dictionary<SoundId, AudioClip> synth = new Dictionary<SoundId, AudioClip>();
        readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();

        AudioSource[] bgm;          // [0], [1]: 번갈아 쓴다
        readonly float[] bgmFade = new float[2];
        int bgmActive;
        AudioSource[] sfx;
        int nextVoice;

        public float Master { get; private set; }
        public float Music { get; private set; }
        public float Effects { get; private set; }
        public bool Muted { get; private set; }

        public static AudioService Create(GameObject host, SoundBankSO bank)
        {
            var s = host.AddComponent<AudioService>();
            s.Init(bank);
            return s;
        }

        void Init(SoundBankSO soundBank)
        {
            bank = soundBank;
            Master = PlayerPrefs.GetFloat(KeyMaster, 0.8f);
            Music = PlayerPrefs.GetFloat(KeyBgm, 0.6f);
            Effects = PlayerPrefs.GetFloat(KeySfx, 0.8f);
            Muted = PlayerPrefs.GetInt(KeyMute, 0) != 0;

            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            bgm = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                bgm[i] = gameObject.AddComponent<AudioSource>();
                bgm[i].loop = true;
                bgm[i].playOnAwake = false;
                bgm[i].volume = 0f;
            }
            sfx = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++)
            {
                sfx[i] = gameObject.AddComponent<AudioSource>();
                sfx[i].playOnAwake = false;
            }

            // 빈 칸의 임시 합성음은 미리 만들어 둔다 (처음 낼 때 끊기지 않게)
            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
                if (bank == null || bank.Sfx(id) == null) synth[id] = SynthSounds.Make(id);
        }

        // ---------------------------------------------------------------- 효과음

        public void Play(SoundId id, float delay = 0f, float volume = 1f)
        {
            if (delay > 0f) { StartCoroutine(PlayLater(id, delay, volume)); return; }

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < SameSoundGap) return;
            lastPlayed[id] = now;

            var clip = bank != null ? bank.Sfx(id) : null;
            if (clip == null) synth.TryGetValue(id, out clip);
            if (clip == null) return;

            var src = sfx[nextVoice];
            nextVoice = (nextVoice + 1) % sfx.Length;
            src.pitch = 1f + Random.Range(-PitchJitter, PitchJitter);   // 연출용 (게임 결과와 무관)
            src.volume = Mathf.Clamp01(volume) * SfxVolume;
            src.clip = clip;
            src.Play();
        }

        IEnumerator PlayLater(SoundId id, float delay, float volume)
        {
            yield return new WaitForSecondsRealtime(delay);
            Play(id, 0f, volume);
        }

        // ---------------------------------------------------------------- 배경 음악

        public void PlayBgm(BgmId id, int act = 0)
        {
            PlayBgm(bank != null ? bank.Bgm(id, act) : null);
        }

        /// <summary>같은 곡이면 그대로 두고, 다른 곡이면 겹쳐 바꾼다. null이면 조용히 사라진다.</summary>
        public void PlayBgm(AudioClip clip)
        {
            var current = bgm[bgmActive];
            if (clip != null && current.clip == clip && current.isPlaying) return;
            if (clip == null && (current.clip == null || !current.isPlaying)) return;

            bgmActive = 1 - bgmActive;
            var next = bgm[bgmActive];
            next.Stop();
            next.clip = clip;
            bgmFade[bgmActive] = 0f;
            if (clip != null) next.Play();
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime / FadeTime;
            for (int i = 0; i < 2; i++)
            {
                bool on = i == bgmActive && bgm[i].clip != null;
                bgmFade[i] = Mathf.MoveTowards(bgmFade[i], on ? 1f : 0f, step);
                bgm[i].volume = bgmFade[i] * MusicVolume;
                if (!on && bgmFade[i] <= 0f && bgm[i].isPlaying) bgm[i].Stop();
            }
        }

        // ---------------------------------------------------------------- 볼륨

        float SfxVolume => Muted ? 0f : Master * Effects;
        float MusicVolume => Muted ? 0f : Master * Music;

        public void SetVolumes(float master, float music, float effects)
        {
            Master = Mathf.Clamp01(master);
            Music = Mathf.Clamp01(music);
            Effects = Mathf.Clamp01(effects);
            PlayerPrefs.SetFloat(KeyMaster, Master);
            PlayerPrefs.SetFloat(KeyBgm, Music);
            PlayerPrefs.SetFloat(KeySfx, Effects);
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(KeyMute, muted ? 1 : 0);
        }

        void OnDisable()
        {
            PlayerPrefs.Save();
        }
    }
}
