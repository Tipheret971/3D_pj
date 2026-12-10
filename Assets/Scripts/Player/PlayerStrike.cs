using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 일격 (05_Combat 7.2, 03 4.3). Q를 누르고 있으면 힘을 모으고, 1초를 채우고 떼면 강한 일격이 나간다.
    /// 1초 전에 떼거나 피격·대시·경직되면 취소되고 재사용 대기 없이 끝난다. 모으는 동안 이동 속도는 30%.
    /// </summary>
    public class PlayerStrike : MonoBehaviour
    {
        const float RecoverTime = 0.3f;   // 일격을 낸 뒤 잠깐 다른 행동을 못 하는 시간 (기획서에 없던 임의 값)

        PlayerStats stats;
        PlayerController controller;
        PlayerHealth health;
        PlayerCombat combat;
        PlayerParry parry;
        GameInput input;

        int level;
        bool charging;
        float chargeStart;
        float cooldownUntil = -1f;
        float recoverUntil = -1f;

        public int Level => level;
        public bool Unlocked => level > 0;
        public bool IsCharging => charging;
        public float ChargeProgress => charging ? Mathf.Clamp01((Time.time - chargeStart) / AbilityRules.StrikeChargeTime) : 0f;
        public bool IsBusy => charging || Time.time < recoverUntil;
        /// <summary>일격을 막 낸 뒤(RecoverTime 동안). 1인칭 검이 앞으로 찌른 자세를 보인다(SwordView)</summary>
        public bool IsReleasing => !charging && Time.time < recoverUntil;
        public float MoveMultiplier => charging ? AbilityRules.StrikeMoveMultiplier : 1f;
        public float CooldownRemaining => Mathf.Max(0f, cooldownUntil - Time.time);

        /// <summary>
        /// Lv3 슈퍼아머 (03 4.3, 05 7.2): 모으는 동안 피격돼도 피해만 받고 모으기가 끊기지 않으며,
        /// 경직·넉백도 받지 않는다. PlayerHealth가 피격 처리에서 확인한다.
        /// </summary>
        public bool HasSuperArmor => charging && level >= AbilityRules.StrikeSuperArmorLevel;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
            parry = GetComponent<PlayerParry>();
            input = GetComponent<GameInput>();
            level = SaveManager.AbilityLevel(AbilityType.Strike);
        }

        void Update()
        {
            if (health.IsDead)
            {
                charging = false;
                return;
            }

            if (charging)
            {
                if (controller.IsStunned || controller.IsDashing || !controller.InputEnabled)
                {
                    charging = false;
                    return;
                }
                if (!input.StrikeHeld)
                {
                    if (ChargeProgress >= 1f) Fire();
                    else charging = false;   // 덜 모았으면 취소, 재사용 대기 없음
                }
                return;
            }

            if (level > 0 && input.StrikePressed && CanStart())
            {
                combat.CancelAttack();
                charging = true;
                chargeStart = Time.time;
                AudioManager.PlayStrikeCharge();
            }
        }

        bool CanStart() => controller.InputEnabled && CooldownRemaining <= 0f && Time.time >= recoverUntil
                           && !controller.IsStunned && !controller.IsDashing && !controller.IsFrozen
                           && (parry == null || !parry.IsBusy);

        /// <summary>피격되면 PlayerHealth가 부른다.</summary>
        public void Cancel() => charging = false;

        void Fire()
        {
            charging = false;
            cooldownUntil = Time.time + AbilityRules.StrikeCooldown[level - 1];
            recoverUntil = Time.time + RecoverTime;
            AudioManager.PlayStrikeRelease();

            if (controller.cameraPivot != null)
            {
                var passives = GetComponent<PlayerPassives>();
                float range = stats.config.attackRange * (passives != null ? passives.RangeMultiplier : 1f) * AbilityRules.StrikeRangeMultiplier;
                CombatVfx.SpawnStrikeSlash(controller.cameraPivot.position, controller.cameraPivot.rotation, range);
            }

            int amount = Mathf.Max(1, Mathf.FloorToInt(stats.config.baseDamage * AbilityRules.StrikeMultiplier[level - 1] * stats.AttackMultiplier));
            combat.DoAreaHit(amount, HitKind.Strike, 1.5f, 0.12f, 3f, "일격", AbilityRules.StrikeRangeMultiplier);
        }
    }
}
