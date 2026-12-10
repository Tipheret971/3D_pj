using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 35층 보스 드래곤 (04 8.5, 7.14). HP 50% 아래에서 2페이즈.
    /// - 앞발 2연타(주황, 패링 가능) · 꼬리 휩쓸기(빨강, 패링 불가, 주위 전체): 플레이어가 뒤쪽 120°에 있을 때, 그리고 평타 사이에 무작위로 섞여.
    /// - 부채꼴 브레스(붉게, 패링·회피 불가): 2초 동안 0.5초마다 피해. 2페이즈는 왼쪽→오른쪽으로 훑는 회전 브레스(120°).
    /// - 비행 돌진: 날갯짓하며 날아올라(맞지 않음) 경로를 바닥에 표시한 뒤, 공중에서 곡선으로 내려오며 아레나를 가로질러 활공. 대시로 피한다. 2페이즈는 2연속.
    /// - 드래곤 피어(파랑): 아레나 전체 1.5초 속박 → 앞발 2연타 또는 비행 돌진으로 연계(브레스는 연계하지 않음).
    /// - 화염 비(2페이즈): 날아올라 아레나 위를 돌며 화염구를 떨어뜨리고, 끝에 착지 충격(점프로 파훼).
    /// 비행 돌진과 화염 비 동안에는 그로기 게이지가 잠긴다. 공중에 있는 동안은 피해를 받지 않는다.
    /// </summary>
    public class Dragon : Boss
    {
        public override HitMaterial SoundMaterial => HitMaterial.Bone;
        static readonly Color FireColor = new Color(1f, 0.55f, 0.1f, 0.6f);

        [Tooltip("장판·경로·브레스 표시용 반투명 재질")] public Material effectMaterial;
        [Tooltip("화염구 재질")] public Material fireMaterial;

        [Header("이동")]
        public float moveSpeed = 3f;
        [Tooltip("초당 회전 각도. 등 뒤로 돌아갈 틈이 생기게 제한한다")] public float turnSpeed = 150f;
        public float idleTime = 1.0f;
        [Tooltip("아레나 중심에서 이 반지름 안에서만 움직인다(아레나 지름 40 m)")] public float arenaRadius = 18f;

        [Header("앞발 2연타")]
        public float pawRange = 4f;
        public float pawHalfAngle = 60f;
        public float pawTelegraph = 0.7f;
        [Tooltip("두 번째 앞발의 예고")] public float pawSecondDelay = 0.5f;
        public float pawRecover = 0.8f;
        public float pawDamageMultiplier = 1f;
        [Header("2페이즈 발밑 장판 (플레이테스트 2026-12-09, 04 7.14)")]
        [Tooltip("2페이즈: 앞발 2연타가 끝나면 플레이어 발밑에 패링·회피(대시 무적) 불가 장판을 깐다")] public bool pawZonePhase2 = true;
        public float pawZoneRadius = 3.5f;
        [Tooltip("깔린 뒤 터지기까지")] public float pawZoneDelay = 1.0f;
        public float pawZoneDamageMultiplier = 1f;
        public float pawKnockback = 2.5f;

        [Header("꼬리 휩쓸기")]
        public float tailRange = 6f;
        [Tooltip("드래곤 정면에서 이 각도보다 뒤에 있으면 꼬리를 쓴다 (뒤쪽 120°)")] public float tailTriggerAngle = 120f;
        public float tailTelegraph = 0.8f;
        public float tailCooldown = 4f;
        public float tailRecover = 0.8f;
        public float tailDamageMultiplier = 1.2f;
        public float tailKnockback = 4f;
        [Tooltip("앞발 사거리 안에서 앞발 대신 꼬리를 쓸 확률(플레이테스트 2026-12-08: 앞발과 섞어 무작위로)")] public float tailMixChance = 0.35f;

        [Header("부채꼴 브레스")]
        public float breathTelegraph = 1.2f;
        public float breathRange = 18f;
        public float breathAngle = 70f;
        public float breathDuration = 2f;
        public float breathTick = 0.5f;
        public float breathDamageMultiplier = 0.7f;   // 플레이테스트: 0.35 → 0.7 (2배)
        public float breathCooldown = 9f;
        public float breathFirstDelay = 5f;
        public float breathRecover = 0.8f;
        [Tooltip("2페이즈 회전 브레스가 훑는 전체 각도")] public float sweepAngle = 120f;
        [Tooltip("2페이즈 회전 브레스 불줄기의 폭")] public float sweepBeamAngle = 30f;

        [Header("비행 돌진")]
        public float flyHeight = 5.5f;   // 플레이테스트 2026-12-10: 실내 보스 아레나 천장(18 m) 위로 올라가지 않도록 10 → 5.5 m (크기 5.4배)
        public float riseTime = 0.8f;   // 플레이테스트 2026-12-08: 날갯짓으로 떠오르는 모습이 보이게 0.5 → 0.8초(돌진 예고는 1.5 → 1.2초로 줄여 합 2초 유지)
        [Tooltip("경로 표시 시간. 피어 연계 때 속박(1.5초)이 풀린 뒤 0.5초가 남도록 riseTime + 이 값 = 2초")] public float dashTelegraph = 1.2f;
        [Tooltip("2페이즈 두 번째 돌진의 경로 표시 시간")] public float dashSecondTelegraph = 1.0f;
        public float dashWidth = 6f;   // 크기 5.4배(몸 지름 5.4 m)에 맞춰 5 → 6 m(임의)
        [Tooltip("돌진을 시작해 이 수평 거리 동안 공중에서 바닥까지 곡선으로 내려온다(처음엔 가파르게, 끝은 완만하게)")] public float dashDescentDistance = 10f;
        public float dashSpeed = 28f;
        public float dashDamageMultiplier = 2f;
        public float dashKnockback = 4f;
        public float dashCooldown = 12f;
        public float dashFirstDelay = 8f;
        public float dashRecover = 1.0f;

        [Header("드래곤 피어")]
        public float fearTelegraph = 1.0f;
        public float fearRootTime = 1.5f;
        public float fearCooldown = 18f;
        public float fearFirstDelay = 12f;
        [Tooltip("이 거리 안이면 앞발로, 밖이면 비행 돌진으로 연계")] public float fearPawDistance = 12f;
        [Tooltip("피어 → 앞발 연계 때 다가가는 속도")] public float fearRushSpeed = 10f;

        [Header("화염 비 (2페이즈)")]
        public int rainCount = 10;
        public float rainInterval = 0.35f;
        public float rainRadius = 2.5f;
        public float rainDelay = 1f;
        [Tooltip("화염구를 플레이어 주변 이 반지름 안에 떨어뜨린다(첫 개는 플레이어 위치)")] public float rainSpread = 3f;
        public float rainDamageMultiplier = 0.7f;
        public float rainCircleRadius = 12f;
        public float rainCooldown = 22f;
        public float landTelegraph = 1f;
        [Tooltip("플레이테스트: 8 m → 맵 전체. 아레나(지름 40 m) 어디에 내려앉아도 끝까지 닿는다")] public float landRadius = 40f;
        public float landRingSpeed = 20f;
        [Tooltip("착지 충격은 바닥에서 이 높이 아래에 있으면 맞는다(일반 점프로 넘음)")] public float landHitHeight = 0.6f;
        public float landDamageMultiplier = 1f;
        [Tooltip("내려앉는 순간 맵 전체 충격(발이 landHitHeight 아래면 맞음, 점프로만 피함). 사용자 요청 2026-12-09, 배율은 임의")] public float landImpactDamageMultiplier = 1f;
        public float landRecover = 1.2f;

        [Header("3D 모델 동작 (05 12.6)")]
        [Tooltip("브레스 동안 늘려 재생할 브레스 클립 구간(초, 타격 시점부터)")] public float breathClipWindow = 0.8f;

        enum State
        {
            Idle, PawWindup, PawSecond, TailWindup, BreathWindup, Breathing,
            DashRise, DashAim, DashGo, FearWindup, FearRush, RainRise, RainFly, LandWindup, Recover
        }

        State state;
        float idleUntil, recoverUntil, stateTimer, nextTick;
        float tailReadyAt, breathReadyAt, dashReadyAt, fearReadyAt, rainReadyAt;
        int dashesLeft, rainLeft;
        bool dashHit;
        Vector3 dashStart, dashEnd, riseFrom, landPoint;
        float dashFromHeight;   // 돌진을 시작할 때의 높이
        bool secondRise;        // 2페이즈 둘째 돌진을 위해 다시 날아오르는 중
        Quaternion breathRotation;
        float rainAngle;
        float groundY;

        Transform fx;
        GameObject breathFan, sweepFan, sweepBeam, landRing;
        Renderer breathFanR, sweepFanR, sweepBeamR;
        EnemyVfx.DragonBreathFx breathFx;

        float BodyRadius => transform.localScale.x * 0.5f;
        Vector3 Feet => new Vector3(transform.position.x, transform.position.y - transform.localScale.y, transform.position.z);   // 지금 높이 기준(공중이면 발도 공중)
        int Dmg(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul));

        bool Airborne => state == State.DashRise || state == State.DashAim || state == State.RainRise
                         || state == State.RainFly || state == State.LandWindup;

        // 비행 돌진과 화염 비(착지까지) 동안 그로기 게이지가 잠긴다 (04 8.5)
        protected override bool AttackLocksGroggy => Airborne || state == State.DashGo;
        public override string StatusText => Airborne ? Loc.T("비행 중", "Airborne") : "";

        protected override void Awake()
        {
            BuildBodyParts();   // 기반 Awake가 렌더러를 모으기 전에 붙여야 피격·예고 색이 함께 바뀐다
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            groundY = transform.position.y;
            idleUntil = Now + 1f;
            breathReadyAt = Now + breathFirstDelay;
            dashReadyAt = Now + dashFirstDelay;
            fearReadyAt = Now + fearFirstDelay;
            rainReadyAt = float.MaxValue;
            BuildFx();
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
            => Airborne ? 0 : base.ModifyIncomingDamage(info, amount);   // 공중에서는 맞지 않는다

        protected override void Think(float dt)
        {
            if (Anim != null) Anim.flapping = Airborne || state == State.DashGo;   // 공중에 있는 동안 날갯짓(05 12.6)
            if (Player == null) return;
            if (Transitioning) return;

            switch (state)
            {
                case State.Idle: UpdateIdle(dt); break;

                case State.PawWindup:
                    if (TickTelegraph(dt))
                    {
                        Paw();
                        TurnToward(Player.position, 360f);   // 둘째 앞발은 다시 플레이어 쪽으로
                        state = State.PawSecond;
                        SelectAttackAnim(5);   // 둘째 앞발: 다른 발로 한 번 더 내려친다 (Attack6)
                        BeginTelegraph(pawSecondDelay);
                    }
                    break;

                case State.PawSecond:
                    if (TickTelegraph(dt))
                    {
                        Paw();
                        if (Phase >= 2 && pawZonePhase2) SpawnPawZone();
                        EnterRecover(pawRecover);
                    }
                    break;

                case State.TailWindup:
                    if (TickTelegraph(dt)) { Tail(); EnterRecover(tailRecover); }
                    break;

                case State.BreathWindup:
                    if (TickTelegraph(dt)) StartBreath();
                    break;

                case State.Breathing: UpdateBreath(dt); break;

                case State.DashRise:
                    stateTimer += dt;
                    SetHeight(Mathf.SmoothStep(0f, flyHeight, stateTimer / riseTime), riseFrom);   // 날갯짓하며 부드럽게 떠오른다
                    if (stateTimer >= riseTime) { BeginDashAim(secondRise ? dashSecondTelegraph : dashTelegraph); secondRise = false; }
                    break;

                case State.DashAim:
                    if (TickTelegraph(dt)) BeginDashGo();
                    break;

                case State.DashGo: UpdateDash(dt); break;

                case State.FearWindup:
                    if (TickTelegraph(dt)) Roar();
                    break;

                case State.FearRush:
                {
                    stateTimer += dt;
                    TurnToward(Player.position, 360f);
                    float d = FlatDistanceTo(Player.position);
                    if (d > PawReach * 0.8f) MoveBy(transform.forward * Mathf.Min(fearRushSpeed * dt, d - PawReach * 0.8f));
                    if (d <= PawReach * 0.8f || stateTimer >= 1.2f)
                    {
                        state = State.PawWindup;
                        BeginTelegraph(pawTelegraph);
                    }
                    break;
                }

                case State.RainRise:
                    stateTimer += dt;
                    SetHeight(Mathf.SmoothStep(0f, flyHeight, stateTimer / riseTime), riseFrom);
                    if (stateTimer >= riseTime)
                    {
                        state = State.RainFly;
                        rainLeft = rainCount;
                        nextTick = Now;
                        rainAngle = Mathf.Atan2(transform.position.z, transform.position.x);
                    }
                    break;

                case State.RainFly: UpdateRain(dt); break;

                case State.LandWindup:
                    if (TickTelegraph(dt)) Land();
                    break;

                case State.Recover:
                    if (Now >= recoverUntil) { state = State.Idle; idleUntil = Now + idleTime; }
                    break;
            }
        }

        // ---- 패턴 고르기 ----

        float PawReach => pawRange + BodyRadius;

        void UpdateIdle(float dt)
        {
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            float behind = Vector3.Angle(transform.forward, to);

            // 등 뒤에 붙어 있으면 꼬리 (회전이 느려 뒤로 돌아갈 틈이 있다)
            if (behind >= tailTriggerAngle && d <= tailRange + BodyRadius && Now >= tailReadyAt && Now >= idleUntil - idleTime * 0.5f)
            {
                BeginTail();
                return;
            }

            TurnToward(Player.position, turnSpeed * dt);
            bool facing = Vector3.Angle(transform.forward, to) < 30f;
            if (d > PawReach * 0.8f && Vector3.Angle(transform.forward, to) < 60f)
                MoveBy(transform.forward * (moveSpeed * dt));
            if (Now < idleUntil) return;

            if (Phase >= 2 && Now >= rainReadyAt) { rainReadyAt = Now + rainCooldown; BeginRise(State.RainRise); return; }
            if (Now >= fearReadyAt)
            {
                fearReadyAt = Now + fearCooldown;
                state = State.FearWindup;
                SelectAttackAnim(2);   // 날개를 펼친 포효
                BeginTelegraph(fearTelegraph, AttackKind.Unavoidable);   // 속박은 피할 수 없다 = 보라(예전 파랑)
                return;
            }
            if (Now >= dashReadyAt && (d > PawReach || Random.value < 0.4f)) { StartDash(); return; }
            if (!facing) return;
            if (Now >= breathReadyAt && d <= breathRange * 0.9f && (d > PawReach || Random.value < 0.5f))
            {
                breathReadyAt = Now + breathCooldown;
                state = State.BreathWindup;
                breathRotation = transform.rotation;
                SelectAttackAnim(1);   // 숨을 들이켰다 불을 뿜는 동작
                BeginTelegraph(breathTelegraph, AttackKind.Unavoidable);   // 브레스는 패링·회피 불가
                ShowBreathWarn();
                AudioManager.Play("sfx_boss_dragon_roar", 1.0f, 0.03f);
                return;
            }
            if (d <= PawReach && Now >= tailReadyAt && Random.value < tailMixChance) { BeginTail(); return; }   // 앞발과 섞어 꼬리
            if (d <= PawReach)
            {
                state = State.PawWindup;
                BeginTelegraph(pawTelegraph);
            }
        }

        // 꼬리 휩쓸기: 몸을 틀며 꼬리로 주위를 한 바퀴 쓴다. 패링 불가(몸이 살짝 붉어짐, 플레이테스트 2026-12-08)
        void BeginTail()
        {
            tailReadyAt = Now + tailCooldown;
            state = State.TailWindup;
            SelectAttackAnim(3);   // 꼬리 휩쓸기 동작
            BeginTelegraph(tailTelegraph, AttackKind.Unparryable);
        }

        void EnterRecover(float seconds)
        {
            state = State.Recover;
            recoverUntil = Now + seconds;
        }

        void TurnToward(Vector3 point, float maxDegrees)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), maxDegrees);
        }

        // ---- 앞발·꼬리 ----

        void Paw()
        {
            FlashAttack();
            // 앞발이 땅을 내려찍는 자리: 뼛가루·파편 + 심장 불씨
            Vector3 paw = transform.position + transform.forward * (BodyRadius * 0.8f + pawRange * 0.5f);
            BossVfx.SpawnGroundImpact(new Vector3(paw.x, groundY - transform.localScale.y, paw.z), 3f, BossVfx.ImpactStyle.Bone, EnemyVfx.FireOrange);
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            if (to.magnitude > PawReach) return;
            if (Vector3.Angle(transform.forward, to) > pawHalfAngle) return;
            if (Player.position.y - Feet.y > 3f) return;
            Hit(Dmg(pawDamageMultiplier), pawKnockback, parryable: true, dodgeable: true);
        }

        /// <summary>2페이즈 앞발 2연타 뒤 플레이어 발밑 장판: 패링 불가, 대시 무적 무시. 원 밖으로 나가거나 2단 점프로 피한다</summary>
        void SpawnPawZone()
        {
            Vector3 p = Player.position;
            AoeZone.Spawn(new Vector3(p.x, 0f, p.z), pawZoneRadius, pawZoneDelay, Dmg(pawZoneDamageMultiplier), effectMaterial, undodgeable: true);   // 보라
        }

        void Tail()
        {
            FlashAttack();
            BossVfx.SpawnTailSweep(Feet, tailRange + BodyRadius);
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            if (to.magnitude > tailRange + BodyRadius) return;
            if (Player.position.y - Feet.y > 3f) return;
            Hit(Dmg(tailDamageMultiplier), tailKnockback, parryable: false, dodgeable: true);   // 몸을 틀며 휘둘러 주위 전체, 패링 불가
        }

        bool Hit(int amount, float knockback, bool parryable, bool dodgeable, bool noStun = false, bool heavy = true)
        {
            var target = Player.GetComponent<IDamageable>();
            if (target == null) return false;
            return target.TakeDamage(new DamageInfo
            {
                amount = amount,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = knockback,
                attacker = parryable ? this : null,
                heavy = heavy,
                unparryable = !parryable,
                undodgeable = !dodgeable,
                noStun = noStun,
            });
        }

        // ---- 브레스 ----

        void ShowBreathWarn()
        {
            bool sweep = Phase >= 2;
            GameObject fan = sweep ? sweepFan : breathFan;
            PlaceOnGround(fan, breathRotation);
            SetColor(sweep ? sweepFanR : breathFanR, AttackPalette.Zone(true));   // 패링·회피 불가 범위 = 반투명 보라
            fan.SetActive(true);
        }

        void StartBreath()
        {
            state = State.Breathing;
            stateTimer = 0f;
            nextTick = 0f;
            AudioManager.Play("sfx_boss_dragon_breath", 0.95f, 0.03f);
            if (Phase >= 2)
            {
                sweepBeam.SetActive(true);
                SetColor(sweepFanR, new Color(1f, 0.25f, 0.1f, 0.15f));
            }
            else SetColor(breathFanR, FireColor);
            if (breathFx != null)
            {
                bool sweep = Phase >= 2;
                float startYaw = sweep ? -(sweepAngle - sweepBeamAngle) * 0.5f : 0f;
                Quaternion rot = breathRotation * Quaternion.Euler(4f, startYaw, 0f);
                Vector3 mouth = BreathOrigin(rot);
                breathFx.PlayBreath(mouth, rot, sweep ? sweepBeamAngle : breathAngle, breathRange);
            }
            StrikeFollowAnim(1, breathDuration, breathClipWindow);   // 불을 뿜는 구간을 브레스 시간만큼 늘려 재생
            UpdateBreath(0f);
        }

        void UpdateBreath(float dt)
        {
            stateTimer += dt;
            bool sweep = Phase >= 2;
            float beamYaw = 0f;
            if (sweep)
            {
                // 왼쪽 끝에서 오른쪽 끝으로 훑는다 (불줄기 가운데가 ±(전체 - 폭)/2)
                float half = (sweepAngle - sweepBeamAngle) * 0.5f;
                beamYaw = Mathf.Lerp(-half, half, Mathf.Clamp01(stateTimer / breathDuration));
                PlaceOnGround(sweepBeam, breathRotation * Quaternion.Euler(0f, beamYaw, 0f));
            }
            if (breathFx != null)
            {
                Quaternion rot = breathRotation * Quaternion.Euler(4f, beamYaw, 0f);
                breathFx.UpdatePose(BreathOrigin(rot), rot, sweep ? sweepBeamAngle : breathAngle, breathRange);
            }

            if (stateTimer >= nextTick && stateTimer < breathDuration)
            {
                nextTick += breathTick;
                FlashAttack();
                Vector3 forward = breathRotation * Quaternion.Euler(0f, beamYaw, 0f) * Vector3.forward;
                float halfAngle = (sweep ? sweepBeamAngle : breathAngle) * 0.5f;
                Vector3 to = Player.position - transform.position;
                to.y = 0f;
                if (to.magnitude <= breathRange + BodyRadius && Vector3.Angle(forward, to) <= halfAngle
                    && Player.position.y - Feet.y < 4f)
                    Hit(Dmg(breathDamageMultiplier), 0f, parryable: false, dodgeable: false, noStun: true, heavy: false);
            }

            if (stateTimer >= breathDuration)
            {
                HideBreath();
                EnterRecover(breathRecover);
            }
        }

        Vector3 BreathOrigin(Quaternion rot) => Feet + Vector3.up * 2.1f + (rot * Vector3.forward) * (BodyRadius * 0.65f);

        void HideBreath()
        {
            if (breathFan != null) breathFan.SetActive(false);
            if (sweepFan != null) sweepFan.SetActive(false);
            if (sweepBeam != null) sweepBeam.SetActive(false);
            if (breathFx != null) breathFx.StopBreath();
        }

        // ---- 비행 돌진 ----

        void StartDash()
        {
            dashReadyAt = Now + dashCooldown;
            dashesLeft = Phase >= 2 ? 2 : 1;
            BeginRise(State.DashRise);
        }

        void BeginRise(State next)
        {
            state = next;
            stateTimer = 0f;
            riseFrom = transform.position;
            CancelTelegraph();
            ChargeAnimStart();   // 날갯짓(착지·돌진 끝까지)
            FlashAttack();
        }

        void SetHeight(float h, Vector3 flat) => TeleportTo(new Vector3(flat.x, groundY + h, flat.z));

        void BeginDashAim(float telegraph)
        {
            state = State.DashAim;
            Vector3 start = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 target = new Vector3(Player.position.x, 0f, Player.position.z);
            Vector3 dir = target - start;
            if (dir.sqrMagnitude < 0.01f) dir = -start;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            dashStart = start;
            dashEnd = start + dir * RayToArenaEdge(start, dir);
            transform.rotation = Quaternion.LookRotation(dir);

            // 돌진 경로는 표시하지 않는다(05 12.9). 몸만 살짝 붉어진다
            SelectAttackAnim(-1);   // 공중 예고는 날갯짓을 그대로 둔다
            BeginTelegraph(telegraph, AttackKind.Unparryable);
        }

        /// <summary>start에서 dir 방향으로 아레나 경계(반지름 arenaRadius)까지의 거리</summary>
        float RayToArenaEdge(Vector3 start, Vector3 dir)
        {
            float b = Vector3.Dot(start, dir);
            float c = start.sqrMagnitude - arenaRadius * arenaRadius;
            float t = -b + Mathf.Sqrt(Mathf.Max(0f, b * b - c));
            return Mathf.Max(4f, t);
        }

        void BeginDashGo()
        {
            state = State.DashGo;
            dashHit = false;
            dashFromHeight = transform.position.y - groundY;   // 공중에서 그대로 출발해 곡선으로 내려온다(플레이테스트 2026-12-08: 예전에는 순간이동하듯 바닥으로 내려왔다)
            FlashAttack();
            AudioManager.Play("sfx_boss_dragon_roar", 1.0f, 0.03f);
        }

        void UpdateDash(float dt)
        {
            Vector3 pos = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 dir = (dashEnd - dashStart).normalized;
            float left = Vector3.Distance(pos, dashEnd);
            float step = Mathf.Min(dashSpeed * dt, left);
            Vector3 next = pos + dir * step;

            if (!dashHit)
            {
                // 이번 프레임에 지나간 구간과 플레이어 사이 거리로 맞았는지 본다
                Vector3 p = new Vector3(Player.position.x, 0f, Player.position.z);
                float along = Mathf.Clamp(Vector3.Dot(p - pos, dir), 0f, step);
                float side = Vector3.Distance(p, pos + dir * along);
                bool inLane = side <= dashWidth * 0.5f && Vector3.Dot(p - pos, dir) >= -BodyRadius && Vector3.Dot(p - pos, dir) <= step + BodyRadius;
                float dy = Player.position.y - Feet.y;   // 발이 플레이어보다 2 m 넘게 위에 있으면(아직 내려오는 중) 맞지 않는다
                if (inLane && dy < 3f && dy > -2f)
                    dashHit = Hit(Dmg(dashDamageMultiplier), dashKnockback, parryable: false, dodgeable: true);
            }

            // 높이: 처음엔 가파르게, 끝은 완만하게 바닥에 닿는다 (1 - t)²
            float t = Mathf.Clamp01(Vector3.Distance(dashStart, next) / Mathf.Max(0.1f, dashDescentDistance));
            SetHeight(dashFromHeight * (1f - t) * (1f - t), next);
            if (left - step > 0.01f) return;

            dashesLeft--;
            if (dashesLeft > 0)
            {
                // 2페이즈: 다시 날아올라 플레이어를 향해 한 번 더 (순간이동하지 않고 떠오른다)
                SetHeight(0f, next);
                secondRise = true;
                BeginRise(State.DashRise);
                return;
            }
            FaceTarget(Player.position);
            ChargeAnimEnd();
            EnterRecover(dashRecover);
        }

        // ---- 드래곤 피어 ----

        void Roar()
        {
            FlashAttack();
            AudioManager.Play("sfx_boss_dragon_roar", 1.0f, 0.03f);
            Vector3 mouth = transform.position + transform.forward * (BodyRadius * 0.9f) + Vector3.up * (transform.localScale.y * 0.5f);
            BossVfx.SpawnRoarWave(mouth, Feet, transform.forward);
            var pc = Player.GetComponent<PlayerController>();
            if (pc != null) pc.Root(fearRootTime);   // 아레나 전체, 피할 수 없다 (피해 없음)

            // 연계: 가까우면 앞발 2연타, 멀면 비행 돌진 (브레스로는 잇지 않는다)
            if (FlatDistanceTo(Player.position) <= fearPawDistance)
            {
                state = State.FearRush;
                stateTimer = 0f;
            }
            else
            {
                dashesLeft = Phase >= 2 ? 2 : 1;
                dashReadyAt = Mathf.Max(dashReadyAt, Now + dashCooldown * 0.5f);
                BeginRise(State.DashRise);   // 날아오르기 0.8초 + 경로 1.2초 → 속박이 풀린 뒤 0.5초 남는다
            }
        }

        // ---- 화염 비 (2페이즈) ----

        void UpdateRain(float dt)
        {
            // 아레나 위를 돈다
            rainAngle += dt * 0.9f;
            Vector3 flat = new Vector3(Mathf.Cos(rainAngle), 0f, Mathf.Sin(rainAngle)) * rainCircleRadius;
            Vector3 cur = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 move = Vector3.MoveTowards(cur, flat, 15f * dt);
            if (move != cur) transform.rotation = Quaternion.LookRotation(move - cur);
            SetHeight(flyHeight, move);

            if (rainLeft > 0 && Now >= nextTick)
            {
                nextTick = Now + rainInterval;
                Vector3 target = new Vector3(Player.position.x, 0f, Player.position.z);
                if (rainLeft != rainCount)
                {
                    Vector2 o = Random.insideUnitCircle * rainSpread;
                    target += new Vector3(o.x, 0f, o.y);
                }
                rainLeft--;
                FlashAttack();
                Meteor.Spawn(target, rainRadius, rainDelay, Dmg(rainDamageMultiplier), 3f, 1.5f, effectMaterial, fireMaterial,
                             dodgeable: true, flameOrb: true);
                return;
            }

            if (rainLeft <= 0 && Now >= nextTick + 0.4f) BeginLand();
        }

        void BeginLand()
        {
            // 플레이어 바로 위가 아니라 아레나 중심 쪽으로 4 m 떨어진 곳에 내려앉는다(몸에 겹치지 않게)
            Vector3 p = new Vector3(Player.position.x, 0f, Player.position.z);
            Vector3 toCenter = -p;
            toCenter = toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector3.forward;
            landPoint = Vector3.ClampMagnitude(p + toCenter * 4f, arenaRadius - 2f);
            SetHeight(flyHeight, landPoint);
            landRing.transform.position = landPoint + Vector3.up * 0.03f;
            landRing.SetActive(true);
            state = State.LandWindup;
            SelectAttackAnim(-1);
            BeginTelegraph(landTelegraph, AttackKind.Unavoidable);   // 충격 고리는 패링·대시 불가, 점프 한 번으로 넘는다
        }

        void Land()
        {
            landRing.SetActive(false);
            SetHeight(0f, landPoint);
            FlashAttack();
            // 내려앉는 순간 맵 전체 충격: 패링·대시 불가, 그 순간 점프해 떠 있으면 피한다(사용자 요청 2026-12-09).
            // 이어서 퍼지는 충격 고리는 따로 한 번 더 맞을 수 있다(가까우면 곧바로 지나간다)
            if (Player.position.y - landPoint.y < landHitHeight)
                Hit(Dmg(landImpactDamageMultiplier), 1.5f, parryable: false, dodgeable: false);
            ShockRing.Spawn(landPoint, landRingSpeed, landRadius, 1f, landHitHeight, Dmg(landDamageMultiplier),
                            effectMaterial, new Color(1f, 0.4f, 0.15f, 0.7f));
            BossVfx.SpawnGroundImpact(landPoint, 7f, BossVfx.ImpactStyle.Bone, EnemyVfx.FireOrange);   // 내려앉는 충격 먼지
            FaceTarget(Player.position);
            StrikeFollowAnim(4, landRecover);   // 내려앉는 동작
            EnterRecover(landRecover);
        }

        // ---- 끊김·페이즈 ----

        protected override void OnAttackCancelled()
        {
            HideBreath();
            ChargeAnimEnd();
            if (landRing != null) landRing.SetActive(false);
            // 공중이나 돌진 중에 끊기면 그 자리 바닥으로 내려온다
            Vector3 flat = new Vector3(transform.position.x, 0f, transform.position.z);
            flat = Vector3.ClampMagnitude(flat, arenaRadius);
            if (Mathf.Abs(transform.position.y - groundY) > 0.01f || state == State.DashGo) SetHeight(0f, flat);
            state = State.Idle;
            idleUntil = Now + idleTime;
        }

        protected override void OnPhaseChanged(int phase)
        {
            rainReadyAt = Now + transitionTime + 2f;   // 전환이 끝나고 곧 화염 비
        }

        // ---- 모양·표시 ----

        /// <summary>프리미티브 캡슐에 머리·날개·꼬리를 붙여 방향을 알 수 있게 한다 (3D 모델은 M6)</summary>
        void BuildBodyParts()
        {
            if (GetComponentInChildren<EnemyAnimator>() != null) return;   // 3D 모델이 있으면 상자를 붙이지 않는다
            var body = GetComponent<Renderer>();
            Material mat = body != null ? body.sharedMaterial : null;
            AddPart("Head", new Vector3(0f, 0.55f, 0.55f), new Vector3(0.35f, 0.3f, 0.6f), mat);
            AddPart("WingL", new Vector3(-0.8f, 0.3f, -0.1f), new Vector3(1.0f, 0.05f, 0.5f), mat);
            AddPart("WingR", new Vector3(0.8f, 0.3f, -0.1f), new Vector3(1.0f, 0.05f, 0.5f), mat);
            AddPart("Tail", new Vector3(0f, -0.6f, -0.85f), new Vector3(0.2f, 0.2f, 1.0f), mat);
        }

        void AddPart(string partName, Vector3 localPos, Vector3 localScale, Material mat)
        {
            if (transform.Find(partName) != null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        void BuildFx()
        {
            fx = new GameObject("DragonFx").transform;
            breathFan = MakeFan("BreathFan", breathAngle, breathRange + BodyRadius, out breathFanR);
            sweepFan = MakeFan("SweepFan", sweepAngle, breathRange + BodyRadius, out sweepFanR);
            sweepBeam = MakeFan("SweepBeam", sweepBeamAngle, breathRange + BodyRadius, out sweepBeamR);
            SetColor(sweepBeamR, FireColor);

            landRing = new GameObject("LandMarker");
            landRing.transform.SetParent(fx, false);
            AoeZone.MakeDisc(landRing.transform, "LandRing", 0f, landRadius * 2f, effectMaterial, AttackPalette.Zone(true));   // 대시 불가 = 반투명 보라
            JumpPlanes.Attach(landRing.transform, landRadius, false, effectMaterial);   // 점프 한 번으로 넘는다 = 빨강 면이 솟음

            breathFan.SetActive(false);
            sweepFan.SetActive(false);
            sweepBeam.SetActive(false);
            landRing.SetActive(false);
            breathFx = EnemyVfx.CreateDragonBreath(fx);
        }

        /// <summary>바닥 부채꼴(+z가 가운데 방향). 양면이라 감기 방향을 신경 쓰지 않는다</summary>
        GameObject MakeFan(string fanName, float angle, float radius, out Renderer r)
        {
            const int segs = 24;
            var verts = new Vector3[segs + 2];
            verts[0] = Vector3.zero;
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(-angle * 0.5f, angle * 0.5f, i / (float)segs);
                verts[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
            }
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                tris[i * 6] = 0; tris[i * 6 + 1] = i + 1; tris[i * 6 + 2] = i + 2;
                tris[i * 6 + 3] = 0; tris[i * 6 + 4] = i + 2; tris[i * 6 + 5] = i + 1;
            }
            var mesh = new Mesh { name = fanName, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(fanName);
            go.transform.SetParent(fx, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            r = go.AddComponent<MeshRenderer>();
            if (effectMaterial != null) r.sharedMaterial = effectMaterial;
            return go;
        }

        void PlaceOnGround(GameObject g, Quaternion rot)
        {
            g.transform.SetPositionAndRotation(new Vector3(transform.position.x, 0.05f, transform.position.z), rot);
        }

        static void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        void OnDisable()
        {
            if (fx != null) fx.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (fx != null) fx.gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            if (fx != null) Destroy(fx.gameObject);
        }
    }
}
