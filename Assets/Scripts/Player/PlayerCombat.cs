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
        PlayerPassives passives;
        bool waveFired;
        bool isAirAttack;

        /// <summary>패시브까지 반영한 검 공격 사거리·부채꼴 각도 (05 4.2, 7A.5)</summary>
        float AttackRange => Config.attackRange * passives.RangeMultiplier;
        float AttackHalfArc => Mathf.Min(180f, Config.attackArc * passives.RangeMultiplier) * 0.5f;

        /// <summary>이번 타의 기본 피해(처형 제외). 공중 공격이면 이중 도약 Lv3 배율이 들어간다 (05 6.1).</summary>
        int StepDamage => Mathf.Max(1, Mathf.FloorToInt(Config.baseDamage * step.damageMultiplier * stats.AttackMultiplier
                                                        * (isAirAttack ? passives.AirDamageMultiplier : 1f)));
        bool AbilityBusy => (parry != null && parry.IsBusy) || (strike != null && strike.IsBusy);

        public bool IsAttacking { get; private set; }
        public int CurrentStepNumber => IsAttacking ? stepIndex + 1 : 0;
        public int StepCount => Config.steps.Length;
        /// <summary>1인칭 검 동작용(SwordView): 이번 타의 진행 시간과 판정 시작(공격 속도가 반영된 단계 시간, 초)</summary>
        public float StepElapsed => IsAttacking ? elapsed : 0f;
        public float StepHitStart => IsAttacking ? step.hitStart : 0f;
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
            passives = GetComponent<PlayerPassives>();
            if (passives == null) passives = gameObject.AddComponent<PlayerPassives>();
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
            isAirAttack = !controller.IsGrounded;
            AudioManager.PlaySwing(step.hitKind == HitKind.Combo3);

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

        /// <summary>
        /// 2단 점프 때 PlayerController가 부른다 (05 3.2, 7.3). 공중 공격 횟수를 한 번 다시 채운다.
        /// 횟수를 더하는 것이 아니라 "아직 안 씀"으로 되돌리는 것이라, 점프 후 공격하지 않고 2단 점프하면 여전히 1회뿐이다.
        /// </summary>
        public void ResetAirAttack() => airAttackUsed = false;

        /// <summary>콤보를 강제로 처음으로 되돌린다. 보스·엘리트의 강공격에 경직될 때도 쓸 예정이다.</summary>
        public void ForceResetCombo() => lastStepIndex = -1;

        void RecordComboProgress()
        {
            lastStepIndex = stepIndex;
            lastEndTime = Time.time;
        }

        /// <summary>
        /// 검 공격 판정 (05 4.2): 플레이어가 **바라보는 방향(카메라, 위아래 시선 포함)** 을 기준으로 한 부채꼴.
        /// 시선 평면에서 좌우 각도가 halfArc 이내이고, 시선 평면에서 위아래로 attackHalfHeight 이내이며, 거리가 range 이내면 맞는다.
        /// 아래를 내려다보면 부채꼴도 아래로 기울어 발밑의 적을 칠 수 있다.
        /// </summary>
        bool InAttackFan(Collider col, Vector3 origin, float range, float halfArc, out Vector3 hitPos)
        {
            // CharacterController는 ClosestPoint를 지원하지 않아 경계 상자로 대신한다
            hitPos = col is CharacterController ? col.bounds.ClosestPoint(origin) : col.ClosestPoint(origin);
            Vector3 d = hitPos - origin;
            if (d.magnitude > range) return false;

            Vector3 local = Quaternion.Inverse(controller.cameraPivot.rotation) * d;
            if (Mathf.Abs(local.y) > Config.attackHalfHeight) return false;
            Vector3 flat = new Vector3(local.x, 0f, local.z);
            return flat.sqrMagnitude <= 0.0001f || Vector3.Angle(Vector3.forward, flat) <= halfArc;
        }

        static HitMaterial ResolveHitMaterial(IDamageable target, in DamageInfo info)
        {
            if (target is ShieldBearer sb && sb.IsShielded(info)) return HitMaterial.Metal;
            return target is Enemy en ? en.SoundMaterial : HitMaterial.Flesh;
        }

        static HitVfxStyle ResolveHitStyle(IDamageable target, in DamageInfo info, bool executed, bool heavyAttack)
        {
            if (executed) return HitVfxStyle.Execution;
            if (target is ShieldBearer sb && sb.IsShielded(info)) return HitVfxStyle.Shielded;
            if (info.kind == HitKind.Strike) return HitVfxStyle.Strike;
            return heavyAttack ? HitVfxStyle.Heavy : HitVfxStyle.Normal;
        }

        /// <summary>검 공격 범위(4.2)와 같은 부채꼴에 한 번 피해를 준다. 일격이 쓴다. 맞힌 적 수를 돌려준다.</summary>
        public int DoAreaHit(int amount, HitKind kind, float knockback, float hitStop, float shakeDegrees, string label, float rangeMultiplier = 1f)
        {
            Vector3 origin = controller.cameraPivot.position;
            float range = AttackRange * rangeMultiplier;
            float halfArc = AttackHalfArc;

            int count = Physics.OverlapSphereNonAlloc(origin, range, overlap, ~0, QueryTriggerInteraction.Ignore);
            var seen = new HashSet<IDamageable>();
            int hits = 0, total = 0;

            for (int i = 0; i < count; i++)
            {
                Collider col = overlap[i];
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.Team == Team.Player || target.IsDead || !seen.Add(target)) continue;

                if (!InAttackFan(col, origin, range, halfArc, out Vector3 hitPos)) continue;

                var info = new DamageInfo
                {
                    amount = triggers.ApplyExecution(target, amount, out bool executed),
                    kind = kind,
                    sourcePosition = transform.position,
                    knockbackDistance = knockback,
                    hitStop = hitStop,
                };
                if (target.TakeDamage(info))
                {
                    hits++;
                    total += info.amount;
                    passives.OnDamageDealt(info.amount, hitPos);
                    CombatVfx.SpawnHitSpark(hitPos, hitPos - origin, ResolveHitStyle(target, info, executed, true));
                    AudioManager.PlayHit(ResolveHitMaterial(target, info), heavy: true);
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
                triggers.FireWave(stepIndex, StepDamage);
            }

            Vector3 origin = controller.cameraPivot.position;
            float range = AttackRange;
            float halfArc = AttackHalfArc;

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

                if (!InAttackFan(col, origin, range, halfArc, out Vector3 hitPos)) continue;

                hitSet.Add(target);

                int amount = triggers.ApplyExecution(target, StepDamage, out bool executed);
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
                    passives.OnDamageDealt(amount, hitPos);
                    maxStop = Mathf.Max(maxStop, step.hitStop);
                    bool heavyAttack = stepIndex >= StepCount - 1 || isAirAttack;
                    CombatVfx.SpawnHitSpark(hitPos, hitPos - origin, ResolveHitStyle(target, info, executed, heavyAttack));
                    AudioManager.PlayHit(ResolveHitMaterial(target, info), heavyAttack);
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
