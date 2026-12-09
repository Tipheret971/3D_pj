using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 1인칭 검(장갑 손 + 강철 장검, 05 12.8). 카메라 자식으로 붙어 화면 오른쪽 아래에 보이고,
    /// 판정과 상관없이 PlayerCombat·PlayerParry·PlayerStrike 상태를 보고 자세를 코드로 정한다.
    /// - 공격(1타 오른쪽 아래 → 왼쪽 위, 2타 왼쪽 아래 → 오른쪽 위 올려 베기, 3타 가운데 찌르기, 공중 공격은 같은 단계 동작):
    ///   판정 시작 직전까지 준비 자세로 당기고,
    ///   판정 시작 앞뒤로 빠르게 휘두른 뒤 끝 자세를 잠깐 유지한다. 다음 타는 끝 자세에서 바로 이어진다.
    /// - 패링 자세: 검을 눕혀 앞을 막는다. 성공하면 잠깐 튕겨 올린다.
    /// - 일격: 모으는 동안 화면 위로 검을 치켜들고 떨며, 내면 화면 가운데를 수직으로 내려벤다.
    /// - 그 밖: 기본 자세로 부드럽게 돌아가고, 걸을 때 살짝 흔들린다.
    /// 자세 값(위치 m, 회전 °)은 모두 임의 값이며 플레이로 맞춘다. 모델은 칼날이 로컬 +Y, 손잡이(쥔 곳)가 원점인 프리팹이다.
    /// </summary>
    public class SwordView : MonoBehaviour
    {
        [System.Serializable]
        public struct Pose
        {
            public Vector3 pos;
            public Vector3 euler;   // Quaternion.Euler(x, y, z): x가 +면 칼끝이 앞으로, y가 +면 오른쪽으로, z가 +면 왼쪽으로 기운다
            public Pose(float x, float y, float z, float rx, float ry, float rz) { pos = new Vector3(x, y, z); euler = new Vector3(rx, ry, rz); }
            public Quaternion Rot => Quaternion.Euler(euler);

            public static Pose Lerp(Pose a, Pose b, float t)
                => new Pose { pos = Vector3.LerpUnclamped(a.pos, b.pos, t), euler = new Vector3(
                    Mathf.LerpAngle(a.euler.x, b.euler.x, t), Mathf.LerpAngle(a.euler.y, b.euler.y, t), Mathf.LerpAngle(a.euler.z, b.euler.z, t)) };
        }

        [Tooltip("손 + 검 프리팹(칼날 +Y, 쥔 곳이 원점). 씬 빌더가 넣는다")] public GameObject modelPrefab;
        [Tooltip("모델을 칼날 축(Y)으로 돌리는 각도. 손등이 화면 오른쪽 바깥을 보게 맞춘다")] public float modelTwist = 0f;

        [Header("자세 (카메라 기준, 임의 값)")]
        public Pose rest = new Pose(0.28f, -0.26f, 0.60f, 30f, -10f, 15f);
        // 사용자 그림(2026-12-09) 기준. 손 위치와 칼끝을 화면 픽셀로 잡고 역산했다.
        // 1타: 화면 오른쪽 아래(칼날은 오른쪽으로 거의 수평) → 왼쪽 위(칼날이 왼쪽 위를 향함)
        public Pose slash1Windup = new Pose(0.19f, -0.33f, 0.50f, 93f, 63f, 0f);
        public Pose slash1End = new Pose(-0.50f, 0.19f, 0.55f, 48f, -74f, 0f);
        // 2타: 1타의 좌우 반대. 왼쪽 아래(칼날은 왼쪽으로 수평) → 오른쪽 위
        public Pose slash2Windup = new Pose(-0.16f, -0.33f, 0.50f, 93f, -63f, 0f);
        public Pose slash2End = new Pose(0.52f, 0.19f, 0.55f, 48f, 74f, 0f);
        // 3타: 오른쪽 아래 화면 밖(허리)에 칼끝만 보이게 당겼다가 → 화면 가운데로 찌르기
        public Pose slash3Windup = new Pose(0.35f, -0.60f, 0.20f, 91f, 1f, 0f);
        public Pose slash3End = new Pose(0.17f, -0.20f, 0.60f, 60f, -10f, 0f);
        public Pose parryGuard = new Pose(0.10f, -0.12f, 0.50f, 15f, 0f, 78f);
        public Pose parrySuccess = new Pose(0.12f, -0.02f, 0.48f, -5f, 0f, 70f);
        public Pose strikeCharge = new Pose(0.00f, 0.36f, 0.50f, -10f, 0f, 0f);   // 화면 위 가운데에 손잡이만 보이게 치켜든다(칼날은 화면 밖 위)
        public Pose strikeRelease = new Pose(0.00f, -0.40f, 0.55f, 153f, 0f, 0f);   // 화면 가운데를 수직으로 내려베어 아래 가운데에서 멈춘다(칼끝은 화면 밖 아래)
        public Pose dashPose = new Pose(0.30f, -0.38f, 0.55f, 35f, -10f, 20f);

        [Header("움직임")]
        [Tooltip("휘두르기 시간(판정 시작 0.05초 전부터)")] public float swingTime = 0.13f;
        [Tooltip("기본·패링 자세로 돌아가는 빠르기(1/초)")] public float followRate = 14f;
        public float bobAmount = 0.012f;
        public float bobSpeed = 9f;

        PlayerCombat combat;
        PlayerParry parry;
        PlayerStrike strike;
        PlayerTriggers triggers;
        PlayerController controller;
        PlayerHealth health;
        Transform model;

        TrailRenderer slashTrail;
        ParticleSystem chargePs;
        ParticleSystem frenzyPs;
        Gradient trailNormalGrad, trailStrikeGrad, trailFrenzyGrad;

        Pose current;
        Pose swingStart;   // 이번 타를 시작할 때의 자세 (준비 동작은 여기서 출발)
        int lastStep;
        float bobPhase;
        Vector3 lastPlayerPos;

        void Start()
        {
            combat = GetComponentInParent<PlayerCombat>();
            parry = GetComponentInParent<PlayerParry>();
            strike = GetComponentInParent<PlayerStrike>();
            triggers = GetComponentInParent<PlayerTriggers>();
            controller = GetComponentInParent<PlayerController>();
            health = GetComponentInParent<PlayerHealth>();
            if (modelPrefab != null)
            {
                model = Instantiate(modelPrefab, transform).transform;
                model.localRotation = Quaternion.Euler(0f, modelTwist, 0f);
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // 1인칭 소품은 그림자를 드리우지 않는다
                SetupSwordVfx();
            }
            current = rest;
            Apply(current);
            if (controller != null) lastPlayerPos = controller.transform.position;
        }

        void SetupSwordVfx()
        {
            // 1. 칼날 궤적 (칼끝 근처에 부착, 휘두르는 순간에만 emitting)
            var trailGo = new GameObject("SlashTrail");
            trailGo.transform.SetParent(transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            slashTrail = trailGo.AddComponent<TrailRenderer>();
            slashTrail.time = 0.13f;
            slashTrail.minVertexDistance = 0.02f;
            slashTrail.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.24f), new Keyframe(0.45f, 0.14f), new Keyframe(1f, 0f));
            slashTrail.sharedMaterial = VfxAssets.TrailAdditive;
            slashTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            slashTrail.emitting = false;

            trailNormalGrad = MakeTrailGrad(Color.white, CombatVfx.SteelCyan);
            trailStrikeGrad = MakeTrailGrad(Color.white, CombatVfx.StrikeGold);
            trailFrenzyGrad = MakeTrailGrad(CombatVfx.StrikeGold, CombatVfx.FrenzyRed);
            slashTrail.colorGradient = trailNormalGrad;

            // 2. 일격 차징 기 모으기 파티클 (검 손잡이~중간으로 빨려 들어감)
            var chargeGo = new GameObject("StrikeChargeVfx");
            chargeGo.transform.SetParent(transform, false);
            chargeGo.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            chargePs = chargeGo.AddComponent<ParticleSystem>();
            var cm = chargePs.main;
            cm.playOnAwake = false;
            cm.loop = true;
            cm.startLifetime = 0.28f;
            cm.startSpeed = 0f;
            cm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            cm.startColor = CombatVfx.StrikeGold;
            cm.simulationSpace = ParticleSystemSimulationSpace.Local;
            cm.maxParticles = 40;

            var ce = chargePs.emission;
            ce.rateOverTime = 35f;

            var cs = chargePs.shape;
            cs.shapeType = ParticleSystemShapeType.Sphere;
            cs.radius = 0.55f;
            cs.radiusThickness = 0.35f;

            var cv = chargePs.velocityOverLifetime;
            cv.enabled = true;
            cv.radial = -2.0f;

            var cc = chargePs.colorOverLifetime;
            cc.enabled = true;
            var cGrad = new Gradient();
            cGrad.SetKeys(
                new[] { new GradientColorKey(CombatVfx.StrikeGold, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) });
            cc.color = cGrad;

            var cr = chargePs.GetComponent<ParticleSystemRenderer>();
            cr.sharedMaterial = VfxAssets.GlowAdditive;
            cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 3. 폭주 중 검날 붉은 불티 오라
            var frenzyGo = new GameObject("FrenzySwordVfx");
            frenzyGo.transform.SetParent(transform, false);
            frenzyGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            frenzyPs = frenzyGo.AddComponent<ParticleSystem>();
            var fm = frenzyPs.main;
            fm.playOnAwake = false;
            fm.loop = true;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.40f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            fm.startColor = CombatVfx.FrenzyRed;
            fm.simulationSpace = ParticleSystemSimulationSpace.World;
            fm.maxParticles = 32;

            var fe = frenzyPs.emission;
            fe.rateOverTime = 24f;

            var fs = frenzyPs.shape;
            fs.shapeType = ParticleSystemShapeType.Box;
            fs.scale = new Vector3(0.06f, 0.55f, 0.06f);

            var fc = frenzyPs.colorOverLifetime;
            fc.enabled = true;
            var fGrad = new Gradient();
            fGrad.SetKeys(
                new[] { new GradientColorKey(CombatVfx.StrikeGold, 0f), new GradientColorKey(CombatVfx.FrenzyRed, 0.5f), new GradientColorKey(CombatVfx.FrenzyRed, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fc.color = fGrad;

            var fr = frenzyPs.GetComponent<ParticleSystemRenderer>();
            fr.sharedMaterial = VfxAssets.GlowAdditive;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Gradient MakeTrailGrad(Color head, Color tail)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 0.35f), new GradientColorKey(tail, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.65f, 0.45f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        void UpdateSwordVfx(bool alive, int stepNo)
        {
            if (triggers == null) triggers = GetComponentInParent<PlayerTriggers>();
            bool frenzy = alive && triggers != null && triggers.FrenzyActive;
            bool charging = alive && strike != null && strike.IsCharging;
            bool releasing = alive && strike != null && strike.IsReleasing;

            if (slashTrail != null)
            {
                bool emit = false;
                if (alive && stepNo > 0 && combat != null)
                {
                    float swingAt = Mathf.Max(0.01f, combat.StepHitStart - 0.05f);
                    emit = combat.StepElapsed >= swingAt && combat.StepElapsed <= swingAt + swingTime + 0.04f;
                    slashTrail.colorGradient = frenzy ? trailFrenzyGrad : trailNormalGrad;
                }
                else if (releasing)
                {
                    emit = true;
                    slashTrail.colorGradient = trailStrikeGrad;
                }
                slashTrail.emitting = emit;
            }

            if (chargePs != null)
            {
                if (charging)
                {
                    float p = strike.ChargeProgress;
                    var em = chargePs.emission;
                    em.rateOverTime = Mathf.Lerp(20f, strike.HasSuperArmor ? 75f : 55f, p);
                    var cm = chargePs.main;
                    cm.startColor = p >= 1f ? Color.white : (strike.HasSuperArmor ? new Color(1f, 0.9f, 0.45f) : CombatVfx.StrikeGold);
                    if (!chargePs.isPlaying) chargePs.Play();
                }
                else if (chargePs.isPlaying)
                {
                    chargePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (frenzyPs != null)
            {
                if (frenzy && !frenzyPs.isPlaying) frenzyPs.Play();
                else if (!frenzy && frenzyPs.isPlaying) frenzyPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        void LateUpdate()
        {
            if (model == null) return;
            bool alive = health == null || !health.IsDead;
            model.gameObject.SetActive(alive);
            float dt = Time.deltaTime;

            int stepNo = combat != null ? combat.CurrentStepNumber : 0;
            UpdateSwordVfx(alive, stepNo);
            if (stepNo > 0)
            {
                if (stepNo != lastStep) swingStart = current;   // 새 타: 지금 자세에서 출발
                lastStep = stepNo;
                current = AttackPose(stepNo - 1, combat.StepElapsed, combat.StepHitStart, swingStart);
                Apply(current);
                return;
            }
            lastStep = 0;

            Pose target = rest;
            float rate = followRate;
            if (strike != null && strike.IsCharging)
            {
                target = strikeCharge;
                float p = strike.ChargeProgress;
                target.pos += Random.insideUnitSphere * (0.006f * p);   // 모을수록 떨린다
            }
            else if (strike != null && strike.IsReleasing) { target = strikeRelease; rate = 40f; }
            else if (parry != null && Time.time - parry.LastSuccessTime < 0.15f) { target = parrySuccess; rate = 40f; }
            else if (parry != null && parry.IsActive) { target = parryGuard; rate = 30f; }
            else if (controller != null && controller.IsDashing) target = dashPose;
            else target.pos += Bob(dt);

            current = Pose.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));
            Apply(current);
        }

        Vector3 Bob(float dt)
        {
            if (controller == null || dt <= 0f) return Vector3.zero;
            Vector3 v = (controller.transform.position - lastPlayerPos) / dt;
            lastPlayerPos = controller.transform.position;
            v.y = 0f;
            float k = controller.IsGrounded ? Mathf.Clamp01(v.magnitude / 6f) : 0f;
            bobPhase += dt * bobSpeed * k;
            return new Vector3(Mathf.Cos(bobPhase) * bobAmount, Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmount, 0f) * k;
        }

        void Apply(Pose p)
        {
            transform.localPosition = p.pos;
            transform.localRotation = p.Rot;
        }

        /// <summary>
        /// 공격 자세. elapsed·hitStart는 공격 속도가 반영된 단계 시간(초).
        /// 판정 시작 0.05초 전까지 준비 자세로, 그 뒤 swingTime 동안 끝 자세로 휘두르고 유지한다.
        /// </summary>
        public Pose AttackPose(int step, float elapsed, float hitStart, Pose from)
        {
            GetStepPoses(step, out Pose windup, out Pose end);
            float swingAt = Mathf.Max(0.01f, hitStart - 0.05f);
            if (elapsed < swingAt)
            {
                float t = elapsed / swingAt;
                return Pose.Lerp(from, windup, 1f - (1f - t) * (1f - t));   // 빠르게 당겼다가 멈춤
            }
            float s = Mathf.Clamp01((elapsed - swingAt) / swingTime);
            return Pose.Lerp(windup, end, 1f - Mathf.Pow(1f - s, 3f));      // 처음이 가장 빠른 휘두르기
        }

        public void GetStepPoses(int step, out Pose windup, out Pose end)
        {
            switch (step)
            {
                case 0: windup = slash1Windup; end = slash1End; break;
                case 1: windup = slash2Windup; end = slash2End; break;
                default: windup = slash3Windup; end = slash3End; break;
            }
        }
    }
}
