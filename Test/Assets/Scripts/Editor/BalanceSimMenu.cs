#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Neokteo.Core;
using Neokteo.Game;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → 밸런스 시뮬레이션: 지금 에셋 데이터로 자동 플레이 봇(AutoPlayer)을 여러 번 돌려
    /// 프로젝트 폴더의 BalanceReport/report.json에 통계를 쓴다. 에셋은 바꾸지 않는다.
    /// </summary>
    public static class BalanceSimMenu
    {
        const int Runs = 200;
        const int StartSeed = 1000;
        const string OutDir = "BalanceReport";

        [MenuItem("Neokteo/밸런스 시뮬레이션 (200런)")]
        public static void RunSim()
        {
            var db = FindDatabase();
            if (db == null)
            {
                EditorUtility.DisplayDialog("밸런스 시뮬레이션", "GameDatabase 에셋을 찾지 못했습니다.", "확인");
                return;
            }
            var data = db.BuildRunData();
            if (data == null) return;   // BuildRunData가 이유를 로그로 남긴다

            string path = RunOne(data, null, "report.json", "밸런스 시뮬레이션");
            if (path != null) EditorUtility.RevealInFinder(path);
        }

        /// <summary>
        /// 보상 풀의 계열마다 봇이 그 계열을 노리게 해서 200런씩 돌린다.
        /// BalanceReport/report_build_순번.json (meta.targetFamily에 계열 이름)과 Console에 계열별 승률을 남긴다.
        /// </summary>
        [MenuItem("Neokteo/밸런스 시뮬레이션 (빌드별 200런)")]
        public static void RunBuildSims()
        {
            var db = FindDatabase();
            if (db == null)
            {
                EditorUtility.DisplayDialog("밸런스 시뮬레이션", "GameDatabase 에셋을 찾지 못했습니다.", "확인");
                return;
            }
            var data = db.BuildRunData();
            if (data == null) return;

            var families = new System.Collections.Generic.List<string>();
            foreach (var c in data.RewardPool)
                if (!string.IsNullOrEmpty(c.Family) && !families.Contains(c.Family)) families.Add(c.Family);
            if (families.Count == 0)
            {
                EditorUtility.DisplayDialog("밸런스 시뮬레이션", "보상 풀에 계열이 정해진 카드가 없습니다.", "확인");
                return;
            }

            var lines = new System.Text.StringBuilder("[Neokteo] 빌드별 시뮬레이션 결과\n");
            for (int i = 0; i < families.Count; i++)
            {
                string path = RunOne(data, families[i], $"report_build_{i + 1}.json", $"빌드 [{families[i]}] ({i + 1}/{families.Count})");
                if (path == null) break;   // 취소
                lines.AppendLine($"{families[i]}: {Path.GetFileName(path)}");
            }
            Debug.Log(lines.ToString());
        }

        /// <summary>시뮬레이션 한 묶음을 돌려 파일로 쓴다. 취소하면 null.</summary>
        static string RunOne(RunData data, string family, string fileName, string title)
        {
            var sim = new BalanceSim(data, firstClear: false, targetFamily: family);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bool cancelled = false;
            try
            {
                sim.Run(StartSeed, Runs, done =>
                {
                    cancelled = EditorUtility.DisplayCancelableProgressBar(title, $"{done} / {Runs} 런", (float)done / Runs);
                    return !cancelled;
                });
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            if (cancelled) return null;

            Directory.CreateDirectory(OutDir);
            string path = Path.Combine(OutDir, fileName);
            File.WriteAllText(path, sim.ToJson(), new System.Text.UTF8Encoding(false));
            Debug.Log($"[Neokteo] {title} 끝 ({watch.Elapsed.TotalSeconds:0.0}초) → {Path.GetFullPath(path)}");
            return path;
        }

        static GameDatabaseSO FindDatabase()
        {
            GameDatabaseSO fallback = null;
            foreach (var guid in AssetDatabase.FindAssets("t:GameDatabaseSO"))
            {
                var db = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (db == null) continue;
                if (db.name == "Season1Database") return db;
                if (fallback == null) fallback = db;
            }
            return fallback;
        }
    }
}
#endif
