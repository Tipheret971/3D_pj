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
    ///
    /// 50층 마법사(re) 옵션 (04 8.8, 7.17):
    /// - summonBosses: HP 70%에 사라지며 30층 골렘(re)을, 40%에 40층 쌍검 기사(re)를 최대 HP 50%로 불러낸다.
    ///   소환한 보스를 처치하면 다시 나타나고, 쌍검 기사(re) 뒤에는 2페이즈로 나타난다(phase2Threshold는 0으로 둔다).
    ///   한 번에 기준을 넘어가지 않도록 피해는 기준 HP에서 멈춘다.
    /// - darkOrbs: 어둠의 구체 3개가 보스 주위를 돌다가 하나씩 플레이어를 쫓는다. 패링하면 보스에게 되돌아가 그로기 게이지를 올린다.
    /// </summary>
    public class Archmage : Boss
    {

        public float moveSpeed = 2.5f;
        [Tooltip("이보다 멀면 천천히 다가온다")] public float approachDistance = 8f;
        [Tooltip("패턴이 끝나고 다음 패턴을 고르기까지")] public float idleTime = 1.2f;
        [Tooltip("메테오 장판·파동·배리어용 반투명 재질")] public Material effectMaterial;
        public Material arrowMaterial;
        public Material rockMaterial;
        [Tooltip("마법 화살 3D 외형(얼음 창, +Z 방향으로 누운 프리팹). 없으면 막대 상자")] public GameObject arrowVisualPrefab;
        [Tooltip("메테오 3D 외형(가장 긴 변 1 m 프리팹). 없으면 구")] public GameObject meteorVisualPrefab;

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
        [Tooltip("부채꼴로 날아가는 속도 배율(25층 플레이테스트 2026-12-09: 1/3). 50층은 1")] public float arrowOutSpeedMultiplier = 1f;
        [Tooltip("2페이즈: 날아간 화살이 잠시 뒤 그때 플레이어 위치로 원래 속도로 되돌아온다(25층 플레이테스트 2026-12-09)")] public bool arrowReturnPhase2;
        [Tooltip("되돌아오기 전에 날아가는 시간")] public float arrowReturnDelay = 1.0f;
        [Tooltip("멈췄다가 방향을 트는 시간")] public float arrowReturnPause = 0.3f;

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

        [Header("50층 (re): 앞선 보스 소환 (04 8.8)")]
        public bool summonBosses;
        [Tooltip("이 HP 비율에서 사라지고 골렘(re)을 불러낸다")] public float summonGolemAt = 0.7f;
        [Tooltip("이 HP 비율에서 사라지고 쌍검 기사(re)를 불러낸다. 처치하면 2페이즈")] public float summonKnightAt = 0.4f;
        [Tooltip("소환한 보스의 최대 HP 배율(B20)")] public float summonHpRatio = 0.5f;

        [Header("50층 (re): 어둠의 구체 (04 8.8)")]
        public bool darkOrbs;
        public Material orbMaterial;
        public int orbCount = 3;
        public float orbCooldown = 20f;
        public float orbFirstDelay = 10f;
        public float orbTelegraph = 0.6f;
        public float orbSpeed = 4f;
        public float orbLife = 8f;
        public float orbDamageMultiplier = 0.8f;
        [Tooltip("패링한 구체가 되돌아와 맞으면 오르는 그로기 게이지")] public float orbGroggy = 60f;
        public float orbOrbitRadius = 2.2f;

        enum State { Idle, ArrowWindup, MeteorWindup, SmallMeteors, BarrierWindup, Barrier, WaveWindup, Waves, OrbWindup, Recover }

        State state;
        float timer;
        float nextArrow, nextMeteor, nextBarrier, nextWave;
        int pending;
        float barrierStored;
        Transform barrierSphere;
        Renderer barrierRenderer;

        // 50층 (re)
        enum Summon { None, Golem, AfterGolem, Knight, Done }
        Summon summonStage;
        Boss activeSummon;
        bool vanished;
        FloorRunner runner;
        float nextOrbs;
        readonly System.Collections.Generic.List<DarkOrb> orbs = new System.Collections.Generic.List<DarkOrb>();

        public override Boss HudBoss => activeSummon != null && !activeSummon.IsDead ? activeSummon : this;
        public override float[] HpMarkers => summonBosses ? new[] { summonGolemAt, summonKnightAt } : base.HpMarkers;

        bool BarrierUp => state == State.Barrier;
        protected override bool AttackLocksGroggy => state == State.Barrier || state == State.BarrierWindup;
        public override string StatusText => BarrierUp
            ? Loc.T("배리어 " + Mathf.Max(0f, timer).ToString("0.0") + "초", "Barrier " + Mathf.Max(0f, timer).ToString("0.0") + "s")
            : "";

        protected override void Start()
        {
            base.Start();
            timer = 1f;
            nextArrow = Now + 2f;
            nextMeteor = Now + 5f;
            nextWave = Now + 8f;
            nextBarrier = Now + barrierFirstDelay;
            nextOrbs = Now + orbFirstDelay;
            runner = FindAnyObjectByType<FloorRunner>();
            Died += _ => { HideBarrier(); ClearOrbs(); };
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (vanished) { UpdateVanished(); return; }
            if (darkOrbs) UpdateOrbs();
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
                                 effectMaterial, rockMaterial, rockVisual: meteorVisualPrefab, darkFlame: darkOrbs);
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
                                 effectMaterial, rockMaterial, rockVisual: meteorVisualPrefab, darkFlame: darkOrbs);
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

                case State.OrbWindup:
                    FaceTarget(Player.position);
                    if (TickTelegraph(dt)) { SpawnOrbs(); EnterRecover(0.5f); }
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
                SelectAttackAnim(3);   // 3D 모델: 배리어 = 지팡이를 세우고 주문을 외는 동작(05 12.6)
                BeginTelegraph(barrierCast);   // 공격이 아닌 시전: 몸 색 없음
                state = State.BarrierWindup;
            }
            else if (darkOrbs && Now >= nextOrbs && orbs.Count == 0)
            {
                nextOrbs = Now + orbCooldown;
                SelectAttackAnim(4);   // 3D 모델: 흑마법 구체 = 지팡이로 마력을 모으는 동작(50층 모델만)
                BeginTelegraph(orbTelegraph);
                state = State.OrbWindup;
            }
            else if (Now >= nextMeteor)
            {
                nextMeteor = Now + meteorCooldown;
                SelectAttackAnim(1);   // 3D 모델: 메테오 = 지팡이를 하늘로 치켜드는 소환 동작
                BeginTelegraph(meteorCast, AttackKind.Unavoidable);   // 메테오는 패링·회피 불가 = 보라
                state = State.MeteorWindup;
            }
            else if (Now >= nextWave)
            {
                nextWave = Now + waveCooldown;
                SelectAttackAnim(2);   // 3D 모델: 파동 = 땅을 내려치는 동작
                BeginTelegraph(waveTelegraph, AttackKind.Unavoidable);   // 파동은 패링·대시 불가(점프로 넘음)
                state = State.WaveWindup;
            }
            else if (Now >= nextArrow)
            {
                nextArrow = Now + arrowCooldown;
                SelectAttackAnim(0);   // 3D 모델: 마법 화살 = 지팡이를 앞으로 내지르는 시전 동작
                BeginTelegraph(arrowTelegraph);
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

                GameObject go;
                if (arrowVisualPrefab != null)
                {
                    // 3D 외형: 빈 루트(진행 방향을 보는 Projectile) 아래에 얼음 창을 붙인다 (05 12.6)
                    go = new GameObject("MagicArrow");
                    Instantiate(arrowVisualPrefab, go.transform);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "MagicArrow";
                    Destroy(go.GetComponent<Collider>());
                    go.transform.localScale = new Vector3(0.18f, 0.18f, 0.9f);
                    if (arrowMaterial != null) go.GetComponent<Renderer>().sharedMaterial = arrowMaterial;
                }
                go.transform.position = muzzle;
                var p = go.AddComponent<Projectile>();
                p.speed = speed * arrowOutSpeedMultiplier;
                p.radius = 0.25f;
                p.lifetime = 5f;
                if (p2 && arrowReturnPhase2)
                {
                    p.returnDelay = arrowReturnDelay;
                    p.returnPause = arrowReturnPause;
                    p.returnSpeed = speed;   // 줄이지 않은 원래 속도
                    p.lifetime = arrowReturnDelay + arrowReturnPause + 5f;
                }
                p.onImpact = (pos, _) => BossVfx.SpawnIceShatter(pos, darkOrbs);   // 얼음 창이 부서진다 (50층 보라 흑빙)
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
                BossVfx.AttachBarrierSwirl(go.transform, 0.56f, EnemyVfx.DarkPurple);
                barrierSphere = go.transform;
            }
            barrierSphere.gameObject.SetActive(true);
            state = State.Barrier;
            timer = barrierDuration;
            SetBarrierColor(0f);
            StrikeFollowAnim(3, barrierDuration, barrierDuration);   // 3D 모델: 배리어가 있는 동안 팔을 든 채 주문을 외는 자세를 원래 속도로 이어 간다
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
                var flash = AoeZone.MakeDisc(null, "BarrierBlast", 0f, 44f, effectMaterial, AttackPalette.Burst(true));
                flash.transform.position = new Vector3(0f, 0.05f, 0f);
                Destroy(flash.gameObject, 0.25f);
                BossVfx.SpawnArenaMagicBlast(transform.position, BossVfx.ArenaFxRadius);
            }
            else
            {
                // 깨지 못했다: 그동안 받은 피해만큼 회복
                RestoreHp(Mathf.RoundToInt(barrierStored));
                BossVfx.SpawnHealBurst(transform.position);
            }
            EnterRecover(0.8f);
        }

        void BreakBarrier()
        {
            HideBarrier();
            // 배리어 구체(로컬 지름 2.4 × 몸 배율)의 실제 크기와 자리에 맞춘다
            Vector3 barrierCenter = barrierSphere != null ? barrierSphere.transform.position : transform.position + Vector3.up * 1.2f;
            BossVfx.SpawnBarrierShatter(barrierCenter, 1.2f * transform.localScale.x);
            AudioManager.Play("sfx_boss_barrier_break", 0.95f, 0.04f);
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
            // 2페이즈는 시간이 갈수록 진한 보라가 되어 패링·회피 불가 폭발을 알린다(05 12.9, 예전에는 빨강으로 변함)
            Color c = Phase >= 2 ? Color.Lerp(new Color(0.7f, 0.5f, 1f, 0.35f), new Color(0.55f, 0.1f, 1f, 0.6f), t)
                                 : new Color(0.7f, 0.5f, 1f, 0.35f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            barrierRenderer.SetPropertyBlock(block);
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
        {
            int result;
            if (BarrierUp)
            {
                if (info.kind == HitKind.Strike)
                {
                    BreakBarrier();   // 일격이 배리어를 깬다. 그 일격의 피해는 그대로 들어간다
                    result = base.ModifyIncomingDamage(info, amount);
                }
                else
                {
                    barrierStored += amount;
                    result = 0;
                }
            }
            else result = base.ModifyIncomingDamage(info, amount);

            // 50층: 한 번에 소환 기준을 넘지 않도록 기준 HP에서 멈춘다(그다음 OnDamaged가 소환한다)
            float floorRatio = NextSummonRatio();
            if (floorRatio > 0f) result = Mathf.Min(result, Mathf.Max(0, Hp - SummonHp(floorRatio)));
            return result;
        }

        // 소환 기준 HP. 피해를 멈추는 곳과 소환을 판단하는 곳이 같은 정수를 써야 한다
        // (예전에는 한쪽은 올림한 정수, 한쪽은 소수 비교라 기준에서 멈춘 뒤 소환되지 않고 피해만 0으로 막혔다 — 플레이테스트)
        int SummonHp(float ratio) => Mathf.CeilToInt(MaxHp * ratio - 0.001f);

        // ---- 50층: 앞선 보스 소환 (04 8.8) ----

        float NextSummonRatio()
        {
            if (!summonBosses) return 0f;
            if (summonStage == Summon.None) return summonGolemAt;
            if (summonStage == Summon.AfterGolem) return summonKnightAt;
            return 0f;
        }

        protected override void OnDamaged(in DamageInfo info)
        {
            base.OnDamaged(info);
            if (!summonBosses || vanished || IsDead) return;
            if (summonStage == Summon.None && Hp <= SummonHp(summonGolemAt)) BeginSummon(Summon.Golem);
            else if (summonStage == Summon.AfterGolem && Hp <= SummonHp(summonKnightAt)) BeginSummon(Summon.Knight);
        }

        void BeginSummon(Summon stage)
        {
            summonStage = stage;
            EndGroggy();   // 그로기 중에 기준에 닿아도 그로기를 끝내고 바로 사라진다(플레이테스트)
            CancelTelegraph();
            OnAttackCancelled();
            ClearOrbs();

            Boss prefab = runner == null ? null : stage == Summon.Golem ? runner.golemRePrefab : runner.knightRePrefab;
            if (prefab == null)
            {
                // 층 진행 밖(훈련장 등)이면 소환 없이 다음 단계로 넘어간다
                EndSummon();
                return;
            }

            // 플레이어 반대편 반지름 8 m에 불러낸다(보스 층 시작 위치와 같은 거리)
            Vector3 away = new Vector3(-Player.position.x, 0f, -Player.position.z);
            Vector3 pos = away.sqrMagnitude > 1f ? away.normalized * 8f : new Vector3(0f, 0f, 8f);
            Enemy e = runner.Summon(prefab, pos, Player.position - pos);
            if (e == null) { EndSummon(); return; }
            // 최대 HP는 원래(50층 스케일링)의 50%. 페이즈 전환 비율은 줄어든 최대 HP 기준으로 그대로 계산된다(B20)
            e.ApplyScaling(e.HpMultiplier * summonHpRatio, e.AttackMultiplier);
            activeSummon = e as Boss;

            vanished = true;
            BossVfx.SpawnShadowBlink(GroundAt(transform.position), transform.localScale.y * 2f, EnemyVfx.DarkPurple);
            BossVfx.SpawnShadowBlink(pos, 3f, EnemyVfx.DarkPurple);   // 불러낸 보스가 나타나는 자리
            SetHidden(true);
        }

        void UpdateVanished()
        {
            if (activeSummon != null && !activeSummon.IsDead) return;
            activeSummon = null;
            vanished = false;
            SetHidden(false);
            BossVfx.SpawnShadowBlink(GroundAt(transform.position), transform.localScale.y * 2f, EnemyVfx.DarkPurple);
            EndSummon();
        }

        void EndSummon()
        {
            bool knightDone = summonStage == Summon.Knight;
            summonStage = summonStage == Summon.Golem ? Summon.AfterGolem : Summon.Done;
            state = State.Recover;
            timer = 1f;
            if (knightDone) ForcePhase2();   // 쌍검 기사(re)를 처치하면 2페이즈에 들어간 마법사가 나타난다
            else if (summonStage == Summon.AfterGolem && Hp <= SummonHp(summonKnightAt)) BeginSummon(Summon.Knight);
        }

        // ---- 50층: 어둠의 구체 (04 8.8) ----

        void SpawnOrbs()
        {
            FlashAttack();
            ClearOrbs();
            for (int i = 0; i < orbCount; i++)
                orbs.Add(DarkOrb.Spawn(this, i * 360f / orbCount, orbOrbitRadius, orbSpeed, orbLife,
                                       Dmg(orbDamageMultiplier), orbMaterial));
        }

        // 구체는 하나씩 쫓는다: 쫓는 구체가 없으면 다음 구체를 보낸다
        void UpdateOrbs()
        {
            orbs.RemoveAll(o => o == null);
            if (orbs.Count == 0) return;
            foreach (DarkOrb o in orbs) if (o.Busy) return;
            orbs[0].Launch(Player);
        }

        void ClearOrbs()
        {
            foreach (DarkOrb o in orbs) if (o != null) Destroy(o.gameObject);
            orbs.Clear();
        }

        /// <summary>패링한 구체가 되돌아와 맞았다: 그로기 게이지 +orbGroggy (04 8.8)</summary>
        public void OnOrbReturned()
        {
            if (IsDead || vanished) return;
            FlashHit();
            AddGroggy(orbGroggy);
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
