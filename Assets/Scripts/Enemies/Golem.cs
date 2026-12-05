using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 5층 보스 문지기 골렘 (04 3.3, 7.5). HP가 35% 아래로 떨어지면 2페이즈.
    /// - 펀치: 정면 부채꼴 강공격. 2페이즈에서 피해와 범위가 커진다.
    /// - 돌 던지기: 느린 큰 돌. 2페이즈에서 피해와 크기가 커진다. 펀치 범위 밖이면 항상 이것을 쓴다.
    /// - 땅 내려찍기: 자기 주변의 매우 넓은 원. 예고 중 붉게 빛나며(패링 불가) 그로기 게이지가 잠긴다.
    ///   대시 무적으로도 피할 수 없고, 터질 때 점프 최대 높이보다 높이 떠 있어야(2단 점프) 피한다.
    ///   2페이즈에서는 내려찍은 1초 뒤 바닥이 한 번 더 터진다.
    /// 펀치 범위 안에서는 펀치와 돌 던지기를 무작위로 고른다. 내려찍기는 재사용 대기가 끝나면 가장 먼저 쓴다.
    /// </summary>
    public class Golem : Boss
    {
        static readonly Color NormalTelegraph = new Color(1f, 0.55f, 0.1f);   // 패링 가능한 예고는 주황
        static readonly Color UnparryableTelegraph = Color.red;               // 패링 불가는 빨강 (04 3.3)

        public float moveSpeed = 2.5f;
        [Tooltip("공격이 끝나고 다음 공격을 고르기까지 걸어서 쫓는 시간")] public float idleTime = 1.2f;
        [Tooltip("2페이즈에서 펀치·돌 던지기 피해 배율")] public float phase2DamageMultiplier = 1.3f;

        [Header("펀치")]
        public float punchRange = 4.5f;
        [Tooltip("2페이즈 펀치 범위 배율")] public float phase2PunchRangeMultiplier = 1.3f;
        public float punchHalfAngle = 60f;
        public float punchTelegraph = 0.8f;
        public float punchRecover = 0.8f;
        public float punchKnockback = 2.5f;

        [Header("돌 던지기")]
        public float throwTelegraph = 0.9f;
        public float throwRecover = 0.8f;
        public float rockSpeed = 12f;
        public float rockSize = 1.0f;
        [Tooltip("2페이즈 돌 크기")] public float phase2RockSize = 1.5f;
        [Tooltip("공격력 대비 돌 피해 배율")] public float rockDamageMultiplier = 0.8f;
        public Material rockMaterial;

        [Header("땅 내려찍기")]
        [Tooltip("플레이테스트: 10 m → 30 m (보스 아레나 전체를 덮는다)")] public float slamRadius = 30f;
        public float slamTelegraph = 1.6f;
        public float slamCooldown = 14f;
        [Tooltip("싸움 시작 뒤 첫 내려찍기까지")] public float slamFirstDelay = 8f;
        [Tooltip("공격력 대비 내려찍기 피해 배율")] public float slamDamageMultiplier = 1.5f;
        public float slamKnockback = 3f;
        [Tooltip("2페이즈: 내려찍은 뒤 바닥이 다시 터지기까지")] public float secondBurstDelay = 1f;
        public float slamRecover = 1.2f;
        [Tooltip("점프 최대 높이보다 이만큼 높이 떠 있어야 피한다")] public float slamHeightMargin = 0.3f;

        enum State { Idle, PunchWindup, ThrowWindup, SlamWindup, SlamAfter, Recover }

        State state;
        float idleUntil, recoverUntil, slamReadyAt, secondBurstAt;
        GameObject slamIndicator;
        Renderer slamIndicatorRenderer;

        float PunchRange => punchRange * (Phase >= 2 ? phase2PunchRangeMultiplier : 1f);
        int PhaseDamage(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * (Phase >= 2 ? phase2DamageMultiplier : 1f)));

        // 내려찍기 예고부터 (2페이즈는 두 번째 폭발까지) 그로기 게이지가 잠긴다
        protected override bool AttackLocksGroggy => state == State.SlamWindup || state == State.SlamAfter;

        protected override void Start()
        {
            base.Start();
            idleUntil = Now + 1f;
            slamReadyAt = Now + slamFirstDelay;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (Transitioning) return;   // 페이즈 전환 동작 중에는 아무것도 하지 않는다

            switch (state)
            {
                case State.Idle:
                {
                    FaceTarget(Player.position);
                    float d = FlatDistanceTo(Player.position);
                    if (Now < idleUntil)
                    {
                        if (d > PunchRange * 0.7f) MoveBy(transform.forward * (moveSpeed * dt));
                        break;
                    }
                    ChooseAttack(d);
                    break;
                }

                case State.PunchWindup:
                    if (TickTelegraph(dt))
                    {
                        Punch();
                        EnterRecover(punchRecover);
                    }
                    break;

                case State.ThrowWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt))
                    {
                        ThrowRock();
                        EnterRecover(throwRecover);
                    }
                    break;

                case State.SlamWindup:
                    if (TickTelegraph(dt))
                    {
                        SlamBurst();
                        slamReadyAt = Now + slamCooldown;
                        if (Phase >= 2)
                        {
                            state = State.SlamAfter;
                            secondBurstAt = Now + secondBurstDelay;
                            SetIndicatorColor(new Color(0.6f, 0.05f, 0.05f));
                        }
                        else
                        {
                            HideIndicator();
                            EnterRecover(slamRecover);
                        }
                    }
                    break;

                case State.SlamAfter:
                    if (Now >= secondBurstAt)
                    {
                        SlamBurst();
                        HideIndicator();
                        EnterRecover(slamRecover);
                    }
                    break;

                case State.Recover:
                    if (Now >= recoverUntil)
                    {
                        state = State.Idle;
                        idleUntil = Now + idleTime;
                    }
                    break;
            }
        }

        void ChooseAttack(float distance)
        {
            if (Now >= slamReadyAt)
            {
                state = State.SlamWindup;
                BeginTelegraph(slamTelegraph, UnparryableTelegraph, instant: true);
                ShowIndicator();
                return;
            }

            // 펀치 범위 밖이면 항상 돌 던지기, 안이면 무작위 (사용자 결정: 보스 패턴 선택은 무작위, 층 구성 고정 F1과 별개)
            bool punch = distance <= PunchRange && Random.value < 0.5f;
            if (punch)
            {
                state = State.PunchWindup;
                BeginTelegraph(punchTelegraph, NormalTelegraph);   // 예고가 시작되면 방향 고정
            }
            else
            {
                state = State.ThrowWindup;
                BeginTelegraph(throwTelegraph, NormalTelegraph);
            }
        }

        void EnterRecover(float seconds)
        {
            state = State.Recover;
            recoverUntil = Now + seconds;
        }

        // ---- 공격 ----

        void Punch()
        {
            FlashAttack();
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            float reach = PunchRange + transform.localScale.x * 0.5f;
            if (to.magnitude > reach) return;
            if (Vector3.Angle(transform.forward, to) > punchHalfAngle) return;
            if (Player.position.y - Feet.y > 3f) return;

            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = PhaseDamage(1f),
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = punchKnockback,
                attacker = this,
                heavy = true,
            });
        }

        void ThrowRock()
        {
            FlashAttack();
            float size = Phase >= 2 ? phase2RockSize : rockSize;
            Vector3 muzzle = transform.position + Vector3.up * (transform.localScale.y * 0.5f)
                             + transform.forward * (transform.localScale.x * 0.5f + size * 0.5f + 0.3f);
            Vector3 aim = Player.position + Vector3.up * 1.0f;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Rock";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = muzzle;
            go.transform.localScale = Vector3.one * size;
            if (rockMaterial != null) go.GetComponent<Renderer>().sharedMaterial = rockMaterial;

            var p = go.AddComponent<Projectile>();
            p.speed = rockSpeed;
            p.radius = size * 0.5f;
            p.lifetime = 6f;
            p.Launch(aim - muzzle, PhaseDamage(rockDamageMultiplier));
        }

        Vector3 Feet => transform.position - Vector3.up * transform.localScale.y;   // 캡슐 높이 2 × 배율의 절반

        void SlamBurst()
        {
            FlashAttack();
            FlashIndicator();

            var stats = Player.GetComponent<PlayerStats>();
            float safeHeight = (stats != null && stats.config != null ? stats.config.jumpHeight : 1.2f) + slamHeightMargin;
            Vector3 to = Player.position - Feet;
            if (to.y > safeHeight) return;   // 2단 점프로 충분히 높이 떠 있으면 피한다
            to.y = 0f;
            if (to.magnitude > slamRadius) return;

            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = Mathf.Max(1, Mathf.RoundToInt(AttackDamage * slamDamageMultiplier)),
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = slamKnockback,
                attacker = this,
                heavy = true,
                unparryable = true,
                undodgeable = true,
            });
        }

        // ---- 내려찍기 범위 표시 ----

        void ShowIndicator()
        {
            HideIndicator();
            Renderer body = GetComponentInChildren<Renderer>();
            slamIndicatorRenderer = AoeZone.MakeDisc(null, "GolemSlam", 0f, slamRadius * 2f,
                body != null ? body.sharedMaterial : null, new Color(0.85f, 0.1f, 0.1f));
            slamIndicatorRenderer.transform.position = Feet + Vector3.up * 0.02f;
            slamIndicator = slamIndicatorRenderer.gameObject;
        }

        void SetIndicatorColor(Color c)
        {
            if (slamIndicatorRenderer == null) return;
            var block = new MaterialPropertyBlock();
            slamIndicatorRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            slamIndicatorRenderer.SetPropertyBlock(block);
        }

        void FlashIndicator()
        {
            // 터지는 순간 하얗게 번쩍인 뒤 원래 색으로 (2페이즈 두 번째 폭발 대기 동안은 어두운 빨강)
            SetIndicatorColor(Color.white);
            CancelInvoke(nameof(RestoreIndicator));
            Invoke(nameof(RestoreIndicator), 0.12f);
        }

        void RestoreIndicator() => SetIndicatorColor(new Color(0.6f, 0.05f, 0.05f));

        void HideIndicator()
        {
            CancelInvoke(nameof(RestoreIndicator));
            if (slamIndicator != null)
            {
                // 마지막 폭발의 번쩍임이 보이도록 잠깐 남겨 둔다
                Destroy(slamIndicator, 0.12f);
            }
            slamIndicator = null;
            slamIndicatorRenderer = null;
        }

        void OnDisable() => HideIndicator();
        void OnDestroy() => HideIndicator();

        protected override void OnAttackCancelled()
        {
            HideIndicator();
            state = State.Idle;
            idleUntil = Now + idleTime;
        }

        protected override void OnPhaseChanged(int phase)
        {
            // 페이즈 전환 뒤 내려찍기 재사용 대기를 초기화한다 → 전환 동작이 끝나면 바로 쓸 수 있다 (플레이테스트)
            slamReadyAt = Now + transitionTime;
        }
    }
}
