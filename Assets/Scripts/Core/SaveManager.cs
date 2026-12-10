using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>02_CoreLoop 4장 저장 데이터</summary>
    [Serializable]
    public class SaveData
    {
        public int currentFloor = 1;
        public int highestFloor = 1;
        public int currentFloorFailCount;
        public int upgradeCurrency;
        public int unlockCurrency;
        public int[] statLevels = new int[ProgressionRules.StatCount];
        public int[] abilityLevels = new int[ProgressionRules.AbilityCount];
        /// <summary>옥상 최종 보스를 처치했다 (게임 클리어, 04 7.18)</summary>
        public bool gameCleared;
        public List<string> seenCutscenes = new List<string>();

        public void Fix()
        {
            currentFloor = Mathf.Clamp(currentFloor, 1, ProgressionRules.RooftopFloor);
            highestFloor = Mathf.Max(currentFloor, highestFloor);
            currentFloorFailCount = Mathf.Max(0, currentFloorFailCount);
            if (statLevels == null || statLevels.Length != ProgressionRules.StatCount)
                Array.Resize(ref statLevels, ProgressionRules.StatCount);
            if (abilityLevels == null || abilityLevels.Length != ProgressionRules.AbilityCount)
                Array.Resize(ref abilityLevels, ProgressionRules.AbilityCount);
            if (seenCutscenes == null)
                seenCutscenes = new List<string>();
        }
    }

    /// <summary>저장 파일(JSON) 읽기·쓰기와 강화·초기화 처리. 파일은 persistentDataPath/save.json.</summary>
    public static class SaveManager
    {
        static SaveData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            try
            {
                if (File.Exists(FilePath)) data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] 저장 파일을 읽지 못해 새로 시작한다: " + e.Message);
            }
            if (data == null) data = new SaveData();
            data.Fix();
        }

        public static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogError("[SaveManager] 저장 실패: " + e.Message); }
        }

        public static void DeleteAll()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch (Exception) { }
            data = new SaveData();
        }

        // ---- 능력치 강화 (03 2장) ----

        public static int StatLevel(StatType s) => Data.statLevels[(int)s];

        public static bool CanUpgrade(StatType s)
        {
            int lv = StatLevel(s);
            return lv < ProgressionRules.MaxLevel(s) && Data.upgradeCurrency >= ProgressionRules.Cost(s, lv + 1);
        }

        public static bool TryUpgrade(StatType s)
        {
            if (!CanUpgrade(s)) return false;
            int next = StatLevel(s) + 1;
            Data.upgradeCurrency -= ProgressionRules.Cost(s, next);
            Data.statLevels[(int)s] = next;
            Save();
            return true;
        }

        /// <summary>능력치 하나를 0레벨로 되돌리고 쓴 정수를 전부 돌려준다. 환급액을 반환한다.</summary>
        public static int ResetStat(StatType s)
        {
            int refund = ProgressionRules.TotalSpent(s, StatLevel(s));
            Data.upgradeCurrency += refund;
            Data.statLevels[(int)s] = 0;
            if (refund > 0) Save();
            return refund;
        }

        public static int ResetAllStats()
        {
            int total = 0;
            for (int i = 0; i < ProgressionRules.StatCount; i++) total += ResetStat((StatType)i);
            return total;
        }

        // ---- 특수 능력 (03 4장): 각인석으로 해금·레벨업, 초기화하면 전부 돌려받는다 ----

        public static int AbilityLevel(AbilityType t) => Data.abilityLevels[(int)t];

        public static bool CanUpgradeAbility(AbilityType t)
        {
            int lv = AbilityLevel(t);
            return lv < AbilityRules.MaxLevel && Data.unlockCurrency >= AbilityRules.Cost(lv + 1);
        }

        public static bool TryUpgradeAbility(AbilityType t)
        {
            if (!CanUpgradeAbility(t)) return false;
            int next = AbilityLevel(t) + 1;
            Data.unlockCurrency -= AbilityRules.Cost(next);
            Data.abilityLevels[(int)t] = next;
            Save();
            return true;
        }

        public static int ResetAbility(AbilityType t)
        {
            int refund = AbilityRules.TotalSpent(AbilityLevel(t));
            Data.unlockCurrency += refund;
            Data.abilityLevels[(int)t] = 0;
            if (refund > 0) Save();
            return refund;
        }

        public static int ResetAllAbilities()
        {
            int total = 0;
            for (int i = 0; i < ProgressionRules.AbilityCount; i++) total += ResetAbility((AbilityType)i);
            return total;
        }

        // ---- 스토리 컷신 시청 기록 ----

        public static bool HasSeenCutscene(string id) => !string.IsNullOrEmpty(id) && Data.seenCutscenes.Contains(id);

        public static void MarkCutsceneSeen(string id)
        {
            if (string.IsNullOrEmpty(id) || Data.seenCutscenes.Contains(id)) return;
            Data.seenCutscenes.Add(id);
            Save();
        }
    }

    /// <summary>준비화면이 층 씬에 넘기는 값. isPractice를 보고 결과 처리에서 보상·진행도 갱신 여부를 정한다 (02 3장).</summary>
    public static class GameSession
    {
        public static bool IsPractice;
        /// <summary>연습 모드로 도전할 층. 일반 도전에서는 쓰지 않는다.</summary>
        public static int PracticeFloor;
    }
}
