using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 시작 화면</summary>
    public sealed partial class RunView
    {
        void ShowTitle()
        {
            showDeck = false;
            HideTooltip();
            UiKit.Clear(titleLayer);
            titleLayer.gameObject.SetActive(true);
            Bgm(BgmId.Title);

            var bg = UiKit.Panel(titleLayer, Pal.Bg, "TitleBg", false);
            UiKit.Fill(bg.rectTransform);
            bg.raycastTarget = true;   // 뒤 화면 클릭 막기
            Atmosphere.Create(bg.transform, -1, false);

            // 제목 뒤 달: 번지는 달무리 + 옅은 원판
            var halo = UiKit.Panel(bg.transform, Pal.A(Pal.ActTheme(-1).Glow, 0.13f), "MoonHalo", false);
            halo.sprite = UiKit.Soft;
            UiKit.Place(halo.rectTransform, UiKit.Center, new Vector2(0, 170), new Vector2(1100, 1100));
            var moon = UiKit.Dot(bg.transform, Pal.A(Pal.Text, 0.06f), "Moon");
            UiKit.Place(moon.rectTransform, UiKit.Center, new Vector2(0, 170), new Vector2(560, 560));
            var fire = UiKit.Dot(bg.transform, Pal.BlueFire, "BlueFire");
            UiKit.Place(fire.rectTransform, UiKit.Center, new Vector2(300, 60), new Vector2(46, 46));
            var fireGlow = UiKit.Panel(fire.transform, Pal.A(Pal.BlueFire, 0.35f), "Glow", false);   // 불빛 번짐 (불을 따라 움직인다)
            fireGlow.sprite = UiKit.Soft;
            UiKit.Place(fireGlow.rectTransform, UiKit.Center, Vector2.zero, new Vector2(260, 260));
            fireGlow.transform.SetAsFirstSibling();
            StartCoroutine(FlickerRoutine(fire));

            var logo = UiKit.Label(bg.transform, "넋터", 160, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Brush(logo);
            logo.gameObject.AddComponent<Outline>().effectColor = Pal.A(Pal.BlueFire, 0.22f);   // 푸른 테 번짐
            logo.GetComponent<Outline>().effectDistance = new Vector2(3, -3);
            logo.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(4, -4);
            UiKit.Place(logo.rectTransform, UiKit.Center, new Vector2(0, 200), new Vector2(900, 200));
            var sub = UiKit.Label(bg.transform, "넋들의 한을 풀어 주는 길", 32, Pal.TextDim);
            UiKit.Place(sub.rectTransform, UiKit.Center, new Vector2(0, 70), new Vector2(1000, 50));

            // 버튼: 이어하기(저장이 있을 때만) / 새 런 시작 / 종료
            float y = -70f;
            if (useSave && SaveService.HasRun)
            {
                var cont = UiKit.Btn(bg.transform, "이어하기", Pal.ButtonWarm, ContinueRun, 32);
                UiKit.Place((RectTransform)cont.transform, UiKit.Center, new Vector2(0, y), new Vector2(320, 84));
                y -= 104f;
            }
            var start = UiKit.Btn(bg.transform, "새 런 시작", useSave && SaveService.HasRun ? Pal.Button : Pal.ButtonWarm, StartFromTitle, 30);
            UiKit.Place((RectTransform)start.transform, UiKit.Center, new Vector2(0, y), new Vector2(320, 84));
            y -= 104f;
            var quit = UiKit.Btn(bg.transform, "종료", Pal.Button, QuitGame, 28);
            UiKit.Place((RectTransform)quit.transform, UiKit.Center, new Vector2(0, y + 6f), new Vector2(320, 72));

            // 막 바로 가기 (테스트): 처음 덱으로 그 막의 1층부터 새로 시작한다
            if (showActSelect && Debug.isDebugBuild)   // 출시 빌드(Development Build 끔)에서는 항상 숨긴다
            {
                var acts = LoadRunData().ResolveActs();
                var head = UiKit.Label(bg.transform, "막 바로 가기 (테스트)", 20, Pal.TextDim, TextAnchor.MiddleLeft);
                UiKit.Place(head.rectTransform, UiKit.BottomLeft, new Vector2(24, 24 + acts.Count * 60f), new Vector2(300, 30));
                for (int i = 0; i < acts.Count; i++)
                {
                    int act = i;
                    var b = UiKit.Btn(bg.transform, acts[i].Name, Pal.Button, () => ShowCharacterSelect(id => { HideTitle(); NewRunAt(act, id); }), 20);
                    UiKit.Place((RectTransform)b.transform, UiKit.BottomLeft, new Vector2(24, 24 + (acts.Count - 1 - i) * 60f), new Vector2(260, 52));
                }
            }

            if (!string.IsNullOrEmpty(titleNotice))
            {
                var notice = UiKit.Label(bg.transform, titleNotice, 22, Pal.Danger);
                UiKit.Place(notice.rectTransform, UiKit.BottomCenter, new Vector2(0, 70), new Vector2(1200, 70));
                titleNotice = null;
            }

            string stats = $"런 {profile.Runs}회 · 완주 {profile.Wins}회";
            var ver = UiKit.Label(bg.transform, "프로토타입 · 시즌 1\n" + stats, 20, Pal.A(Pal.TextDim, 0.6f), TextAnchor.LowerRight);
            UiKit.Place(ver.rectTransform, UiKit.BottomRight, new Vector2(-24, 16), new Vector2(400, 60));
        }

        void HideTitle()
        {
            titleLayer.gameObject.SetActive(false);
            UiKit.Clear(titleLayer);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>새 런은 진행 중인 저장을 덮어쓴다. 캐릭터를 고르는 화면으로 간다.</summary>
        void StartFromTitle()
        {
            ShowCharacterSelect(id => { HideTitle(); NewRunAt(0, id); });
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>시작 화면의 푸른 불이 천천히 일렁인다.</summary>
        IEnumerator FlickerRoutine(Image img)
        {
            var rt = img.rectTransform;
            Vector2 origin = rt.anchoredPosition;
            Color c = img.color;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (img == null) yield break;
                c.a = 0.45f + 0.25f * Mathf.Sin(t * 2.3f) + 0.08f * Mathf.Sin(t * 7.1f);
                img.color = c;
                rt.anchoredPosition = origin + new Vector2(6f * Mathf.Sin(t * 0.9f), 8f * Mathf.Sin(t * 1.3f));
                yield return null;
            }
        }
    }
}
