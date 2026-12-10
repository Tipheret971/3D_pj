using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 그로기 밸런싱용 기록 (05 8.4). 보스전 한 판 동안 보스마다 게이지를 쌓은 타격 수, 그로기 횟수·시점,
    /// 그로기 중에 넣은 피해를 모은다. 층이 끝나면 FloorRunner가 Write를 불러
    /// persistentDataPath/groggy_log.csv에 한 줄씩(보스마다) 덧붙이고 콘솔에도 요약을 남긴다.
    /// 결과 화면은 에디터·개발 빌드에서 요약을 보여 준다(FloorHud).
    /// 게임 규칙에는 영향을 주지 않는다.
    /// </summary>
    public static class GroggyLog
    {
        public class Entry
        {
            public string boss;
            public float groggyMax;
            public int combo3, strike, parry, other;   // 게이지가 실제로 오른 횟수
            public int blocked;                        // 잠김·그로기 중이라 게이지가 오르지 않은 3타·일격·패링
            public int gaugeGroggies, patternGroggies;
            public readonly List<float> groggyTimes = new List<float>();   // 전투 시작부터 초
            public int damage, groggyDamage;
            public float gaugeAtEnd;
        }

        static readonly List<Entry> entries = new List<Entry>();
        static readonly Dictionary<Boss, Entry> byBoss = new Dictionary<Boss, Entry>();
        static float startTime;

        public static IReadOnlyList<Entry> Entries => entries;
        public static string LastSummary { get; private set; } = "";
        public static string FilePath => Path.Combine(Application.persistentDataPath, "groggy_log.csv");

        /// <summary>층 전투가 시작될 때 부른다.</summary>
        public static void Begin()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            entries.Clear();
            byBoss.Clear();
            LastSummary = "";
            startTime = Time.time;
#endif
        }

        static Entry Get(Boss b)
        {
            if (!byBoss.TryGetValue(b, out Entry e))
            {
                e = new Entry { boss = b.BossName, groggyMax = b.groggyMax };
                byBoss[b] = e;
                entries.Add(e);
            }
            return e;
        }

        public static void Gauge(Boss b, HitKind kind, bool applied)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Entry e = Get(b);
            if (!applied) { e.blocked++; return; }
            switch (kind)
            {
                case HitKind.Combo3: e.combo3++; break;
                case HitKind.Strike: e.strike++; break;
                case HitKind.Parry: e.parry++; break;
            }
#endif
        }

        public static void GaugeOther(Boss b)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Get(b).other++;
#endif
        }

        public static void Groggy(Boss b, bool fromGauge)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Entry e = Get(b);
            if (fromGauge) e.gaugeGroggies++; else e.patternGroggies++;
            e.groggyTimes.Add(Time.time - startTime);
#endif
        }

        public static void Damage(Boss b, int amount, bool groggy)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Entry e = Get(b);
            e.damage += amount;
            if (groggy) e.groggyDamage += amount;
#endif
        }

        /// <summary>층이 끝날 때 부른다. 기록이 없으면(보스 층이 아니면) 아무것도 하지 않는다.</summary>
        public static void Write(int floor, string result, float elapsed, int failCount)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (entries.Count == 0) return;
            foreach (var kv in byBoss)
                if (kv.Key != null) kv.Value.gaugeAtEnd = kv.Key.Groggy;

            var sb = new StringBuilder();
            var summary = new StringBuilder();
            bool newFile = !File.Exists(FilePath);
            if (newFile)
                sb.AppendLine("date,floor,boss,result,elapsed,failCount,groggyMax,gaugeGroggies,patternGroggies,groggyTimes,combo3,strike,parry,other,blocked,gaugeAtEnd,damage,groggyDamage");
            string date = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            foreach (Entry e in entries)
            {
                var times = new StringBuilder();
                foreach (float t in e.groggyTimes) times.Append(times.Length > 0 ? " " : "").Append(t.ToString("0"));
                sb.Append(date).Append(',').Append(floor).Append(',').Append(e.boss).Append(',').Append(result).Append(',')
                  .Append(elapsed.ToString("0")).Append(',').Append(failCount).Append(',').Append(e.groggyMax.ToString("0")).Append(',')
                  .Append(e.gaugeGroggies).Append(',').Append(e.patternGroggies).Append(',').Append(times).Append(',')
                  .Append(e.combo3).Append(',').Append(e.strike).Append(',').Append(e.parry).Append(',').Append(e.other).Append(',')
                  .Append(e.blocked).Append(',').Append(e.gaugeAtEnd.ToString("0")).Append(',').Append(e.damage).Append(',').Append(e.groggyDamage)
                  .AppendLine();

                int pct = e.damage > 0 ? Mathf.RoundToInt(100f * e.groggyDamage / e.damage) : 0;
                if (summary.Length > 0) summary.Append('\n');
                summary.Append(e.boss).Append("  그로기 ").Append(e.gaugeGroggies)
                       .Append(e.patternGroggies > 0 ? " (+패턴 " + e.patternGroggies + ")" : "")
                       .Append(e.groggyTimes.Count > 0 ? "  [" + times + "초]" : "")
                       .Append("  3타 ").Append(e.combo3).Append(" 일격 ").Append(e.strike).Append(" 패링 ").Append(e.parry)
                       .Append(e.other > 0 ? " 기타 " + e.other : "")
                       .Append("  막힘 ").Append(e.blocked)
                       .Append("  남은 게이지 ").Append(e.gaugeAtEnd.ToString("0")).Append('/').Append(e.groggyMax.ToString("0"))
                       .Append("  그로기 중 피해 ").Append(pct).Append('%');
            }
            LastSummary = summary.ToString();

            try { File.AppendAllText(FilePath, sb.ToString(), new UTF8Encoding(newFile)); }
            catch (IOException ex) { Debug.LogWarning("[GroggyLog] 기록 실패: " + ex.Message); }
            Debug.Log("[GroggyLog] " + floor + "층 " + result + " " + elapsed.ToString("0") + "초\n" + LastSummary + "\n→ " + FilePath);
#endif
        }
    }
}
