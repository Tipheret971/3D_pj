using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>검 3타 콤보와 공격 판정 (05_Combat 4장, 10장).</summary>
    public class PlayerCombat : MonoBehaviour
    {
        PlayerStats stats;
        PlayerController controller;
        PlayerHealth health;
        GameInput input;
        CameraShake shake;

        AttackStep step;
        int stepIndex = -1;
        int lastStepIndex = -1;
        float elapsed;
        float prevElapsed;
        bool buffered;
        bool airAttack;
        float lastEndTime = -999f;

        readonly HashSet<IDamageable> hitSet = new HashSet<IDamageable>();
        readonly Collider[] overlap = new Collider[64];

        PlayerConfig Config => stats.config;

        public bool IsAttacking { get; private set; }
        public int CurrentStepNumber => IsAttacking ? stepIndex + 1 : 0;
        public int StepCount => Config.steps.Length;
        public float MoveMultiplier => IsAttacking ? Config.attackMoveMultiplier : 1f;

        /// <summary>판정이 끝난 뒤의 후딜레이는 대시로 끊을 수 있다. 판정 전에는 끊을 수 없다.</summary>
        public bool CanCancelIntoDash => !IsAttacking || elapsed >= step.hitStart + step.hitWindow;

        public int LastHitDamage { get; private set; }
        public string LastHitStepName { get; private set; } = "";
        public float LastHitTime { get; private set; } = -999f;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            input = GetComponent<GameInput>();
            shake = GetComponentInChildren<CameraShake>();
        }

        void Update()
        {
            if (health.IsDead)
            {
                if (IsAttacking) CancelAttack();
                return;
            }

            bool pressed = controller.InputEnabled && input.AttackPressed;

            if (IsAttacking)
            {
                float speed = stats.AttackSpeed;
                // 동작이 끝나기 0.2초 전부터 누른 입력은 기억해 두었다가 다음 타로 잇는다
                if (pressed && (step.duration - elapsed) / speed <= Config.inputBufferTime) buffered = true;

                if (!controller.IsFrozen)
                {
                    prevElapsed = elapsed;
                    elapsed += Time.deltaTime * speed;
                    TryHit();
                }

                if (elapsed >= step.duration) FinishAttack();
            }
            else if (pressed && CanStart())
            {
                StartAttack(NextStepIndex());
            }
        }

        bool CanStart() => controller.InputEnabled && !controller.IsDashing && !controller.IsStunned
                           && !controller.IsFrozen && !health.IsDead;

        int NextStepIndex()
        {
            if (!controller.IsGrounded) return 0;
            bool canContinue = lastStepIndex >= 0 && lastStepIndex < StepCount - 1
                               && Time.time - lastEndTime <= Config.comboResetTime;
            return canContinue ? lastStepIndex + 1 : 0;
        }

        void StartAttack(int index)
        {
            stepIndex = index;
            step = Config.steps[index];
            elapsed = 0f;
            prevElapsed = 0f;
            buffered = false;
            IsAttacking = true;
            hitSet.Clear();

            airAttack = !controller.IsGrounded;
            if (airAttack)
                controller.TryHover(Config.airAttackHoverTime);
            else
                controller.PushOver(transform.forward * Config.attackStepForward, step.hitStart / stats.AttackSpeed);
        }

        void FinishAttack()
        {
            IsAttacking = false;
            // 공중 공격은 콤보를 이어 가지 않는다
            lastStepIndex = airAttack ? -1 : stepIndex;
            lastEndTime = Time.time;

            bool again = buffered;
            buffered = false;
            if (again && CanStart()) StartAttack(NextStepIndex());
        }

        public void CancelAttack()
        {
            IsAttacking = false;
            buffered = false;
            lastStepIndex = -1;
        }

        void TryHit()
        {
            bool inWindow = elapsed >= step.hitStart && prevElapsed <= step.hitStart + step.hitWindow;
            if (!inWindow) return;

            Vector3 origin = controller.cameraPivot.position;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            float range = Config.attackRange;
            float halfArc = Config.attackArc * 0.5f;

            int count = Physics.OverlapSphereNonAlloc(origin, range, overlap, ~0, QueryTriggerInteraction.Ignore);
            int hits = 0;
            int totalDamage = 0;
            float maxStop = 0f;

            for (int i = 0; i < count; i++)
            {
                Collider col = overlap[i];
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.Team == Team.Player || target.IsDead) continue;
                if (hitSet.Contains(target)) continue;

                Vector3 closest = col.ClosestPoint(origin);
                Vector3 d = closest - origin;
                if (d.magnitude > range) continue;
                if (Mathf.Abs(d.y) > Config.attackHalfHeight) continue;
                Vector3 flat = new Vector3(d.x, 0f, d.z);
                if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(forward, flat) > halfArc) continue;

                hitSet.Add(target);

                int amount = Mathf.Max(1, Mathf.FloorToInt(Config.baseDamage * step.damageMultiplier * stats.AttackMultiplier));
                var info = new DamageInfo
                {
                    amount = amount,
                    kind = step.hitKind,
                    sourcePosition = transform.position,
                    knockbackDistance = step.knockbackDistance,
                    hitStop = step.hitStop,
                };

                if (target.TakeDamage(info))
                {
                    hits++;
                    totalDamage += amount;
                    maxStop = Mathf.Max(maxStop, step.hitStop);
                }
            }

            if (hits == 0) return;

            // 여러 마리를 동시에 맞혀도 히트스톱은 가장 긴 값 하나만 적용한다
            controller.Freeze(maxStop);
            if (shake != null) shake.Shake(step.shakeDegrees);
            LastHitDamage = totalDamage;
            LastHitStepName = step.name + (hits > 1 ? " x" + hits : "");
            LastHitTime = Time.time;
        }
    }
}
