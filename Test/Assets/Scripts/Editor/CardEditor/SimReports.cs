#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 밸런스 시뮬레이션 보고서(BalanceReport/report*.json)에서 카드 통계를 읽는다 (카드 에디터용).
    /// report.json = 자유롭게 고르는 봇, report_build_N.json = 계열을 노리는 봇.
    /// </summary>
    public sealed class SimReports
    {
        [Serializable] class Report { public Meta meta; public CardStat[] cards; }
        [Serializable] class Meta { public string targetFamily; public string generated; public int runs; }

        [Serializable]
        public class CardStat
        {
            public string id;
            public int offered, picked, bought, plays, inDecks, inWinDecks;
        }

        public sealed class Entry
        {
            public string Label;       // "자유" 또는 계열 이름
            public string Generated;   // 보고서를 만든 시각
            public int Runs;
            public readonly Dictionary<string, CardStat> Cards = new Dictionary<string, CardStat>();
        }

        public readonly List<Entry> Entries = new List<Entry>();

        public static string Dir => Path.Combine(Path.GetDirectoryName(Application.dataPath), "BalanceReport");

        public static SimReports Load()
        {
            var reports = new SimReports();
            if (!Directory.Exists(Dir)) return reports;

            var files = new List<string>();
            string free = Path.Combine(Dir, "report.json");
            if (File.Exists(free)) files.Add(free);
            var builds = Directory.GetFiles(Dir, "report_build_*.json");
            Array.Sort(builds, StringComparer.Ordinal);
            files.AddRange(builds);

            foreach (var path in files)
            {
                Report r;
                try { r = JsonUtility.FromJson<Report>(File.ReadAllText(path)); }
                catch (Exception e)
                {
                    Debug.LogWarning($"[카드 에디터] 보고서를 읽지 못했다: {Path.GetFileName(path)} ({e.Message})");
                    continue;
                }
                if (r?.cards == null) continue;
                var entry = new Entry
                {
                    Label = string.IsNullOrEmpty(r.meta?.targetFamily) ? "자유" : r.meta.targetFamily,
                    Generated = r.meta?.generated ?? "",
                    Runs = r.meta?.runs ?? 0,
                };
                foreach (var c in r.cards)
                    if (!string.IsNullOrEmpty(c.id)) entry.Cards[c.id] = c;
                reports.Entries.Add(entry);
            }
            return reports;
        }
    }
}
#endif
