using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 20층 보스 고스트 (04 8.2, 7.11). 그로기 게이지가 없고 패턴 파훼로만 그로기에 빠진다(B14).
    /// - 1단계(HP 100~60%): 시작하자마자 숨는다. 패턴 1(바람 3~4번 → 유령 손 돌진)을 반복한다.
    ///   손을 패링하면 손이 4초 그로기로 떨어지고, 손에 준 피해가 본체 HP로 들어간다. 놓치면 바로 바람부터 다시(B10).
    /// - 2단계(60~30%): 패턴마다 패턴 2(70%)·패턴 1(30%)(B11). 패턴 2는 추적 장판 3~4번(맞으면 속박) → 큰 장판(회피·패링 불가)
    ///   → 가운데에 손이 5초 솟음(피해 70% 감소, 일격을 맞히면 4초 그로기, 큰 장판에 맞았으면 1초 만에 사라짐).
    /// - 3단계(30% 이하): 페이즈 전환으로 나타나 빠르게 움직이며 거리를 둔다. 돌진(패링 불가 3번 + 패링 가능 1번, 패링하면 4초 그로기)과
    ///   분신(속박 + 분신 5·본체가 하나씩 돌진, 분신을 패링하면 폭발 함정, 본체를 패링하면 4초 그로기, 첫 돌진은 항상 분신)을 번갈아 쓴다.
    /// </summary>
    public class Ghost : Boss
    {
        public override HitMaterial SoundMaterial => HitMaterial.Ether;
        static readonly Color WindLaneColor = AttackPalette.Zone(false);   // 바람: 패링 불가·대시 가능 장판 = 반투명 빨강
        static readonly Color HandLaneColor = new Color(0.85f, 0.90f, 0.96f, 0.26f);   // 손 돌진: 패링 가능·방향 표시용 은백색 반투명 장판
        static readonly Color WindBlowColor = AttackPalette.Burst(false);
        static readonly Color WindArrowColor = AttackPalette.Fill(false);   // 진행 방향 화살표
        const int LaneArrowCount = 6;
        static readonly Color TrackColor = AttackPalette.Zone(false);
        static readonly Color TrackReadyColor = AttackPalette.Fill(false);   // 마지막 0.5초 조금 더 진하게
        static readonly Color BigRingColor = AttackPalette.Zone(true);   // 큰 장판: 패링·회피 불가 = 보라
        static readonly Color BigFillColor = AttackPalette.Fill(true);

        [Header("공통")]
        [Tooltip("돌진·소환 위치를 아레나 중심에서 이 거리 안으로 제한한다(보스 아레나 반지름 20 m)")] public float arenaRadius = 18f;
        [Tooltip("바람·손 경로 길이(맵 전체)")] public float laneLength = 44f;
        [Tooltip("장판·경로 표시용 반투명 재질")] public Material markerMaterial;
        public Material handMaterial;
        [Tooltip("분신 재질(반투명, 본체보다 밝게)")] public Material cloneMaterial;
        [Tooltip("유령 손 3D 외형(손가락 +Z, 손바닥 아래, 가운데가 원점). 없으면 상자(05 12.6)")] public GameObject handVisualPrefab;
        [Tooltip("솟은 손 외형의 높이(m)")] public float riseVisualHeight = 4.5f;
        [Tooltip("돌진하는 손을 들어 올린 각도(도). 0이면 손바닥이 땅을 향해 미끄러진다(플레이테스트: 45°)")] public float handDashPitch = 45f;
        [Tooltip("분신 프리팹(본체 모델을 밝은 반투명 재질로). 없으면 캡슐")] public GhostPart clonePrefab;
        [Tooltip("페이즈 전환으로 나타날 때 여운 동작 시간(StrikeFollowAnim 1번)")] public float appearAnimTime = 2.5f;

        [Header("패턴 1 — 바람")]
        public float windWidth = 15f;
        public float windTelegraph = 1.5f;
        [Tooltip("바람이 분 뒤 다음 바람 예고까지")] public float windGap = 0.6f;
        public float windKnockback = 4f;
        [Tooltip("바닥에서 이 높이까지 맞는다(점프로는 못 피함)")] public float windHeight = 4f;
        public float windDamageMultiplier = 0.8f;

        [Header("패턴 1 — 유령 손 돌진")]
        [Tooltip("플레이테스트: 10 m → 7 m (70%)")] public float handLaneWidth = 7f;
        [Tooltip("손의 진행 방향 길이 = 3D 손 외형 길이 (플레이테스트: 가로로 긴 벽 → 진행 방향으로 긴 거대한 손 12 m → 3D 모델로 보니 너무 커서 6 m)")] public float handLength = 6f;
        public float handHeight = 4.5f;
        public float handTelegraph = 1.5f;
        public float handSpeed = 30f;
        public float handDamageMultiplier = 1.2f;
        public float handKnockback = 2.5f;
        [Tooltip("손을 패링하거나 솟은 손에 일격을 맞히면 그로기 시간(실제 시간). 플레이테스트: 6초 → 4초")] public float handGroggy = 4f;
        [Tooltip("손이 그로기일 때 받는 피해 배율(04 8.0 패턴 그로기)")] public float handGroggyDamageTaken = 1.5f;

        [Header("패턴 2 — 추적 장판·거대한 손")]
        [Tooltip("1단계는 HP가 이 비율 아래로 떨어지면 2단계가 된다")] public float stage2Threshold = 0.6f;
        [Tooltip("2단계에서 패턴 2를 고를 확률(B11)")] public float pattern2Chance = 0.7f;
        public float trackRadius = 2.5f;
        public float trackFollowTime = 1.6f;
        [Tooltip("터지기 직전 이 시간 동안 밝아진다(그동안에도 계속 따라온다, 플레이테스트)")] public float trackHoldTime = 0.5f;
        public float trackSpeed = 6f;
        [Tooltip("바닥에서 이 높이 아래에 있으면 맞는다(일반 점프로 피함)")] public float trackHitHeight = 0.6f;
        public float trackDamageMultiplier = 0.5f;
        public float bigRadius = 6f;
        public float bigTelegraph = 2f;
        public float bigDamageMultiplier = 2f;
        public float bigKnockback = 3f;
        public float bigHitHeight = 3f;
        [Tooltip("큰 장판 뒤 손이 솟아 있는 시간")] public float riseTime = 5f;
        [Tooltip("큰 장판에 맞았으면 솟은 손이 이 시간 뒤 사라진다(플레이테스트)")] public float riseTimeWhenHit = 1f;
        [Tooltip("솟은 손이 받는 피해 배율(70% 감소)")] public float riseDamageTaken = 0.3f;

        [Header("3단계 — 본체")]
        public float moveSpeed = 7.5f;
        [Tooltip("플레이어가 이 거리 안이면 멀어진다")] public float keepAway = 6f;
        [Tooltip("패턴 사이에 돌아다니는 시간")] public float roamTime = 2.5f;
        public float dashTelegraph = 0.8f;
        public float dashSpeed = 22f;
        [Tooltip("플레이어를 지나쳐 더 가는 거리")] public float dashOvershoot = 5f;
        public float dashDamageMultiplier = 1f;
        public float dashKnockback = 3f;
        public float dashHitRadius = 1.4f;
        public float fastTelegraph = 0.6f;
        public float fastSpeed = 40f;
        public float fastDamageMultiplier = 1.2f;
        [Tooltip("마지막 돌진을 패링하면 그로기")] public float dashGroggy = 4f;

        [Header("3단계 — 분신")]
        public int cloneCount = 5;
        public float cloneRadius = 10f;
        public float cloneTelegraph = 0.8f;
        public float cloneSpeed = 25f;
        [Tooltip("한 명이 돌진을 마치고 다음 예고까지")] public float cloneGap = 0.3f;
        [Tooltip("본체 돌진을 패링하면 그로기. 플레이테스트: 5초 → 4초")] public float cloneGroggy = 4f;
        public float cloneExplodeMultiplier = 1f;
        public float cloneBodyDamageMultiplier = 1.2f;
        public float cloneFadeTime = 0.4f;

        enum State
        {
            None, Gap,
            WindTele, WindAfter, HandTele, HandDash, HandDown,
            Track, TrackGap, Big, Rise,
            Roam, DashTele, Dashing, DashGap, Clone,
        }
        enum CloneStep { Tele, Dash, Gap }

        State state;
        float timer;
        int count;

        PlayerHealth health;
        PlayerController pc;
        PlayerParry parry;
        Transform fx;
        Transform windLane;
        Renderer windLaneR, trackDisc, bigRing, bigFill;
        GhostPart hand;
        Transform handVisual;
        BoxCollider handBox;
        Vector3 handMeshSize = Vector3.one, handBoxSize = Vector3.one;
        enum HandPose { Dash, Down, Rise }

        Vector3 laneDir, laneMid, handPos, trackPos, bigPos;
        float handTraveled, handDownUntil, handGroggyUntil;
        bool hitDone;

        int dashIndex;
        Vector3 dashDir;
        float dashLeft;
        bool nextIsClone;
        float strafeDir = 1f, strafeFlipAt;

        readonly List<GhostPart> clones = new List<GhostPart>();
        readonly List<int> cloneOrder = new List<int>();
        int cloneTurn;
        CloneStep cloneStep;
        Transform dasher;

        public override bool UsesGroggyGauge => false;
        public override float[] HpMarkers => new[] { stage2Threshold, phase2Threshold };
        public override string StatusText => Phase >= 2 ? "" : HandGroggy ? Loc.T("손 그로기!", "Hand Groggy!") : Loc.T("숨어 있음", "Hidden");

        bool HandGroggy => state == State.HandDown || (state == State.Rise && Time.time < handGroggyUntil);
        bool Hidden => Phase < 2;

        protected override void Start()
        {
            base.Start();
            if (Player != null)
            {
                health = Player.GetComponent<PlayerHealth>();
                pc = Player.GetComponent<PlayerController>();
                parry = Player.GetComponent<PlayerParry>();
            }
            BuildFx();
            SetHidden(true);   // 시작하자마자 사라진다
            Died += _ => CleanupAll(true);
            state = State.Gap;
            timer = 0.5f;
        }

        // ================= 진행 =================

        protected override void Think(float dt)
        {
            if (Player == null || health == null) return;
            if (Transitioning) return;

            switch (state)
            {
                case State.Gap:
                    timer -= dt;
                    if (timer <= 0f) NextPattern();
                    break;

                // ---- 패턴 1 ----
                case State.WindTele:
                    timer -= dt;
                    if (timer <= 0f) BlowWind();
                    break;
                case State.WindAfter:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        windLane.gameObject.SetActive(false);
                        if (--count > 0) BeginWind();
                        else BeginHandLane();
                    }
                    break;
                case State.HandTele:
                    timer -= dt;
                    if (timer <= 0f) { state = State.HandDash; handTraveled = 0f; hitDone = false; }
                    break;
                case State.HandDash: UpdateHandDash(dt); break;
                case State.HandDown:
                    if (Time.time >= handDownUntil) EndHiddenPattern(0.8f);
                    break;

                // ---- 패턴 2 ----
                case State.Track: UpdateTrack(dt); break;
                case State.TrackGap:
                    timer -= dt;
                    if (timer <= 0f) BeginTrack();
                    break;
                case State.Big: UpdateBig(dt); break;
                case State.Rise:
                    timer -= dt;
                    bool groggyOver = handGroggyUntil > 0f && Time.time >= handGroggyUntil;
                    bool riseOver = handGroggyUntil <= 0f && timer <= 0f;
                    if (groggyOver || riseOver) EndHiddenPattern(1f);
                    break;

                // ---- 3단계 ----
                case State.Roam: UpdateRoam(dt); break;
                case State.DashTele: UpdateDashTele(dt); break;
                case State.Dashing: UpdateDashing(dt); break;
                case State.DashGap:
                    timer -= dt;
                    if (timer <= 0f) BeginDashTele();
                    break;
                case State.Clone: UpdateClone(dt); break;
            }
        }

        void NextPattern()
        {
            if (!Hidden) { state = State.Roam; timer = roamTime; return; }
            bool stage2 = Hp <= MaxHp * stage2Threshold;
            if (stage2 && Random.value < pattern2Chance) StartPattern2();
            else StartPattern1();
        }

        void EndHiddenPattern(float gap)
        {
            HideHand();
            windLane.gameObject.SetActive(false);
            pc?.Unroot();
            state = State.Gap;
            timer = gap;
        }

        // ================= 패턴 1: 바람과 유령 손 =================

        void StartPattern1()
        {
            count = Random.Range(3, 5);   // 3~4번
            BeginWind();
        }

        void BeginWind()
        {
            laneDir = RandomFlatDir();
            laneMid = LaneMid(PlayerFlat, laneDir);
            PlaceLane(windLane, windLaneR, laneMid, laneDir, windWidth, WindLaneColor);
            state = State.WindTele;
            timer = windTelegraph;
        }

        void BlowWind()
        {
            SetColor(windLaneR, WindBlowColor);
            BossVfx.SpawnGhostWind(laneMid, laneDir, windWidth, laneLength);
            AudioManager.Play("sfx_boss_ghost_wind", 0.9f, 0.04f);
            Vector3 p = Player.position;
            if (Lateral(p, laneMid, laneDir) <= windWidth * 0.5f && p.y < windHeight)
            {
                health.TakeDamage(new DamageInfo
                {
                    amount = Dmg(windDamageMultiplier),
                    kind = HitKind.Normal,
                    sourcePosition = p - laneDir,   // 바람 방향으로 밀린다
                    knockbackDistance = windKnockback,
                    unparryable = true,
                });
            }
            state = State.WindAfter;
            timer = windGap;
        }

        void BeginHandLane()
        {
            laneDir = RandomFlatDir();
            laneMid = LaneMid(PlayerFlat, laneDir);
            PlaceLane(windLane, windLaneR, laneMid, laneDir, handLaneWidth, HandLaneColor);
            // 손 앞끝이 경로 시작점에 오도록 둔다
            handPos = laneMid - laneDir * (laneLength * 0.5f + handLength * 0.5f);
            ShowHand(handPos + Vector3.up * (handHeight * 0.5f), Quaternion.LookRotation(laneDir), new Vector3(handLaneWidth, handHeight, handLength), HandPose.Dash);
            AudioManager.Play("sfx_boss_ghost_hand", 0.85f, 0.04f);
            state = State.HandTele;
            timer = handTelegraph;
        }

        void UpdateHandDash(float dt)
        {
            float step = handSpeed * dt;
            handPos += laneDir * step;
            handTraveled += step;
            hand.transform.position = handPos + Vector3.up * (handHeight * 0.5f);

            if (!hitDone)
            {
                // 손 몸통(진행 방향 길이 handLength) 안에 플레이어가 들어오면 맞는다
                Vector3 p = Player.position;
                Vector3 rel = new Vector3(p.x - handPos.x, 0f, p.z - handPos.z);
                float along = Vector3.Dot(rel, laneDir);
                if (along <= handLength * 0.5f + 0.8f && along > -handLength * 0.5f
                    && Lateral(p, laneMid, laneDir) <= handLaneWidth * 0.5f && p.y < handHeight)
                {
                    hitDone = true;
                    health.TakeDamage(new DamageInfo
                    {
                        amount = Dmg(handDamageMultiplier),
                        kind = HitKind.Normal,
                        sourcePosition = new Vector3(p.x, p.y, p.z) - laneDir,
                        knockbackDistance = handKnockback,
                        attacker = hand,
                        heavy = true,
                    });
                    if (state != State.HandDash) { windLane.gameObject.SetActive(false); return; }   // 패링되어 손이 떨어졌다
                }
            }

            // 패링하지 못하고 끝까지 지나갔다: 딜 타임 없이 바람부터 다시 (B10)
            if (handTraveled >= laneLength + handLength)
            {
                windLane.gameObject.SetActive(false);
                HideHand();
                StartPattern1();
            }
        }

        // ================= 패턴 2: 추적 장판과 거대한 손 =================

        void StartPattern2()
        {
            count = Random.Range(3, 5);
            BeginTrack();
        }

        void BeginTrack()
        {
            trackPos = PlayerFlat;
            trackDisc.gameObject.SetActive(true);
            trackDisc.transform.localScale = new Vector3(trackRadius * 2f, 0.005f, trackRadius * 2f);
            trackDisc.transform.position = trackPos + Vector3.up * 0.03f;
            SetColor(trackDisc, TrackColor);
            state = State.Track;
            timer = trackFollowTime + trackHoldTime;
        }

        void UpdateTrack(float dt)
        {
            timer -= dt;
            trackPos = Vector3.MoveTowards(trackPos, PlayerFlat, trackSpeed * dt);   // 터지는 순간까지 따라온다 (플레이테스트)
            if (timer <= trackHoldTime) SetColor(trackDisc, TrackReadyColor);
            trackDisc.transform.position = trackPos + Vector3.up * 0.03f;
            if (timer > 0f) return;

            trackDisc.gameObject.SetActive(false);
            Vector3 p = Player.position;
            if (FlatDistance(p, trackPos) <= trackRadius && p.y < trackHitHeight)
            {
                bool hit = health.TakeDamage(new DamageInfo
                {
                    amount = Dmg(trackDamageMultiplier),
                    kind = HitKind.Normal,
                    sourcePosition = trackPos,
                    knockbackDistance = 0.01f,
                    unparryable = true,
                });
                if (hit) pc?.Root(60f);   // 패턴이 끝날 때(큰 장판이 터질 때)까지 속박
            }

            if (--count > 0) { state = State.TrackGap; timer = 0.25f; }
            else BeginBig();
        }

        void BeginBig()
        {
            bigPos = PlayerFlat;
            bigRing.gameObject.SetActive(true);
            bigFill.gameObject.SetActive(true);
            bigRing.transform.position = bigPos + Vector3.up * 0.02f;
            bigRing.transform.localScale = new Vector3(bigRadius * 2f, 0.005f, bigRadius * 2f);
            bigFill.transform.position = bigPos + Vector3.up * 0.03f;
            bigFill.transform.localScale = new Vector3(0.05f, 0.005f, 0.05f);
            state = State.Big;
            timer = bigTelegraph;
        }

        void UpdateBig(float dt)
        {
            timer -= dt;
            float d = Mathf.Lerp(0.05f, bigRadius * 2f, Mathf.Clamp01(1f - timer / bigTelegraph));
            bigFill.transform.localScale = new Vector3(d, 0.005f, d);
            if (timer > 0f) return;

            bigRing.gameObject.SetActive(false);
            bigFill.gameObject.SetActive(false);
            Vector3 p = Player.position;
            bool bigHit = false;
            if (FlatDistance(p, bigPos) <= bigRadius && p.y < bigHitHeight)
            {
                bigHit = health.TakeDamage(new DamageInfo
                {
                    amount = Dmg(bigDamageMultiplier),
                    kind = HitKind.Normal,
                    sourcePosition = bigPos,
                    knockbackDistance = bigKnockback,
                    unparryable = true,
                    undodgeable = true,
                    heavy = true,
                });
            }
            pc?.Unroot();
            BossVfx.SpawnSpectralBurst(bigPos, bigRadius);   // 큰 장판이 터지는 영체 폭발

            // 가운데에서 손이 솟아 5초 남는다. 큰 장판에 맞았으면 1초 만에 사라진다 (플레이테스트)
            Vector3 face = PlayerFlat - bigPos;
            ShowHand(bigPos + Vector3.up * 2f, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward),
                     new Vector3(2.5f, 4f, 1f), HandPose.Rise);
            handGroggyUntil = -1f;
            state = State.Rise;
            timer = bigHit ? riseTimeWhenHit : riseTime;
        }

        // ================= 손·분신이 맞았을 때 =================

        /// <summary>손·분신(GhostPart)이 맞은 공격. 손에 준 피해는 본체 HP로 넘긴다.</summary>
        public void OnPartHit(GhostPart part, DamageInfo info, int amount)
        {
            if (IsDead) return;

            if (part.isClone)
            {
                // 분신을 패링하면 폭발해 플레이어가 피해를 받는다 (B13)
                if (info.kind == HitKind.Parry) ExplodeClone(part);
                return;
            }

            float mul = HandGroggy ? handGroggyDamageTaken : state == State.Rise ? riseDamageTaken : 1f;

            if (state == State.HandDash && info.kind == HitKind.Parry)
            {
                // 손을 패링하면 땅에 떨어져 그로기
                state = State.HandDown;
                handDownUntil = Time.time + handGroggy;
                // 땅에 떨어져 납작하게 엎어진다
                hand.transform.position = handPos + Vector3.up * 0.75f;
                SetHandBox(new Vector3(handLaneWidth, 1.5f, handLength));
                PoseHandVisual(HandPose.Down);
            }
            else if (state == State.Rise && info.kind == HitKind.Strike && handGroggyUntil <= 0f)
            {
                handGroggyUntil = Time.time + handGroggy;   // 일격을 맞히면 6초 그로기, 피해 감소 없음
            }

            int forwarded = Mathf.FloorToInt(amount * mul);
            if (forwarded > 0)
                TakeDamage(new DamageInfo { amount = forwarded, kind = HitKind.Normal, sourcePosition = Player != null ? Player.position : transform.position });
        }

        // ================= 3단계: 본체 =================

        protected override void OnPhaseChanged(int phase)
        {
            CleanupAll(false);
            SetHidden(false);
            BossVfx.AttachGhostMist(transform);
            Vector3 p = PlayerFlat;
            Vector3 away = p.sqrMagnitude > 1f ? -p.normalized : Vector3.forward;
            TeleportTo(away * 12f + Vector3.up * transform.localScale.y);
            FaceTarget(Player != null ? Player.position : Vector3.zero);
            StrikeFollowAnim(1, appearAnimTime);   // 등장: 몸을 웅크렸다 두 팔을 들며 포효하는 동작(zombie_roar)
            state = State.Roam;
            timer = roamTime;
        }

        protected override void OnAttackCancelled()
        {
            // 그로기·페이즈 전환: 하던 공격을 정리한다
            SetController(true);
            ChargeAnimEnd();
            ReleaseClones();
            pc?.Unroot();
            if (Phase >= 2)
            {
                state = State.Roam;
                timer = roamTime;
            }
        }

        protected override void OnDamaged(in DamageInfo info)
        {
            int phaseBefore = Phase;
            base.OnDamaged(info);
            if (Phase != phaseBefore || info.kind != HitKind.Parry) return;

            if (state == State.Dashing && dashIndex == 3)
            {
                EnterPatternGroggy(dashGroggy);   // 패링 가능한 마지막 돌진을 패링
            }
            else if (state == State.Clone && dasher == transform)
            {
                EnterPatternGroggy(cloneGroggy);  // 분신 패턴 중 본체를 패링: 즉시 패턴 종료(OnAttackCancelled에서 분신 정리)
            }
        }

        void UpdateRoam(float dt)
        {
            FaceTarget(Player.position);
            float d = FlatDistanceTo(Player.position);
            if (Now >= strafeFlipAt)
            {
                strafeDir = -strafeDir;
                strafeFlipAt = Now + 2f;
            }
            Vector3 move;
            if (d < keepAway) move = (-transform.forward + transform.right * (strafeDir * 0.6f)).normalized * moveSpeed;
            else if (d > 14f) move = transform.forward * (moveSpeed * 0.5f);
            else move = transform.right * (strafeDir * moveSpeed * 0.5f);
            Drift(move * dt);

            timer -= dt;
            if (timer > 0f) return;
            if (nextIsClone) StartClone();
            else { dashIndex = 0; BeginDashTele(); }
            nextIsClone = !nextIsClone;
        }

        void BeginDashTele()
        {
            bool fast = dashIndex == 3;
            // 패링 불가 돌진은 몸이 살짝 붉게, 패링 가능한 마지막 돌진은 몸 색 없음(05 12.9)
            BeginTelegraph(fast ? fastTelegraph : dashTelegraph, fast ? AttackKind.Parryable : AttackKind.Unparryable);
            state = State.DashTele;
        }

        void UpdateDashTele(float dt)
        {
            if (TelegraphRemaining > 0.2f) FaceTarget(Player.position);   // 끝나기 0.2초 전에 방향 고정
            if (!TickTelegraph(dt)) return;

            dashDir = transform.forward;
            dashLeft = FlatDistanceTo(Player.position) + dashOvershoot;
            hitDone = false;
            FlashAttack();
            ChargeAnimStart();      // 두 손을 앞으로 뻗고 날아드는 자세
            SetController(false);   // 유령이라 벽·기둥·플레이어를 통과한다 (아레나 밖으로는 나가지 않음)
            state = State.Dashing;
        }

        void UpdateDashing(float dt)
        {
            bool fast = dashIndex == 3;
            float step = (fast ? fastSpeed : dashSpeed) * dt;
            Drift(dashDir * step);
            dashLeft -= step;

            if (!hitDone && CloseTo(transform, dashHitRadius * transform.localScale.x))
            {
                hitDone = true;
                health.TakeDamage(new DamageInfo
                {
                    amount = Dmg(fast ? fastDamageMultiplier : dashDamageMultiplier),
                    kind = HitKind.Normal,
                    sourcePosition = transform.position,
                    knockbackDistance = dashKnockback,
                    attacker = this,
                    unparryable = !fast,
                    heavy = true,
                });
                if (state != State.Dashing) return;   // 패링되어 그로기
            }

            Vector3 flat = new Vector3(transform.position.x, 0f, transform.position.z);
            if (dashLeft > 0f && flat.magnitude < arenaRadius) return;

            SetController(true);
            ChargeAnimEnd();
            dashIndex++;
            if (dashIndex < 4) { state = State.DashGap; timer = 0.35f; }
            else { state = State.Roam; timer = roamTime; }
        }

        // ---- 분신 ----

        void StartClone()
        {
            pc?.Root(60f);   // 패턴 동안 속박 (패턴이 끝나면 푼다)
            Vector3 center = PlayerFlat;
            float start = Random.Range(0f, 360f);
            int total = cloneCount + 1;
            var spots = new Vector3[total];
            for (int i = 0; i < total; i++)
            {
                float a = (start + 360f * i / total) * Mathf.Deg2Rad;
                Vector3 s = center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * cloneRadius;
                if (s.magnitude > arenaRadius) s = s.normalized * arenaRadius;
                spots[i] = s;
            }

            ReleaseClones();
            for (int i = 0; i < cloneCount; i++) clones.Add(MakeClone(spots[i]));
            TeleportTo(spots[cloneCount] + Vector3.up * transform.localScale.y);
            FaceTarget(Player.position);

            cloneOrder.Clear();
            for (int i = 0; i < total; i++) cloneOrder.Add(i);   // cloneCount번째 = 본체
            for (int i = cloneOrder.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cloneOrder[i], cloneOrder[j]) = (cloneOrder[j], cloneOrder[i]);
            }
            // 첫 돌진은 반드시 분신이 한다 (플레이테스트): 본체가 첫 순서면 뒤의 아무 분신과 바꾼다
            if (cloneOrder[0] == cloneCount && cloneOrder.Count > 1)
            {
                int j = Random.Range(1, cloneOrder.Count);
                (cloneOrder[0], cloneOrder[j]) = (cloneOrder[j], cloneOrder[0]);
            }
            cloneTurn = 0;
            state = State.Clone;
            BeginCloneTele();
        }

        void BeginCloneTele()
        {
            int who = cloneOrder[cloneTurn];
            if (who == cloneCount) { dasher = transform; BeginTelegraph(cloneTelegraph); }
            else
            {
                GhostPart c = clones[who];
                if (c == null) { NextCloneTurn(); return; }   // 이미 폭발한 분신
                dasher = c.transform;
                c.Warn(cloneTelegraph);
            }
            cloneStep = CloneStep.Tele;
            timer = cloneTelegraph;
        }

        void UpdateClone(float dt)
        {
            if (dasher == null) { NextCloneTurn(); return; }
            switch (cloneStep)
            {
                case CloneStep.Tele:
                    FaceFlat(dasher, Player.position);
                    if (dasher == transform) TickTelegraph(dt);
                    timer -= dt;
                    if (timer > 0f) return;
                    dashDir = FlatDir(dasher.position, Player.position);
                    dashLeft = FlatDistance(dasher.position, Player.position) + dashOvershoot;
                    hitDone = false;
                    if (dasher == transform) { FlashAttack(); ChargeAnimStart(); SetController(false); }
                    else dasher.GetComponent<GhostPart>()?.DashAnim(true);
                    cloneStep = CloneStep.Dash;
                    break;

                case CloneStep.Dash:
                    float step = cloneSpeed * dt;
                    if (dasher == transform) Drift(dashDir * step);
                    else dasher.position += dashDir * step;
                    dashLeft -= step;

                    if (!hitDone && CloseTo(dasher, dashHitRadius * dasher.localScale.x))
                    {
                        hitDone = true;
                        if (dasher == transform)
                        {
                            health.TakeDamage(new DamageInfo
                            {
                                amount = Dmg(cloneBodyDamageMultiplier),
                                kind = HitKind.Normal,
                                sourcePosition = transform.position,
                                knockbackDistance = 2.5f,
                                attacker = this,
                                heavy = true,
                            });
                            if (state != State.Clone) return;   // 본체를 패링했다
                        }
                        else if (parry != null && parry.IsActive)
                        {
                            // 분신 돌진은 피해가 없다. 패링하면 분신이 폭발한다(함정)
                            GhostPart c = dasher.GetComponent<GhostPart>();
                            parry.TryParry(new DamageInfo { amount = 0, sourcePosition = dasher.position, attacker = c });
                            if (dasher == null || !dasher.gameObject.activeSelf) { NextCloneTurn(); return; }
                        }
                    }

                    Vector3 flat = new Vector3(dasher.position.x, 0f, dasher.position.z);
                    if (dashLeft > 0f && flat.magnitude < arenaRadius) return;
                    if (dasher == transform) { SetController(true); ChargeAnimEnd(); }
                    else dasher.GetComponent<GhostPart>()?.DashAnim(false);
                    cloneStep = CloneStep.Gap;
                    timer = cloneGap;
                    break;

                case CloneStep.Gap:
                    timer -= dt;
                    if (timer <= 0f) NextCloneTurn();
                    break;
            }
        }

        void NextCloneTurn()
        {
            cloneTurn++;
            if (cloneTurn < cloneOrder.Count) { BeginCloneTele(); return; }
            // 모두 돌진했다: 패턴 종료
            ReleaseClones();
            pc?.Unroot();
            SetController(true);
            state = State.Roam;
            timer = roamTime;
        }

        void ExplodeClone(GhostPart c)
        {
            if (c == null || !c.gameObject.activeSelf) return;
            FlashAttack();
            health?.TakeDamage(new DamageInfo
            {
                amount = Dmg(cloneExplodeMultiplier),
                kind = HitKind.Normal,
                sourcePosition = c.transform.position,
                knockbackDistance = 1.5f,
                unparryable = true,
                undodgeable = true,
            });
            int i = clones.IndexOf(c);
            if (i >= 0) clones[i] = null;
            Vector3 cp = c.transform.position;
            BossVfx.SpawnSpectralBurst(new Vector3(cp.x, 0f, cp.z), 2.5f);   // 분신 자폭
            c.gameObject.SetActive(false);
            Destroy(c.gameObject);
        }

        GhostPart MakeClone(Vector3 ground)
        {
            if (clonePrefab != null)
            {
                // 본체와 같은 3D 모델(밝은 반투명 재질). 판정은 거리로 하므로 CharacterController는 꺼서 플레이어를 막지 않게 한다
                Vector3 scale = transform.localScale * 1.15f;
                var c = Instantiate(clonePrefab, ground + Vector3.up * scale.y, Quaternion.LookRotation(FlatDir(ground, PlayerFlat)));
                c.name = "GhostClone";
                c.transform.localScale = scale;
                var cc = c.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                c.owner = this;
                c.isClone = true;
                c.kind = EnemyKind.Boss;
                c.displayName = "분신";
                return c;
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "GhostClone";
            go.transform.localScale = transform.localScale * 1.15f;   // 본체보다 조금 크다
            go.transform.position = ground + Vector3.up * go.transform.localScale.y;
            go.GetComponent<Collider>().isTrigger = true;   // 지나가며 플레이어를 밀지 않는다
            if (cloneMaterial != null) go.GetComponent<Renderer>().sharedMaterial = cloneMaterial;
            var part = go.AddComponent<GhostPart>();
            part.owner = this;
            part.isClone = true;
            part.kind = EnemyKind.Boss;
            part.displayName = "분신";
            part.transform.rotation = Quaternion.LookRotation(FlatDir(ground, PlayerFlat));
            return part;
        }

        void ReleaseClones()
        {
            foreach (GhostPart c in clones)
                if (c != null) c.FadeOut(cloneFadeTime);   // 빠르게 투명해지다가 사라진다 (B13)
            clones.Clear();
            dasher = null;
        }

        // ================= 보조 =================

        void BuildFx()
        {
            fx = new GameObject("GhostFx").transform;
            windLane = MakeLane("WindLane", windWidth, WindArrowColor, out windLaneR);
            trackDisc = AoeZone.MakeDisc(fx, "TrackZone", 0.03f, trackRadius * 2f, markerMaterial, TrackColor);
            bigRing = AoeZone.MakeDisc(fx, "BigRing", 0.02f, bigRadius * 2f, markerMaterial, BigRingColor);
            bigFill = AoeZone.MakeDisc(fx, "BigFill", 0.03f, 0.05f, markerMaterial, BigFillColor);
            trackDisc.gameObject.SetActive(false);
            bigRing.gameObject.SetActive(false);
            bigFill.gameObject.SetActive(false);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "GhostHand";
            if (handMaterial != null) go.GetComponent<Renderer>().sharedMaterial = handMaterial;
            if (handVisualPrefab != null)
            {
                // 상자는 판정만 하고 3D 손을 보여 준다. GhostPart가 붙기 전에 자식으로 넣어야 맞을 때 번쩍임에 함께 들어간다
                go.GetComponent<Renderer>().enabled = false;
                handVisual = Instantiate(handVisualPrefab, go.transform, false).transform;
                handVisual.name = "Visual";
                Bounds b = new Bounds();
                bool any = false;
                foreach (Renderer r in handVisual.GetComponentsInChildren<Renderer>())
                {
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
                if (any) handMeshSize = b.size;
            }
            handBox = go.GetComponent<BoxCollider>();
            // 유령이라 플레이어가 손을 그대로 통과한다(플레이어 이동만 막지 않음, 검·검기 판정은 그대로 맞는다)
            var playerCol = Player != null ? Player.GetComponent<CharacterController>() : null;
            if (playerCol != null && handBox != null) Physics.IgnoreCollision(playerCol, handBox, true);
            hand = go.AddComponent<GhostPart>();
            BossVfx.AttachGhostMist(go.transform, 1.5f);   // 유령 손이 지나간 자리에 안개가 남는다
            hand.owner = this;
            hand.kind = EnemyKind.Boss;
            hand.displayName = "유령 손";
            go.SetActive(false);
        }

        /// <summary>
        /// 경로 표시: 반투명 직사각형(폭 × laneLength) + 진행 방향을 가리키는 화살표(V자) 여러 개.
        /// 묶음(Transform)의 +z가 진행 방향이다.
        /// </summary>
        Transform MakeLane(string name, float width, Color arrowColor, out Renderer area)
        {
            var root = new GameObject(name).transform;
            root.SetParent(fx, false);

            Transform box = MakeFlat(root, "Area", Color.white);
            box.localScale = new Vector3(width, 0.02f, laneLength);
            area = box.GetComponent<Renderer>();

            // 화살표: 길이 방향으로 고르게, 팔 길이는 폭에 비례
            float arm = Mathf.Clamp(width * 0.3f, 1.5f, 4f);
            const float halfAngle = 40f;
            float s = Mathf.Sin(halfAngle * Mathf.Deg2Rad), c = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            float spacing = laneLength / LaneArrowCount;
            for (int i = 0; i < LaneArrowCount; i++)
            {
                float z = -laneLength * 0.5f + spacing * (i + 0.5f) + arm * c * 0.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform a = MakeFlat(root, "Arrow", arrowColor);
                    a.localScale = new Vector3(0.45f, 0.03f, arm);
                    a.localPosition = new Vector3(side * s * arm * 0.5f, 0.01f, z - c * arm * 0.5f);
                    a.localRotation = Quaternion.Euler(0f, -side * halfAngle, 0f);
                }
            }
            root.gameObject.SetActive(false);
            return root;
        }

        Transform MakeFlat(Transform parent, string name, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            if (markerMaterial != null) r.sharedMaterial = markerMaterial;
            SetColor(r, color);
            return go.transform;
        }

        void PlaceLane(Transform lane, Renderer r, Vector3 mid, Vector3 dir, float width, Color color)
        {
            lane.gameObject.SetActive(true);
            lane.position = mid + Vector3.up * 0.04f;
            lane.rotation = Quaternion.LookRotation(dir);
            SetColor(r, color);
        }

        void ShowHand(Vector3 pos, Quaternion rot, Vector3 size, HandPose pose)
        {
            hand.transform.SetPositionAndRotation(pos, rot);
            SetHandBox(size);
            PoseHandVisual(pose);
            hand.StopWarn();
            hand.gameObject.SetActive(true);
        }

        /// <summary>
        /// 손 판정 상자 크기. 3D 외형이 있으면 손의 배율은 1로 두고 BoxCollider 크기만 바꾼다
        /// (비균등 배율 아래에서 외형을 비스듬히 돌리면 찌그러지므로). 외형이 없으면 예전처럼 상자 자체를 늘린다.
        /// </summary>
        void SetHandBox(Vector3 size)
        {
            handBoxSize = size;
            if (handVisual != null && handBox != null)
            {
                hand.transform.localScale = Vector3.one;
                handBox.size = size;
                handBox.center = Vector3.zero;
            }
            else hand.transform.localScale = size;
        }

        /// <summary>
        /// 손 3D 외형을 판정 상자에 맞춘다(외형 배율은 균등이라 손 모양 비율이 그대로다).
        /// 돌진: 손가락이 진행 방향(+Z)이고 손을 handDashPitch(45°)만큼 들어 올린 모습, 손끝을 상자 앞끝에 맞춘다.
        /// 떨어짐: 손바닥을 땅에 대고 납작하게 엎드림. 솟은 손: 손가락이 위, 손바닥이 플레이어 쪽, 높이 riseVisualHeight, 0.4 m를 땅에 묻는다.
        /// 아래끝은 상자 바닥(땅)에 맞춘다.
        /// </summary>
        void PoseHandVisual(HandPose pose)
        {
            if (handVisual == null) return;
            Vector3 m = handMeshSize;
            float k, pitch, sink = 0f;
            bool alignFront = true;
            switch (pose)
            {
                case HandPose.Rise:
                    k = riseVisualHeight / Mathf.Max(0.01f, m.z);
                    pitch = 90f;   // X축 -90°: 손가락(+Z) → 위, 손바닥(아래) → +Z(플레이어 쪽)
                    sink = 0.4f;
                    alignFront = false;
                    break;
                case HandPose.Down:
                    k = handLength * 0.95f / Mathf.Max(0.01f, m.z);
                    pitch = 0f;
                    break;
                default:
                    k = handLength / Mathf.Max(0.01f, m.z);
                    pitch = handDashPitch;
                    break;
            }
            float c = Mathf.Abs(Mathf.Cos(pitch * Mathf.Deg2Rad)), s = Mathf.Abs(Mathf.Sin(pitch * Mathf.Deg2Rad));
            float halfH = 0.5f * k * (c * m.y + s * m.z);   // 돌린 외형의 위아래 반높이
            float halfL = 0.5f * k * (c * m.z + s * m.y);   // 돌린 외형의 앞뒤 반길이
            handVisual.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
            handVisual.localScale = Vector3.one * k;
            float z = alignFront ? handBoxSize.z * 0.5f - halfL : 0f;
            handVisual.localPosition = new Vector3(0f, -handBoxSize.y * 0.5f + halfH - sink, z);
        }

        void HideHand()
        {
            if (hand != null) hand.gameObject.SetActive(false);
        }

        void CleanupAll(bool destroy)
        {
            pc?.Unroot();
            ReleaseClones();
            HideHand();
            if (fx != null)
            {
                windLane.gameObject.SetActive(false);
                trackDisc.gameObject.SetActive(false);
                bigRing.gameObject.SetActive(false);
                bigFill.gameObject.SetActive(false);
            }
            if (!destroy) return;
            if (fx != null) Destroy(fx.gameObject);
            if (hand != null) Destroy(hand.gameObject);
        }

        void OnDestroy()
        {
            if (fx != null) Destroy(fx.gameObject);
            if (hand != null) Destroy(hand.gameObject);
        }

        /// <summary>
        /// 유령 이동(플레이테스트 2026-12-09: 외벽·기둥에 끼임). CharacterController.Move를 쓰지 않고 위치를 직접 옮겨
        /// 벽과 기둥을 통과하고, 활동 범위는 아레나 중심 arenaRadius 안으로 묶는다. 컨트롤러는 맞는 판정용으로만 남는다.
        /// </summary>
        void Drift(Vector3 delta)
        {
            Vector3 p = transform.position + delta;
            Vector3 flat = new Vector3(p.x, 0f, p.z);
            if (flat.magnitude > arenaRadius)
            {
                flat = flat.normalized * arenaRadius;
                p = new Vector3(flat.x, p.y, flat.z);
            }
            transform.position = p;
        }

        void SetController(bool on)
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null && !IsDead && !Hidden) cc.enabled = on;
        }

        static void SetColor(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        int Dmg(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul));

        Vector3 PlayerFlat => new Vector3(Player.position.x, 0f, Player.position.z);

        bool CloseTo(Transform t, float radius)
        {
            Vector3 p = Player.position;
            return FlatDistance(p, t.position) <= radius && Mathf.Abs(p.y - (t.position.y - t.localScale.y)) < 2.5f;
        }

        static Vector3 RandomFlatDir()
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>점 p를 지나는 dir 방향 직선 위에서 아레나 중심에 가장 가까운 점 (경로의 가운데)</summary>
        static Vector3 LaneMid(Vector3 p, Vector3 dir)
        {
            p.y = 0f;
            return p + dir * Vector3.Dot(-p, dir);
        }

        static float Lateral(Vector3 p, Vector3 mid, Vector3 dir)
        {
            Vector3 v = p - mid;
            v.y = 0f;
            return (v - dir * Vector3.Dot(v, dir)).magnitude;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        static Vector3 FlatDir(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0f;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }

        static void FaceFlat(Transform t, Vector3 target)
        {
            Vector3 d = target - t.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d);
        }
    }
}
