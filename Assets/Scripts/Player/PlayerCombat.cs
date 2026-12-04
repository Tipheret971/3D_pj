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
        bool airAttackUsed;
        float lastEndTime = -999f;

        readonly HashSet<IDamageable> hitSet = new HashSet<IDamageable>();
        readonly Collider[] overlap = new Collider[64];

        PlayerConfig Config => stats.config;
        PlayerParry parry;
        PlayerStrike strike;
        PlayerTriggers triggers;
        bool waveFired;
        bool AbilityBusy => (parry != null && parry.IsBusy) || (strike != null && strike.IsBusy);

        public bool IsAttacking { get; private set; }
        public int CurrentStepNumber => IsAttacking ? stepIndex + 1 : 0;
        public int StepCount => Config.steps.Length;
        public float MoveMultiplier => IsAttacking ? Config.attackMoveMultiplier : 1f;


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
            parry = GetComponent<PlayerParry>();
            strike = GetComponent<PlayerStrike>();
            // 조건 발동 능력은 M4-2에서 추가됐다. 그 전에 만든 씬에도 붙도록 없으면 여기서 붙인다.
            triggers = GetComponent<PlayerTriggers>();
            if (triggers == null) triggers = gameObject.AddComponent<PlayerTriggers>();
        }

        void Update()
        {
            if (health.IsDead)
            {
                if (IsAttacking) CancelAttack();
                return;
            }

            if (controller.IsGrounded) airAttackUsed = false;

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

        // 공중에서는 한 번 뜰 때 공격을 1회만 할 수 있다. 착지하면 다시 쓸 수 있다.
        bool CanStart() => controller.InputEnabled && !controller.IsDashing && !controller.IsStunned
                           && !controller.IsFrozen && !health.IsDead && !AbilityBusy
                           && (controller.IsGrounded || !airAttackUsed);

        int NextStepIndex()
        {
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
            waveFired = false;
            hitSet.Clear();

            if (!controller.IsGrounded)
            {
                airAttackUsed = true;
                controller.TryHover(Config.airAttackHoverTime);
            }

            if (step.forwardStep > 0f)
                controller.PushOver(transform.forward * step.forwardStep, step.hitStart / stats.AttackSpeed);
        }

        void FinishAttack()
        {
            IsAttacking = false;
            RecordComboProgress();

            bool again = buffered;
            buffered = false;
            if (again && CanStart()) StartAttack(NextStepIndex());
        }

        /// <summary>
        /// 공격 동작을 끊는다(대시, 피격).
        /// 판정이 나가기 전에 끊기면 콤보를 초기화하고, 판정이 시작된 뒤에 끊기면 그 타를 친 것으로 치고
        /// 끊긴 시점부터 유지 시간(0.5초)을 센다.
        /// </summary>
        public void CancelAttack()
        {
            if (!IsAttacking) return;
            IsAttacking = false;
            buffered = false;
            if (elapsed < step.hitStart) ForceResetCombo();
            else RecordComboProgress();
        }

        /// <summary>콤보를 강제로 처음으로 되돌린다. 보스·엘리트의 강공격에 경직될 때도 쓸 예정이다.</summary>
        public void ForceResetCombo() => lastStepIndex = -1;

        void RecordComboProgress()
        {
            lastStepIndex = stepIndex;
            lastEndTime = Time.time;
        }

        /// <summary>검 공격 범위(4.2)와 같은 부채꼴에 한 번 피해를 준다. 일격이 쓴다. 맞힌 적 수를 돌려준다.</summary>
        public int DoAreaHit(int amount, HitKind kind, float knockback, float hitStop, float shakeDegrees, string label, float rangeMultiplier = 1f)
        {
            Vector3 origin = controller.cameraPivot.position;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            float range = Config.attackRange * rangeMultiplier;
            float halfArc = Config.attackArc * 0.5f;

            int count = Physics.OverlapSphereNonAlloc(origin, range, overlap, ~0, QueryTriggerInteraction.Ignore);
            var seen = new HashSet<IDamageable>();
            int hits = 0, total = 0;

            for (int i = 0; i < count; i++)
            {
                Collider col = overlap[i];
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.Team == Team.Player || target.IsDead || !seen.Add(target)) continue;

                Vector3 closest = col is CharacterController ? col.bounds.ClosestPoint(origin) : col.ClosestPoint(origin);
                Vector3 d = closest - origin;
                if (d.magnitude > range) continue;
                if (Mathf.Abs(d.y) > Config.attackHalfHeight) continue;
                Vector3 flat = new Vector3(d.x, 0f, d.z);
                if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(forward, flat) > halfArc) continue;

                var info = new DamageInfo
                {
                    amount = triggers.ApplyExecution(target, amount, out _),
                    kind = kind,
                    sourcePosition = transform.position,
                    knockbackDistance = knockback,
                    hitStop = hitStop,
                };
                if (target.TakeDamage(info))
                {
                    hits++;
                    total += info.amount;
                }
            }

            if (hits > 0)
            {
                controller.Freeze(hitStop);
                if (shake != null) shake.Shake(shakeDegrees);
                LastHitDamage = total;
                LastHitStepName = label + (hits > 1 ? " x" + hits : "");
                LastHitTime = Time.time;
            }
            return hits;
        }

        void TryHit()
        {
            bool inWindow = elapsed >= step.hitStart && prevElapsed <= step.hitStart + step.hitWindow;
            if (!inWindow) return;

            // 검기: 판정이 시작되는 순간 한 번 정면으로 날린다 (근접 판정의 적중 여부와 관계없음)
            if (!waveFired)
            {
                waveFired = true;
                triggers.FireWave(stepIndex, Mathf.Max(1, Mathf.FloorToInt(Config.baseDamage * step.damageMultiplier * stats.AttackMultiplier)));
            }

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

                // CharacterController는 ClosestPoint를 지원하지 않아 경계 상자로 대신한다
                Vector3 closest = col is CharacterController ? col.bounds.ClosestPoint(origin) : col.ClosestPoint(origin);
                Vector3 d = closest - origin;
                if (d.magnitude > range) continue;
                if (Mathf.Abs(d.y) > Config.attackHalfHeight) continue;
                Vector3 flat = new Vector3(d.x, 0f, d.z);
                if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(forward, flat) > halfArc) continue;

                hitSet.Add(target);

                int amount = Mathf.Max(1, Mathf.FloorToInt(Config.baseDamage * step.damageMultiplier * stats.AttackMultiplier));
                amount = triggers.ApplyExecution(target, amount, out _);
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
