using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    public enum HitVfxStyle
    {
        Normal,     // 일반 1·2타 타격 (은백색 스파크)
        Heavy,      // 3타·공중 강타 (황금 스파크 + 십자 섬광)
        Strike,     // 일격 (강렬한 황금/청백 충격파 + 다수 스파크)
        Shielded,   // 방패병 정면 막힘 (둔탁한 청회색 튕김)
        Execution,  // 처형 발동 (붉은+황금 강렬한 마무리 섬광)
    }

    /// <summary>
    /// 플레이어 전투·특수 능력 이펙트 팩토리 (M6 이펙트 1단계).
    /// 선명한 스타일라이즈드 판타지 톤이며, AttackPalette(적 예고 빨강/보라/노랑)를 가리지 않도록
    /// 은청·하늘·황금·백금 계열을 중심으로 구성한다.
    /// </summary>
    public static class CombatVfx
    {
        static readonly List<GameObject> Active = new List<GameObject>();

        // 스타일라이즈드 플레이어 팔레트
        public static readonly Color SteelCyan = new Color(0.72f, 0.93f, 1.00f, 1f);
        public static readonly Color ParryCyan = new Color(0.50f, 0.92f, 1.00f, 1f);
        public static readonly Color StrikeGold = new Color(1.00f, 0.84f, 0.34f, 1f);
        public static readonly Color FrenzyRed = new Color(1.00f, 0.32f, 0.18f, 1f);
        public static readonly Color SlowBlue = new Color(0.45f, 0.72f, 1.00f, 1f);
        public static readonly Color LifestealRed = new Color(0.95f, 0.20f, 0.32f, 1f);

        /// <summary>씬 전환·재시작 시 남아 있는 일회성 이펙트를 모두 정리한다 (FloorRunner가 호출).</summary>
        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Object.Destroy(Active[i]);
            Active.Clear();
            EnemyVfx.DestroyAll();
            BossVfx.DestroyAll();
        }

        static GameObject CreateRoot(string name, Vector3 pos, Quaternion rot, float life)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(pos, rot);
            var auto = go.AddComponent<VfxAutoDestroy>();
            auto.Init(life);
            Active.Add(go);
            return go;
        }

        static void Untrack(GameObject go) => Active.Remove(go);

        /// <summary>적 타격 시 불꽃·스파크 이펙트.</summary>
        public static void SpawnHitSpark(Vector3 pos, Vector3 incomingDir, HitVfxStyle style)
        {
            Vector3 backDir = incomingDir.sqrMagnitude > 0.0001f ? -incomingDir.normalized : Vector3.up;
            Quaternion rot = Quaternion.LookRotation(backDir);
            var root = CreateRoot("Vfx_Hit_" + style, pos, rot, 0.65f);

            Color coreColor, sparkColor;
            int count;
            float speedMin, speedMax, sizeScale, ringSize;

            switch (style)
            {
                case HitVfxStyle.Heavy:
                    coreColor = Color.white;
                    sparkColor = StrikeGold;
                    count = 16; speedMin = 4.5f; speedMax = 9.5f; sizeScale = 1.25f; ringSize = 1.05f;
                    break;
                case HitVfxStyle.Strike:
                    coreColor = Color.white;
                    sparkColor = StrikeGold;
                    count = 26; speedMin = 6.0f; speedMax = 13.0f; sizeScale = 1.65f; ringSize = 1.8f;
                    break;
                case HitVfxStyle.Shielded:
                    coreColor = new Color(0.8f, 0.88f, 0.95f, 0.9f);
                    sparkColor = new Color(0.62f, 0.72f, 0.82f, 1f);
                    count = 10; speedMin = 2.5f; speedMax = 5.5f; sizeScale = 0.8f; ringSize = 0.7f;
                    break;
                case HitVfxStyle.Execution:
                    coreColor = StrikeGold;
                    sparkColor = FrenzyRed;
                    count = 28; speedMin = 5.5f; speedMax = 12.5f; sizeScale = 1.7f; ringSize = 1.9f;
                    break;
                default: // Normal
                    coreColor = Color.white;
                    sparkColor = SteelCyan;
                    count = 11; speedMin = 3.5f; speedMax = 7.5f; sizeScale = 1.0f; ringSize = 0.75f;
                    break;
            }

            // 1. 중심 섬광 (짧고 선명하게 번쩍임)
            AddSingleFlash(root.transform, coreColor, sparkColor, 0.55f * sizeScale, 0.14f, VfxAssets.SparkAdditive);

            // 2. 사방으로 튀는 스파크 입자
            AddBurstSparks(root.transform, sparkColor, count, speedMin, speedMax, 0.10f * sizeScale, 0.22f * sizeScale, 0.22f, 0.36f, 50f);

            // 3. 강타·일격·처형·방패 막힘은 짧은 충격파 링 추가
            if (style != HitVfxStyle.Normal)
                AddExpandingRing(root.transform, sparkColor, 0.15f, ringSize, 0.20f, false);
        }

        /// <summary>패링 성공 시 검 앞 금속 섬광 + 충격파 링 + 청백/황금 스파크 (임시 "패링!" 문구 대체).</summary>
        public static void SpawnParryFlash(Vector3 pos, Vector3 forward, bool isCounterLv3)
        {
            Quaternion rot = forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward) : Quaternion.identity;
            var root = CreateRoot("Vfx_ParryFlash", pos, rot, 0.75f);

            Color mainCol = isCounterLv3 ? StrikeGold : ParryCyan;
            Color subCol = isCounterLv3 ? ParryCyan : Color.white;

            // 밝은 별빛 섬광
            AddSingleFlash(root.transform, Color.white, mainCol, 1.35f, 0.20f, VfxAssets.SparkAdditive);
            // 빠르게 퍼지는 이중 링
            AddExpandingRing(root.transform, mainCol, 0.12f, 1.55f, 0.22f, false);
            AddExpandingRing(root.transform, subCol, 0.08f, 1.05f, 0.16f, false);
            // 금속 불꽃 스파크 (전방·측면 방사)
            AddBurstSparks(root.transform, mainCol, 24, 4.0f, 10.5f, 0.08f, 0.18f, 0.24f, 0.42f, 85f);
        }

        /// <summary>일격 발동 시 화면 앞을 수직으로 가르는 강력한 황금 검광 아크 + 전방 스파크.</summary>
        public static void SpawnStrikeSlash(Vector3 origin, Quaternion camRot, float range)
        {
            var root = CreateRoot("Vfx_StrikeSlash", origin, camRot, 0.55f);

            // 수직으로 세운 대형 초승달 검광 (로컬 Z로 90도 회전해 수직 슬래시)
            var arc = new GameObject("StrikeArc");
            arc.transform.SetParent(root.transform, false);
            arc.transform.localPosition = new Vector3(0f, -0.05f, 1.05f);
            arc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var mf = arc.AddComponent<MeshFilter>();
            mf.sharedMesh = VfxAssets.CrescentMesh;
            var mr = arc.AddComponent<MeshRenderer>();
            mr.sharedMaterial = VfxAssets.SlashMeshAdditive;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var anim = arc.AddComponent<VfxSlashArcAnim>();
            float arcWidth = Mathf.Clamp(range * 0.72f, 2.2f, 4.2f);
            anim.Init(StrikeGold, new Vector3(arcWidth, 1f, 2.2f), new Vector3(arcWidth * 1.25f, 1f, 3.0f), 0.26f, 4.5f);

            // 전방으로 퍼지는 황금 스파크
            AddBurstSparks(root.transform, StrikeGold, 22, 6.0f, 14.0f, 0.10f, 0.24f, 0.22f, 0.38f, 32f);
            AddSingleFlash(root.transform, Color.white, StrikeGold, 1.4f, 0.18f, VfxAssets.SparkAdditive);
        }

        /// <summary>저스트 회피 성공 시 플레이어 주위 청백 잔상 링 + 스파크.</summary>
        public static void SpawnJustDodgeBurst(Vector3 pos)
        {
            var root = CreateRoot("Vfx_JustDodge", pos, Quaternion.identity, 0.6f);
            AddExpandingRing(root.transform, ParryCyan, 0.4f, 2.6f, 0.26f, true);
            AddBurstSparks(root.transform, ParryCyan, 16, 3.0f, 7.0f, 0.08f, 0.16f, 0.20f, 0.34f, 90f);
        }

        /// <summary>2단 점프 시 발밑 바람·빛 고리.</summary>
        public static void SpawnDoubleJumpRing(Vector3 feetPos)
        {
            var root = CreateRoot("Vfx_DoubleJump", feetPos + Vector3.up * 0.08f, Quaternion.identity, 0.5f);
            AddExpandingRing(root.transform, SteelCyan, 0.35f, 2.1f, 0.28f, true);
            AddBurstSparks(root.transform, SteelCyan, 10, 2.0f, 4.5f, 0.07f, 0.13f, 0.18f, 0.28f, 80f);
        }

        /// <summary>폭주 발동 순간 붉은 오라 폭발.</summary>
        public static void SpawnFrenzyBurst(Vector3 pos)
        {
            var root = CreateRoot("Vfx_FrenzyBurst", pos, Quaternion.identity, 0.7f);
            AddExpandingRing(root.transform, FrenzyRed, 0.5f, 3.8f, 0.32f, true);
            AddBurstSparks(root.transform, FrenzyRed, 22, 3.5f, 8.5f, 0.10f, 0.22f, 0.28f, 0.48f, 90f);
        }

        /// <summary>시간 감속 발동 순간 푸른 시공간 파동 링.</summary>
        public static void SpawnTimeSlowBurst(Vector3 pos)
        {
            var root = CreateRoot("Vfx_TimeSlowBurst", pos, Quaternion.identity, 0.8f);
            AddExpandingRing(root.transform, SlowBlue, 0.4f, 6.5f, 0.40f, true);
            AddExpandingRing(root.transform, Color.white, 0.2f, 3.8f, 0.26f, true);
        }

        /// <summary>흡혈 회복 시 적 위치에서 플레이어 쪽으로 날아드는 붉은 빛 입자.</summary>
        public static void SpawnLifestealOrbs(Vector3 fromPos, Transform playerTarget)
        {
            if (playerTarget == null) return;
            var root = CreateRoot("Vfx_Lifesteal", fromPos, Quaternion.identity, 0.6f);
            var homing = root.AddComponent<VfxHomingOrbs>();
            homing.Init(playerTarget, LifestealRed, 5, 0.42f);
        }

        /// <summary>검기 적중/벽 소멸 시 짧은 청백 스파크.</summary>
        public static void SpawnWaveImpact(Vector3 pos, Vector3 normal)
        {
            Quaternion rot = normal.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(normal) : Quaternion.identity;
            var root = CreateRoot("Vfx_WaveImpact", pos, rot, 0.45f);
            AddSingleFlash(root.transform, Color.white, SteelCyan, 0.7f, 0.12f, VfxAssets.GlowAdditive);
            AddBurstSparks(root.transform, SteelCyan, 10, 3.0f, 7.0f, 0.07f, 0.15f, 0.16f, 0.28f, 65f);
        }

        // ── 내부 파티클 빌더 ──────────────────────────────────────────

        static void AddSingleFlash(Transform parent, Color startCol, Color endCol, float size, float duration, Material mat)
        {
            var go = new GameObject("Flash");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = duration;
            main.startLifetime = duration;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startRotation = Random.Range(0f, Mathf.PI * 2f);
            main.startColor = startCol;
            main.maxParticles = 2;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var shape = ps.shape;
            shape.enabled = false;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 0.5f), new GradientColorKey(endCol, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.25f, 1.15f), new Keyframe(1f, 0.1f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps.Play();
        }

        static void AddBurstSparks(Transform parent, Color color, int count, float speedMin, float speedMax,
            float sizeMin, float sizeMax, float lifeMin, float lifeMax, float coneAngle)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifeMax;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = color;
            main.gravityModifier = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 4;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = 0.04f;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.dampen = 0.18f;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.25f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0.15f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f;
            r.lengthScale = 1.4f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps.Play();
        }

        static void AddExpandingRing(Transform parent, Color color, float startSize, float endSize, float duration, bool horizontal)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = duration;
            main.startLifetime = duration;
            main.startSpeed = 0f;
            main.startSize = endSize;
            main.startColor = color;
            main.maxParticles = 2;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var shape = ps.shape;
            shape.enabled = false;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            float startRatio = endSize > 0.001f ? Mathf.Clamp01(startSize / endSize) : 0.1f;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, startRatio, 0f, 3f), new Keyframe(1f, 1f, 0f, 0f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.35f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.RingAdditive;
            r.renderMode = horizontal ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps.Play();
        }

        // ── 내부 보조 컴포넌트 ────────────────────────────────────────

        sealed class VfxAutoDestroy : MonoBehaviour
        {
            float dieAt;
            public void Init(float life) => dieAt = Time.time + life;
            void Update() { if (Time.time >= dieAt) Destroy(gameObject); }
            void OnDestroy() => Untrack(gameObject);
        }

        sealed class VfxSlashArcAnim : MonoBehaviour
        {
            Vector3 startScale, endScale;
            Color color;
            float duration, elapsed, forwardSpeed;
            MaterialPropertyBlock mpb;
            Renderer rend;

            public void Init(Color c, Vector3 s0, Vector3 s1, float dur, float speed)
            {
                color = c; startScale = s0; endScale = s1; duration = dur; forwardSpeed = speed;
                rend = GetComponent<Renderer>();
                mpb = new MaterialPropertyBlock();
                transform.localScale = startScale;
                ApplyAlpha(1f);
            }

            void Update()
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);
                transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                transform.localPosition += Vector3.forward * (forwardSpeed * (1f - ease * 0.7f) * Time.deltaTime);
                ApplyAlpha(1f - t * t);
                if (t >= 1f) Destroy(gameObject);
            }

            void ApplyAlpha(float a)
            {
                if (rend == null) return;
                Color c = new Color(color.r, color.g, color.b, a);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                rend.SetPropertyBlock(mpb);
            }
        }

        sealed class VfxHomingOrbs : MonoBehaviour
        {
            Transform target;
            float duration, elapsed;
            Transform[] orbs;
            Vector3[] startOffsets;

            public void Init(Transform t, Color color, int count, float dur)
            {
                target = t;
                duration = dur;
                orbs = new Transform[count];
                startOffsets = new Vector3[count];

                for (int i = 0; i < count; i++)
                {
                    var go = new GameObject("Orb");
                    go.transform.SetParent(transform, false);
                    Vector3 offset = Random.insideUnitSphere * 0.65f;
                    go.transform.localPosition = offset;
                    startOffsets[i] = offset;
                    orbs[i] = go.transform;

                    var ps = go.AddComponent<ParticleSystem>();
                    var main = ps.main;
                    main.loop = true;
                    main.startLifetime = 0.14f;
                    main.startSpeed = 0f;
                    main.startSize = 0.22f;
                    main.startColor = color;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.maxParticles = 16;

                    var em = ps.emission;
                    em.rateOverTime = 45f;

                    var sh = ps.shape;
                    sh.enabled = false;

                    var sz = ps.sizeOverLifetime;
                    sz.enabled = true;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));

                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    r.sharedMaterial = VfxAssets.GlowAdditive;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    ps.Play();
                }
            }

            void Update()
            {
                if (target == null) { Destroy(gameObject); return; }
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t;
                Vector3 dst = target.position + Vector3.up * 1.15f;

                for (int i = 0; i < orbs.Length; i++)
                {
                    if (orbs[i] == null) continue;
                    Vector3 p0 = transform.position + startOffsets[i];
                    // 살짝 호를 그리며 플레이어 가슴 높이로 빨려 들어감
                    Vector3 mid = (p0 + dst) * 0.5f + startOffsets[i] * 0.8f + Vector3.up * 0.4f;
                    Vector3 a = Vector3.Lerp(p0, mid, ease);
                    Vector3 b = Vector3.Lerp(mid, dst, ease);
                    orbs[i].position = Vector3.Lerp(a, b, ease);
                }
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
