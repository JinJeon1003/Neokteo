#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Neokteo.Game;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → Create Sound Bank: Assets/Data/SoundBank.asset을 만들고 빈 효과음 칸에
    /// Assets/Audio/Kenney의 추천 소리를 넣은 뒤, Sounds 칸이 빈 GameDatabase에 연결한다.
    /// 이미 채운 칸은 건드리지 않으므로 몇 번 눌러도 안전하다. 추천이 없는 칸은 비워 둔다 (임시 합성음).
    /// </summary>
    public static class SoundBankCreator
    {
        const string BankPath = "Assets/Data/SoundBank.asset";
        const string Kenney = "Assets/Audio/Kenney";

        /// <summary>칸 이름(SoundBankSO 필드) → 추천 소리 경로. 바꾸고 싶으면 에셋에서 직접 바꾼다.</summary>
        static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>
        {
            { "click", Kenney + "/interface-sounds/click_002.ogg" },
            { "nodeChoose", Kenney + "/impact-sounds/impactWood_light_002.ogg" },
            { "cardPlay", Kenney + "/rpg-audio/bookFlip2.ogg" },
            { "hanHit", Kenney + "/impact-sounds/impactSoft_heavy_000.ogg" },
            { "matchHit", Kenney + "/impact-sounds/impactBell_heavy_000.ogg" },
            { "playerHit", Kenney + "/impact-sounds/impactPunch_heavy_000.ogg" },
            { "coin", Kenney + "/rpg-audio/handleCoins.ogg" },
        };

        [MenuItem("Neokteo/Create Sound Bank")]
        public static void CreateSoundBank()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");

            var bank = AssetDatabase.LoadAssetAtPath<SoundBankSO>(BankPath);
            bool created = bank == null;
            if (created)
            {
                bank = ScriptableObject.CreateInstance<SoundBankSO>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }

            // 빈 칸만 채운다
            var so = new SerializedObject(bank);
            int filled = 0;
            var missing = new List<string>();
            foreach (var kv in Defaults)
            {
                var prop = so.FindProperty(kv.Key);
                if (prop == null || prop.objectReferenceValue != null) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(kv.Value);
                if (clip == null) { missing.Add(kv.Value); continue; }
                prop.objectReferenceValue = clip;
                filled++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bank);

            // Sounds 칸이 빈 GameDatabase에 연결
            int linked = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:GameDatabaseSO"))
            {
                var db = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (db == null || db.sounds != null) continue;
                db.sounds = bank;
                EditorUtility.SetDirty(db);
                linked++;
            }

            AssetDatabase.SaveAssets();
            Selection.activeObject = bank;
            EditorGUIUtility.PingObject(bank);

            Debug.Log($"[Neokteo] {BankPath} {(created ? "만듦" : "있음")} · 효과음 {filled}칸 채움 · GameDatabase {linked}개에 연결");
            foreach (var m in missing) Debug.LogWarning("[Neokteo] 추천 소리를 찾지 못해 칸을 비워 둠: " + m);
        }
    }
}
#endif
