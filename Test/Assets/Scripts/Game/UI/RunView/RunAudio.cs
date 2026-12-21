using System;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 소리 (화면에 맞는 배경 음악, 효과음 바로 가기, 오른쪽 위 소리 조절 창)</summary>
    public sealed partial class RunView
    {
        AudioService sound;
        GameObject soundPanel;

        void InitAudio()
        {
            sound = AudioService.Create(gameObject, database != null ? database.sounds : null);
            UiButton.Clicked = () => Sfx(SoundId.Click);
        }

        void OnDestroy()
        {
            UiButton.Clicked = null;
            CoreLog.OnWarning -= LogCoreWarning;
        }

        void Sfx(SoundId id, float delay = 0f, float volume = 1f)
        {
            if (sound != null) sound.Play(id, delay, volume);
        }

        void Bgm(BgmId id)
        {
            if (sound != null) sound.PlayBgm(id, run != null ? run.ActIndex : 0);
        }

        /// <summary>지금 단계에 맞는 배경 음악 (다시 그릴 때마다 부르지만 같은 곡이면 그대로 이어진다)</summary>
        void UpdateBgm()
        {
            if (run == null || titleLayer.gameObject.activeSelf) return;   // 시작 화면은 ShowTitle이 정한다
            switch (run.Phase)
            {
                case RunPhase.Combat:
                    var type = run.Position != null ? run.Position.Type : NodeType.Battle;
                    Bgm(type == NodeType.Boss ? BgmId.Boss : type == NodeType.Elite ? BgmId.Elite : BgmId.Combat);
                    break;
                case RunPhase.Victory: Bgm(BgmId.Victory); break;
                case RunPhase.Defeat: Bgm(BgmId.Defeat); break;
                default: Bgm(BgmId.Map); break;
            }
        }

        // ---------------------------------------------------------------- 소리 조절 창

        /// <summary>오른쪽 위 "소리" 버튼과 조절 창. 시작 화면 위에도 보이게 뼈대에 한 번만 있다.</summary>
        void BindSoundControls(SoundPanelView v)
        {
            soundPanel = v.panel;
            soundPanel.SetActive(false);
            v.toggle.OnClick(() => soundPanel.SetActive(!soundPanel.activeSelf));

            v.master.SetValueWithoutNotify(sound.Master);
            v.music.SetValueWithoutNotify(sound.Music);
            v.effects.SetValueWithoutNotify(sound.Effects);
            v.master.onValueChanged.AddListener(x => sound.SetVolumes(x, sound.Music, sound.Effects));
            v.music.onValueChanged.AddListener(x => sound.SetVolumes(sound.Master, x, sound.Effects));
            v.effects.onValueChanged.AddListener(x => sound.SetVolumes(sound.Master, sound.Music, x));

            Action showMute = () =>
            {
                v.mute.SetPlate(sound.Muted ? Pal.ButtonWarm : Pal.Button);
                v.mute.Label.text = sound.Muted ? "소리 켜기" : "음소거";
            };
            showMute();
            v.mute.OnClick(() => { sound.SetMuted(!sound.Muted); showMute(); });
        }
    }
}
