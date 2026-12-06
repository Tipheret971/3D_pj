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

        enum State { Chase, BasicWindup, Recover, ThrowWindup, SwordFlying, DashWindup, Dashing, ChainWindup, BackWindup, BackPause, Vanished }

        State state;
        bool thrust;
        float recoverUntil, throwReadyAt, chainReadyAt, pauseUntil, markerElapsed, dashTravel, dashLimit;
        int backIndex;
        bool dashHit;
        Vector3 dashDir;
        ThrownSword sword;
        Transform marker, markerFill;

        float Speed => moveSpeed * (Phase >= 2 ? phase2Multiplier : 1f);
        int Damage(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * (Phase >= 2 ? phase2Multiplier : 1f)));
        Vector3 Feet => transform.position - Vector3.up * transform.localScale.y;

        protected override void Start()
        {
            base.Start();
            throwReadyAt = Now + 3f;
            chainReadyAt = Now + chainFirstDelay;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (Transitioning) return;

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
                        sword = ThrownSword.Spawn(this, from, Player.position - transform.position, swordDistance, swordSpeed,
                                                  Damage(swordDamageMultiplier), 0.8f, swordMaterial);
                        throwReadyAt = Now + throwCooldown;
                        state = State.SwordFlying;
                    }
                    break;

                case State.SwordFlying:
                    FaceTarget(Player.position);
                    if (sword == null || sword.Parried)
                    {
                        // 칼을 패링당하면 칼이 사라지고 돌진하지 않는다
                        sword = null;
                        EnterRecover(dashRecover);
                    }
                    else if (sword.Landed)
                    {
                        FaceTarget(sword.transform.position);
                        state = State.DashWindup;
                        BeginTelegraph(dashTelegraph, UnparryableTelegraph, instant: true);
                    }
                    break;

                case State.DashWindup:
                    if (sword != null) FaceTarget(sword.transform.position);
                    if (TickTelegraph(dt))
                    {
                        if (sword == null) { EnterRecover(dashRecover); break; }
                        Vector3 to = sword.transform.position - transform.position;
                        to.y = 0f;
                        dashDir = to.sqrMagnitude > 0.001f ? to.normalized : transform.forward;
                        dashLimit = to.magnitude;
                        dashTravel = 0f;
                        dashHit = false;
                        FlashAttack();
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
                        RetrieveSword();
                        EnterRecover(dashRecover);
                    }
                    break;
                }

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
                BeginTelegraph(chainTelegraph, ChainTelegraph);
                return;
            }
            if (Now >= throwReadyAt && d >= throwMinDistance)
            {
                state = State.ThrowWindup;
                BeginTelegraph(throwTelegraph, ThrowTelegraph);
                return;
            }
            if (d <= basicStartRange)
            {
                // 정면 찌르기와 X자 베기 중 무작위 (예고가 시작되면 방향 고정)
                thrust = Random.value < 0.5f;
                state = State.BasicWindup;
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

        void Cleanup()
        {
            ClearMarker();
            ClearRect();
            RetrieveSword();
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
            state = State.Chase;
        }

        protected override void OnPhaseChanged(int phase)
        {
            // 전환 동작이 끝나면 바로 다시 몰아붙인다
            throwReadyAt = Mathf.Min(throwReadyAt, Now + transitionTime + 1f);
        }
    }
}
