using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Neokteo.Game
{
    /// <summary>
    /// 배경 음악과 효과음. 배경 음악은 소스 두 개로 겹쳐 바꾸고(페이드), 곡마다 반복 구간·한 번 재생·음량 보정을 따른다.
    /// 효과음은 소스 여러 개를 돌려 쓴다.
    /// 볼륨(전체·음악·효과음)과 음소거는 PlayerPrefs에 남는다.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        const float DefaultFade = 1.0f;       // 배경 음악이 바뀌는 시간 (곡의 fade 칸이 0일 때)
        const int SfxVoices = 10;             // 한꺼번에 날 수 있는 효과음 수
        const float SameSoundGap = 0.04f;     // 같은 효과음이 이보다 빨리 겹치면 건너뛴다
        const float PitchJitter = 0.04f;      // 효과음 음높이를 살짝 흔든다 (같은 소리가 덜 거슬리게)

        const string KeyMaster = "Neokteo.Volume.Master";
        const string KeyBgm = "Neokteo.Volume.Bgm";
        const string KeySfx = "Neokteo.Volume.Sfx";
        const string KeyMute = "Neokteo.Volume.Mute";

        SoundBankSO bank;
        readonly Dictionary<SfxId, AudioClip> synth = new Dictionary<SfxId, AudioClip>();
        readonly Dictionary<SfxId, float> lastPlayed = new Dictionary<SfxId, float>();

        BgmVoice[] bgm;             // [0], [1]: 곡이 바뀔 때 번갈아 쓴다
        readonly float[] bgmFade = new float[2];
        int bgmActive;
        float fadeTime = DefaultFade;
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

            bgm = new BgmVoice[2];
            for (int i = 0; i < 2; i++) bgm[i] = new BgmVoice(gameObject);
            sfx = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++)
            {
                sfx[i] = gameObject.AddComponent<AudioSource>();
                sfx[i].playOnAwake = false;
            }

            // 빈 칸의 임시 합성음은 미리 만들어 둔다 (처음 낼 때 끊기지 않게)
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
                if (bank == null || bank.Sfx(id) == null) synth[id] = SynthSfx.Make(id);
        }

        // ---------------------------------------------------------------- 효과음

        public void PlaySfx(SfxId id, float delay = 0f, float volume = 1f)
        {
            if (delay > 0f) { StartCoroutine(PlaySfxLater(id, delay, volume)); return; }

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

        IEnumerator PlaySfxLater(SfxId id, float delay, float volume)
        {
            yield return new WaitForSecondsRealtime(delay);
            PlaySfx(id, 0f, volume);
        }

        // ---------------------------------------------------------------- 배경 음악

        public void PlayBgm(BgmId id, int act = 0)
        {
            PlayBgm(bank != null ? bank.Bgm(id, act) : null);
        }

        /// <summary>
        /// 같은 곡이면 그대로 두고(한 번 재생 곡은 끝났어도 다시 틀지 않는다), 다른 곡이면 겹쳐 바꾼다.
        /// null이면 조용히 사라진다.
        /// </summary>
        public void PlayBgm(BgmTrack track)
        {
            var clip = track != null ? track.clip : null;
            var current = bgm[bgmActive];
            if (clip != null && current.Clip == clip && (current.IsPlaying || track.playOnce)) return;
            if (clip == null && (current.Clip == null || !current.IsPlaying)) return;

            fadeTime = track != null && track.fade > 0f ? track.fade : DefaultFade;
            bgmActive = 1 - bgmActive;
            bgmFade[bgmActive] = 0f;
            bgm[bgmActive].Start(track);
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime / fadeTime;
            for (int i = 0; i < 2; i++)
            {
                var v = bgm[i];
                bool on = i == bgmActive && v.Clip != null;
                bgmFade[i] = Mathf.MoveTowards(bgmFade[i], on ? 1f : 0f, step);
                v.SetVolume(bgmFade[i] * v.Gain * MusicVolume);
                if (!on && bgmFade[i] <= 0f && v.IsPlaying) v.Stop();
                v.KeepLooping();
            }
        }

        /// <summary>
        /// 배경 음악 한 줄. 반복 구간이 있으면 소스 두 개를 오디오 시계(dspTime)에 맞춰 번갈아 예약해
        /// 구간 끝에서 구간 시작으로 샘플 단위로 이어 붙인다. 한 바퀴 앞서 예약하므로 프레임이 멈춰도(창 전환 등) 끊기지 않는다.
        /// </summary>
        sealed class BgmVoice
        {
            const double StartDelay = 0.05;   // 예약 재생을 걸 여유 (초)

            readonly AudioSource[] src = new AudioSource[2];
            BgmTrack track;
            bool region;          // 반복 구간을 쓰는가
            int startSample, endSample;
            double segmentLength; // 구간 한 바퀴 (초)
            double nextSwap;      // 다음 소스가 이어받는 dspTime
            int playing;          // 지금 소리 내는 소스

            public BgmVoice(GameObject host)
            {
                for (int i = 0; i < 2; i++)
                {
                    src[i] = host.AddComponent<AudioSource>();
                    src[i].playOnAwake = false;
                    src[i].volume = 0f;
                }
            }

            public AudioClip Clip => src[0].clip;
            public bool IsPlaying => src[0].isPlaying || src[1].isPlaying;
            public float Gain => track != null ? track.Gain : 1f;

            public void SetVolume(float v) { src[0].volume = v; src[1].volume = v; }

            /// <summary>멈추고 반복 예약도 끊는다 (다시 틀려면 Start).</summary>
            public void Stop() { src[0].Stop(); src[1].Stop(); region = false; }

            public void Start(BgmTrack t)
            {
                Stop();
                track = t;
                var clip = t != null ? t.clip : null;
                src[0].clip = clip;
                src[1].clip = clip;
                playing = 0;
                if (clip == null) { region = false; return; }

                int total = clip.samples;
                startSample = Mathf.Clamp(Mathf.RoundToInt(t.loopStart * clip.frequency), 0, total - 1);
                endSample = t.loopEnd > 0f ? Mathf.Clamp(Mathf.RoundToInt(t.loopEnd * clip.frequency), startSample + 1, total) : total;
                region = !t.playOnce && (startSample > 0 || endSample < total);
                segmentLength = (double)(endSample - startSample) / clip.frequency;

                src[0].loop = !t.playOnce && !region;
                src[1].loop = false;
                src[0].timeSamples = 0;
                if (!region) { src[0].Play(); return; }

                // 첫 바퀴는 곡 처음부터 구간 끝까지, 그 뒤로는 구간만
                double t0 = AudioSettings.dspTime + StartDelay;
                src[0].PlayScheduled(t0);
                nextSwap = t0 + (double)endSample / clip.frequency;
                src[0].SetScheduledEndTime(nextSwap);
                Schedule(1, nextSwap);
            }

            /// <summary>소스 i를 구간 시작부터 at에 틀고 한 바퀴 뒤에 멈추게 예약한다.</summary>
            void Schedule(int i, double at)
            {
                src[i].Stop();
                src[i].timeSamples = startSample;
                src[i].PlayScheduled(at);
                src[i].SetScheduledEndTime(at + segmentLength);
            }

            /// <summary>이어받기가 지났으면 다음 바퀴를 예약한다. 너무 오래 멈춰 두 바퀴를 놓쳤으면 구간 시작부터 다시 건다.</summary>
            public void KeepLooping()
            {
                if (!region || Clip == null) return;
                double now = AudioSettings.dspTime;
                if (now < nextSwap) return;

                if (now >= nextSwap + segmentLength)
                {
                    nextSwap = now + StartDelay;
                    Schedule(1 - playing, nextSwap);
                }
                playing = 1 - playing;
                nextSwap += segmentLength;
                Schedule(1 - playing, nextSwap);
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
