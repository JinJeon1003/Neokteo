using System;
using System.IO;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>
    /// 저장 파일 읽기·쓰기. persistentDataPath 아래 두 파일을 쓴다.
    ///   profile.json : 런과 상관없이 남는 기록 (첫 클리어, 통계, 영구 플래그)
    ///   run.json     : 진행 중인 런 (런이 끝나면 지운다)
    /// 쓰기는 임시 파일에 쓴 뒤 바꿔 끼우고, 직전 파일을 .bak으로 하나 남긴다.
    /// 읽다가 깨져 있으면 .bak을 대신 읽는다.
    /// </summary>
    public static class SaveService
    {
        const string RunFile = "run.json";
        const string ProfileFile = "profile.json";

        static string Dir => Application.persistentDataPath;
        static string RunPath => Path.Combine(Dir, RunFile);
        static string ProfilePath => Path.Combine(Dir, ProfileFile);

        // ---------------- 런 ----------------

        public static bool HasRun => File.Exists(RunPath) || File.Exists(RunPath + ".bak");

        public static void SaveRun(RunSave save)
        {
            if (save != null) Write(RunPath, JsonUtility.ToJson(save, true));
        }

        public static RunSave LoadRun()
        {
            return Read<RunSave>(RunPath);
        }

        public static void DeleteRun()
        {
            TryDelete(RunPath);
            TryDelete(RunPath + ".bak");
            TryDelete(RunPath + ".tmp");
        }

        // ---------------- 프로필 ----------------

        /// <summary>없거나 읽을 수 없으면 새 프로필</summary>
        public static ProfileSave LoadProfile()
        {
            var p = Read<ProfileSave>(ProfilePath);
            if (p == null) return new ProfileSave();
            if (p.Flags == null) p.Flags = new System.Collections.Generic.List<string>();
            return p;
        }

        public static void SaveProfile(ProfileSave profile)
        {
            if (profile != null) Write(ProfilePath, JsonUtility.ToJson(profile, true));
        }

        // ---------------- 공통 ----------------

        static void Write(string path, string json)
        {
            string tmp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(tmp, json);
                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
                else File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[저장] {path} 저장 실패: {e.Message}");
            }
        }

        static T Read<T>(string path) where T : class
        {
            return TryRead<T>(path) ?? TryRead<T>(path + ".bak");
        }

        static T TryRead<T>(string path) where T : class
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                return string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<T>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[저장] {path} 읽기 실패: {e.Message}");
                return null;
            }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception e) { Debug.LogWarning($"[저장] {path} 삭제 실패: {e.Message}"); }
        }
    }
}
