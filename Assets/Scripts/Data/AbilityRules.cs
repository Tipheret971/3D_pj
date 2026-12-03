namespace TowerClimb
{
    /// <summary>특수 능력 9종. abilityLevels 배열의 칸 번호와 같다 (03_Progression 4.3).</summary>
    public enum AbilityType { Parry, Strike, Frenzy, Shockwave, TimeSlow, Execution, Range, DoubleJump, Lifesteal }

    /// <summary>특수 능력의 비용과 레벨별 수치. 수치는 모두 초안 값이다.</summary>
    public static class AbilityRules
    {
        public const int MaxLevel = 3;

        static readonly string[] names = { "패링", "일격", "폭주", "충격파", "시간 감속", "처형", "공격 범위 증가", "이중 도약", "흡혈" };
        static readonly string[] kinds = { "액티브 · 마우스 오른쪽", "액티브 · Q 누르고 있기", "조건 발동", "조건 발동", "조건 발동", "조건 발동", "패시브", "패시브", "패시브" };

        // 03 4.2: 해금(Lv1) 2, Lv2 2, Lv3 3 = 합계 7
        static readonly int[] costs = { 2, 2, 3 };

        // 패링 (03 4.3, 05 7.1)
        public static readonly float[] ParryWindow = { 0.2f, 0.25f, 0.3f };
        public static readonly float[] ParryStagger = { 1.0f, 1.5f, 2.0f };
        public const float ParryCounterMultiplier = 1.5f;   // Lv3 성공 시 반격
        public const float ParryFailLockTime = 0.3f;
        public const float ParryFailCooldown = 5f;

        // 일격 (03 4.3, 05 7.2)
        public static readonly float[] StrikeMultiplier = { 4f, 5.5f, 7f };
        public static readonly float[] StrikeCooldown = { 12f, 10f, 8f };
        public const float StrikeChargeTime = 1f;
        public const float StrikeMoveMultiplier = 0.3f;
        public const float StrikeRangeMultiplier = 1.3f;   // 플레이테스트: 검 공격 범위보다 30% 길다
        public const int StrikeSuperArmorLevel = 3;        // 이 레벨부터 모으는 동안 슈퍼아머 (피격돼도 끊기지 않고 밀리지 않음)

        /// <summary>지금까지 구현된 능력만 준비화면에 보여 준다. 구현하면 여기에 추가한다.</summary>
        public static bool Implemented(AbilityType t) => t == AbilityType.Parry || t == AbilityType.Strike;

        public static string Name(AbilityType t) => names[(int)t];
        public static string Kind(AbilityType t) => kinds[(int)t];

        /// <summary>레벨 targetLevel(1~3)로 올릴 때의 각인석 비용</summary>
        public static int Cost(int targetLevel) => costs[targetLevel - 1];

        public static int TotalSpent(int level)
        {
            int sum = 0;
            for (int l = 1; l <= level; l++) sum += Cost(l);
            return sum;
        }

        public static string Effect(AbilityType t, int level)
        {
            if (level <= 0) return "잠김";
            int i = level - 1;
            switch (t)
            {
                case AbilityType.Parry:
                    return "판정 " + ParryWindow[i] + "초, 경직 " + ParryStagger[i] + "초" + (level >= 3 ? ", 반격 150%" : "");
                case AbilityType.Strike:
                    return "피해 " + (StrikeMultiplier[i] * 100f) + "%, 쿨 " + StrikeCooldown[i] + "초"
                           + (level >= StrikeSuperArmorLevel ? ", 모으는 동안 슈퍼아머" : "");
                default:
                    return "";
            }
        }
    }
}
