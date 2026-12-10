using System.Collections.Generic;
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
    /// 30층 골렘(re)은 같은 클래스에 강화 옵션을 켠 프리팹이다(04 8.4, 7.13): 펀치 2연타, 폭발하는 흑마법 돌,
    /// 내려찍기 1페이즈 2회·2페이즈 3회, 흑마법 사슬(맞으면 끌려와 속박 + 펀치 2연타), 2페이즈 어둠의 균열.
    /// </summary>
    public class Golem : Boss
    {
        public override HitMaterial SoundMaterial => HitMaterial.Stone;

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
        [Tooltip("펀치 범위 안에서 펀치 대신 돌을 던질 확률(플레이테스트: 0.5 → 0.15, 가까우면 펀치를 주로)")] public float closeThrowChance = 0.15f;

        [Header("돌 던지기")]
        public float throwTelegraph = 0.9f;
        public float throwRecover = 0.8f;
        public float rockSpeed = 12f;
        public float rockSize = 1.0f;
        [Tooltip("2페이즈 돌 크기")] public float phase2RockSize = 1.5f;
        [Tooltip("공격력 대비 돌 피해 배율")] public float rockDamageMultiplier = 0.8f;
        public Material rockMaterial;
        [Tooltip("내려찍기 장판용 반투명 재질(색은 AttackPalette)")] public Material markerMaterial;
        [Tooltip("날아가는 돌 3D 외형 프리팹(지름 1 m 기준, rockSize로 키운다). 없으면 구")] public GameObject rockVisualPrefab;
        [Tooltip("날아가는 돌이 굴러가는 속도(도/초)")] public float rockSpinSpeed = 360f;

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
        [Tooltip("1페이즈 내려찍기 폭발 횟수 (30층 골렘(re)은 2)")] public int slamBurstsPhase1 = 1;
        [Tooltip("2페이즈 내려찍기 폭발 횟수 (30층 골렘(re)은 3). 폭발 사이 간격은 secondBurstDelay")] public int slamBurstsPhase2 = 2;

        // ---- 30층 골렘(re) 흑마법 강화 (04 8.4, 7.13). 5층 골렘은 모두 꺼 둔다 ----
        [Header("30층 강화: 펀치 2연타")]
        [Tooltip("1이면 단발, 2면 좌우 2연타")] public int punchHits = 1;
        [Tooltip("두 번째 펀치의 예고(주황, 패링 가능)")] public float punchSecondDelay = 0.6f;   // 플레이테스트: 0.4 → 0.6초

        [Header("30층 강화: 흑마법 돌")]
        [Tooltip("0보다 크면 돌이 땅·벽에 닿을 때 이 반지름으로 폭발한다")] public float rockBlastRadius = 0f;
        public float rockBlastDamageMultiplier = 0.8f;
        public Material darkMaterial;

        [Header("30층 강화: 흑마법 사슬")]
        public bool chainEnabled;
        public float chainTelegraph = 0.8f;
        public float chainSpeed = 25f;
        public float chainMaxDistance = 20f;
        [Tooltip("사슬이 날아가는 높이 (바닥 기준, 플레이어 가슴)")] public float chainHeight = 1f;
        public float chainCooldown = 9f;
        [Tooltip("싸움 시작 뒤 첫 사슬까지")] public float chainFirstDelay = 4f;
        public float chainDamageMultiplier = 0.4f;
        [Tooltip("사슬에 맞은 플레이어가 끌려오는 데 걸리는 시간")] public float chainPullTime = 0.3f;
        public float chainRootTime = 1f;
        [Tooltip("끌려온 뒤 바로 이어지는 펀치 2연타의 첫 예고")] public float chainPunchTelegraph = 0.6f;
        [Tooltip("사슬 한 토막 3D 외형 프리팹(+Z 방향으로 누운 고리 여러 개). 없으면 검보라 선")] public GameObject chainSegmentPrefab;
        [Tooltip("사슬 토막 한 개의 길이(m). 프리팹을 만들 때 맞춘 길이와 같아야 한다")] public float chainSegmentLength = 1.5f;

        [Header("30층 강화: 어둠의 균열 (2페이즈)")]
        public bool riftEnabled;
        public float riftTelegraph = 0.8f;
        public int riftCount = 3;
        public float riftRadius = 4f;
        public float riftLifetime = 12f;
        public float riftTick = 0.5f;
        public float riftDamageMultiplier = 0.15f;
        public float riftCooldown = 16f;
        [Tooltip("균열을 놓는 아레나 중심 반지름")] public float riftSpread = 15f;

        enum State { Idle, PunchWindup, PunchSecond, ThrowWindup, SlamWindup, SlamAfter, ChainWindup, ChainFly, RiftWindup, Recover }

        State state;
        float idleUntil, recoverUntil, slamReadyAt, secondBurstAt;
        int burstsLeft;
        float chainReadyAt, riftReadyAt;
        Vector3 chainDir, chainHead;
        float chainTraveled;
        LineRenderer chainLine;
        Transform chainRoot;
        readonly List<Transform> chainSegments = new List<Transform>();
        GameObject slamIndicator;
        float fillStart, fillDuration = 1f;
        Renderer slamIndicatorRenderer;

        float PunchRange => punchRange * (Phase >= 2 ? phase2PunchRangeMultiplier : 1f);
        float BodyRadius => transform.localScale.x * 0.5f;   // 캡슐 반지름 0.5 × 배율
        int PhaseDamage(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * (Phase >= 2 ? phase2DamageMultiplier : 1f)));

        // 내려찍기 예고부터 (2페이즈는 두 번째 폭발까지) 그로기 게이지가 잠긴다
        protected override bool AttackLocksGroggy => state == State.SlamWindup || state == State.SlamAfter;

        protected override void Start()
        {
            base.Start();
            idleUntil = Now + 1f;
            slamReadyAt = Now + slamFirstDelay;
            chainReadyAt = Now + chainFirstDelay;
        }

        protected override void Think(float dt)
        {
            UpdateIndicatorFill();
            if (Player == null) return;
            if (Transitioning) return;   // 페이즈 전환 동작 중에는 아무것도 하지 않는다

            switch (state)
            {
                case State.Idle:
                {
                    FaceTarget(Player.position);
                    // 몸 겉면에서 잰 거리. 펀치 판정(PunchRange + 몸 반지름)과 맞춘다 (플레이테스트: 골렘 크기 2배로 몸 반지름이 커짐)
                    float d = FlatDistanceTo(Player.position) - BodyRadius;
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
                        if (punchHits >= 2)
                        {
                            // 좌우 2연타: 두 번째는 0.4초 뒤. 그동안 플레이어 쪽으로 다시 돌아선다
                            FaceTarget(Player.position);
                            state = State.PunchSecond;
                            SelectAttackAnim(0);   // 3D 모델: 둘째 펀치도 같은 펀치 동작(05 12.6)
                            BeginTelegraph(punchSecondDelay);
                        }
                        else EnterRecover(punchRecover);
                    }
                    break;

                case State.PunchSecond:
                    if (TickTelegraph(dt))
                    {
                        Punch();
                        EnterRecover(punchRecover);
                    }
                    break;

                case State.ChainWindup:
                    if (TelegraphRemaining > 0.2f) FaceTarget(Player.position);
                    if (TickTelegraph(dt)) LaunchChain();
                    break;

                case State.ChainFly: UpdateChain(dt); break;

                case State.RiftWindup:
                    if (TickTelegraph(dt))
                    {
                        PlaceRifts();
                        EnterRecover(slamRecover);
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
                        burstsLeft = (Phase >= 2 ? slamBurstsPhase2 : slamBurstsPhase1) - 1;
                        if (burstsLeft > 0)
                        {
                            state = State.SlamAfter;
                            secondBurstAt = Now + secondBurstDelay;
                            RestartFill(secondBurstDelay);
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
                        if (--burstsLeft > 0) { secondBurstAt = Now + secondBurstDelay; RestartFill(secondBurstDelay); break; }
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
                SelectAttackAnim(2);   // 3D 모델: 내려찍기 = 두 주먹으로 땅을 치는 동작
                BeginTelegraph(slamTelegraph, AttackKind.Unavoidable);
                ShowIndicator();
                return;
            }

            // 30층: 2페이즈 균열 → 펀치 범위 밖이면 사슬 (재사용이 끝났을 때)
            if (riftEnabled && Phase >= 2 && Now >= riftReadyAt)
            {
                riftReadyAt = Now + riftCooldown;
                state = State.RiftWindup;
                SelectAttackAnim(4);   // 3D 모델: 균열 = 땅에 흑마법을 거는 동작(30층 모델만, 없으면 기본 펀치)
                BeginTelegraph(riftTelegraph, AttackKind.Unavoidable);   // 균열은 회피·패링 불가
                return;
            }
            if (chainEnabled && distance > PunchRange && Now >= chainReadyAt)
            {
                chainReadyAt = Now + chainCooldown;
                state = State.ChainWindup;
                SelectAttackAnim(3);   // 3D 모델: 사슬 = 끌어당기는 동작(30층 모델만)
                BeginTelegraph(chainTelegraph);
                return;
            }

            // 펀치 범위 밖이면 항상 돌 던지기, 안이면 대부분 펀치(돌은 closeThrowChance). 사용자 결정: 보스 패턴 선택은 무작위(층 구성 고정 F1과 별개),
            // 플레이테스트: 가까운 플레이어에게는 펀치를 많이 (예전 50%)
            bool punch = distance <= PunchRange && Random.value >= closeThrowChance;
            if (punch)
            {
                state = State.PunchWindup;
                SelectAttackAnim(0);   // 3D 모델: 펀치
                BeginTelegraph(punchTelegraph);   // 예고가 시작되면 방향 고정
            }
            else
            {
                state = State.ThrowWindup;
                SelectAttackAnim(1);   // 3D 모델: 돌 던지기
                BeginTelegraph(throwTelegraph);
            }
        }

        void EnterRecover(float seconds)
        {
            state = State.Recover;
            recoverUntil = Now + seconds;
        }

        // ---- 공격 ----

        bool DarkMagic => punchHits > 1 || slamBurstsPhase1 > 1 || riftCount > 0;   // 30층 골렘(re) (SlamBurst와 같은 판별)

        void Punch()
        {
            FlashAttack();
            // 주먹이 땅을 치는 자리: 바위 파편·먼지 (30층은 흑마법 불티)
            Vector3 fist = transform.position + transform.forward * (transform.localScale.x * 0.5f + PunchRange * 0.6f);
            BossVfx.SpawnGroundImpact(new Vector3(fist.x, Feet.y, fist.z), 2.5f,
                DarkMagic ? BossVfx.ImpactStyle.Dark : BossVfx.ImpactStyle.Stone, DarkMagic ? EnemyVfx.DarkPurple : Color.clear);
            AudioManager.Play("sfx_boss_golem_slam", 0.78f, 0.06f);
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            float reach = PunchRange + BodyRadius;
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

            GameObject go;
            if (rockVisualPrefab != null)
            {
                // 3D 돌: 빈 루트(Projectile이 진행 방향으로 돌린다) 아래에서 외형만 굴린다
                go = new GameObject("Rock");
                var visual = Instantiate(rockVisualPrefab, go.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Random.rotation;
                visual.AddComponent<SpinVisual>().degreesPerSecond = rockSpinSpeed;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Rock";
                Destroy(go.GetComponent<Collider>());
                if (rockMaterial != null) go.GetComponent<Renderer>().sharedMaterial = rockMaterial;
            }
            go.transform.position = muzzle;
            go.transform.localScale = Vector3.one * size;

            var p = go.AddComponent<Projectile>();
            p.speed = rockSpeed;
            p.radius = size * 0.5f;
            p.lifetime = 6f;
            if (rockBlastRadius > 0f)
            {
                // 흑마법 돌: 땅·벽에 닿으면 폭발. 패링하면 폭발 없이 사라진다 (04 8.4)
                p.blastRadius = rockBlastRadius;
                p.blastDamage = PhaseDamage(rockBlastDamageMultiplier);
                p.blastMaterial = markerMaterial;
                if (darkMaterial != null && rockVisualPrefab == null) go.GetComponent<Renderer>().sharedMaterial = darkMaterial;
            }
            bool darkRock = rockBlastRadius > 0f;
            float impactRadius = darkRock ? rockBlastRadius : size * 1.2f;
            p.onImpact = (pos, hitPlayer) =>
            {
                if (!darkRock || hitPlayer)
                {
                    BossVfx.SpawnGroundImpact(pos, impactRadius,
                        darkRock ? BossVfx.ImpactStyle.Dark : BossVfx.ImpactStyle.Stone, darkRock ? EnemyVfx.DarkPurple : Color.clear);
                    AudioManager.Play("sfx_boss_golem_slam", 0.65f, 0.08f);
                }
            };
            p.Launch(aim - muzzle, PhaseDamage(rockDamageMultiplier));
        }

        // ---- 흑마법 사슬 (30층) ----

        // 사슬은 플레이어 가슴 높이(바닥 + 1 m)로 수평으로 날아간다. 플레이테스트: 몸 가운데 높이에서 뻗으면 머리 위로 지나갔다
        Vector3 ChainOrigin => new Vector3(transform.position.x, Feet.y + chainHeight, transform.position.z) + transform.forward * (transform.localScale.x * 0.5f);

        void LaunchChain()
        {
            FlashAttack();
            AudioManager.Play("sfx_boss_golem_chain", 0.9f, 0.05f);
            chainDir = transform.forward;
            chainHead = ChainOrigin;
            chainTraveled = 0f;
            if (chainSegmentPrefab != null)
            {
                if (chainRoot == null) chainRoot = new GameObject("GolemChain").transform;
                chainRoot.gameObject.SetActive(true);
            }
            else
            {
                if (chainLine == null)
                {
                    var go = new GameObject("GolemChain");
                    chainLine = go.AddComponent<LineRenderer>();
                    chainLine.positionCount = 2;
                    chainLine.widthMultiplier = 0.25f;
                    if (darkMaterial != null) chainLine.sharedMaterial = darkMaterial;
                }
                chainLine.gameObject.SetActive(true);
            }
            LayoutChain(chainHead, chainHead);   // 지난번 사슬 토막이 한 프레임 남아 보이지 않게 모두 숨긴다
            state = State.ChainFly;
        }

        /// <summary>
        /// 사슬 외형을 시작점부터 머리까지 다시 놓는다. 3D 사슬은 토막(chainSegmentLength)을 이어 붙이고,
        /// 머리 쪽 마지막 토막은 머리에 끝이 닿도록 뒤로 겹쳐 놓는다(길이를 늘이지 않는다).
        /// </summary>
        void LayoutChain(Vector3 from, Vector3 to)
        {
            if (chainSegmentPrefab == null)
            {
                if (chainLine == null) return;
                chainLine.SetPosition(0, from);
                chainLine.SetPosition(1, to);
                return;
            }
            if (chainRoot == null) return;

            Vector3 delta = to - from;
            float length = delta.magnitude;
            float seg = Mathf.Max(0.1f, chainSegmentLength);
            int count = length < 0.01f ? 0 : Mathf.CeilToInt(length / seg);
            Quaternion rot = length < 0.01f ? Quaternion.identity : Quaternion.LookRotation(delta / length);
            while (chainSegments.Count < count)
            {
                var s = Instantiate(chainSegmentPrefab, chainRoot);
                chainSegments.Add(s.transform);
            }
            for (int i = 0; i < chainSegments.Count; i++)
            {
                var t = chainSegments[i];
                bool on = i < count;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (!on) continue;
                // 토막 가운데 위치. 마지막 토막은 끝이 머리에 오도록 앞 토막과 겹쳐 놓는다
                float center = i == count - 1 ? length - seg * 0.5f : (i + 0.5f) * seg;
                t.SetPositionAndRotation(from + rot * Vector3.forward * center, rot);
            }
        }

        void UpdateChain(float dt)
        {
            float step = chainSpeed * dt;
            chainHead += chainDir * step;
            chainTraveled += step;
            LayoutChain(ChainOrigin, chainHead);

            // 사슬 머리가 플레이어 몸에 닿았나 (수평 0.9 m, 높이는 발~머리)
            Vector3 p = Player.position;
            Vector3 flat = new Vector3(p.x - chainHead.x, 0f, p.z - chainHead.z);
            float h = chainHead.y - p.y;
            if (flat.magnitude <= 0.9f && h > -0.5f && h < 2.2f)
            {
                var parry = Player.GetComponent<PlayerParry>();
                var health = Player.GetComponent<PlayerHealth>();
                bool hit = health != null && health.TakeDamage(new DamageInfo
                {
                    amount = PhaseDamage(chainDamageMultiplier),
                    kind = HitKind.Normal,
                    sourcePosition = chainHead - chainDir,
                    knockbackDistance = 0.01f,
                    projectile = true,   // 패링하면 튕겨 나간다(게이지 없음)
                });
                bool parried = parry != null && Mathf.Approximately(parry.LastSuccessTime, Time.time);
                if (hit) { PullPlayer(); return; }
                if (parried) { EndChain(); EnterRecover(throwRecover); return; }
                // 대시 무적으로 피했다: 그대로 지나간다
            }

            if (chainTraveled >= chainMaxDistance)
            {
                EndChain();
                EnterRecover(throwRecover);
            }
        }

        /// <summary>사슬에 맞으면 골렘 앞으로 끌려와 속박되고 곧바로 펀치 2연타가 이어진다</summary>
        void PullPlayer()
        {
            EndChain();
            var pc = Player.GetComponent<PlayerController>();
            if (pc != null)
            {
                Vector3 front = transform.position + transform.forward * (transform.localScale.x * 0.5f + PunchRange * 0.5f);
                Vector3 delta = front - Player.position;
                delta.y = 0f;
                pc.PushOver(delta, chainPullTime);
                pc.Root(chainRootTime);
            }
            state = State.PunchWindup;
            SelectAttackAnim(0);
            BeginTelegraph(chainPunchTelegraph);
        }

        void EndChain()
        {
            if (chainLine != null) chainLine.gameObject.SetActive(false);
            if (chainRoot != null) chainRoot.gameObject.SetActive(false);
        }

        // ---- 어둠의 균열 (30층 2페이즈) ----

        void PlaceRifts()
        {
            FlashAttack();
            for (int i = 0; i < riftCount; i++)
            {
                Vector2 o = Random.insideUnitCircle * riftSpread;
                DarkRift.Spawn(new Vector3(o.x, 0f, o.y), riftRadius, riftLifetime, riftTick,
                               Mathf.Max(1, Mathf.RoundToInt(AttackDamage * riftDamageMultiplier)), markerMaterial);
            }
        }

        Vector3 Feet => transform.position - Vector3.up * transform.localScale.y;   // 캡슐 높이 2 × 배율의 절반

        void SlamBurst()
        {
            FlashAttack();
            FlashIndicator();
            EnemyVfx.SpawnGolemSlamBurst(Feet, slamRadius, DarkMagic);
            AudioManager.Play("sfx_boss_golem_quake", 1.0f, 0.03f);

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

        // ---- 내려찍기 범위 표시 (05 12.9: 패링·대시 모두 불가 = 반투명 보라, 안쪽 원이 차오르면 터짐) ----

        void ShowIndicator()
        {
            HideIndicator();
            var root = new GameObject("GolemSlam");
            root.transform.position = Feet + Vector3.up * 0.02f;
            slamIndicator = root;
            AoeZone.MakeDisc(root.transform, "Ring", 0f, slamRadius * 2f, markerMaterial, AttackPalette.Zone(true));
            slamIndicatorRenderer = AoeZone.MakeDisc(root.transform, "Fill", 0.01f, 0.05f, markerMaterial, AttackPalette.Fill(true));
            JumpPlanes.Attach(root.transform, slamRadius, true, markerMaterial);   // 2단 점프로만 피한다 = 보라 면이 솟음
            fillStart = Now;
            fillDuration = slamTelegraph;
        }

        /// <summary>안쪽 원을 처음부터 다시 duration 동안 채운다(2페이즈 두 번째 폭발 대기)</summary>
        void RestartFill(float duration)
        {
            fillStart = Now;
            fillDuration = Mathf.Max(0.05f, duration);
        }

        void UpdateIndicatorFill()
        {
            if (slamIndicatorRenderer == null) return;
            float d = Mathf.Lerp(0.05f, slamRadius * 2f, Mathf.Clamp01((Now - fillStart) / fillDuration));
            slamIndicatorRenderer.transform.localScale = new Vector3(d, 0.005f, d);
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
            // 터지는 순간 같은 색을 밝게 번쩍인 뒤 원래 색으로
            SetIndicatorColor(AttackPalette.Burst(true));
            CancelInvoke(nameof(RestoreIndicator));
            Invoke(nameof(RestoreIndicator), 0.12f);
        }

        void RestoreIndicator() => SetIndicatorColor(AttackPalette.Fill(true));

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

        void OnDisable() { HideIndicator(); EndChain(); }
        void OnDestroy()
        {
            HideIndicator();
            if (chainLine != null) Destroy(chainLine.gameObject);
            if (chainRoot != null) Destroy(chainRoot.gameObject);
        }

        protected override void OnAttackCancelled()
        {
            HideIndicator();
            EndChain();
            state = State.Idle;
            idleUntil = Now + idleTime;
        }

        protected override void OnPhaseChanged(int phase)
        {
            // 페이즈 전환 뒤 내려찍기 재사용 대기를 초기화한다 → 전환 동작이 끝나면 바로 쓸 수 있다 (플레이테스트)
            slamReadyAt = Now + transitionTime;
            riftReadyAt = Now + transitionTime + 3f;   // 30층: 전환 뒤 내려찍기 다음에 균열
        }
    }
}
