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
            UiKit.ButtonClicked = () => Sfx(SoundId.Click);
        }

        void OnDestroy()
        {
            UiKit.ButtonClicked = null;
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

        /// <summary>오른쪽 위 "소리" 버튼과 조절 창. 시작 화면 위에도 보이게 한 번만 만든다.</summary>
        void BuildSoundControls(RectTransform root)
        {
            var btn = UiKit.Btn(root, "소리", Pal.Button, () => soundPanel.SetActive(!soundPanel.activeSelf), 20);
            UiKit.Place((RectTransform)btn.transform, UiKit.TopRight, new Vector2(-16, -20), new Vector2(88, 44));

            var panel = UiKit.Panel(root, Pal.A(Pal.Panel, 0.96f), "SoundPanel");
            panel.raycastTarget = true;
            soundPanel = panel.gameObject;
            UiKit.Place(panel.rectTransform, UiKit.TopRight, new Vector2(-16, -72), new Vector2(380, 236));

            float y = -20f;
            AddVolumeRow(panel.transform, "전체", sound.Master, ref y, v => sound.SetVolumes(v, sound.Music, sound.Effects));
            AddVolumeRow(panel.transform, "음악", sound.Music, ref y, v => sound.SetVolumes(sound.Master, v, sound.Effects));
            AddVolumeRow(panel.transform, "효과음", sound.Effects, ref y, v => sound.SetVolumes(sound.Master, sound.Music, v));

            Button mute = null;
            mute = UiKit.Btn(panel.transform, sound.Muted ? "소리 켜기" : "음소거", sound.Muted ? Pal.ButtonWarm : Pal.Button, () =>
            {
                sound.SetMuted(!sound.Muted);
                mute.GetComponent<Image>().color = sound.Muted ? Pal.ButtonWarm : Pal.Button;
                mute.GetComponentInChildren<Text>().text = sound.Muted ? "소리 켜기" : "음소거";
            }, 18);
            UiKit.Place((RectTransform)mute.transform, UiKit.TopCenter, new Vector2(0f, y - 8f), new Vector2(160, 42));

            soundPanel.SetActive(false);
        }

        void AddVolumeRow(Transform parent, string name, float value, ref float y, Action<float> onChange)
        {
            var label = UiKit.Label(parent, name, 20, Pal.Text, TextAnchor.MiddleLeft);
            UiKit.Place(label.rectTransform, UiKit.TopLeft, new Vector2(20, y), new Vector2(80, 40));

            var slider = MakeSlider(parent, value, onChange);
            UiKit.Place((RectTransform)slider.transform, UiKit.TopLeft, new Vector2(104, y - 13f), new Vector2(250, 14));
            y -= 52f;
        }

        /// <summary>코드로 만드는 가로 슬라이더 (0~1)</summary>
        static Slider MakeSlider(Transform parent, float value, Action<float> onChange)
        {
            var bg = UiKit.Panel(parent, Pal.PanelLight, "Slider");
            bg.raycastTarget = true;

            var fillArea = UiKit.Fill(UiKit.Rect(bg.transform, "FillArea"));
            var fill = UiKit.Panel(fillArea, Pal.Gold, "Fill");
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = UiKit.Fill(UiKit.Rect(bg.transform, "HandleArea"), 10f, 0f, 10f, 0f);
            var handle = UiKit.Dot(handleArea, Pal.Text, "Handle");
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(24f, 10f);   // 높이는 막대보다 10 크게

            var slider = bg.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }
    }
}
