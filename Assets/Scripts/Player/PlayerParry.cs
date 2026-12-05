using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 패링 (05_Combat 7.1, 03 4.3). 마우스 오른쪽을 누르면 판정 시간 동안 패링 자세를 취한다.
    /// 그 사이 적의 근접 공격·투사체가 닿으면 피해를 무효로 하고 적을 경직시킨다(Lv3은 반격 150%).
    /// 아무것도 막지 못하면 0.3초 동안 다른 행동을 못 하고, 재사용 대기 5초는 실패했을 때만 적용한다.
    /// </summary>
    public class PlayerParry : MonoBehaviour
    {
        PlayerStats stats;
        PlayerController controller;
        PlayerHealth health;
        PlayerCombat combat;
        PlayerStrike strike;
        GameInput input;
        CameraShake shake;

        int level;
        bool windowOpen;
        float activeUntil = -1f;
        float lockUntil = -1f;
        float cooldownUntil = -1f;

        public int Level => level;
        public bool Unlocked => level > 0;
        public bool IsActive => windowOpen && Time.time < activeUntil;
        public bool IsLocked => Time.time < lockUntil;
        public bool IsBusy => IsActive || IsLocked;
        public float CooldownRemaining => Mathf.Max(0f, cooldownUntil - Time.time);
        public float LastSuccessTime { get; private set; } = -999f;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
            strike = GetComponent<PlayerStrike>();
            input = GetComponent<GameInput>();
            shake = GetComponentInChildren<CameraShake>();
            level = SaveManager.AbilityLevel(AbilityType.Parry);
        }

        void Update()
        {
            if (health.IsDead)
            {
                windowOpen = false;
                return;
            }

            // 판정 시간이 끝날 때까지 아무것도 막지 못했다 = 실패
            if (windowOpen && Time.time >= activeUntil)
            {
                windowOpen = false;
                lockUntil = Time.time + AbilityRules.ParryFailLockTime;
                cooldownUntil = Time.time + AbilityRules.ParryFailCooldown;
            }

            if (level > 0 && input.ParryPressed && CanStart())
            {
                combat.CancelAttack();
                windowOpen = true;
                activeUntil = Time.time + AbilityRules.ParryWindow[level - 1];
            }
        }

        bool CanStart() => controller.InputEnabled && !windowOpen && !IsLocked && CooldownRemaining <= 0f
                           && !controller.IsStunned && !controller.IsDashing && !controller.IsFrozen
                           && (strike == null || !strike.IsBusy);

        /// <summary>PlayerHealth가 피해를 받기 직전에 부른다. 패링에 성공하면 true(피해 없음).</summary>
        public bool TryParry(in DamageInfo info)
        {
            if (!IsActive || info.unparryable) return false;

            windowOpen = false;
            activeUntil = -1f;
            LastSuccessTime = Time.time;

            Enemy attacker = info.attacker;
            if (attacker != null && !attacker.IsDead)
            {
                int amount = 0;
                if (level >= 3)
                    amount = Mathf.Max(1, Mathf.FloorToInt(stats.config.baseDamage * AbilityRules.ParryCounterMultiplier * stats.AttackMultiplier));
                bool dealt = attacker.TakeDamage(new DamageInfo
                {
                    amount = amount,
                    kind = HitKind.Parry,
                    sourcePosition = transform.position,
                    knockbackDistance = 0.5f,
                    hitStop = 0.10f,
                    staggerDuration = AbilityRules.ParryStagger[level - 1],
                });
                // Lv3 반격 피해에도 흡혈이 적용된다
                if (dealt && amount > 0)
                {
                    var passives = GetComponent<PlayerPassives>();
                    if (passives != null) passives.OnDamageDealt(amount);
                }
            }

            controller.Freeze(0.10f);
            if (shake != null) shake.Shake(1.5f);
            return true;
        }
    }
}
