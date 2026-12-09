using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 공격 범위 증가·흡혈(패시브)과 이중 도약(액티브, P11)의 수치를 들고 있는 컴포넌트 (03 4.3, 05 7.3, 7A.5~7A.6).
    /// 이중 도약 입력은 PlayerController가 처리하고, 여기서는 해금 레벨과 배율만 알려 준다.
    /// - 공격 범위 증가: 검 공격(콤보·공중 공격·일격)의 사거리와 부채꼴 각도 +20/35/50%.
    /// - 이중 도약: Lv1 공중에서 한 번 더 점프, Lv2 낙하 속도 -30%, Lv3 공중에서 낸 검 공격 피해 ×1.3.
    /// - 흡혈: 플레이어가 준 피해(검, 일격, 검기, 패링 반격)의 3/5/7%만큼 HP를 회복한다.
    /// </summary>
    public class PlayerPassives : MonoBehaviour
    {
        PlayerHealth health;
        int rangeLevel, jumpLevel, lifestealLevel;
        float healRemainder;   // 1 미만의 회복량을 모아 두었다가 1이 되면 회복한다

        public int RangeLevel => rangeLevel;
        public int DoubleJumpLevel => jumpLevel;
        public int LifestealLevel => lifestealLevel;

        /// <summary>검 공격 사거리·부채꼴 각도에 곱하는 값</summary>
        public float RangeMultiplier => rangeLevel > 0 ? 1f + AbilityRules.RangeBonus[rangeLevel - 1] : 1f;
        public bool HasDoubleJump => jumpLevel >= 1;
        /// <summary>낙하할 때 중력과 최대 낙하 속도에 곱하는 값</summary>
        public float FallMultiplier => jumpLevel >= 2 ? AbilityRules.DoubleJumpFallMultiplier : 1f;
        /// <summary>공중에서 낸 검 공격의 조건 배율 (05 6.1)</summary>
        public float AirDamageMultiplier => jumpLevel >= 3 ? AbilityRules.DoubleJumpAirDamage : 1f;

        public int LastHealAmount { get; private set; }
        public float LastHealTime { get; private set; } = -999f;

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
            rangeLevel = SaveManager.AbilityLevel(AbilityType.Range);
            jumpLevel = SaveManager.AbilityLevel(AbilityType.DoubleJump);
            lifestealLevel = SaveManager.AbilityLevel(AbilityType.Lifesteal);
        }

        /// <summary>플레이어가 적에게 피해를 준 뒤 부른다. 흡혈 회복을 처리하고 실제 회복량(>0이면 이펙트 표시 가능)을 돌려준다.</summary>
        public int OnDamageDealt(int amount, Vector3 hitPos = default)
        {
            if (lifestealLevel <= 0 || amount <= 0 || health == null || health.IsDead) return 0;
            healRemainder += amount * AbilityRules.LifestealRatio[lifestealLevel - 1];
            int heal = Mathf.FloorToInt(healRemainder);
            if (heal <= 0) return 0;
            healRemainder -= heal;
            int healed = health.Heal(heal);
            if (healed > 0)
            {
                LastHealAmount = healed;
                LastHealTime = Time.time;
                if (hitPos != default) CombatVfx.SpawnLifestealOrbs(hitPos, transform);
            }
            return healed;
        }
    }
}
