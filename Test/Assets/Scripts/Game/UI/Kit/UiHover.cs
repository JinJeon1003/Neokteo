using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 마우스를 올리고 뗄 때 콜백을 부른다.
    /// 마우스가 움직여서 들어왔을 때만 바로 Enter를 부른다. 가만히 있는 커서 밑에 새로 나타났으면(화면 전환·카드 도착)
    /// 그 위에서 마우스가 처음 움직일 때 Enter를 부른다.
    /// </summary>
    public sealed class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
    {
        public Action Enter;
        public Action Exit;

        bool pending;   // 커서는 위에 있지만 아직 움직이지 않아 Enter를 미룬 상태
        bool entered;   // Enter를 불렀다 (Exit를 짝 맞춰 부른다)

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.delta.sqrMagnitude > 0f) Fire();
            else pending = true;
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (pending && eventData.delta.sqrMagnitude > 0f) Fire();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pending = false;
            if (!entered) return;
            entered = false;
            if (Exit != null) Exit();
        }

        void OnDisable()
        {
            pending = false;
            entered = false;
        }

        void Fire()
        {
            pending = false;
            if (entered) return;
            entered = true;
            if (Enter != null) Enter();
        }
    }
}
