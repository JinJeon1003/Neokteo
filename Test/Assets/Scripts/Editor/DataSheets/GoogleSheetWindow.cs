#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 구글 시트 연결. 시트 하나에 탭(cards / enemies / relics / rules / characters / groups / enemy_cards)을 두고
    /// "링크가 있는 모든 사용자: 뷰어"로 공유한 뒤, 탭마다 CSV로 받아 DataSheets/*.csv에 쓰고 바로 가져오기를 한다.
    /// 시트 주소는 이 PC의 EditorPrefs에만 저장한다 (링크만 알면 누구나 볼 수 있으므로 git에 올리지 않는다).
    /// </summary>
    public sealed class GoogleSheetWindow : EditorWindow
    {
        public static readonly string[] Tabs = { "cards", "enemies", "relics", "rules", "characters", "groups", "enemy_cards" };

        static string Key(string name)
        {
            // 프로젝트마다 따로 저장한다
            unchecked
            {
                uint h = 2166136261u;
                foreach (char c in Application.dataPath) h = (h ^ c) * 16777619u;
                return $"Neokteo.GoogleSheet.{h:x8}.{name}";
            }
        }

        public static string SheetId
        {
            get => EditorPrefs.GetString(Key("id"), "");
            set => EditorPrefs.SetString(Key("id"), value ?? "");
        }

        public static string GetGid(string tab) => EditorPrefs.GetString(Key("gid." + tab), "");
        static void SetGid(string tab, string gid) => EditorPrefs.SetString(Key("gid." + tab), gid ?? "");

        // ---- 창 ----

        string sheetInput;
        readonly Dictionary<string, string> gidInput = new Dictionary<string, string>();
        string message;
        MessageType messageType;

        [MenuItem("Neokteo/데이터 시트/구글 시트 연결 설정…", priority = 120)]
        public static void Open()
        {
            var w = GetWindow<GoogleSheetWindow>(true, "구글 시트 연결");
            w.minSize = new Vector2(560, 420);
            w.Load();
        }

        void Load()
        {
            sheetInput = SheetId;
            foreach (var tab in Tabs) gidInput[tab] = GetGid(tab);
            message = null;
        }

        void OnEnable()
        {
            if (sheetInput == null) Load();
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "1. 구글 시트 하나에 탭 7개(cards / enemies / relics / rules / characters / groups / enemy_cards)를 만들고, 내보낸 CSV를 탭마다 업로드합니다\n" +
                "   (파일 → 가져오기 → 업로드 → \"현재 시트 바꾸기\"). 탭 전체를 서식 → 숫자 → 일반 텍스트로 두면 값이 날짜로 바뀌지 않습니다.\n" +
                "2. 공유 → 일반 액세스를 \"링크가 있는 모든 사용자: 뷰어\"로 바꿉니다.\n" +
                "3. 아래에 시트 주소를 붙이고, 탭마다 그 탭을 연 상태의 주소(…#gid=숫자)나 gid 숫자를 붙입니다.\n" +
                "주소는 이 PC에만 저장되고 git에는 올라가지 않습니다.", MessageType.Info);

            EditorGUILayout.Space();
            sheetInput = EditorGUILayout.TextField("시트 주소", sheetInput);
            foreach (var tab in Tabs)
                gidInput[tab] = EditorGUILayout.TextField($"{tab} 탭 (주소 또는 gid)", gidInput.TryGetValue(tab, out var g) ? g : "");

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("저장", GUILayout.Height(28))) Save();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(SheetId)))
                {
                    if (GUILayout.Button("브라우저에서 열기", GUILayout.Height(28)))
                        Application.OpenURL(GoogleSheetLink.EditUrl(SheetId));
                    if (GUILayout.Button("받아서 가져오기", GUILayout.Height(28)))
                    {
                        Save();
                        if (messageType != MessageType.Error) PullMenu();
                    }
                }
            }

            if (!string.IsNullOrEmpty(message))
            {
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox(message, messageType);
            }
        }

        void Save()
        {
            var problems = new List<string>();
            string id = GoogleSheetLink.ParseSheetId(sheetInput);
            if (id == null) problems.Add("시트 주소에서 시트 ID를 찾지 못했다 (…/spreadsheets/d/ID/… 형태)");
            else { SheetId = id; sheetInput = id; }

            foreach (var tab in Tabs)
            {
                string raw = gidInput.TryGetValue(tab, out var g) ? g : "";
                if (string.IsNullOrWhiteSpace(raw)) { SetGid(tab, ""); continue; }
                string gid = GoogleSheetLink.ParseGid(raw);
                if (gid == null) { problems.Add($"{tab}: gid를 찾지 못했다 (탭 주소 끝의 #gid=숫자)"); continue; }
                SetGid(tab, gid);
                gidInput[tab] = gid;
            }

            if (problems.Count > 0) { message = string.Join("\n", problems); messageType = MessageType.Error; }
            else
            {
                var empty = Tabs.Where(t => string.IsNullOrEmpty(GetGid(t))).ToList();
                message = "저장했다." + (empty.Count > 0 ? $" gid가 빈 탭({string.Join(", ", empty)})은 받지 않고 로컬 CSV를 그대로 쓴다." : "");
                messageType = MessageType.Info;
            }
            GUI.FocusControl(null);
        }

        // ---- 받기 ----

        [MenuItem("Neokteo/데이터 시트/구글 시트에서 받아 가져오기", priority = 121)]
        public static void PullMenu()
        {
            string report = Pull();
            if (report == null) return;   // 설정 창을 열었다
            Debug.Log("[구글 시트] " + report);
            EditorUtility.DisplayDialog("구글 시트에서 받아 가져오기", report.Length > 1500 ? report.Substring(0, 1500) + "\n…(나머지는 Console)" : report, "확인");
        }

        /// <summary>탭을 모두 받은 뒤에만 파일을 쓴다 (하나라도 실패하면 아무것도 쓰지 않는다). 그다음 가져오기.</summary>
        static string Pull()
        {
            string id = SheetId;
            var tabs = Tabs.Where(t => !string.IsNullOrEmpty(GetGid(t))).ToList();
            if (string.IsNullOrEmpty(id) || tabs.Count == 0)
            {
                Open();
                return null;
            }

            var received = new Dictionary<string, string>();
            var errors = new List<string>();
            try
            {
                for (int i = 0; i < tabs.Count; i++)
                {
                    string tab = tabs[i];
                    if (EditorUtility.DisplayCancelableProgressBar("구글 시트", $"{tab} 받는 중…", (float)i / tabs.Count))
                        return "취소했다. 아무것도 바꾸지 않았다.";
                    string csv = GoogleSheetLink.Download(id, GetGid(tab), out string error);
                    if (csv == null) errors.Add($"{tab}: {error}");
                    else received[tab] = csv;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (errors.Count > 0)
                return "받기 실패 — 아무것도 바꾸지 않았다.\n\n" + string.Join("\n", errors);

            foreach (var kv in received)
            {
                string path = DataSheets.SheetPath(kv.Key + ".csv");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, kv.Value, new UTF8Encoding(true));   // 엑셀에서도 열 수 있게 BOM
            }

            var skipped = Tabs.Except(tabs).ToList();
            return $"받은 탭: {string.Join(", ", received.Keys)}" +
                   (skipped.Count > 0 ? $"\n받지 않은 탭(로컬 CSV 사용): {string.Join(", ", skipped)}" : "") +
                   "\n\n" + DataSheets.Import();
        }
    }
}
#endif
