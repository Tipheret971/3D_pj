using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 옥상 최종 보스 장검 기사 (04 8.9, 7.18). 3페이즈: HP 50%에서 2페이즈(공격력 +30%), 20%에서 3페이즈(모든 공격 패링 불가).
    /// 패턴:
    /// 1. 종베기 — 앞쪽 좁은 직사각형. 2. 횡베기 — 앞쪽 넓은 부채꼴. (가까울 때 무작위)
    /// 3. 찌르며 돌진 — 앞으로 돌진하며 지나는 길을 친다. 패링 불가(빨강 예고), 대시로 피한다.
    /// 4. 반격 태세 — 2초 동안 3번 맞으면 반지름 10 m 패링·회피 불가 폭발. 3번 미만이면 그냥 풀린다(B22).
    /// 5. 도약 내려찍기 — 플레이어 위치로 뛰어 내려찍는다.
    /// 6. 발 구르기 충격파 — 바닥을 따라 퍼지는 고리. 패링·회피 불가, 점프로 넘는다.
    /// 7. 차징 — 5초. 일격을 맞히면 패턴 그로기 4초, 3페이즈 10초(B23). 못 끊으면 맵 끝까지 닿는 종베기(패링만 가능) → 맵 전체 회전베기(대시만 가능).
    ///    3페이즈에서는 종베기도 패링할 수 없고 회전베기도 대시로 못 피한다(B24: 일격으로 끊는 것만 답).
    /// 1·2·5는 패링·회피 가능(B25, 3페이즈 제외). 수치는 대부분 임의 값이다.
    /// 차징은 시간이 되면 바로 쓰고, 나머지(근접·돌진·반격·도약·발 구르기)는 쓸 수 있는 것 중 무작위로 고른다(플레이테스트).
    /// </summary>
    [DefaultExecutionOrder(100)]   // LateUpdate에서 검 방향을 잡을 때 EnemyAnimator(방향 고정)가 먼저 돌도록
    public class LongswordKnight : Boss
    {
        public override HitMaterial SoundMaterial => HitMaterial.Metal;

        public float moveSpeed = 5f;
        [Tooltip("2페이즈부터 공격력 배율")] public float phase2DamageMultiplier = 1.3f;
        public Material swordMaterial;
        [Tooltip("범위 표시용 반투명 재질")] public Material effectMaterial;

        [Header("근접: 종베기·횡베기")]
        public float meleeStartRange = 3.5f;
        public float meleeTelegraph = 0.6f;
        public float meleeRecover = 0.6f;
        public float verticalLength = 4.5f;
        public float verticalWidth = 1.6f;
        public float horizontalReach = 4f;
        public float horizontalHalfAngle = 80f;
        public float meleeDamageMultiplier = 1f;

        [Header("찌르며 돌진")]
        public float thrustCooldown = 6f;
        public float thrustMinDistance = 0f;
        public float thrustMaxDistance = 14f;
        public float thrustTelegraph = 0.7f;
        public float thrustSpeed = 20f;
        public float thrustDistance = 10f;
        public float thrustHitRadius = 1.4f;
        public float thrustDamageMultiplier = 1.2f;
        public float thrustRecover = 0.8f;

        [Header("도약 내려찍기")]
        public float leapCooldown = 9f;
        public float leapMinDistance = 0f;
        public float leapTelegraph = 0.6f;
        public float leapAirTime = 0.9f;
        public float leapHeight = 5f;
        public float leapRadius = 2.5f;
        public float leapDamageMultiplier = 1.4f;
        public float leapRecover = 1.4f;

        [Header("발 구르기 충격파")]
        public float stompCooldown = 11f;
        public float stompFirstDelay = 6f;
        public float stompTelegraph = 0.8f;
        public float stompSpeed = 9f;
        public float stompMaxRadius = 25f;
        public float stompThickness = 0.8f;
        [Tooltip("발이 바닥에서 이 높이 아래면 맞는다(점프로 넘음)")] public float stompHitHeight = 0.6f;
        public float stompDamageMultiplier = 0.9f;
        public float stompRecover = 0.8f;

        [Header("반격 태세")]
        public float counterCooldown = 16f;
        public float counterFirstDelay = 12f;
        public float counterDuration = 2f;
        public int counterHits = 3;
        public float counterRadius = 10f;
        public float counterDamageMultiplier = 2.5f;
        public float counterRecover = 0.8f;

        [Header("차징")]
        public float chargeCooldown = 30f;
        public float chargeFirstDelay = 20f;
        public float chargeTime = 5f;
        [Tooltip("일격으로 끊으면 들어가는 패턴 그로기(B23)")] public float chargeBreakGroggy = 4f;
        [Tooltip("3페이즈에서 일격으로 끊으면 들어가는 패턴 그로기(플레이테스트: 3페이즈는 이때가 유일한 딜 타임, 2026-12-09: 10 → 8초)")] public float chargeBreakGroggyPhase3 = 8f;
        public float chargeSlashTelegraph = 0.6f;
        public float chargeSlashLength = 40f;
        public float chargeSlashWidth = 2.4f;
        public float chargeSlashDamageMultiplier = 2f;
        public float chargeSpinTelegraph = 0.8f;
        public float chargeSpinDamageMultiplier = 2f;
        public float chargeRecover = 1.5f;

        enum State { Chase, MeleeWindup, ThrustWindup, Thrusting, LeapWindup, Leaping, StompWindup, Counter,
                     Charging, ChargeSlashWindup, ChargeSpinWindup, Recover }

        // 3D 모델 동작 번호 (EnemyAnimator: 0 = Attack, 1부터 extraAttacks = Attack2…, 05 12.6)
        const int AnimVertical = 0, AnimHorizontal = 1, AnimThrust = 2, AnimLeap = 3, AnimStomp = 4, AnimCounter = 5, AnimCharge = 6, AnimSpin = 7, AnimChargeSlash = 8, AnimCounterSpin = 9;
        [Header("3D 모델 동작")]
        [Tooltip("도약 동작에서 뛰어오른 순간(hit)부터 내려찍는 순간까지 클립 길이(초)")] public float leapClipWindow = 0.7f;
        [Tooltip("도약할 때 검을 역수로 돌려 쥐는 데 걸리는 시간(초). 다시 바로 쥘 때도 같다")] public float gripFlipTime = 0.2f;
        [Tooltip("역수로 쥔 검 끝이 아래에서 앞으로 기우는 정도(뛰어오를 때 → 착지할 때, 0 = 수직)")] public Vector2 plungeTilt = new Vector2(0.5f, 0.12f);
        [Tooltip("대기·이동 때 검 끝이 수직 위에서 정면으로 기우는 각도(°)")] public float holdTilt = 40f;
        [Tooltip("종베기: 손 높이(모델 기준, 키 2 m에서 중심 0)가 x 이상이면 검이 수직, y이면 정면(수평)")] public Vector2 verticalHandY = new Vector2(0.5f, 0.0f);
        [Tooltip("종베기: 손이 더 내려갈 때 검 끝이 수직 위에서 기우는 최대 각도(°, 90 = 정면, 그 이상은 정면 아래)")] public float verticalMaxTilt = 120f;
        [Tooltip("검 방향이 목표를 따라가는 빠르기(클수록 바로 따라감)")] public float bladeFollow = 20f;
        [Tooltip("충격파: 검 끝을 아래로 고정해 쥔 채 내려찍는다. 검 끝이 앞으로 기우는 정도(검을 머리 위로 들 때 → 내려찍을 때, 0 = 수직). 들 때 수직이면 검이 머리를 뚫는다")] public Vector2 stompTilt = new Vector2(1.2f, 0.1f);
        [Tooltip("반격 발동 회전베기: 회전베기 동작(한 바퀴 돌며 베기)을 이 시간(초)에 재생")] public float counterSpinAnimTime = 0.7f;
        [Tooltip("반격 발동 회전베기: 회전베기 클립에서 돌기 시작한 순간부터 쓸 길이(초)")] public float counterSpinClipWindow = 1.0f;
        [Tooltip("반격 태세·차징 자세 유지: 자세를 잡은 순간(hit)부터 이 길이(초)만 천천히 재생")] public float holdClipWindow = 0.7f;

        State state;
        float recoverUntil;
        bool vertical;
        float thrustReadyAt, leapReadyAt, stompReadyAt, counterReadyAt, chargeReadyAt;
        Vector3 dashDir;
        float dashTravel;
        bool dashHit;
        Vector3 leapFrom, leapTo;
        float leapElapsed;
        int counterCount;
        float stateUntil;
        Transform sword, marker;
        Transform grip;                 // 3D 모델 장검을 쥔 축(LongswordGrip, 로컬 +Z = 검 끝 방향)
        Quaternion gripBase = Quaternion.identity;
        float gripFlip, gripTarget, gripRestoreAt = -1f;
        bool stompGrip;                 // 충격파: 도약과 같은 역수 파지를 쓰되 기울기는 stompTilt
        float stompStartAt;
        BossVfx.KnightSoulAuraFx soulAura;
        BossVfx.KnightChargeFx chargeFx;

        Vector3 Feet => transform.position - Vector3.up * transform.localScale.y;
        bool Phase3 => Phase >= 3;

        protected override bool AttackLocksGroggy =>
            state == State.Counter || state == State.Charging || state == State.ChargeSlashWindup || state == State.ChargeSpinWindup;

        public override string StatusText =>
            state == State.Counter ? Loc.T("반격 태세 " + counterCount + "/" + counterHits, "Counter Stance " + counterCount + "/" + counterHits)
            : state == State.Charging ? Loc.T("차징 " + Mathf.Max(0f, stateUntil - Now).ToString("0.0") + "초", "Charging " + Mathf.Max(0f, stateUntil - Now).ToString("0.0") + "s")
            : "";

        protected override void Start()
        {
            base.Start();
            thrustReadyAt = Now + 3f;
            leapReadyAt = Now + 5f;
            stompReadyAt = Now + stompFirstDelay;
            counterReadyAt = Now + counterFirstDelay;
            chargeReadyAt = Now + chargeFirstDelay;
            // 3D 모델이 있으면 장검 소품을 손에 쥐고 있어 막대 검을 만들지 않는다 (05 12.6)
            if (Anim == null) MakeSword();
            else
            {
                grip = FindChild(transform, "LongswordGrip");
                if (grip != null) { gripBase = grip.localRotation; bladeReach = BladeReach(grip); }
            }
            HoldSword(false);
            // 검 궤적: 휘두를 때만 검은 기운 + 보라 날빛이 남는다(05 12.10)
            BossVfx.AttachBladeTrail(Anim == null ? sword : FindChild(transform, "Longsword"), BossVfx.SoulViolet, 9f);
            soulAura = BossVfx.AttachKnightSoulAura(transform);
            chargeFx = BossVfx.AttachKnightCharge(transform);
            Died += _ => { soulAura?.StopAura(); chargeFx?.SetCharging(false, false); };
        }

        protected override void OnPhaseChanged(int phase)
        {
            base.OnPhaseChanged(phase);
            soulAura?.SetPhase(phase);
        }

        // 3D 모델 장검 방향(사용자 결정 2026-12-09): 애니메이션이 손을 옮긴 뒤 쥔 점은 그대로 두고 검 끝 방향만 동작에 맞춘다.
        // 그로기 = 아래로 늘어뜨림, 대기·이동 = 수직에서 앞으로 holdTilt° 기울임, 종베기(차징 포함) = 손 높이에 따라 수직 → 정면 → 정면 아래,
        // 횡베기 = 수평으로 눕혀 몸 중심에서 손 쪽 바깥(손을 따라 원을 그림), 찌르며 돌진 = 돌진 동안 정면.
        // 도약·충격파는 그 위에 역수 파지(검 끝이 땅 쪽)를 gripFlip만큼 섞는다. 그 밖의 동작(반격 태세·회전베기·경직·사망)은 동작 그대로.
        public enum BladeMode { Clip, Hold, Vertical, Horizontal, Forward, Down }
        Quaternion bladeRot;
        bool bladeInit;
        float bladeReach;               // 쥔 점에서 검 끝까지 월드 길이

        /// <summary>쥔 축(로컬 +Z = 검 끝)에서 검 끝까지의 월드 길이. 소품 메시 경계 상자의 꼭짓점 중 +Z로 가장 먼 것</summary>
        public static float BladeReach(Transform grip)
        {
            float best = 0f;
            foreach (var mf in grip.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = mf.transform.TransformPoint(c);
                    best = Mathf.Max(best, Vector3.Dot(w - grip.position, grip.forward));
                }
            }
            foreach (var sm in grip.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Bounds b = sm.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 w = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    best = Mathf.Max(best, Vector3.Dot(w - grip.position, grip.forward));
                }
            }
            return best;
        }

        BladeMode CurrentBladeMode()
        {
            if (Anim == null || IsDead) return BladeMode.Clip;
            if (IsGroggy) return BladeMode.Down;   // 그로기: 검을 아래로 늘어뜨린다(사용자 결정)
            if (state == State.Thrusting) return BladeMode.Forward;
            if (Anim.IsIdleOrMoving) return BladeMode.Hold;
            AnimationClip c = Anim.CurrentClip;
            if (c == null) return BladeMode.Clip;
            if (c == Anim.attack) return BladeMode.Vertical;
            var ex = Anim.extraAttacks;
            if (ex.Length > 0 && c == ex[0].clip) return BladeMode.Horizontal;
            if (ex.Length > AnimCharge - 1 && c == ex[AnimCharge - 1].clip) return BladeMode.Vertical;
            return BladeMode.Clip;
        }

        /// <summary>검 방향 계산(미리보기 CharacterPreview도 쓴다). held = 동작 그대로 쥔 회전. 손 높이·위치는 root 기준(로컬)</summary>
        public static Quaternion BladeTarget(BladeMode mode, Transform root, Vector3 handWorld, Quaternion held, float holdTiltDeg, Vector2 verticalHandY, float verticalMaxDeg, float bladeReach = 0f)
        {
            Vector3 fwd = root.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 dir;
            switch (mode)
            {
                case BladeMode.Hold:
                {
                    float r = holdTiltDeg * Mathf.Deg2Rad;
                    dir = Vector3.up * Mathf.Cos(r) + fwd * Mathf.Sin(r);
                    break;
                }
                case BladeMode.Vertical:
                {
                    // 손이 verticalHandY.x 위면 수직(0°), verticalHandY.y에서 정면(90°), 그 아래로 같은 기울기로 verticalMaxDeg까지
                    float y = root.InverseTransformPoint(handWorld).y;
                    float deg = 90f * (verticalHandY.x - y) / Mathf.Max(0.05f, verticalHandY.x - verticalHandY.y);
                    deg = Mathf.Clamp(deg, 0f, verticalMaxDeg) * Mathf.Deg2Rad;
                    dir = Vector3.up * Mathf.Cos(deg) + fwd * Mathf.Sin(deg);
                    break;
                }
                case BladeMode.Horizontal:
                {
                    Vector3 v = handWorld - root.position;
                    v.y = 0f;
                    dir = v.sqrMagnitude > 0.01f ? v.normalized : fwd;
                    break;
                }
                case BladeMode.Forward: dir = fwd; break;
                case BladeMode.Down:
                {
                    // 아래로 늘어뜨리되 검이 길어 바닥을 뚫지 않도록, 검 끝이 바닥에 닿을 만큼만 앞으로 기울인다
                    float feet = root.position.y - root.lossyScale.y;
                    float h = Mathf.Max(0.05f, handWorld.y - feet);
                    float a = bladeReach > h ? Mathf.Acos(h / bladeReach) : 0f;
                    a = Mathf.Max(a, 8f * Mathf.Deg2Rad);
                    dir = Vector3.down * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                    break;
                }
                default: return held;
            }
            Vector3 upHint = held * Vector3.up;
            if (Mathf.Abs(Vector3.Dot(upHint, dir)) > 0.95f) upHint = held * Vector3.forward;
            return Quaternion.LookRotation(dir, upHint);
        }

        void LateUpdate()
        {
            if (grip == null) return;
            gripFlip = Mathf.MoveTowards(gripFlip, IsDead ? 0f : gripTarget, Time.deltaTime / Mathf.Max(0.01f, gripFlipTime));
            Quaternion held = grip.parent.rotation * gripBase;
            Quaternion want = BladeTarget(CurrentBladeMode(), transform, grip.position, held, holdTilt, verticalHandY, verticalMaxTilt, bladeReach);
            if (gripFlip > 0f)
            {
                // 도약·충격파 역수 파지: 동작 클립이 정수(검 끝이 앞·위)로 내려찍어 손 회전을 그대로 뒤집으면 착지 때 검 끝이 몸 쪽을 향해서, 월드 방향으로 맞춘다
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();
                float t = state == State.Leaping ? Mathf.Clamp01(leapElapsed / Mathf.Max(0.05f, leapAirTime)) : 1f;
                if (stompGrip) t = state == State.StompWindup ? Mathf.Clamp01((Now - stompStartAt) / Mathf.Max(0.05f, stompTelegraph)) : 1f;
                float tilt = stompGrip ? Mathf.Lerp(stompTilt.x, stompTilt.y, t * t) : Mathf.Lerp(plungeTilt.x, plungeTilt.y, t);
                Vector3 tip = (Vector3.down + fwd * tilt).normalized;
                Quaternion plunge = Quaternion.LookRotation(tip, Vector3.Cross(fwd, Vector3.up));
                want = Quaternion.Slerp(want, plunge, Mathf.SmoothStep(0f, 1f, gripFlip));
            }
            // 동작이 바뀔 때 검이 튀지 않도록 부드럽게 따라간다
            bladeRot = bladeInit ? Quaternion.Slerp(bladeRot, want, 1f - Mathf.Exp(-bladeFollow * Time.deltaTime)) : want;
            bladeInit = true;
            grip.rotation = bladeRot;
        }

        static Transform FindChild(Transform t, string name)
        {
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
                if (c.name == name) return c;
            return null;
        }

        // 3D 모델: 역수 파지를 풀 시각. 파지 방향은 LateUpdate. 회전베기는 동작 클립이 몸을 한 바퀴 돌린다(골반 방향 고정 안 함)
        void TickModelMotion(float dt)
        {
            if (gripRestoreAt >= 0f && Now >= gripRestoreAt) { gripTarget = 0f; gripRestoreAt = -1f; }
            if (gripTarget <= 0f && gripFlip <= 0f) stompGrip = false;
        }

        int Damage(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * (Phase >= 2 ? phase2DamageMultiplier : 1f)));

        // 3페이즈는 모든 공격이 패링 불가라 패링 가능한 공격도 몸이 붉어진다(05 12.9)
        void Telegraph(float seconds, AttackKind kind) =>
            BeginTelegraph(seconds, Phase3 && kind == AttackKind.Parryable ? AttackKind.Unparryable : kind);

        protected override void Think(float dt)
        {
            TickModelMotion(dt);
            chargeFx?.SetCharging(state == State.Charging && !Transitioning, Phase3);
            if (Player == null) return;
            if (Transitioning) return;

            switch (state)
            {
                case State.Chase: Chase(dt); break;

                case State.MeleeWindup:
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    ClearMarker();
                    AudioManager.Play("sfx_boss_longsword_spin", 1.0f, 0.03f);
                    if (vertical) RectHit(verticalLength, verticalWidth, meleeDamageMultiplier, 1.2f, false, false);
                    else FanHit(horizontalReach, horizontalHalfAngle, meleeDamageMultiplier, 1.2f);
                    EnterRecover(meleeRecover);
                    break;

                case State.ThrustWindup:
                    FaceTarget(Player.position);
                    if (!TickTelegraph(dt)) break;
                    dashDir = transform.forward;
                    dashTravel = 0f;
                    dashHit = false;
                    FlashAttack();
                    state = State.Thrusting;
                    break;

                case State.Thrusting:
                {
                    float step = Mathf.Min(thrustSpeed * dt, thrustDistance - dashTravel);
                    Vector3 before = transform.position;
                    MoveBy(dashDir * step);
                    Vector3 moved = transform.position - before;
                    moved.y = 0f;
                    dashTravel += step;
                    if (!dashHit) TryThrustHit();
                    bool blocked = step > 0.0001f && moved.magnitude < step * 0.3f;
                    if (dashTravel >= thrustDistance - 0.01f || blocked) EnterRecover(thrustRecover);
                    break;
                }

                case State.LeapWindup:
                    if (!TickTelegraph(dt)) break;
                    leapFrom = transform.position;
                    leapTo = Ground(Player.position);
                    if (leapTo.magnitude > 18f) leapTo = leapTo.normalized * 18f;
                    leapTo.y = transform.localScale.y;
                    leapElapsed = 0f;
                    FlashAttack();
                    StrikeFollowAnim(AnimLeap, leapAirTime, leapClipWindow);   // 뛰어오른 순간부터 내려찍는 순간까지를 체공 시간에 맞춰 늘린다
                    gripTarget = 1f;   // 3D 모델: 검을 역수로 돌려 쥐고 땅에 꽂는다
                    gripRestoreAt = -1f;
                    stompGrip = false;
                    state = State.Leaping;
                    break;

                case State.Leaping:
                {
                    leapElapsed += dt;
                    float t = Mathf.Clamp01(leapElapsed / leapAirTime);
                    Vector3 p = Vector3.Lerp(leapFrom, leapTo, t) + Vector3.up * (4f * leapHeight * t * (1f - t));
                    TeleportTo(p);
                    HoldSword(true);   // 검을 역수로 세워 든다
                    if (t >= 1f)
                    {
                        ClearMarker();
                        HoldSword(false);
                        gripRestoreAt = Now + leapRecover * 0.6f;   // 꽂은 검을 뽑을 즈음 다시 바로 쥔다
                        FlashAttack();
                        BossVfx.SpawnLeapSlam(Feet, leapRadius);
                        Vector3 to = Player.position - Feet;
                        if (to.y < 3f)
                        {
                            to.y = 0f;
                            if (to.magnitude <= leapRadius + 0.4f) Hit(Damage(leapDamageMultiplier), 2.5f, true, false, false);
                        }
                        EnterRecover(leapRecover);
                    }
                    break;
                }

                case State.StompWindup:
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    // 패링·회피 불가, 점프로 넘는다 (ShockRing은 패링·대시 무적을 무시한다)
                    ShockRing.Spawn(Ground(transform.position), stompSpeed, stompMaxRadius, stompThickness, stompHitHeight,
                                    Damage(stompDamageMultiplier), effectMaterial, new Color(1f, 0.75f, 0.4f, 0.8f));
                    // 검을 꽂은 자리: 갈라진 땅·검은 기운
                    BossVfx.SpawnGroundImpact(Ground(transform.position + transform.forward * (transform.localScale.x * 0.6f)), 3f,
                                              BossVfx.ImpactStyle.Dark, BossVfx.SoulViolet);
                    gripRestoreAt = Now + stompRecover * 0.6f;   // 꽂은 검을 뽑을 즈음 다시 바로 쥔다
                    EnterRecover(stompRecover);
                    break;

                case State.Counter:
                    FaceTarget(Player.position);
                    if (Now >= stateUntil)
                    {
                        // 3번 미만이면 그냥 풀린다(B22)
                        CancelTelegraph();
                        EnterRecover(counterRecover);
                    }
                    break;

                case State.Charging:
                    FaceTarget(Player.position);
                    if (Now >= stateUntil)
                    {
                        // 못 끊었다: 맵 끝까지 닿는 종베기 (패링만 가능, 3페이즈는 패링도 불가)
                        HoldSword(false);
                        state = State.ChargeSlashWindup;
                        SelectAttackAnim(AnimChargeSlash);   // 치켜든 검을 그대로 내려친다(종베기와 같은 동작)
                        // 패링만 가능(대시 불가): 패링이 답이라 몸 색 없음. 3페이즈는 패링도 불가 = 보라
                        BeginTelegraph(chargeSlashTelegraph, Phase3 ? AttackKind.Unavoidable : AttackKind.Parryable);
                    }
                    break;

                case State.ChargeSlashWindup:
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    ClearMarker();
                    AudioManager.Play("sfx_boss_longsword_spin", 1.0f, 0.03f);
                    BossVfx.SpawnChargeVerticalSlash(Feet, transform.forward, chargeSlashLength, chargeSlashWidth, Phase3);
                    AudioManager.Play("sfx_boss_longsword_spin", 0.95f, 0.04f);
                    RectHit(chargeSlashLength, chargeSlashWidth, chargeSlashDamageMultiplier, 3f, false, true);
                    // 이어서 맵 전체 회전베기 (대시로만 피함, 3페이즈는 대시로도 못 피함)
                    state = State.ChargeSpinWindup;
                    SelectAttackAnim(AnimSpin);   // 3D 모델: 예고 동안 몸을 한 바퀴 돌리며 베어 끝에서 맞힌다
                    BeginTelegraph(chargeSpinTelegraph, Phase3 ? AttackKind.Unavoidable : AttackKind.Unparryable);   // 근접이라 바닥 표시 없음
                    break;

                case State.ChargeSpinWindup:
                    if (Anim == null) transform.Rotate(0f, 360f * dt / chargeSpinTelegraph, 0f);   // 3D 모델은 동작 클립이 돈다
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    ClearMarker();
                    AudioManager.Play("sfx_boss_longsword_spin", 1.0f, 0.03f);
                    BossVfx.SpawnArenaSpinSlash(Feet, BossVfx.ArenaFxRadius, Phase3);
                    // 높이와 상관없이 맞는다(점프로 못 피함)
                    Hit(Damage(chargeSpinDamageMultiplier), 3f, true, true, Phase3);
                    FaceTarget(Player.position);
                    EnterRecover(chargeRecover);
                    break;

                case State.Recover:
                    if (Now >= recoverUntil) state = State.Chase;
                    break;
            }
        }

        enum Pick { Melee, Counter, Stomp, Leap, Thrust }
        readonly Pick[] choices = new Pick[5];

        void Chase(float dt)
        {
            FaceTarget(Player.position);
            float d = FlatDistanceTo(Player.position);

            // 차징은 시간이 되면 바로 쓴다. 나머지는 지금 쓸 수 있는 것 중 무작위(플레이테스트: 근접 패링 싸움만 반복돼 밋밋함)
            if (Now >= chargeReadyAt)
            {
                chargeReadyAt = Now + chargeCooldown;
                state = State.Charging;
                stateUntil = Now + chargeTime;
                HoldSword(true, up: true);
                SelectAttackAnim(-1);
                BeginTelegraph(chargeTime);   // 공격이 아니라 몸 색 없음(예전 보라 빛은 없앰, 05 12.9). HUD가 알린다
                StrikeFollowAnim(AnimCharge, chargeTime, holdClipWindow);   // 검을 높이 든 자세를 차징 동안 유지
                AudioManager.Play("sfx_boss_longsword_charge", 0.9f, 0.02f);
                return;
            }

            int n = 0;
            if (d <= meleeStartRange) choices[n++] = Pick.Melee;
            if (Now >= counterReadyAt && d <= 8f) choices[n++] = Pick.Counter;
            if (Now >= stompReadyAt) choices[n++] = Pick.Stomp;
            if (Now >= leapReadyAt && d >= leapMinDistance) choices[n++] = Pick.Leap;
            if (Now >= thrustReadyAt && d >= thrustMinDistance && d <= thrustMaxDistance) choices[n++] = Pick.Thrust;
            if (n > 0)
            {
                switch (choices[Random.Range(0, n)])
                {
                    case Pick.Counter:
                        counterReadyAt = Now + counterCooldown;
                        counterCount = 0;
                        state = State.Counter;
                        stateUntil = Now + counterDuration;
                        SelectAttackAnim(-1);
                        BeginTelegraph(counterDuration);   // 반격 태세는 따로 색을 넣지 않는다(사용자 결정 2026-12-09, 예전 하늘색). 막기 자세와 HUD로 알린다
                        StrikeFollowAnim(AnimCounter, counterDuration, holdClipWindow);   // 막기 자세를 반격 태세 동안 유지
                        return;
                    case Pick.Stomp:
                        stompReadyAt = Now + stompCooldown;
                        state = State.StompWindup;
                        SelectAttackAnim(AnimStomp);
                        BeginTelegraph(stompTelegraph, AttackKind.Unavoidable);   // 충격파는 패링·대시 불가, 점프로 넘는다
                        gripTarget = 1f;   // 3D 모델: 검 끝이 아래를 향하도록 쥐고 내려찍는다(사용자 결정)
                        gripRestoreAt = -1f;
                        stompGrip = true;
                        stompStartAt = Now;
                        return;
                    case Pick.Leap:
                        leapReadyAt = Now + leapCooldown;
                        state = State.LeapWindup;
                        SelectAttackAnim(AnimLeap);
                        Telegraph(leapTelegraph, AttackKind.Parryable);   // 도약은 돌진처럼 바닥 표시 없음
                        return;
                    case Pick.Thrust:
                        thrustReadyAt = Now + thrustCooldown;
                        state = State.ThrustWindup;
                        SelectAttackAnim(AnimThrust);
                        Telegraph(thrustTelegraph, AttackKind.Unparryable);   // 돌진은 패링 불가(플레이테스트)
                        return;
                    default:
                        vertical = Random.value < 0.5f;   // 종베기·횡베기 무작위 (예고가 시작되면 방향 고정)
                        state = State.MeleeWindup;
                        SelectAttackAnim(vertical ? AnimVertical : AnimHorizontal);
                        Telegraph(meleeTelegraph, AttackKind.Parryable);   // 근접이라 바닥 표시 없음
                        return;
                }
            }
            MoveBy(transform.forward * (moveSpeed * dt));
        }

        void EnterRecover(float seconds)
        {
            state = State.Recover;
            recoverUntil = Now + seconds;
        }

        // ---- 반격 태세·차징: 맞은 것 세기 / 일격으로 끊기 ----

        protected override void OnDamaged(in DamageInfo info)
        {
            if (state == State.Counter && !IsGroggy)
            {
                counterCount++;
                if (counterCount >= counterHits) CounterBlast();
            }
            else if (state == State.Charging && info.kind == HitKind.Strike)
            {
                // 일격으로 차징을 끊었다: 패턴 그로기 4초, 3페이즈 8초 (B23)
                HoldSword(false);
                chargeFx?.SetCharging(false, false);
                BossVfx.SpawnChargeBreak(transform.position + Vector3.up * (transform.localScale.y * 0.35f));   // 가슴 높이
                state = State.Recover;
                recoverUntil = Now;
                EnterPatternGroggy(Phase3 ? chargeBreakGroggyPhase3 : chargeBreakGroggy);
            }
            base.OnDamaged(info);
        }

        void CounterBlast()
        {
            CancelTelegraph();
            FlashAttack();
            BossVfx.SpawnCounterBlast(Feet, counterRadius);
            ShowDisc(Ground(transform.position), counterRadius * 2f);
            Invoke(nameof(ClearMarker), 0.25f);
            Vector3 to = Player.position - Feet;
            if (to.y < 4f)
            {
                to.y = 0f;
                if (to.magnitude <= counterRadius + 0.4f) Hit(Damage(counterDamageMultiplier), 3f, true, true, true);
            }
            // 3D 모델: 반격은 회전베기 동작 그대로(사용자 결정). 맞히는 순간부터 몸을 한 바퀴 돌리며 벤다
            StrikeFollowAnim(AnimCounterSpin, counterSpinAnimTime, counterSpinClipWindow);
            EnterRecover(counterRecover);
        }

        // ---- 판정 ----

        void Hit(int amount, float knockback, bool heavy, bool unparryable, bool undodgeable)
        {
            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = amount,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = knockback,
                attacker = this,
                heavy = heavy,
                unparryable = unparryable || Phase3,   // 3페이즈: 모든 공격 패링 불가
                undodgeable = undodgeable,
            });
        }

        void FanHit(float reach, float halfAngle, float damageMul, float knockback)
        {
            Vector3 to = Player.position - transform.position;
            if (Player.position.y - Feet.y > 3f) return;
            to.y = 0f;
            if (to.magnitude > reach + transform.localScale.x * 0.5f) return;
            if (Vector3.Angle(transform.forward, to) > halfAngle) return;
            Hit(Damage(damageMul), knockback, false, false, false);
        }

        void RectHit(float length, float width, float damageMul, float knockback, bool heavy, bool undodgeable)
        {
            if (Player.position.y - Feet.y > 3f) return;
            Vector3 local = transform.InverseTransformDirection(Player.position - Feet);
            if (local.z < -0.4f || local.z > length + 0.4f) return;
            if (Mathf.Abs(local.x) > width * 0.5f + 0.4f) return;
            Hit(Damage(damageMul), knockback, heavy, false, undodgeable);
        }

        void TryThrustHit()
        {
            Vector3 to = Player.position - transform.position;
            if (Player.position.y - Feet.y > 2.5f) return;
            to.y = 0f;
            if (to.magnitude > thrustHitRadius) return;
            dashHit = true;
            Hit(Damage(thrustDamageMultiplier), 2f, true, true, false);
        }

        static Vector3 Ground(Vector3 p) => new Vector3(p.x, 0f, p.z);

        // ---- 표시: 검, 직사각형·원 범위 ----

        void MakeSword()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Longsword";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(0.08f, 0.08f, 1.5f);
            if (swordMaterial != null) go.GetComponent<Renderer>().sharedMaterial = swordMaterial;
            sword = go.transform;
        }

        void HoldSword(bool raised, bool up = false)
        {
            if (sword == null) return;
            if (!raised)
            {
                sword.localPosition = new Vector3(0.55f, 0f, 0.6f);
                sword.localRotation = Quaternion.Euler(20f, 0f, 0f);
            }
            else if (up)
            {
                sword.localPosition = new Vector3(0.3f, 1.3f, 0.1f);    // 차징: 높이 든다
                sword.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            else
            {
                sword.localPosition = new Vector3(0f, -0.2f, 0.45f);    // 도약: 역수로 세워 아래를 향한다
                sword.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        /// <summary>반격 폭발 순간의 번쩍임(패링·회피 불가 = 보라를 밝게)</summary>
        void ShowDisc(Vector3 ground, float diameter)
        {
            ClearMarker();
            Renderer r = AoeZone.MakeDisc(null, "LongswordArea", 0f, diameter, effectMaterial, AttackPalette.Burst(true));
            r.transform.position = ground + Vector3.up * 0.02f;
            marker = r.transform;
        }

        static void SetColor(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        void ClearMarker()
        {
            if (marker != null) Destroy(marker.gameObject);
            marker = null;
        }

        void OnDisable() => ClearMarker();
        void OnDestroy() => ClearMarker();

        protected override void OnAttackCancelled()
        {
            ClearMarker();
            HoldSword(false);
            chargeFx?.SetCharging(false, false);
            gripTarget = 0f;
            gripRestoreAt = -1f;
            stompGrip = false;
            // 공중에서 끊기면 착지 지점 바닥으로 내려온다
            if (state == State.Leaping)
            {
                Vector3 p = transform.position;
                p.y = transform.localScale.y;
                TeleportTo(p);
            }
            state = State.Recover;
            recoverUntil = Now + 0.5f;
        }
    }
}
