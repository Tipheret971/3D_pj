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
    public class LongswordKnight : Boss
    {
        static readonly Color NormalTelegraph = new Color(1f, 0.55f, 0.1f);
        static readonly Color UnparryableTelegraph = Color.red;
        static readonly Color CounterTelegraph = new Color(0.4f, 0.8f, 1f);
        static readonly Color ChargeTelegraph = new Color(0.75f, 0.35f, 1f);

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
        [Tooltip("3페이즈에서 일격으로 끊으면 들어가는 패턴 그로기(플레이테스트: 3페이즈는 이때가 유일한 딜 타임)")] public float chargeBreakGroggyPhase3 = 10f;
        public float chargeSlashTelegraph = 0.6f;
        public float chargeSlashLength = 40f;
        public float chargeSlashWidth = 2.4f;
        public float chargeSlashDamageMultiplier = 2f;
        public float chargeSpinTelegraph = 0.8f;
        public float chargeSpinDamageMultiplier = 2f;
        public float chargeRecover = 1.5f;

        enum State { Chase, MeleeWindup, ThrustWindup, Thrusting, LeapWindup, Leaping, StompWindup, Counter,
                     Charging, ChargeSlashWindup, ChargeSpinWindup, Recover }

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

        Vector3 Feet => transform.position - Vector3.up * transform.localScale.y;
        bool Phase3 => Phase >= 3;

        protected override bool AttackLocksGroggy =>
            state == State.Counter || state == State.Charging || state == State.ChargeSlashWindup || state == State.ChargeSpinWindup;

        public override string StatusText =>
            state == State.Counter ? "반격 태세 " + counterCount + "/" + counterHits + " — 치지 마라"
            : state == State.Charging ? "차징 " + Mathf.Max(0f, stateUntil - Now).ToString("0.0") + "초 — 일격으로 끊어라"
            : "";

        protected override void Start()
        {
            base.Start();
            thrustReadyAt = Now + 3f;
            leapReadyAt = Now + 5f;
            stompReadyAt = Now + stompFirstDelay;
            counterReadyAt = Now + counterFirstDelay;
            chargeReadyAt = Now + chargeFirstDelay;
            MakeSword();
            HoldSword(false);
        }

        int Damage(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * (Phase >= 2 ? phase2DamageMultiplier : 1f)));

        // 3페이즈는 모든 예고가 빨강(패링 불가)
        void Telegraph(float seconds, Color color) =>
            BeginTelegraph(seconds, Phase3 ? UnparryableTelegraph : color, instant: Phase3 || color == UnparryableTelegraph);

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (Transitioning) return;

            switch (state)
            {
                case State.Chase: Chase(dt); break;

                case State.MeleeWindup:
                    if (vertical) UpdateRectMarker(verticalLength, verticalWidth);
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    ClearMarker();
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
                    ShowDisc(Ground(leapTo), leapRadius * 2f);
                    FlashAttack();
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
                        FlashAttack();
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
                        BeginTelegraph(chargeSlashTelegraph, Phase3 ? UnparryableTelegraph : NormalTelegraph, instant: true);
                    }
                    break;

                case State.ChargeSlashWindup:
                    UpdateRectMarker(chargeSlashLength, chargeSlashWidth);
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    ClearMarker();
                    RectHit(chargeSlashLength, chargeSlashWidth, chargeSlashDamageMultiplier, 3f, false, true);
                    // 이어서 맵 전체 회전베기 (대시로만 피함, 3페이즈는 대시로도 못 피함)
                    ShowDisc(Ground(transform.position), 44f);
                    state = State.ChargeSpinWindup;
                    BeginTelegraph(chargeSpinTelegraph, UnparryableTelegraph, instant: true);
                    break;

                case State.ChargeSpinWindup:
                    transform.Rotate(0f, 360f * dt / chargeSpinTelegraph, 0f);
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    ClearMarker();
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
                BeginTelegraph(chargeTime, ChargeTelegraph);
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
                        BeginTelegraph(counterDuration, CounterTelegraph, instant: true);
                        return;
                    case Pick.Stomp:
                        stompReadyAt = Now + stompCooldown;
                        state = State.StompWindup;
                        BeginTelegraph(stompTelegraph, UnparryableTelegraph, instant: true);
                        return;
                    case Pick.Leap:
                        leapReadyAt = Now + leapCooldown;
                        state = State.LeapWindup;
                        Telegraph(leapTelegraph, NormalTelegraph);
                        return;
                    case Pick.Thrust:
                        thrustReadyAt = Now + thrustCooldown;
                        state = State.ThrustWindup;
                        Telegraph(thrustTelegraph, UnparryableTelegraph);   // 돌진은 패링 불가(플레이테스트)
                        return;
                    default:
                        vertical = Random.value < 0.5f;   // 종베기·횡베기 무작위 (예고가 시작되면 방향 고정)
                        state = State.MeleeWindup;
                        Telegraph(meleeTelegraph, NormalTelegraph);
                        if (vertical) ShowRectMarker();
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
                // 일격으로 차징을 끊었다: 패턴 그로기 4초, 3페이즈 10초 (B23)
                HoldSword(false);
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
            ShowDisc(Ground(transform.position), counterRadius * 2f);
            Invoke(nameof(ClearMarker), 0.25f);
            Vector3 to = Player.position - Feet;
            if (to.y < 4f)
            {
                to.y = 0f;
                if (to.magnitude <= counterRadius + 0.4f) Hit(Damage(counterDamageMultiplier), 3f, true, true, true);
            }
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

        Transform rectMarker;

        void ShowRectMarker()
        {
            ClearMarker();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "LongswordSlashArea";
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            if (effectMaterial != null) r.sharedMaterial = effectMaterial;
            SetColor(r, new Color(1f, 0.6f, 0.2f, 0.35f));
            rectMarker = go.transform;
        }

        void UpdateRectMarker(float length, float width)
        {
            if (rectMarker == null) ShowRectMarker();
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 origin = Ground(Feet);
            rectMarker.SetPositionAndRotation(origin + fwd * (length * 0.5f) + Vector3.up * 0.02f, Quaternion.LookRotation(fwd));
            rectMarker.localScale = new Vector3(width, 0.01f, length);
            if (Phase3 || state == State.ChargeSlashWindup)
                SetColor(rectMarker.GetComponent<Renderer>(), Phase3 ? new Color(1f, 0.2f, 0.2f, 0.4f) : new Color(1f, 0.6f, 0.2f, 0.4f));
        }

        /// <summary>바닥 원 범위 표시(도약 착지, 반격 폭발, 회전베기)</summary>
        void ShowDisc(Vector3 ground, float diameter)
        {
            ClearMarker();
            Renderer r = AoeZone.MakeDisc(null, "LongswordArea", 0f, diameter, effectMaterial,
                                          Phase3 ? new Color(1f, 0.2f, 0.2f, 0.35f) : new Color(1f, 0.6f, 0.2f, 0.35f));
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
            if (rectMarker != null) Destroy(rectMarker.gameObject);
            marker = null;
            rectMarker = null;
        }

        void OnDisable() => ClearMarker();
        void OnDestroy() => ClearMarker();

        protected override void OnAttackCancelled()
        {
            ClearMarker();
            HoldSword(false);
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
