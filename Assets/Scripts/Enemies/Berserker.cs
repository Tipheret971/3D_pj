using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 광전사(엘리트, 04 3.2, 7.3). 패턴 셋:
    /// - 광역 공격: 준비 동작 뒤 자기 주변 원 안을 친다(강공격, 재사용 6초).
    /// - 정면 공격: 돌격병처럼 준비 동작 뒤 정면 부채꼴을 친다(재사용 1.5초). 광역 공격이 재사용 대기일 때 쓴다.
    /// - 돌진: 근접 사거리 밖이면 예고 뒤 돌진을 3번 잇고 잠깐 지쳐 멈춘다(강공격, 재사용 5초).
    /// 근접 사거리(광역·정면 공통) 안이면 광역 → 정면 순으로, 밖이면 돌진을 쓴다. 쓸 수 있는 패턴이 없으면 걸어서 쫓는다.
    /// 돌진 중에는 일반 타격·3타로 끊기지 않고, 일격·패링에 맞으면 하던 패턴이 끊긴다.
    /// </summary>
    public class Berserker : Enemy
    {
        public float moveSpeed = 3.5f;

        [Header("근접 (광역·정면 공통 사거리)")]
        public float meleeRange = 3.5f;

        [Header("광역 공격")]
        [Tooltip("05 8.3 엘리트 최소 예고 0.5초")] public float aoeTelegraph = 0.8f;
        public float aoeCooldown = 6f;
        public float aoeRecover = 0.8f;
        public float aoeKnockback = 2.5f;

        [Header("정면 공격")]
        public float frontTelegraph = 0.5f;
        public float frontCooldown = 1.5f;
        [Tooltip("정면 부채꼴의 절반 각도")] public float frontHalfAngle = 60f;
        public float frontRecover = 0.6f;
        [Tooltip("공격 직후 이 시간 동안 몸을 돌리지 않는다")] public float frontHoldFacing = 0.3f;
        public float frontKnockback = 1f;

        [Header("돌진")]
        [Tooltip("근접 사거리 밖이고 이 거리 안이면 돌진한다")] public float dashEngageRange = 14f;
        [Tooltip("마지막 돌진이 끝나거나 일격·패링으로 끊긴 때부터")] public float dashCooldown = 5f;
        public float firstDashTelegraph = 0.8f;
        public float nextDashTelegraph = 0.5f;
        [Tooltip("돌진 예고가 끝나기 이 시간 전부터 방향을 고정한다")] public float aimLockTime = 0.25f;
        public float dashSpeed = 18f;
        public float dashDistance = 9f;
        public int dashCount = 3;
        [Tooltip("돌진 중 이 거리 안에 플레이어가 있으면 맞는다")] public float dashHitRadius = 1.4f;
        public float dashKnockback = 2.5f;
        [Tooltip("3번 돌진한 뒤 멈춰 있는 시간(반격 기회)")] public float exhaustTime = 1.5f;

        enum State { Chase, AoeWindup, FrontWindup, Recover, DashWindup, Dash }

        State state;
        float aoeReadyAt, frontReadyAt, dashReadyAt, recoverUntil, faceLockUntil;
        int dashIndex;
        float dashTravelled;
        bool dashHit;
        Vector3 dashDir;
        GameObject aoeIndicator;

        protected override bool ResistsLightStagger => state == State.Dash;

        protected override void Start()
        {
            base.Start();
            aoeReadyAt = frontReadyAt = dashReadyAt = Now + 1f;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;

            switch (state)
            {
                case State.Chase: Chase(dt); break;

                case State.AoeWindup:
                    if (TickTelegraph(dt))
                    {
                        HideIndicator();
                        AoeHit();
                        aoeReadyAt = Now + aoeCooldown;
                        EnterRecover(aoeRecover, 0f);
                    }
                    break;

                case State.FrontWindup:
                    // 돌격병과 같이 예고가 시작된 뒤에는 방향을 바꾸지 않는다
                    if (TickTelegraph(dt))
                    {
                        FrontHit();
                        frontReadyAt = Now + frontCooldown;
                        EnterRecover(frontRecover, frontHoldFacing);
                    }
                    break;

                case State.Recover:
                    if (Now >= faceLockUntil) FaceTarget(Player.position);
                    if (Now >= recoverUntil) state = State.Chase;
                    break;

                case State.DashWindup:
                    if (TelegraphRemaining > aimLockTime) FaceTarget(Player.position);
                    if (TickTelegraph(dt))
                    {
                        state = State.Dash;
                        dashDir = transform.forward;
                        dashTravelled = 0f;
                        dashHit = false;
                        FlashAttack();
                        ChargeAnimStart();   // 3D 모델: 숙이고 도끼를 앞세운 돌진, 날은 아래로(05 12.6)
                    }
                    break;

                case State.Dash:
                {
                    float step = dashSpeed * dt;
                    Vector3 before = transform.position;
                    MoveBy(dashDir * step);
                    Vector3 moved = transform.position - before;
                    moved.y = 0f;
                    dashTravelled += step;
                    if (!dashHit) TryDashHit();
                    if (state != State.Dash) break;   // 패링으로 경직돼 돌진이 끊겼다
                    // 벽·기둥에 막히면 그 자리에서 돌진을 끝낸다
                    bool blocked = step > 0.0001f && moved.magnitude < step * 0.3f;
                    if (dashTravelled >= dashDistance || blocked) EndDash();
                    break;
                }
            }
        }

        void Chase(float dt)
        {
            FaceTarget(Player.position);
            float d = FlatDistanceTo(Player.position);

            if (d <= meleeRange)
            {
                // 근접 사거리 안: 광역 우선, 대기 중이면 정면
                if (Now >= aoeReadyAt)
                {
                    state = State.AoeWindup;
                    SelectAttackAnim(1);   // 3D 모델: 광역 = 회전 베기(05 12.6)
                    BeginTelegraph(aoeTelegraph);
                    ShowIndicator();
                    return;
                }
                if (Now >= frontReadyAt)
                {
                    state = State.FrontWindup;
                    SelectAttackAnim(0);   // 정면 = 도끼 내려찍기
                    BeginTelegraph(frontTelegraph);
                    return;
                }
                if (d > meleeRange * 0.6f) MoveBy(transform.forward * (moveSpeed * dt));
                return;
            }

            // 근접 사거리 밖: 돌진, 대기 중이면 걸어서 쫓는다
            if (Now >= dashReadyAt && d <= dashEngageRange)
            {
                dashIndex = 0;
                state = State.DashWindup;
                SelectAttackAnim(2);   // 돌진 준비 자세
                BeginTelegraph(firstDashTelegraph);
                return;
            }
            MoveBy(transform.forward * (moveSpeed * dt));
        }

        void EnterRecover(float duration, float holdFacing)
        {
            state = State.Recover;
            recoverUntil = Now + duration;
            faceLockUntil = Now + holdFacing;
        }

        void EndDash()
        {
            dashIndex++;
            if (dashIndex < dashCount)
            {
                ChargeAnimEnd();
                state = State.DashWindup;
                SelectAttackAnim(2);
                BeginTelegraph(nextDashTelegraph);
                return;
            }
            dashReadyAt = Now + dashCooldown;
            ChargeAnimEnd(true, exhaustTime);   // 마지막 돌진 뒤: 휘청이는 충돌 경직 동작
            EnterRecover(exhaustTime, exhaustTime);   // 지쳐 멈춘 동안은 몸도 돌리지 않는다
        }

        // ---- 판정 ----

        void AoeHit()
        {
            FlashAttack();
            Vector3 to = Player.position - transform.position;
            if (Mathf.Abs(to.y) > 2f) return;
            to.y = 0f;
            if (to.magnitude > meleeRange) return;
            Hit(aoeKnockback, true);
        }

        void FrontHit()
        {
            FlashAttack();
            Vector3 to = Player.position - transform.position;
            if (Mathf.Abs(to.y) > 2f) return;
            to.y = 0f;
            if (to.magnitude > meleeRange) return;
            if (Vector3.Angle(transform.forward, to) > frontHalfAngle) return;
            Hit(frontKnockback, false);
        }

        void TryDashHit()
        {
            Vector3 to = Player.position - transform.position;
            if (Mathf.Abs(to.y) > 1.8f) return;
            to.y = 0f;
            if (to.magnitude > dashHitRadius) return;
            dashHit = true;
            Hit(dashKnockback, true);
        }

        void Hit(float knockback, bool heavy)
        {
            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = AttackDamage,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = knockback,
                attacker = this,
                heavy = heavy,
            });
        }

        // ---- 광역 공격 범위 표시 (바닥 원) ----

        void ShowIndicator()
        {
            HideIndicator();
            Vector3 feet = transform.position;
            feet.y -= transform.localScale.y;   // 캡슐 높이 2 × 배율의 절반
            Renderer body = GetComponentInChildren<Renderer>();
            Renderer disc = AoeZone.MakeDisc(null, "BerserkerAoe", 0f, meleeRange * 2f,
                body != null ? body.sharedMaterial : null, new Color(0.9f, 0.45f, 0.1f));
            disc.transform.position = feet + Vector3.up * 0.02f;
            aoeIndicator = disc.gameObject;
        }

        void HideIndicator()
        {
            if (aoeIndicator != null) Destroy(aoeIndicator);
            aoeIndicator = null;
        }

        void OnDisable() => HideIndicator();
        void OnDestroy() => HideIndicator();

        protected override void OnStaggered(bool strong)
        {
            if (!strong) return;
            // 일격·패링에 맞으면 하던 패턴이 끊기고, 끊긴 패턴은 그때부터 재사용 대기
            switch (state)
            {
                case State.AoeWindup: aoeReadyAt = Now + aoeCooldown; break;
                case State.FrontWindup: frontReadyAt = Now + frontCooldown; break;
                case State.DashWindup:
                case State.Dash: dashReadyAt = Now + dashCooldown; break;
            }
            ChargeAnimEnd();
            HideIndicator();
            state = State.Chase;
        }

        protected override void OnRespawned()
        {
            ChargeAnimEnd();
            HideIndicator();
            state = State.Chase;
            aoeReadyAt = frontReadyAt = dashReadyAt = Now + 1f;
        }
    }
}
