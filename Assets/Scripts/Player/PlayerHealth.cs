using UnityEngine;

namespace TowerClimb
{
    /// <summary>플레이어 HP, 피격, 저스트 회피 판정 (05_Combat 5.1, 8.1).</summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Tooltip("훈련장용: 쓰러지면 2초 뒤 일어난다. 층 도전 씬에서는 끈다(실패 처리)")]
        public bool autoRevive = true;

        PlayerStats stats;
        PlayerController controller;
        PlayerCombat combat;
        PlayerParry parry;
        PlayerStrike strike;

        float invulnUntil;
        float lastJustDodgeDashTime = -999f;

        public Team Team => Team.Player;
        public int Current { get; private set; }
        public int Max => stats.MaxHp;
        public bool IsDead => Current <= 0;
        public float LastDamagedTime { get; private set; } = -999f;
        public float LastJustDodgeTime { get; private set; } = -999f;
        public Vector3 LastHitSource { get; private set; }
        public event System.Action<Vector3> Damaged;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            parry = GetComponent<PlayerParry>();
            strike = GetComponent<PlayerStrike>();
        }

        void Start() => Current = Max;

        public bool TakeDamage(in DamageInfo info)
        {
            if (IsDead) return false;

            // 패링 자세 중에 닿으면 피해 없이 받아친다 (05 7.1)
            if (parry != null && parry.TryParry(info)) return false;

            if (controller.IsDashInvulnerable && !info.undodgeable)
            {
                // 판정이 닿기 직전(0.15초 이내)에 대시를 시작했다면 저스트 회피
                if (controller.TimeSinceDashStart <= stats.config.justDodgeWindow
                    && !Mathf.Approximately(lastJustDodgeDashTime, controller.DashStartTime))
                {
                    lastJustDodgeDashTime = controller.DashStartTime;
                    LastJustDodgeTime = Time.time;
                    CombatVfx.SpawnJustDodgeBurst(transform.position + Vector3.up * 0.9f);
                    AudioManager.PlayJustDodge();
                }
                return false;
            }

            if (Time.time < invulnUntil) return false;

            int dmg = Mathf.Max(1, Mathf.FloorToInt(info.amount * stats.DamageTakenMultiplier));
            Current = Mathf.Max(0, Current - dmg);
            invulnUntil = Time.time + stats.config.hitInvulnTime;
            LastDamagedTime = Time.time;
            LastHitSource = info.sourcePosition;
            Damaged?.Invoke(info.sourcePosition);
            AudioManager.PlayPlayerHit();

            // 일격 Lv3 슈퍼아머: 피해만 받고 모으기 유지, 경직·넉백 없음 (05 7.2)
            if ((strike != null && strike.HasSuperArmor) || info.noStun)
            {
                if (IsDead && autoRevive) Invoke(nameof(Revive), 2f);
                return true;
            }

            combat.CancelAttack();
            if (info.heavy) combat.ForceResetCombo();   // 강공격에 경직되면 콤보 초기화 (05 4.1)
            if (strike != null) strike.Cancel();
            controller.Stun(stats.config.hitStunTime);
            float knock = info.knockbackDistance > 0f ? info.knockbackDistance : stats.config.hitKnockbackDistance;
            controller.Knockback(transform.position - info.sourcePosition, knock);

            if (IsDead && autoRevive) Invoke(nameof(Revive), 2f);
            return true;
        }

        /// <summary>HP를 회복한다(최대 HP를 넘지 않음). 실제로 회복한 양을 돌려준다. 흡혈이 쓴다.</summary>
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = Current;
            Current = Mathf.Min(Max, Current + amount);
            return Current - before;
        }

        // 프로토타입 편의: 쓰러지면 2초 뒤 같은 자리에서 일어난다. 실제 실패 처리는 M2에서 붙인다.
        void Revive()
        {
            Current = Max;
            invulnUntil = Time.time + 1f;
        }
    }
}
