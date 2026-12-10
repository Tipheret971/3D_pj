namespace TowerClimb
{
    /// <summary>특수 능력 9종. abilityLevels 배열의 칸 번호와 같다 (03_Progression 4.3).</summary>
    public enum AbilityType { Parry, Strike, Frenzy, Shockwave, TimeSlow, Execution, Range, DoubleJump, Lifesteal }

    /// <summary>특수 능력의 비용과 레벨별 수치. 수치는 모두 초안 값이다.</summary>
    public static class AbilityRules
    {
        public const int MaxLevel = 3;

        static readonly string[] names = { "패링", "일격", "폭주", "검기", "시간 감속", "처형", "공격 범위 증가", "이중 도약", "흡혈" };
        static readonly string[] namesEng = { "Parry", "Heavy Strike", "Frenzy", "Sword Wave", "Time Slow", "Execution", "Attack Range+", "Double Jump", "Lifesteal" };
        // 03 4.1 (P11): 플레이어의 조작이 직접 달라지는 능력은 액티브(패링·일격·이중 도약), 알아서 발동·적용되는 능력은 패시브
        static readonly string[] kinds = { "액티브 · 마우스 오른쪽", "액티브 · Q 누르고 있기", "패시브", "패시브", "패시브", "패시브", "패시브", "액티브 · 공중에서 Space", "패시브" };
        static readonly string[] kindsEng = { "Active · Right Click", "Active · Hold Q", "Passive", "Passive", "Passive", "Passive", "Passive", "Active · Space in Air", "Passive" };

        /// <summary>준비화면에 보여 주는 순서: 액티브 3종 → 패시브 6종. 저장 칸 번호(AbilityType)와는 별개다.</summary>
        public static readonly AbilityType[] DisplayOrder =
        {
            AbilityType.Parry, AbilityType.Strike, AbilityType.DoubleJump,
            AbilityType.Frenzy, AbilityType.Shockwave, AbilityType.TimeSlow, AbilityType.Execution, AbilityType.Range, AbilityType.Lifesteal,
        };

        public static bool IsActive(AbilityType t) => t == AbilityType.Parry || t == AbilityType.Strike || t == AbilityType.DoubleJump;

        // 03 4.2: 해금(Lv1) 2, Lv2 2, Lv3 3 = 합계 7
        static readonly int[] costs = { 2, 2, 3 };

        // 패링 (03 4.3, 05 7.1)
        public static readonly float[] ParryWindow = { 0.2f, 0.25f, 0.3f };
        public static readonly float[] ParryStagger = { 1.0f, 1.5f, 2.0f };
        public const float ParryCounterMultiplier = 1.5f;   // Lv3 성공 시 반격
        public const float ParryFailLockTime = 0.3f;
        public const float ParryFailCooldown = 5f;
        public const float ParryRearBlindAngle = 120f;   // 정 후방 기준 이 각도(좌우 60°씩) 안에서 온 공격은 패링할 수 없다 (플레이테스트)

        // 일격 (03 4.3, 05 7.2)
        public static readonly float[] StrikeMultiplier = { 4f, 5.5f, 7f };
        public static readonly float[] StrikeCooldown = { 12f, 10f, 8f };
        public const float StrikeChargeTime = 1f;
        public const float StrikeMoveMultiplier = 0.3f;
        public const float StrikeRangeMultiplier = 1.3f;   // 플레이테스트: 검 공격 범위보다 30% 길다
        public const int StrikeSuperArmorLevel = 3;        // 이 레벨부터 모으는 동안 슈퍼아머 (피격돼도 끊기지 않고 밀리지 않음)

        // 폭주 (03 4.3): HP 40% 이하에서 발동, 재발동 대기 25초(발동 시점부터), 받는 피해 +20%
        public const float FrenzyHpThreshold = 0.4f;
        public const float FrenzyRearm = 25f;
        public const float FrenzyDamageTaken = 1.2f;
        public static readonly float[] FrenzyDuration = { 6f, 8f, 10f };
        public static readonly float[] FrenzyAttackBonus = { 0.20f, 0.30f, 0.40f };
        public static readonly float[] FrenzyAttackSpeedBonus = { 0.15f, 0.20f, 0.25f };

        // 검기 (03 4.3, 05 7A.2): 기본 공격마다 정면으로 날아가는 검기. 피해는 그 타 피해의 30/40/60%.
        // 크기·사거리·속도는 기획서에 수치가 없어 정한 임의 값이다.
        public static readonly float[] WaveDamageRatio = { 0.30f, 0.40f, 0.60f };
        public static readonly float[] WaveLength = { 1.6f, 2.2f, 3.0f };      // 1·2타 사선 검기의 길이(m)
        public static readonly float[] WaveThrustSize = { 0.5f, 0.7f, 1.0f };  // 3타 찌르기 검기의 지름(m)
        public static readonly float[] WaveDistance = { 6f, 8f, 11f };         // 날아가는 거리(m)
        public const float WaveSpeed = 20f;
        public const float WaveThickness = 0.35f;                               // 사선 검기의 두께(판정)
        public const float WaveSlashAngle = 35f;                                // 사선 기울기(도)

        // 시간 감속 (03 4.3): 저스트 회피 시 적 속도 50%
        public const float TimeSlowScale = 0.5f;
        public static readonly float[] TimeSlowDuration = { 3f, 4f, 5f };
        public static readonly float[] TimeSlowRearm = { 20f, 18f, 15f };

        // 처형 (03 4.3): 기준 HP 이하인 적을 검으로 치면 즉시 처치, 보스는 대신 피해 ×1.5
        public static readonly float[] ExecutionThreshold = { 0.15f, 0.20f, 0.25f };
        public const float ExecutionBossMultiplier = 1.5f;

        // 공격 범위 증가 (03 4.3): 검 공격의 사거리와 부채꼴 각도를 함께 늘린다
        public static readonly float[] RangeBonus = { 0.20f, 0.35f, 0.50f };

        // 이중 도약 (03 4.3): Lv1 2단 점프, Lv2 낙하 속도 -30%, Lv3 공중 공격 피해 ×1.3. 아래 레벨 효과는 계속 유지된다.
        public const float DoubleJumpFallMultiplier = 0.7f;
        public const float DoubleJumpAirDamage = 1.3f;

        // 흡혈 (03 4.3): 가한 피해의 일부만큼 HP 회복
        public static readonly float[] LifestealRatio = { 0.03f, 0.05f, 0.07f };

        /// <summary>지금까지 구현된 능력만 준비화면에 보여 준다. 구현하면 여기에 추가한다.</summary>
        public static bool Implemented(AbilityType t) => true;

        public static string Name(AbilityType t) => Loc.T(names[(int)t], namesEng[(int)t]);
        public static string Kind(AbilityType t) => Loc.T(kinds[(int)t], kindsEng[(int)t]);

        /// <summary>레벨 targetLevel(1~3)로 올릴 때의 각인석 비용</summary>
        public static int Cost(int targetLevel) => costs[targetLevel - 1];

        public static int TotalSpent(int level)
        {
            int sum = 0;
            for (int l = 1; l <= level; l++) sum += Cost(l);
            return sum;
        }

        static string Pct(float v) => UnityEngine.Mathf.RoundToInt(v * 100f) + "%";

        public static string Effect(AbilityType t, int level)
        {
            if (level <= 0) return Loc.T("잠김", "Locked");
            int i = level - 1;
            switch (t)
            {
                case AbilityType.Parry:
                    return Loc.T("판정 ", "Window ") + ParryWindow[i] + Loc.T("초, 경직 ", "s, Stagger ") + ParryStagger[i] + Loc.T("초", "s") + (level >= 3 ? Loc.T(", 반격 150%", ", Counter 150%") : "");
                case AbilityType.Strike:
                    return Loc.T("피해 ", "Dmg ") + (StrikeMultiplier[i] * 100f) + Loc.T("%, 쿨 ", "%, CD ") + StrikeCooldown[i] + Loc.T("초", "s")
                           + (level >= StrikeSuperArmorLevel ? Loc.T(", 모으는 동안 슈퍼아머", ", Super Armor on Charge") : "");
                case AbilityType.Frenzy:
                    return FrenzyDuration[i] + Loc.T("초, 공격력 +", "s, ATK +") + Pct(FrenzyAttackBonus[i]) + Loc.T(", 공속 +", ", SPD +") + Pct(FrenzyAttackSpeedBonus[i]);
                case AbilityType.Shockwave:
                    return Loc.T("피해 ", "Dmg ") + Pct(WaveDamageRatio[i]) + Loc.T(", 사거리 ", ", Range ") + WaveDistance[i] + "m";
                case AbilityType.TimeSlow:
                    return TimeSlowDuration[i] + Loc.T("초, 대기 ", "s, CD ") + TimeSlowRearm[i] + Loc.T("초", "s");
                case AbilityType.Execution:
                    return Loc.T("HP " + Pct(ExecutionThreshold[i]) + " 이하", "Below " + Pct(ExecutionThreshold[i]) + " HP");
                case AbilityType.Range:
                    return Loc.T("사거리·범위 +", "Range & Arc +") + Pct(RangeBonus[i]);
                case AbilityType.DoubleJump:
                    return level == 1 ? Loc.T("2단 점프", "Double Jump")
                         : level == 2 ? Loc.T("2단 점프, 낙하 속도 -30%", "Double Jump, Fall Speed -30%")
                                      : Loc.T("2단 점프, 낙하 -30%, 공중 공격 피해 +30%", "Double Jump, Fall -30%, Air Attack +30%");
                case AbilityType.Lifesteal:
                    return Loc.T("피해의 " + Pct(LifestealRatio[i]) + " 회복", "Heal " + Pct(LifestealRatio[i]) + " of Damage");
                default:
                    return "";
            }
        }
    }
}
