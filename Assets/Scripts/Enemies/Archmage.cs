using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 25층 보스 마법사 (04 8.3, 7.12). HP 35% 미만에서 2페이즈.
    /// - 마법 화살: 정면 부채꼴 화살. 패링할 수 있다(투사체라 그로기 게이지 없음).
    /// - 메테오: 플레이어 위치에 지름 18 m 메테오. 2페이즈는 작은 메테오 여러 개가 함께 떨어진다. 회피·패링 불가.
    /// - 배리어: 5초 동안 피해를 받지 않는다. 일격을 맞히면 깨진다. 깨지 못하면 1페이즈는 그동안 받은 피해만큼 회복,
    ///   2페이즈는 맵 전체 폭발(회피·패링 불가). 배리어 동안은 다른 패턴을 쓰지 않는다(B15).
    /// - 파동: 발밑에서 퍼지는 고리. 점프로 넘는다. 회피·패링 불가.
    /// 거리를 따로 유지하지 않고 순간이동도 없다(B16). 패턴 사이에는 천천히 다가온다.
    /// </summary>
    public class Archmage : Boss
    {
        static readonly Color Orange = new Color(1f, 0.55f, 0.1f);

        public float moveSpeed = 2.5f;
        [Tooltip("이보다 멀면 천천히 다가온다")] public float approachDistance = 8f;
        [Tooltip("패턴이 끝나고 다음 패턴을 고르기까지")] public float idleTime = 1.2f;
        [Tooltip("메테오 장판·파동·배리어용 반투명 재질")] public Material effectMaterial;
        public Material arrowMaterial;
        public Material rockMaterial;

        [Header("마법 화살")]
        public float arrowCooldown = 4f;
        public float arrowTelegraph = 0.6f;
        public int arrowCount = 5;
        public int arrowCountPhase2 = 9;
        public float arrowSpread = 60f;
        public float arrowSpeed = 16f;
        public float arrowSpeedPhase2Multiplier = 1.4f;
        public float arrowDamageMultiplier = 0.7f;
        public float arrowDamagePhase2Multiplier = 1.3f;
        public float arrowRecover = 0.5f;

        [Header("메테오")]
        public float meteorCooldown = 10f;
        [Tooltip("시전 예고(붉게, 패링 불가)")] public float meteorCast = 0.5f;
        [Tooltip("사용자 결정: 지름 15 m → 18 m(플레이테스트)")] public float meteorRadius = 9f;
        public float meteorDelay = 2f;
        public float meteorDamageMultiplier = 2f;
        [Tooltip("바닥에서 이 높이 아래면 맞는다(점프로 못 피함)")] public float meteorHitHeight = 6f;
        public int smallMeteorCount = 12;
        public float smallMeteorRadius = 1.5f;
        public float smallMeteorDelay = 0.6f;
        [Tooltip("작은 메테오가 떨어지는 플레이어 주변 반지름")] public float smallMeteorSpread = 10f;
        public float smallMeteorDamageMultiplier = 0.6f;
        public float meteorRecover = 0.8f;

        [Header("배리어")]
        public float barrierCooldown = 20f;
        public float barrierFirstDelay = 15f;
        public float barrierDuration = 5f;
        public float barrierCast = 0.6f;
        [Tooltip("2페이즈 배리어를 깨지 못했을 때 맵 전체 폭발 피해 배율")] public float barrierBlastMultiplier = 3f;

        [Header("파동")]
        public float waveCooldown = 12f;
        public float waveTelegraph = 0.8f;
        public int waveCount = 3;
        [Tooltip("플레이테스트: 5 → 6")] public int waveCountPhase2 = 6;
        public float waveInterval = 0.8f;
        [Tooltip("플레이테스트: 0.5 → 0.65초 (고리 간격 4 m → 약 5.2 m)")] public float waveIntervalPhase2 = 0.65f;
        public float waveSpeed = 8f;
        public float waveThickness = 0.8f;
        [Tooltip("발이 바닥에서 이 높이 아래면 맞는다(점프로 넘음)")] public float waveHitHeight = 0.6f;
        public float waveMaxRadius = 30f;
        public float waveDamageMultiplier = 0.8f;

        enum State { Idle, ArrowWindup, MeteorWindup, SmallMeteors, BarrierWindup, Barrier, WaveWindup, Waves, Recover }

        State state;
        float timer;
        float nextArrow, nextMeteor, nextBarrier, nextWave;
        int pending;
        float barrierStored;
        Transform barrierSphere;
        Renderer barrierRenderer;

        bool BarrierUp => state == State.Barrier;
        protected override bool AttackLocksGroggy => state == State.Barrier || state == State.BarrierWindup;
        public override string StatusText => BarrierUp
            ? "배리어 " + Mathf.Max(0f, timer).ToString("0.0") + "초 — 일격으로 파괴" + (Phase >= 2 ? " (못 깨면 맵 전체 폭발)" : " (못 깨면 회복)")
            : "";

        protected override void Start()
        {
            base.Start();
            timer = 1f;
            nextArrow = Now + 2f;
            nextMeteor = Now + 5f;
            nextWave = Now + 8f;
            nextBarrier = Now + barrierFirstDelay;
            Died += _ => HideBarrier();
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (Transitioning) return;

            switch (state)
            {
                case State.Idle: UpdateIdle(dt); break;

                case State.ArrowWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt)) { FireArrows(); EnterRecover(arrowRecover); }
                    break;

                case State.MeteorWindup:
                    if (!TickTelegraph(dt)) break;
                    FlashAttack();
                    Meteor.Spawn(GroundAt(Player.position), meteorRadius, meteorDelay, Dmg(meteorDamageMultiplier), meteorHitHeight, 3f,
                                 effectMaterial, rockMaterial);
                    if (Phase >= 2)
                    {
                        // 작은 메테오를 큰 메테오 예고 동안 나눠 떨어뜨려 이동을 방해한다
                        pending = smallMeteorCount;
                        timer = 0f;
                        state = State.SmallMeteors;
                    }
                    else EnterRecover(meteorRecover);
                    break;

                case State.SmallMeteors:
                    timer -= dt;
                    if (timer > 0f) break;
                    timer = meteorDelay / smallMeteorCount;
                    Vector2 o = Random.insideUnitCircle * smallMeteorSpread;
                    Vector3 spot = new Vector3(Player.position.x + o.x, 0f, Player.position.z + o.y);
                    if (spot.magnitude > 19f) spot = spot.normalized * 19f;
                    Meteor.Spawn(spot, smallMeteorRadius, smallMeteorDelay, Dmg(smallMeteorDamageMultiplier), meteorHitHeight, 1f,
                                 effectMaterial, rockMaterial);
                    if (--pending <= 0) EnterRecover(meteorRecover);
                    break;

                case State.BarrierWindup:
                    if (TickTelegraph(dt)) RaiseBarrier();
                    break;

                case State.Barrier: UpdateBarrier(dt); break;

                case State.WaveWindup:
                    if (!TickTelegraph(dt)) break;
                    pending = Phase >= 2 ? waveCountPhase2 : waveCount;
                    timer = 0f;
                    state = State.Waves;
                    break;

                case State.Waves:
                    timer -= dt;
                    if (timer > 0f) break;
                    FlashAttack();
                    ShockRing.Spawn(GroundAt(transform.position), waveSpeed, waveMaxRadius, waveThickness, waveHitHeight,
                                    Dmg(waveDamageMultiplier), effectMaterial, new Color(0.75f, 0.4f, 1f, 0.8f));
                    timer = Phase >= 2 ? waveIntervalPhase2 : waveInterval;
                    if (--pending <= 0) EnterRecover(0.6f);
                    break;

                case State.Recover:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Idle; timer = idleTime; }
                    break;
            }
        }

        void UpdateIdle(float dt)
        {
            FaceTarget(Player.position);
            if (FlatDistanceTo(Player.position) > approachDistance) MoveBy(transform.forward * (moveSpeed * dt));

            timer -= dt;
            if (timer > 0f) return;

            // 우선순위: 배리어 → 메테오 → 파동 → 마법 화살
            if (Now >= nextBarrier)
            {
                nextBarrier = Now + barrierCooldown;
                BeginTelegraph(barrierCast, Orange);
                state = State.BarrierWindup;
            }
            else if (Now >= nextMeteor)
            {
                nextMeteor = Now + meteorCooldown;
                BeginTelegraph(meteorCast, Color.red, instant: true);   // 패링 불가 공격은 처음부터 빨강
                state = State.MeteorWindup;
            }
            else if (Now >= nextWave)
            {
                nextWave = Now + waveCooldown;
                BeginTelegraph(waveTelegraph, Color.red, instant: true);
                state = State.WaveWindup;
            }
            else if (Now >= nextArrow)
            {
                nextArrow = Now + arrowCooldown;
                BeginTelegraph(arrowTelegraph, Orange);
                state = State.ArrowWindup;
            }
        }

        void EnterRecover(float seconds)
        {
            state = State.Recover;
            timer = seconds;
        }

        // ---- 마법 화살 ----

        void FireArrows()
        {
            FlashAttack();
            bool p2 = Phase >= 2;
            int n = p2 ? arrowCountPhase2 : arrowCount;
            float speed = arrowSpeed * (p2 ? arrowSpeedPhase2Multiplier : 1f);
            int dmg = Dmg(arrowDamageMultiplier * (p2 ? arrowDamagePhase2Multiplier : 1f));

            float r = transform.localScale.x * 0.5f;
            Vector3 muzzle = transform.position + Vector3.up * 0.4f + transform.forward * (r + 0.6f);
            Vector3 center = (Player.position + Vector3.up * 1.0f) - muzzle;
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0f : Mathf.Lerp(-arrowSpread * 0.5f, arrowSpread * 0.5f, i / (float)(n - 1));
                Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * center;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "MagicArrow";
                Destroy(go.GetComponent<Collider>());
                go.transform.position = muzzle;
                go.transform.localScale = new Vector3(0.18f, 0.18f, 0.9f);
                if (arrowMaterial != null) go.GetComponent<Renderer>().sharedMaterial = arrowMaterial;
                var p = go.AddComponent<Projectile>();
                p.speed = speed;
                p.radius = 0.25f;
                p.lifetime = 5f;
                p.Launch(dir, dmg);
            }
        }

        // ---- 배리어 ----

        void RaiseBarrier()
        {
            barrierStored = 0f;
            if (barrierSphere == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Barrier";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 2.4f;   // 크기 배율이 곱해져 몸을 감싼다
                barrierRenderer = go.GetComponent<Renderer>();
                if (effectMaterial != null) barrierRenderer.sharedMaterial = effectMaterial;
                barrierSphere = go.transform;
            }
            barrierSphere.gameObject.SetActive(true);
            state = State.Barrier;
            timer = barrierDuration;
            SetBarrierColor(0f);
        }

        void UpdateBarrier(float dt)
        {
            FaceTarget(Player.position);
            timer -= dt;
            SetBarrierColor(1f - Mathf.Clamp01(timer / barrierDuration));
            if (timer > 0f) return;

            HideBarrier();
            if (Phase >= 2)
            {
                // 깨지 못했다: 맵 전체 폭발 (회피·패링 불가)
                FlashAttack();
                var health = Player.GetComponent<PlayerHealth>();
                health?.TakeDamage(new DamageInfo
                {
                    amount = Dmg(barrierBlastMultiplier),
                    kind = HitKind.Normal,
                    sourcePosition = transform.position,
                    knockbackDistance = 3f,
                    unparryable = true,
                    undodgeable = true,
                    heavy = true,
                });
                var flash = AoeZone.MakeDisc(null, "BarrierBlast", 0f, 44f, effectMaterial, new Color(1f, 0.85f, 1f, 0.6f));
                flash.transform.position = new Vector3(0f, 0.05f, 0f);
                Destroy(flash.gameObject, 0.25f);
            }
            else
            {
                // 깨지 못했다: 그동안 받은 피해만큼 회복
                RestoreHp(Mathf.RoundToInt(barrierStored));
            }
            EnterRecover(0.8f);
        }

        void BreakBarrier()
        {
            HideBarrier();
            CancelTelegraph();
            EnterRecover(1.2f);
        }

        void HideBarrier()
        {
            if (barrierSphere != null) barrierSphere.gameObject.SetActive(false);
        }

        void SetBarrierColor(float t)
        {
            if (barrierRenderer == null) return;
            // 2페이즈는 시간이 갈수록 붉어져 폭발을 알린다
            Color c = Phase >= 2 ? Color.Lerp(new Color(0.7f, 0.5f, 1f, 0.35f), new Color(1f, 0.2f, 0.2f, 0.55f), t)
                                 : new Color(0.7f, 0.5f, 1f, 0.35f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            barrierRenderer.SetPropertyBlock(block);
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
        {
            if (BarrierUp)
            {
                if (info.kind == HitKind.Strike)
                {
                    BreakBarrier();   // 일격이 배리어를 깬다. 그 일격의 피해는 그대로 들어간다
                    return base.ModifyIncomingDamage(info, amount);
                }
                barrierStored += amount;
                return 0;
            }
            return base.ModifyIncomingDamage(info, amount);
        }

        protected override void OnAttackCancelled()
        {
            // 그로기·페이즈 전환: 배리어는 회복·폭발 없이 사라진다
            HideBarrier();
            state = State.Recover;
            timer = 0.5f;
        }

        Vector3 GroundAt(Vector3 p) => new Vector3(p.x, 0f, p.z);

        int Dmg(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul));
    }
}
