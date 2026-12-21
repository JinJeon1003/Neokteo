using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>굿판 쉼터 화면</summary>
    public sealed class RestView : MonoBehaviour
    {
        public RestOptionView[] options;     // 쉬기·정화·강화 (RunController.RestOptions 차례)
    }
}
