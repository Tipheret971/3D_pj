using UnityEngine;

namespace TowerClimb
{
    public enum StatType { MaxHp, Attack, AttackSpeed, MoveSpeed, Defense }
    public enum FloorType { Normal, Elite, Boss }

    /// <summary>03_Progression의 강화 비용·최대 레벨·층별 보상과 층 유형 규칙. 수치는 모두 초안 값이다.</summary>
    public static class ProgressionRules
    {
        public const int StatCount = 5;
        public const int AbilityCount = 9;
        /// <summary>옥상(최종 보스) 층 번호. 50층 다음이다 (04 0장, 8.9). 그 위로는 층이 없다</summary>
        public const int RooftopFloor = 51;

        public static bool IsRooftop(int floor) => floor == RooftopFloor;
        /// <summary>화면에 보일 층 이름: 51층은 "옥상"/"Rooftop"</summary>
        public static string FloorName(int floor) => IsRooftop(floor) ? Loc.T("옥상", "Rooftop") : Loc.T(floor + "층", "Floor " + floor);

        static readonly int[] maxLevels = { 30, 30, 20, 15, 20 };
        static readonly int[] baseCosts = { 15, 15, 20, 20, 20 };
        static readonly int[] costSteps = { 5, 5, 7, 10, 7 };
        static readonly string[] names = { "최대 체력", "공격력", "공격 속도", "이동 속도", "방어력" };
        static readonly string[] namesEng = { "Max HP", "Attack Power", "Attack Speed", "Move Speed", "Defense" };

        public static int MaxLevel(StatType s) => maxLevels[(int)s];
        public static string Name(StatType s) => Loc.T(names[(int)s], namesEng[(int)s]);

        /// <summary>레벨 L로 올릴 때의 정수 비용 = 기본비용 + 증가량 × (L - 1)</summary>
        public static int Cost(StatType s, int targetLevel) => baseCosts[(int)s] + costSteps[(int)s] * (targetLevel - 1);

        /// <summary>1레벨부터 level까지 쓴 정수 합계 (초기화 환급액)</summary>
        public static int TotalSpent(StatType s, int level)
        {
            int sum = 0;
            for (int l = 1; l <= level; l++) sum += Cost(s, l);
            return sum;
        }

        /// <summary>레벨 level에서의 효과를 사람이 읽는 문자열로 만든다.</summary>
        public static string Effect(StatType s, int level, PlayerConfig c)
        {
            switch (s)
            {
                case StatType.MaxHp: return (c.maxHp + c.maxHpBonusPerLevel * level) + " HP";
                case StatType.Attack: return Loc.T("피해 +", "Damage +") + Mathf.RoundToInt(c.attackBonusPerLevel * level * 100f) + "%";
                case StatType.AttackSpeed: return "+" + Mathf.RoundToInt(c.attackSpeedBonusPerLevel * level * 100f) + "%";
                case StatType.MoveSpeed: return "+" + Mathf.RoundToInt(c.moveSpeedBonusPerLevel * level * 100f) + "%";
                default: return Loc.T("받는 피해 -", "Damage Taken -") + Mathf.RoundToInt(c.defenseReductionPerLevel * level * 100f) + "%";
            }
        }

        /// <summary>04 1장: 5의 배수는 보스, 6층부터 각 구간의 두 번째·네 번째 층은 엘리트</summary>
        public static FloorType TypeOf(int floor)
        {
            if (floor % 5 == 0 || IsRooftop(floor)) return FloorType.Boss;
            int pos = floor % 5;
            if (floor >= 6 && (pos == 2 || pos == 4)) return FloorType.Elite;
            return FloorType.Normal;
        }

        public static string TypeName(FloorType t) => t == FloorType.Boss ? Loc.T("보스", "Boss") : t == FloorType.Elite ? Loc.T("엘리트", "Elite") : Loc.T("일반", "Normal");

        /// <summary>03 1장 층별 지급량 (첫 클리어)</summary>
        public static void Reward(int floor, out int essence, out int sigil)
        {
            // 옥상: 재화 없음. 재화 총량은 50층까지로 설계했고(03 1장) 옥상을 깨면 게임 클리어다 (04 7.18, 임의)
            if (IsRooftop(floor)) { essence = 0; sigil = 0; return; }
            switch (TypeOf(floor))
            {
                case FloorType.Boss: essence = 100 + 10 * floor; sigil = 3; break;
                case FloorType.Elite: essence = 30 + 6 * floor; sigil = 1; break;
                default: essence = 20 + 5 * floor; sigil = 1; break;
            }
        }

        /// <summary>
        /// 보스 층의 추천 능력 (04 8.0, B5). 일격으로만 파훼되는 패턴이 있는 25층·50층·옥상(51)은 일격.
        /// 없으면 null. 준비화면 도전 층 정보에 표시한다.
        /// </summary>
        public static AbilityType? RecommendedAbility(int floor) =>
            floor == 25 || floor == 50 || floor == 51 ? AbilityType.Strike : (AbilityType?)null;

        /// <summary>제한 시간 (04 1.1·F2): 실패 보정 전제 첫 도전 긴장감을 위해 일반·엘리트 3분, 보스 4분</summary>
        public static float TimeLimit(int floor) => TypeOf(floor) == FloorType.Boss ? 240f : 180f;
    }
}
