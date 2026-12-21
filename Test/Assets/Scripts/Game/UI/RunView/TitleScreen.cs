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

            var v = Instantiate(UiLibrarySO.Instance.title, titleLayer, false);
            v.atmosphere.SetTheme(-1);
            StartCoroutine(FlickerRoutine(v.fire));

            // 이어하기는 저장이 있을 때만
            bool hasRun = useSave && SaveService.HasRun;
            v.continueButton.gameObject.SetActive(hasRun);
            v.continueButton.OnClick(ContinueRun);
            v.startButton.SetPlate(hasRun ? Pal.Button : Pal.ButtonWarm);
            v.startButton.OnClick(StartFromTitle);
            v.quitButton.OnClick(QuitGame);

            // 막 바로 가기 (테스트): 처음 덱으로 그 막의 1층부터 새로 시작한다
            bool actSelect = showActSelect && Debug.isDebugBuild;   // 출시 빌드(Development Build 끔)에서는 항상 숨긴다
            v.actSelect.SetActive(actSelect);
            if (actSelect)
            {
                var acts = LoadRunData().ResolveActs();
                for (int i = 0; i < acts.Count; i++)
                {
                    int act = i;
                    var b = UiKit.Clone(v.actButton);
                    b.Label.text = acts[i].Name;
                    b.OnClick(() => ShowCharacterSelect(id => { HideTitle(); NewRunAt(act, id); }));
                }
            }

            v.notice.text = titleNotice ?? "";
            titleNotice = null;
            v.stats.text = $"프로토타입 · 시즌 1\n런 {profile.Runs}회 · 완주 {profile.Wins}회";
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
