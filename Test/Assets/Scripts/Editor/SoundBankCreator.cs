#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Neokteo.Game;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → Create Sound Bank: Assets/Data/SoundBank.asset을 만들고, 빈 칸에 소리 파일을 이름으로 넣은 뒤
    /// Sounds 칸이 빈 GameDatabase에 연결한다. 이름 규칙은 AudioImportSettings에 있다.
    /// - 효과음: Assets/Audio/Sfx의 SfxId snake_case 이름 (click, node_choose, han_hit…) → sfx○○ 칸
    /// - 배경 음악: Assets/Audio/Bgm의 title, map1·map2…, combat, elite, boss, victory, defeat → bgm○○ 칸
    /// 이미 채운 칸은 건드리지 않으므로 몇 번 눌러도 안전하다. 파일이 없는 효과음 칸은 비워 둔다 (임시 합성음).
    /// </summary>
    public static class SoundBankCreator
    {
        const string BankPath = "Assets/Data/SoundBank.asset";

        /// <summary>배경 음악 칸 이름 → 곡 파일 이름 (확장자 빼고, 대소문자 무시). 막별 지도는 map1, map2…</summary>
        static readonly Dictionary<string, string> BgmNames = new Dictionary<string, string>
        {
            { "bgmTitle", "title" },
            { "bgmCombat", "combat" },
            { "bgmElite", "elite" },
            { "bgmBoss", "boss" },
            { "bgmVictory", "victory" },
            { "bgmDefeat", "defeat" },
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
            EnsureFolders();
            var so = new SerializedObject(bank);
            var missing = new List<string>();
            int filled = FillSfx(so, missing);
            int bgmFilled = FillBgm(so);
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

            Debug.Log($"[Neokteo] {BankPath} {(created ? "만듦" : "있음")} · 효과음 {filled}칸 · 배경 음악 {bgmFilled}칸 채움 · GameDatabase {linked}개에 연결");
            if (missing.Count > 0)
                Debug.Log($"[Neokteo] {AudioImportSettings.SfxFolder}에 없어 임시 합성음을 쓰는 효과음: {string.Join(", ", missing)}");
        }

        /// <summary>빈 배경 음악 칸에 Assets/Audio/Bgm의 곡을 이름으로 넣는다. 막별 지도는 칸이 비어 있을 때만 map1부터 이어진 만큼 채운다.</summary>
        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Audio")) AssetDatabase.CreateFolder("Assets", "Audio");
            if (!AssetDatabase.IsValidFolder(AudioImportSettings.BgmFolder)) AssetDatabase.CreateFolder("Assets/Audio", "Bgm");
            if (!AssetDatabase.IsValidFolder(AudioImportSettings.SfxFolder)) AssetDatabase.CreateFolder("Assets/Audio", "Sfx");
        }

        /// <summary>폴더 안 소리 파일: 이름(확장자 빼고, 소문자) → 클립</summary>
        static Dictionary<string, AudioClip> ClipsIn(string folder)
        {
            var clips = new Dictionary<string, AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) clips[System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant()] = clip;
            }
            return clips;
        }

        /// <summary>빈 효과음 칸(sfx + SfxId 이름)에 Assets/Audio/Sfx의 같은 이름(snake_case) 파일을 넣는다.</summary>
        static int FillSfx(SerializedObject so, List<string> missing)
        {
            var clips = ClipsIn(AudioImportSettings.SfxFolder);
            int filled = 0;
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
            {
                var prop = so.FindProperty("sfx" + id);
                if (prop == null) { Debug.LogWarning("[Neokteo] SoundBankSO에 효과음 칸이 없음: sfx" + id); continue; }
                if (prop.objectReferenceValue != null) continue;
                string file = AudioImportSettings.FileName(id.ToString());
                if (!clips.TryGetValue(file, out var clip)) { missing.Add(file); continue; }
                prop.objectReferenceValue = clip;
                filled++;
            }
            return filled;
        }

        static int FillBgm(SerializedObject so)
        {
            var clips = ClipsIn(AudioImportSettings.BgmFolder);

            int filled = 0;
            foreach (var kv in BgmNames)
            {
                var clipProp = so.FindProperty(kv.Key + ".clip");
                if (clipProp == null || clipProp.objectReferenceValue != null) continue;
                if (!clips.TryGetValue(kv.Value, out var clip)) continue;
                clipProp.objectReferenceValue = clip;
                if (kv.Value == "victory" || kv.Value == "defeat")   // 짧은 끝 곡은 한 번만
                    so.FindProperty(kv.Key + ".playOnce").boolValue = true;
                filled++;
            }

            var maps = so.FindProperty("bgmMapByAct");
            if (maps != null && maps.arraySize == 0)
            {
                for (int act = 1; clips.TryGetValue("map" + act, out var clip); act++)
                {
                    maps.arraySize = act;
                    var t = maps.GetArrayElementAtIndex(act - 1);
                    t.FindPropertyRelative("clip").objectReferenceValue = clip;
                    t.FindPropertyRelative("playOnce").boolValue = false;
                    t.FindPropertyRelative("loopStart").floatValue = 0f;
                    t.FindPropertyRelative("loopEnd").floatValue = 0f;
                    t.FindPropertyRelative("gainDb").floatValue = 0f;
                    t.FindPropertyRelative("fade").floatValue = 0f;
                    filled++;
                }
            }
            return filled;
        }
    }
}
#endif
