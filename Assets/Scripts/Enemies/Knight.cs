using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 10층 보스 쌍검 기사 (04 3.3, 7.7). 플레이어만큼 빠르게 움직인다. HP가 25% 아래로 떨어지면 2페이즈(이동 속도·공격력 ×1.5).
    /// - 평타 2종(정면 찌르기, X자 베기): 짧은 예고 뒤 무작위로 하나.
    /// - 칼 던지고 돌진: 플레이어 쪽으로 15 m 날아가 멈추는 칼(약함, 패링·회피 가능) → 예고 뒤 칼로 돌진하며 회수(강함, 회피만 가능).
    ///   칼을 패링하면 칼이 사라지고 돌진하지 않는다.
    /// - 순간이동 연쇄 낙하: 예고 → 플레이어 뒤로 순간이동해 내려치기 ×2(패링·회피 가능) → 사라진 뒤 플레이어를 따라다니는 장판이 차오르고,
    ///   다 차면 그 자리에 내려찍는다(회피 불가, 패링으로만 막음).
    /// 40층 쌍검 기사(re)는 같은 클래스에 강화 옵션을 켠 프리팹이다(04 8.6, 7.15): 칼 2자루 왕복 돌진, 흑염 X자 검기,
    /// 2페이즈 쌍검 회오리, 페이즈 전환 검무(아레나 중앙, 반지름 10 m 지속 피해). 내려치기 3회·장판 1.5초는 인스펙터 값.
    /// </summary>
    public class Knight : Boss
    {
        static readonly Color NormalTelegraph = new Color(1f, 0.55f, 0.1f);
        static readonly Color UnparryableTelegraph = Color.red;
        // 순간이동 연쇄 낙하의 시작 예고는 파랑 (모션이 없어 평타·칼 던지기 예고와 구분하기 위해, 플레이테스트)
        static readonly Color ChainTelegraph = new Color(0.2f, 0.45f, 1f);
        // 칼 던지기 예고는 초록 (플레이테스트)
        static readonly Color ThrowTelegraph = new Color(0.2f, 0.85f, 0.3f);

        [Header("공통")]
        [Tooltip("플레이어 기본 이동 속도(6 m/s)와 같다")] public float moveSpeed = 6f;
        [Tooltip("2페이즈 이동 속도·공격력 배율")] public float phase2Multiplier = 1.5f;
        [Tooltip("아레나 중심에서 이 반지름 밖으로는 순간이동하지 않는다")] public float arenaLimit = 18f;

        [Header("평타")]
        public float basicStartRange = 3f;
        public float basicTelegraph = 0.5f;
        public float basicRecover = 0.5f;
        public float thrustReach = 4f;
        public float thrustHalfAngle = 20f;
        public float xSlashReach = 3.2f;
        public float xSlashHalfAngle = 70f;

        [Header("칼 던지고 돌진")]
        public float throwCooldown = 8f;
        [Tooltip("이 거리 이상 떨어져 있을 때만 던진다")] public float throwMinDistance = 4f;
        public float throwTelegraph = 0.6f;
        public float swordDistance = 15f;
        public float swordSpeed = 20f;
        [Tooltip("공격력 대비 칼 피해 (약함)")] public float swordDamageMultiplier = 0.6f;
        public float dashTelegraph = 0.6f;
        [Tooltip("플레이테스트: 25 → 50 m/s (2배)")] public float dashSpeed = 50f;
        public float dashHitRadius = 1.6f;
        [Tooltip("공격력 대비 돌진 피해 (강함)")] public float dashDamageMultiplier = 1.8f;
        public float dashRecover = 0.8f;
        public Material swordMaterial;
        [Tooltip("던지는 칼 3D 외형 프리팹(없으면 막대 상자)")] public GameObject swordVisualPrefab;

        [Header("순간이동 연쇄 낙하")]
        [Tooltip("플레이테스트: 14 → 9초")] public float chainCooldown = 9f;
        [Tooltip("싸움 시작 뒤 첫 사용까지")] public float chainFirstDelay = 6f;
        public float chainTelegraph = 0.6f;
        [Tooltip("플레이어 뒤 이 거리로 순간이동")] public float behindDistance = 2f;
        [Tooltip("순간이동 뒤 내려치기까지 (플레이테스트: 0.6 → 0.5 → 0.9초, 후방 공격은 패링이 안 되므로 뒤돌아볼 시간)")] public float backSlashTelegraph = 0.9f;
        [Tooltip("내려치기 직사각형 범위: 기사 앞쪽 길이")] public float backSlashLength = 3.5f;
        [Tooltip("내려치기 직사각형 범위: 폭")] public float backSlashWidth = 2.2f;
        public float backSlashPause = 0.3f;
        public int backSlashCount = 2;
        public float markerRadius = 2.5f;
        [Tooltip("장판이 다 차오르는 시간")] public float markerFillTime = 2f;
        [Tooltip("공격력 대비 마지막 내려찍기 피해")] public float finalSlamMultiplier = 2f;
        public float finalRecover = 1f;
        public Material markerMaterial;       // 반투명 바깥 장판
        public Material markerFillMaterial;   // 불투명 진한 안쪽 장판

        // ---- 40층 쌍검 기사(re) 강화 (04 8.6, 7.15). 10층 기사는 모두 꺼 둔다 ----
        [Header("40층 강화: 칼 2자루 왕복 돌진")]
        [Tooltip("칼 하나는 플레이어 등 뒤로, 하나는 머리 위로 던져 제자리에 떨어뜨리고 뒤 → 처음 위치로 왕복 돌진")] public bool twinSwords;
        [Tooltip("플레이어 쪽 칼이 플레이어보다 이만큼 뒤에 떨어진다")] public float twinBehindDistance = 4f;
        [Tooltip("머리 위로 던진 칼의 최고 높이")] public float upSwordHeight = 6f;
        [Tooltip("돌아오는 돌진의 예고(빨강)")] public float returnDashTelegraph = 0.5f;

        [Header("40층 강화: 흑염 X자 검기")]
        public bool crossWaveEnabled;
        [Tooltip("이 거리 이상 떨어져 있을 때만 쓴다")] public float crossMinDistance = 6f;
        public float crossTelegraph = 0.6f;
        public float crossWidth = 4f;
        public float crossSpeed = 18f;
        public float crossDistance = 25f;
        [Tooltip("X 교차점 높이(가슴)")] public float crossHeight = 1.2f;
        [Tooltip("팔이 수평과 이루는 각도. 클수록 양옆 빈 곳(X자 사이)이 넓다")] public float crossArmAngle = 60f;
        public float crossDamageMultiplier = 0.8f;
        public float crossCooldown = 6f;
        public float crossRecover = 0.5f;
        public Material crossMaterial;

        [Header("40층 강화: 쌍검 회오리 (2페이즈)")]
        public bool spinEnabled;
        public float spinTelegraph = 1f;
        public float spinDuration = 3f;
        public float spinSpeed = 4.5f;
        public float spinRadius = 2.5f;
        public float spinTick = 0.5f;
        public float spinDamageMultiplier = 0.5f;
        [Tooltip("회오리가 끝나고 어지러워 멈추는 시간(반격 기회)")] public float spinDizzy = 1.5f;
        public float spinCooldown = 14f;

        [Header("40층 강화: 페이즈 전환 검무")]
        [Tooltip("페이즈 전환 동안 아레나 중앙에서 검무. 전환 시간(transitionTime)이 검무 시간이다")] public bool swordDance;
        public float danceRadius = 10f;
        public float danceTick = 0.5f;
        public float danceDamageMultiplier = 0.3f;

        enum State { Chase, BasicWindup, Recover, ThrowWindup, SwordFlying, DashWindup, Dashing, ChainWindup, BackWindup, BackPause, Vanished,
                     CrossWindup, SpinWindup, Spinning }

        State state;
        // 40층 강화 상태
        Transform upSword;
        Vector3 upSwordBase, dashTarget;
        float upSwordTime, upSwordDuration, crossReadyAt, spinReadyAt, spinUntil, nextTick;
        bool upSwordLanded, returning;
        Renderer spinDisc, danceDisc;
        bool thrust;
        float recoverUntil, throwReadyAt, chainReadyAt, pauseUntil, markerElapsed, dashTravel, dashLimit;
        int backIndex;
        bool dashHit;
        Vector3 dashDir;
        ThrownSword sword;
        Transform marker, markerFill;
        Transform rightHandSword, leftHandSword;

        float Speed => moveSpeed * (Phase >= 2 ? phase2Multiplier : 1f);
        int Damage(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * (Phase >= 2 ? phase2Multiplier : 1f)));
        Vector3 Feet => transform.position - Vector3.up * transform.localScale.y;

        protected override void Awake()
        {
            base.Awake();
            foreach (Transform t in GetComponentsInChildren<Transform>())
            {
                if (t.name == "RightSword") rightHandSword = t;
                else if (t.name == "LeftSword") leftHandSword = t;
            }
        }

        protected override void Start()
        {
            base.Start();
            throwReadyAt = Now + 3f;
            chainReadyAt = Now + chainFirstDelay;
            crossReadyAt = Now + 2f;
            spinReadyAt = float.MaxValue;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (Transitioning)
            {
                if (swordDance) UpdateDance(dt);
                return;
            }
            if (danceDisc != null) { Destroy(danceDisc.gameObject); danceDisc = null; }

            switch (state)
            {
                case State.Chase: Chase(dt); break;

                case State.BasicWindup:
                    if (TickTelegraph(dt))
                    {
                        FlashAttack();
                        if (thrust) MeleeHit(thrustReach, thrustHalfAngle, 1f, 0.8f);
                        else MeleeHit(xSlashReach, xSlashHalfAngle, 1f, 1.2f);
                        EnterRecover(basicRecover);
                    }
                    break;

                case State.Recover:
                    FaceTarget(Player.position);
                    if (Now >= recoverUntil) state = State.Chase;
                    break;

                // ---- 칼 던지고 돌진 ----
                case State.ThrowWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt))
                    {
                        FlashAttack();
                        Vector3 from = transform.position + transform.forward * (transform.localScale.x * 0.5f + 0.8f);
                        // 40층: 플레이어 등 뒤에 떨어지게 멀리 던진다 (벽에 닿으면 그 앞에서 멈춤)
                        float distance = twinSwords ? FlatDistanceTo(Player.position) + twinBehindDistance : swordDistance;
                        sword = ThrownSword.Spawn(this, from, Player.position - transform.position, distance, swordSpeed,
                                                  Damage(swordDamageMultiplier), 0.8f, swordMaterial, swordVisualPrefab);
                        if (rightHandSword != null) rightHandSword.gameObject.SetActive(false);
                        if (twinSwords)
                        {
                            ThrowSwordUp(distance / swordSpeed);
                            if (leftHandSword != null) leftHandSword.gameObject.SetActive(false);
                        }
                        throwReadyAt = Now + throwCooldown;
                        returning = false;
                        state = State.SwordFlying;
                    }
                    break;

                case State.SwordFlying:
                    FaceTarget(Player.position);
                    UpdateUpSword(dt);
                    if (sword == null || sword.Parried)
                    {
                        // 칼을 패링당하면 칼이 사라지고 돌진하지 않는다 (40층: 머리 위 칼도 거두고 패턴 끝)
                        RetrieveSword();
                        ClearUpSword();
                        EnterRecover(dashRecover);
                    }
                    else if (sword.Landed && (!twinSwords || upSwordLanded))
                    {
                        dashTarget = sword.transform.position;
                        FaceTarget(dashTarget);
                        state = State.DashWindup;
                        SelectAttackAnim(3);   // 돌진 준비 자세
                        BeginTelegraph(dashTelegraph, UnparryableTelegraph, instant: true);
                    }
                    break;

                case State.DashWindup:
                    FaceTarget(dashTarget);
                    if (TickTelegraph(dt))
                    {
                        if (!returning && sword == null) { RetrieveSword(); ClearUpSword(); EnterRecover(dashRecover); break; }
                        Vector3 to = dashTarget - transform.position;
                        to.y = 0f;
                        dashDir = to.sqrMagnitude > 0.001f ? to.normalized : transform.forward;
                        dashLimit = to.magnitude;
                        dashTravel = 0f;
                        dashHit = false;
                        FlashAttack();
                        ChargeAnimStart();   // 고속 돌진 자세
                        state = State.Dashing;
                    }
                    break;

                case State.Dashing:
                {
                    float step = Mathf.Min(dashSpeed * dt, dashLimit - dashTravel);
                    Vector3 before = transform.position;
                    MoveBy(dashDir * step);
                    Vector3 moved = transform.position - before;
                    moved.y = 0f;
                    dashTravel += step;
                    if (!dashHit) TryDashHit();
                    if (state != State.Dashing) break;
                    bool blocked = step > 0.0001f && moved.magnitude < step * 0.3f;
                    if (dashTravel >= dashLimit - 0.01f || blocked)
                    {
                        ChargeAnimEnd();
                        if (twinSwords && !returning && upSword != null)
                        {
                            // 40층: 플레이어 뒤의 칼을 회수하고 처음 위치(머리 위로 던진 칼)로 돌아오는 돌진
                            RetrieveSword();
                            returning = true;
                            dashTarget = new Vector3(upSword.position.x, transform.position.y, upSword.position.z);
                            FaceTarget(dashTarget);
                            state = State.DashWindup;
                            SelectAttackAnim(3);
                            BeginTelegraph(returnDashTelegraph, UnparryableTelegraph, instant: true);
                            break;
                        }
                        RetrieveSword();
                        ClearUpSword();
                        EnterRecover(dashRecover);
                    }
                    break;
                }

                // ---- 40층: 흑염 X자 검기 ----
                case State.CrossWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt))
                    {
                        FlashAttack();
                        Vector3 from = Feet + transform.forward * (transform.localScale.x * 0.5f + 0.5f);
                        CrossWave.Spawn(from, Player.position - transform.position, crossWidth, crossSpeed, crossDistance,
                                        Damage(crossDamageMultiplier), crossHeight, crossArmAngle, crossMaterial);
                        crossReadyAt = Now + crossCooldown;
                        EnterRecover(crossRecover);
                    }
                    break;

                // ---- 40층 2페이즈: 쌍검 회오리 ----
                case State.SpinWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt))
                    {
                        state = State.Spinning;
                        spinUntil = Now + spinDuration;
                        nextTick = Now;
                        spinDisc = AoeZone.MakeDisc(null, "KnightSpin", 0f, spinRadius * 2f, markerMaterial, new Color(1f, 0.2f, 0.15f, 0.35f));
                    }
                    break;

                case State.Spinning:
                    UpdateSpin(dt);
                    break;

                // ---- 순간이동 연쇄 낙하 ----
                case State.ChainWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt))
                    {
                        backIndex = 0;
                        BlinkBehind();
                    }
                    break;

                case State.BackWindup:
                    UpdateRect();
                    if (TickTelegraph(dt))
                    {
                        FlashAttack();
                        ClearRect();
                        RectHit(backSlashLength, backSlashWidth, 1f, 1.2f);
                        backIndex++;
                        state = State.BackPause;
                        pauseUntil = Now + backSlashPause;
                    }
                    break;

                case State.BackPause:
                    if (Now < pauseUntil) break;
                    if (backIndex < backSlashCount) BlinkBehind();
                    else Vanish();
                    break;

                case State.Vanished:
                    UpdateMarker(dt);
                    break;
            }
        }

        void Chase(float dt)
        {
            FaceTarget(Player.position);
            float d = FlatDistanceTo(Player.position);

            if (Now >= chainReadyAt)
            {
                state = State.ChainWindup;
                SelectAttackAnim(-1);   // 시작 예고는 모션 없이 파란 빛으로만 구분 (04 7.7)
                BeginTelegraph(chainTelegraph, ChainTelegraph);
                return;
            }
            if (spinEnabled && Phase >= 2 && Now >= spinReadyAt)
            {
                spinReadyAt = Now + spinCooldown;
                state = State.SpinWindup;
                SelectAttackAnim(5);    // 40층: 쌍검 회오리 회전 베기
                BeginTelegraph(spinTelegraph, UnparryableTelegraph, instant: true);
                return;
            }
            if (Now >= throwReadyAt && d >= throwMinDistance)
            {
                state = State.ThrowWindup;
                SelectAttackAnim(2);    // 칼 던지기
                BeginTelegraph(throwTelegraph, ThrowTelegraph);
                return;
            }
            if (crossWaveEnabled && Now >= crossReadyAt && d >= crossMinDistance)
            {
                state = State.CrossWindup;
                SelectAttackAnim(1);    // 40층 흑염 X자 검기 = X자 베기 동작 공유
                BeginTelegraph(crossTelegraph, NormalTelegraph);
                return;
            }
            if (d <= basicStartRange)
            {
                // 정면 찌르기와 X자 베기 중 무작위 (예고가 시작되면 방향 고정)
                thrust = Random.value < 0.5f;
                state = State.BasicWindup;
                SelectAttackAnim(thrust ? 0 : 1);
                BeginTelegraph(basicTelegraph, NormalTelegraph);
                return;
            }
            MoveBy(transform.forward * (Speed * dt));
        }

        void EnterRecover(float seconds)
        {
            state = State.Recover;
            recoverUntil = Now + seconds;
        }

        // ---- 판정 ----

        void MeleeHit(float reach, float halfAngle, float damageMul, float knockback)
        {
            Vector3 to = Player.position - transform.position;
            if (Player.position.y - Feet.y > 3f) return;
            to.y = 0f;
            if (to.magnitude > reach + transform.localScale.x * 0.5f) return;
            if (Vector3.Angle(transform.forward, to) > halfAngle) return;
            Hit(Damage(damageMul), knockback, false, false, false);
        }

        void TryDashHit()
        {
            Vector3 to = Player.position - transform.position;
            if (Player.position.y - Feet.y > 2.5f) return;
            to.y = 0f;
            if (to.magnitude > dashHitRadius) return;
            dashHit = true;
            // 회피는 되지만 패링은 안 된다
            Hit(Damage(dashDamageMultiplier), 3f, true, true, false);
        }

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
                unparryable = unparryable,
                undodgeable = undodgeable,
            });
        }

        void RetrieveSword()
        {
            if (sword != null) Destroy(sword.gameObject);
            sword = null;
            if (rightHandSword != null) rightHandSword.gameObject.SetActive(true);
        }

        // ---- 순간이동 ----

        void BlinkBehind()
        {
            Vector3 back = -Player.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.001f) back = Vector3.back;
            Vector3 p = Player.position + back.normalized * behindDistance;
            p.y = 0f;
            if (p.magnitude > arenaLimit) p = p.normalized * arenaLimit;
            p.y = transform.localScale.y;
            TeleportTo(p);
            FaceTarget(Player.position);
            state = State.BackWindup;
            SelectAttackAnim(4);   // 뒤로 순간이동 후 내려치기
            BeginTelegraph(backSlashTelegraph, NormalTelegraph);   // 예고가 시작되면 방향 고정
            ShowRect();
        }

        void Vanish()
        {
            SetHidden(true);
            markerElapsed = 0f;
            Renderer outer = AoeZone.MakeDisc(null, "KnightMarker", 0f, markerRadius * 2f, markerMaterial, new Color(0.9f, 0.85f, 1f, 0.35f));
            marker = outer.transform;
            Renderer fill = AoeZone.MakeDisc(null, "KnightMarkerFill", 0f, 0.01f, markerFillMaterial, new Color(0.25f, 0.1f, 0.45f));
            markerFill = fill.transform;
            state = State.Vanished;
            UpdateMarker(0f);
        }

        void UpdateMarker(float dt)
        {
            markerElapsed += dt;
            Vector3 ground = new Vector3(Player.position.x, 0f, Player.position.z);   // 플레이어 발밑을 따라다닌다
            marker.position = ground + Vector3.up * 0.02f;
            markerFill.position = ground + Vector3.up * 0.03f;
            float t = Mathf.Clamp01(markerElapsed / markerFillTime);
            float d = Mathf.Lerp(0.05f, markerRadius * 2f, t);
            markerFill.localScale = new Vector3(d, 0.005f, d);

            if (t >= 1f) FinalSlam(ground);
        }

        void FinalSlam(Vector3 ground)
        {
            ClearMarker();
            TeleportTo(ground + Vector3.up * transform.localScale.y);
            SetHidden(false);
            FaceTarget(Player.position);
            FlashAttack();
            StrikeFollowAnim(4, 0.7f);   // 내려찍은 직후 타격 자세 여운

            Vector3 to = Player.position - ground;
            if (to.y < 4f)
            {
                to.y = 0f;
                // 회피는 안 되고 패링으로만 막는다
                if (to.magnitude <= markerRadius) Hit(Damage(finalSlamMultiplier), 2.5f, true, false, true);
            }
            chainReadyAt = Now + chainCooldown;
            EnterRecover(finalRecover);
        }

        // ---- 뒤 내려치기 범위 표시: 반투명 직사각형 + 기사 쪽에서 먼 쪽으로 차오르는 불투명 직사각형 ----

        Transform rect, rectFill;

        void ShowRect()
        {
            ClearRect();
            rect = MakeFlatBox("KnightSlashArea", markerMaterial, new Color(0.9f, 0.85f, 1f, 0.35f));
            rectFill = MakeFlatBox("KnightSlashFill", markerFillMaterial, new Color(0.25f, 0.1f, 0.45f));
            UpdateRect();
        }

        void UpdateRect()
        {
            if (rect == null) return;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 origin = Feet;
            origin.y = 0f;
            Quaternion rot = Quaternion.LookRotation(fwd);

            rect.SetPositionAndRotation(origin + fwd * (backSlashLength * 0.5f) + Vector3.up * 0.02f, rot);
            rect.localScale = new Vector3(backSlashWidth, 0.01f, backSlashLength);

            float t = Mathf.Clamp01(1f - TelegraphRemaining / backSlashTelegraph);
            float len = Mathf.Max(0.02f, backSlashLength * t);
            rectFill.SetPositionAndRotation(origin + fwd * (len * 0.5f) + Vector3.up * 0.03f, rot);
            rectFill.localScale = new Vector3(backSlashWidth, 0.01f, len);
        }

        void ClearRect()
        {
            if (rect != null) Destroy(rect.gameObject);
            if (rectFill != null) Destroy(rectFill.gameObject);
            rect = null;
            rectFill = null;
        }

        static Transform MakeFlatBox(string name, Material mat, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
            return go.transform;
        }

        /// <summary>기사 앞쪽 직사각형(길이 × 폭) 안의 플레이어를 친다</summary>
        void RectHit(float length, float width, float damageMul, float knockback)
        {
            if (Player.position.y - Feet.y > 3f) return;
            Vector3 local = transform.InverseTransformDirection(Player.position - Feet);
            // 플레이어 몸 반지름(0.4 m)만큼 넉넉하게
            if (local.z < -0.4f || local.z > length + 0.4f) return;
            if (Mathf.Abs(local.x) > width * 0.5f + 0.4f) return;
            Hit(Damage(damageMul), knockback, false, false, false);
        }

        void ClearMarker()
        {
            if (marker != null) Destroy(marker.gameObject);
            if (markerFill != null) Destroy(markerFill.gameObject);
            marker = null;
            markerFill = null;
        }

        // ---- 40층: 머리 위로 던진 칼 ----

        void ThrowSwordUp(float flightTime)
        {
            ClearUpSword();
            GameObject go;
            if (swordVisualPrefab != null)
            {
                go = Instantiate(swordVisualPrefab);
                go.name = "UpSword";
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "UpSword";
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = new Vector3(0.15f, 0.15f, 1.4f);
                if (swordMaterial != null) go.GetComponent<Renderer>().sharedMaterial = swordMaterial;
            }
            upSword = go.transform;
            upSwordBase = new Vector3(transform.position.x, 0f, transform.position.z);
            upSwordTime = 0f;
            upSwordDuration = Mathf.Max(0.5f, flightTime);
            upSwordLanded = false;
            UpdateUpSword(0f);
        }

        void UpdateUpSword(float dt)
        {
            if (upSword == null || upSwordLanded) return;
            upSwordTime += dt;
            float t = Mathf.Clamp01(upSwordTime / upSwordDuration);
            float start = transform.localScale.y * 2f;   // 머리 높이에서 출발
            float landY = swordVisualPrefab != null ? 0.25f : 0.5f;
            float h = Mathf.Lerp(start, landY, t) + 4f * (upSwordHeight - start) * t * (1f - t);
            upSword.position = upSwordBase + Vector3.up * Mathf.Max(landY, h);
            upSword.rotation = Quaternion.Euler(-90f + 360f * t * 2f, transform.eulerAngles.y, 0f);   // 빙글빙글 돌며 떨어진다
            if (t >= 1f)
            {
                upSwordLanded = true;
                upSword.rotation = Quaternion.Euler(60f, transform.eulerAngles.y, 0f);   // 바닥에 꽂힌 모양
            }
        }

        void ClearUpSword()
        {
            if (upSword != null) Destroy(upSword.gameObject);
            upSword = null;
            upSwordLanded = false;
            if (leftHandSword != null) leftHandSword.gameObject.SetActive(true);
        }

        // ---- 40층 2페이즈: 쌍검 회오리 ----

        void UpdateSpin(float dt)
        {
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d > 0.5f) MoveBy(to / d * Mathf.Min(spinSpeed * dt, d - 0.5f));
            transform.Rotate(0f, 900f * dt, 0f);   // 회전하는 모습
            if (spinDisc != null) spinDisc.transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);

            if (Now >= nextTick)
            {
                nextTick += spinTick;
                FlashAttack();
                if (d <= spinRadius + 0.4f && Player.position.y - Feet.y < 3f)
                    Hit(Damage(spinDamageMultiplier), 2f, false, true, false);   // 패링 불가, 대시 가능
            }

            if (Now >= spinUntil)
            {
                ClearSpin();
                FaceTarget(Player.position);
                RecoilAnim(spinDizzy);     // 어지러워 휘청이는 동작
                EnterRecover(spinDizzy);   // 어지러워 멈춘다 (반격 기회)
            }
        }

        void ClearSpin()
        {
            if (spinDisc != null) Destroy(spinDisc.gameObject);
            spinDisc = null;
        }

        // ---- 40층 페이즈 전환: 검무 ----

        void UpdateDance(float dt)
        {
            transform.Rotate(0f, 900f * dt, 0f);
            if (Now < nextTick) return;
            nextTick += danceTick;
            FlashAttack();
            Vector3 to = Player.position - transform.position;
            if (Player.position.y - Feet.y > 3f) return;
            to.y = 0f;
            if (to.magnitude > danceRadius) return;
            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = Mathf.Max(1, Mathf.RoundToInt(AttackDamage * danceDamageMultiplier)),
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                unparryable = true,
                undodgeable = true,
                noStun = true,   // 지속 피해: 가장자리로 빠져나갈 수 있게 경직 없이
            });
        }

        void Cleanup()
        {
            ChargeAnimEnd();
            ClearMarker();
            ClearRect();
            RetrieveSword();
            ClearUpSword();
            ClearSpin();
            if (danceDisc != null) { Destroy(danceDisc.gameObject); danceDisc = null; }
        }

        void OnDisable() => Cleanup();
        void OnDestroy() => Cleanup();

        protected override void OnAttackCancelled()
        {
            // 그로기·페이즈 전환: 칼·장판을 치우고, 사라져 있었다면 그 자리에 다시 나타난다
            bool wasChain = state == State.ChainWindup || state == State.BackWindup || state == State.BackPause || state == State.Vanished;
            Cleanup();
            SetHidden(false);
            if (wasChain) chainReadyAt = Now + chainCooldown;
            if (state == State.ThrowWindup || state == State.SwordFlying || state == State.DashWindup || state == State.Dashing)
                throwReadyAt = Now + throwCooldown;
            if (state == State.CrossWindup) crossReadyAt = Now + crossCooldown;
            state = State.Chase;
        }

        protected override void OnPhaseChanged(int phase)
        {
            // 전환 동작이 끝나면 바로 다시 몰아붙인다
            throwReadyAt = Mathf.Min(throwReadyAt, Now + transitionTime + 1f);
            spinReadyAt = Now + transitionTime + 3f;   // 40층: 전환 뒤 조금 있다가 회오리

            if (swordDance)
            {
                // 아레나 중앙으로 순간이동해 전환 시간 동안 제자리 검무 (2페이즈 쌍검 회오리와 같은 회전 자세·각속도)
                TeleportTo(new Vector3(0f, transform.localScale.y, 0f));
                StrikeFollowAnim(5, transitionTime, 2.0f);
                nextTick = Now + danceTick;
                if (danceDisc != null) Destroy(danceDisc.gameObject);
                danceDisc = AoeZone.MakeDisc(null, "KnightDance", 0f, danceRadius * 2f, markerMaterial, new Color(1f, 0.15f, 0.1f, 0.35f));
                danceDisc.transform.position = new Vector3(0f, 0.03f, 0f);
            }
        }
    }
}
