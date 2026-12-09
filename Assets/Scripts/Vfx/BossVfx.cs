using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 보스별 시그니처 이펙트 팩토리 (M6 이펙트 3단계).
    /// 옥상 장검 기사(갑옷 틈 영혼·차징 기 흡수·차징 종베기·맵 전체 회전베기·반격·도약),
    /// 대마법사(배리어 오라/파괴/맵 폭발/회복), 고스트(유령 안개·돌풍), 라이프코어(하늘 레이저·배리어)를 담당한다.
    /// CombatVfx.DestroyAll() 호출 시 함께 정리된다.
    /// </summary>
    public static class BossVfx
    {
        static readonly List<GameObject> Active = new List<GameObject>();

        public static readonly Color SoulViolet = new Color(0.62f, 0.25f, 1.00f, 1f);
        public static readonly Color SoulBright = new Color(0.86f, 0.52f, 1.00f, 1f);
        public static readonly Color GhostMist = new Color(0.68f, 0.86f, 0.96f, 0.55f);
        public static readonly Color HealGreen = new Color(0.35f, 0.95f, 0.65f, 1f);

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Object.Destroy(Active[i]);
            Active.Clear();
        }

        static GameObject CreateRoot(string name, Vector3 pos, Quaternion rot, float life)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(pos, rot);
            var auto = go.AddComponent<BossVfxAutoDestroy>();
            auto.Init(life);
            Active.Add(go);
            return go;
        }

        static void Untrack(GameObject go) => Active.Remove(go);

        // ================= 1. 옥상 최종 보스: 장검 기사 =================

        /// <summary>갑옷 틈에서 상시 일렁이는 보라 영혼 오라 (페이즈가 오를수록 강해짐).</summary>
        public static KnightSoulAuraFx AttachKnightSoulAura(Transform knight)
        {
            var go = new GameObject("Vfx_KnightSoulAura");
            go.transform.SetParent(knight, false);
            go.transform.localPosition = Vector3.up * 0.2f;
            var ctrl = go.AddComponent<KnightSoulAuraFx>();
            ctrl.Init();
            return ctrl;
        }

        /// <summary>차징(5초) 동안 주변에서 보라·백금 기가 빨려 들어가는 집중 이펙트.</summary>
        public static KnightChargeFx AttachKnightCharge(Transform knight)
        {
            var go = new GameObject("Vfx_KnightCharge");
            go.transform.SetParent(knight, false);
            go.transform.localPosition = Vector3.up * 0.4f;
            var ctrl = go.AddComponent<KnightChargeFx>();
            ctrl.Init();
            return ctrl;
        }

        /// <summary>일격으로 차징을 파훼했을 때 터지는 황금·청백 파훼 충격파.</summary>
        public static void SpawnChargeBreak(Vector3 center)
        {
            var root = CreateRoot("Vfx_ChargeBreak", center + Vector3.up * 1.4f, Quaternion.identity, 0.95f);
            AddFlash(root.transform, Color.white, CombatVfx.StrikeGold, 3.6f, 0.25f, VfxAssets.SparkAdditive);
            AddRing(root.transform, CombatVfx.StrikeGold, 0.5f, 7.5f, 0.35f, false);
            AddRing(root.transform, CombatVfx.ParryCyan, 0.4f, 6.0f, 0.30f, true);
            AddSparks(root.transform, CombatVfx.StrikeGold, CombatVfx.ParryCyan, 36, 5.5f, 14.0f, 0.14f, 0.32f, 0.32f, 0.65f, 0.5f);
        }

        /// <summary>차징 종베기: 맵 끝(40 m)까지 바닥과 공중을 가르며 쇄도하는 거대한 수직 검광.</summary>
        public static void SpawnChargeVerticalSlash(Vector3 feetPos, Vector3 forward, float length, float width, bool phase3)
        {
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(forward);
            var root = CreateRoot("Vfx_ChargeVerticalSlash", feetPos + Vector3.up * 0.12f, rot, 1.15f);

            Color cMain = phase3 ? EnemyVfx.DarkPurple : SoulBright;
            Color cCore = phase3 ? EnemyVfx.DarkMagenta : Color.white;

            // 1. 앞쪽으로 고속 쇄도하는 초대형 수직 초승달 검광 2겹
            for (int i = 0; i < 2; i++)
            {
                var blade = new GameObject("VerticalBlade_" + i);
                blade.transform.SetParent(root.transform, false);
                blade.transform.localPosition = new Vector3(0f, 2.2f, 1.5f + i * 1.8f);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                var mf = blade.AddComponent<MeshFilter>();
                mf.sharedMesh = VfxAssets.CrescentMesh;
                var mr = blade.AddComponent<MeshRenderer>();
                mr.sharedMaterial = VfxAssets.SlashMeshAdditive;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var anim = blade.AddComponent<SlashRushAnim>();
                Color col = i == 0 ? cCore : cMain;
                anim.Init(col, new Vector3(5.6f, 2.2f, 3.5f), new Vector3(7.2f, 2.8f, 4.8f), length * 0.9f, 0.55f);
            }

            // 2. 종베기 경로를 따라 지면에서 솟아오르는 균열 불꽃·스파크
            var lineGo = new GameObject("SlashGroundTrail");
            lineGo.transform.SetParent(root.transform, false);
            lineGo.transform.localPosition = new Vector3(0f, 0.25f, length * 0.45f);
            var ps = lineGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 11.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            main.startColor = cMain;
            main.gravityModifier = 0.8f;
            main.maxParticles = 110;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 95) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(width * 0.9f, 0.4f, length * 0.9f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(3.5f, 8.5f);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            colLife.color = FadeGradient(cCore, cMain);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 1.8f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>차징 뒤 맵 전체 회전베기: 보스 중심에서 맵 끝까지 360° 휩쓰는 초대형 검기 폭풍.</summary>
        public static void SpawnArenaSpinSlash(Vector3 feetPos, float arenaRadius, bool phase3)
        {
            var root = CreateRoot("Vfx_ArenaSpinSlash", feetPos + Vector3.up * 1.3f, Quaternion.identity, 1.25f);
            Color cMain = phase3 ? EnemyVfx.DarkPurple : SoulViolet;
            Color cSub = phase3 ? EnemyVfx.DarkMagenta : SoulBright;

            // 다중 수평 검광 충격파 링 (바닥~가슴~머리 높이 3단)
            AddRing(root.transform, Color.white, 2.0f, arenaRadius * 2.1f, 0.36f, true);
            AddRing(root.transform, cMain, 2.5f, arenaRadius * 2.25f, 0.48f, true);
            AddRing(root.transform, cSub, 1.5f, arenaRadius * 1.85f, 0.42f, true);
            AddFlash(root.transform, Color.white, cMain, 6.0f, 0.28f, VfxAssets.SparkAdditive);

            // 360° 사방으로 휘몰아치는 검기 폭풍 스파크
            var go = new GameObject("SpinStormSparks");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.9f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.40f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 38f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.52f);
            main.startColor = cSub;
            main.maxParticles = 140;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 125) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 1.2f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(4.5f, 7.5f); // 회전 베기 느낌의 소용돌이

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Color.white, cMain);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.055f;
            r.lengthScale = 2.0f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>장검 기사 반격 발동 폭발 (반지름 10 m 강렬한 보라·백금 원형 검기 폭발).</summary>
        public static void SpawnCounterBlast(Vector3 feetPos, float radius)
        {
            var root = CreateRoot("Vfx_CounterBlast", feetPos + Vector3.up * 1.1f, Quaternion.identity, 1.0f);
            AddFlash(root.transform, Color.white, EnemyVfx.DarkPurple, 4.5f, 0.25f, VfxAssets.SparkAdditive);
            AddRing(root.transform, Color.white, 1.0f, radius * 2.05f, 0.28f, true);
            AddRing(root.transform, EnemyVfx.DarkPurple, 1.4f, radius * 2.15f, 0.38f, true);
            AddSparks(root.transform, SoulBright, EnemyVfx.DarkPurple, 55, 8.0f, 20.0f, 0.16f, 0.36f, 0.30f, 0.62f, 0.35f);
        }

        /// <summary>장검 기사 도약 내려찍기 착지 충격.</summary>
        public static void SpawnLeapSlam(Vector3 feetPos, float radius)
        {
            var root = CreateRoot("Vfx_LeapSlam", feetPos + Vector3.up * 0.12f, Quaternion.identity, 0.9f);
            AddRing(root.transform, SoulViolet, 0.6f, radius * 2.2f, 0.32f, true);
            AddSparks(root.transform, SoulBright, EnemyVfx.DarkPurple, 26, 4.0f, 10.5f, 0.12f, 0.26f, 0.26f, 0.55f, 1.2f);
        }

        // ================= 2. 대마법사·라이프코어 배리어 / 폭발 / 레이저 =================

        /// <summary>배리어 구체 주변에 맴도는 마력 입자 오라 (배리어 활성화 동안 유지).</summary>
        public static ParticleSystem AttachBarrierSwirl(Transform barrierRoot, float radius, Color color)
        {
            var go = new GameObject("BarrierSwirl");
            go.transform.SetParent(barrierRoot, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 55;

            var em = ps.emission;
            em.rateOverTime = 34f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;
            sh.radiusThickness = 0.06f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Color.white, color);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>배리어 파괴 시 사방으로 산산조각 나는 마력 파편·섬광.</summary>
        public static void SpawnBarrierShatter(Vector3 center, float radius)
        {
            var root = CreateRoot("Vfx_BarrierShatter", center, Quaternion.identity, 0.95f);
            AddFlash(root.transform, Color.white, CombatVfx.ParryCyan, radius * 2.2f, 0.22f, VfxAssets.SparkAdditive);
            AddRing(root.transform, CombatVfx.ParryCyan, radius * 0.8f, radius * 3.2f, 0.30f, false);
            AddSparks(root.transform, CombatVfx.ParryCyan, EnemyVfx.DarkPurple, 38, 5.5f, 13.5f, 0.14f, 0.30f, 0.32f, 0.65f, 1.3f);
        }

        /// <summary>대마법사 2페이즈·라이프코어 배리어 시간 초과 맵 전체 마력 폭발.</summary>
        public static void SpawnArenaMagicBlast(Vector3 center, float radius)
        {
            var root = CreateRoot("Vfx_ArenaMagicBlast", new Vector3(center.x, 0.3f, center.z), Quaternion.identity, 1.3f);
            AddFlash(root.transform, Color.white, EnemyVfx.DarkPurple, 7.5f, 0.32f, VfxAssets.GlowAdditive);
            AddRing(root.transform, Color.white, 1.5f, radius * 2.1f, 0.42f, true);
            AddRing(root.transform, EnemyVfx.DarkPurple, 2.0f, radius * 2.2f, 0.55f, true);
            AddSparks(root.transform, EnemyVfx.DarkMagenta, EnemyVfx.DarkPurple, 70, 10f, 24f, 0.20f, 0.45f, 0.40f, 0.85f, 0.6f);
        }

        /// <summary>대마법사 1페이즈 배리어 회복 시 솟아오르는 녹청/황금 회복 입자.</summary>
        public static void SpawnHealBurst(Vector3 pos)
        {
            var root = CreateRoot("Vfx_HealBurst", pos + Vector3.up * 0.4f, Quaternion.identity, 0.95f);
            AddRing(root.transform, HealGreen, 0.5f, 3.4f, 0.42f, true);
            AddSparks(root.transform, Color.white, HealGreen, 26, 2.2f, 5.5f, 0.14f, 0.28f, 0.40f, 0.80f, -0.6f);
        }

        /// <summary>라이프코어 하늘 레이저 기둥 낙하 충격.</summary>
        public static void SpawnLaserStrike(Vector3 groundPos, float radius)
        {
            var root = CreateRoot("Vfx_LaserStrike", groundPos + Vector3.up * 0.12f, Quaternion.identity, 0.85f);
            AddFlash(root.transform, Color.white, EnemyVfx.DarkMagenta, radius * 1.9f, 0.22f, VfxAssets.SparkAdditive);
            AddRing(root.transform, EnemyVfx.DarkPurple, radius * 0.4f, radius * 2.2f, 0.30f, true);
            AddSparks(root.transform, Color.white, EnemyVfx.DarkPurple, 24, 4.5f, 11.0f, 0.14f, 0.28f, 0.25f, 0.55f, 0.8f);
        }

        // ================= 3. 20층 고스트: 안개·돌풍 =================

        /// <summary>고스트 본체 주변에 은은히 피어오르는 서늘한 유령 안개.</summary>
        public static ParticleSystem AttachGhostMist(Transform ghost)
        {
            Transform existing = ghost.Find("Vfx_GhostMist");
            if (existing != null)
            {
                var existPs = existing.GetComponent<ParticleSystem>();
                if (existPs != null && !existPs.isPlaying) existPs.Play();
                return existPs;
            }
            var go = new GameObject("Vfx_GhostMist");
            go.transform.SetParent(ghost, false);
            go.transform.localPosition = Vector3.up * 0.1f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.45f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = GhostMist;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;

            var em = ps.emission;
            em.rateOverTime = 14f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.65f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(GhostMist, 0f), new GradientColorKey(SoulViolet, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.SmokeAlpha;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>고스트 바람 패턴 발동 시 레인을 따라 휩쓰는 고속 유령 돌풍·안개.</summary>
        public static void SpawnGhostWind(Vector3 laneMid, Vector3 laneDir, float width, float length = 42f)
        {
            laneDir.y = 0f;
            laneDir = laneDir.sqrMagnitude > 0.0001f ? laneDir.normalized : Vector3.forward;
            Vector3 startPos = laneMid - laneDir * (length * 0.45f) + Vector3.up * 1.1f;
            Quaternion rot = Quaternion.LookRotation(laneDir);
            var root = CreateRoot("Vfx_GhostWind", startPos, rot, 1.1f);

            // 고속으로 휩쓰는 바람 줄기
            var go = new GameObject("WindStreaks");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.35f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(34f, 48f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
            main.startColor = new Color(0.85f, 0.94f, 1.0f, 0.85f);
            main.maxParticles = 95;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 80) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(width * 0.9f, 1.8f, 2.0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Color.white, GhostMist);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.07f;
            r.lengthScale = 2.4f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        // ================= 내부 헬퍼 =================

        static Gradient FadeGradient(Color c0, Color c1)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.45f), new GradientColorKey(c1, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static void AddFlash(Transform parent, Color c0, Color c1, float size, float duration, Material mat)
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
            main.startColor = c0;
            main.maxParticles = 2;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var sh = ps.shape;
            sh.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(c0, c1);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1.15f), new Keyframe(1f, 0.1f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        static void AddRing(Transform parent, Color color, float startSize, float endSize, float duration, bool horizontal)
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

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var sh = ps.shape;
            sh.enabled = false;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            float r0 = endSize > 0.001f ? Mathf.Clamp01(startSize / endSize) : 0.1f;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, r0, 0f, 3f), new Keyframe(1f, 1f, 0f, 0f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Color.white, color);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.RingAdditive;
            r.renderMode = horizontal ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        static void AddSparks(Transform parent, Color c0, Color c1, int count, float sMin, float sMax,
            float szMin, float szMax, float lMin, float lMax, float gravity)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lMax;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
            main.startColor = c0;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 4;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(c0, c1);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f;
            r.lengthScale = 1.5f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        // ================= 내부 보조 컴포넌트 =================

        sealed class BossVfxAutoDestroy : MonoBehaviour
        {
            float dieAt;
            public void Init(float life) => dieAt = Time.time + life;
            void Update() { if (Time.time >= dieAt) Destroy(gameObject); }
            void OnDestroy() => Untrack(gameObject);
        }

        sealed class SlashRushAnim : MonoBehaviour
        {
            Vector3 s0, s1;
            Color color;
            float distance, duration, elapsed;
            Renderer rend;
            MaterialPropertyBlock mpb;

            public void Init(Color c, Vector3 startScale, Vector3 endScale, float dist, float dur)
            {
                color = c; s0 = startScale; s1 = endScale; distance = dist; duration = dur;
                rend = GetComponent<Renderer>();
                mpb = new MaterialPropertyBlock();
                transform.localScale = s0;
                ApplyAlpha(1f);
            }

            void Update()
            {
                elapsed += Time.deltaTime * Enemy.TimeScale;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(s0, s1, t);
                transform.localPosition += Vector3.forward * (distance / duration * Time.deltaTime * Enemy.TimeScale);
                ApplyAlpha(1f - t * t);
                if (t >= 1f) Destroy(gameObject);
            }

            void ApplyAlpha(float a)
            {
                if (rend == null) return;
                Color c = new Color(color.r * 1.8f, color.g * 1.8f, color.b * 1.8f, a);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                rend.SetPropertyBlock(mpb);
            }
        }

        /// <summary>옥상 장검 기사 몸 전체에 미약한 검은 기운과 은은한 보랏빛이 감도는 영혼 연기 오라.</summary>
        public sealed class KnightSoulAuraFx : MonoBehaviour
        {
            ParticleSystem darkMistPs, violetMistPs;

            public void Init()
            {
                // 1. 몸 전체를 은은하게 감도는 미약한 검은 기운 (발광 없는 Alpha-Blend 연기)
                darkMistPs = MakeAuraMist("DarkAuraMist",
                    new Color(0.05f, 0.03f, 0.07f, 0.34f),
                    new Color(0.03f, 0.02f, 0.05f, 0.18f),
                    maxAlpha: 0.34f, rate: 20f, sizeMin: 0.42f, sizeMax: 0.85f,
                    boxScale: new Vector3(0.55f, 1.35f, 0.45f));

                // 2. 검은 기운 사이로 미약하게 감도는 어두운 보랏빛 연기 (Additive 없이 부드럽게)
                violetMistPs = MakeAuraMist("FaintVioletMist",
                    new Color(0.24f, 0.09f, 0.40f, 0.24f),
                    new Color(0.11f, 0.04f, 0.20f, 0.12f),
                    maxAlpha: 0.24f, rate: 14f, sizeMin: 0.38f, sizeMax: 0.78f,
                    boxScale: new Vector3(0.48f, 1.25f, 0.38f));
            }

            ParticleSystem MakeAuraMist(string name, Color c0, Color c1, float maxAlpha, float rate,
                float sizeMin, float sizeMax, Vector3 boxScale)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                var m = ps.main;
                m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.25f, 2.1f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
                m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startColor = Color.white;
                m.gravityModifier = -0.07f; // 아주 천천히 감돌며 위로 새어나옴
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.maxParticles = 65;

                var em = ps.emission;
                em.rateOverTime = rate;

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = boxScale;

                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.26f;
                noise.frequency = 0.65f;
                noise.scrollSpeed = 0.35f;

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.45f), new Keyframe(0.5f, 1.05f), new Keyframe(1f, 1.55f)));

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(maxAlpha, 0.28f), new GradientAlphaKey(maxAlpha * 0.55f, 0.72f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = VfxAssets.SmokeAlpha;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ps.Play();
                return ps;
            }

            public void SetPhase(int phase)
            {
                float mul = phase >= 3 ? 1.6f : phase >= 2 ? 1.3f : 1f;
                if (darkMistPs != null) { var e = darkMistPs.emission; e.rateOverTime = 20f * mul; }
                if (violetMistPs != null) { var e = violetMistPs.emission; e.rateOverTime = 14f * mul; }
            }

            public void StopAura()
            {
                if (darkMistPs != null) darkMistPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (violetMistPs != null) violetMistPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        /// <summary>옥상 장검 기사 차징(5초) 중 기가 빨려 들어가는 집중 이펙트 컨트롤러.</summary>
        public sealed class KnightChargeFx : MonoBehaviour
        {
            ParticleSystem inhalePs, corePs;
            bool playing;

            public void Init()
            {
                // 1. 주변 반경 6.5 m에서 중심으로 맹렬히 빨려 들어가는 기 입자
                var iGo = new GameObject("ChargeInhale");
                iGo.transform.SetParent(transform, false);
                inhalePs = iGo.AddComponent<ParticleSystem>();
                var im = inhalePs.main;
                im.playOnAwake = false;
                im.loop = true;
                im.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
                im.startSpeed = 0f;
                im.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
                im.startColor = SoulBright;
                im.simulationSpace = ParticleSystemSimulationSpace.Local;
                im.maxParticles = 140;

                var iem = inhalePs.emission;
                iem.rateOverTime = 95f;

                var ish = inhalePs.shape;
                ish.shapeType = ParticleSystemShapeType.Sphere;
                ish.radius = 6.2f;
                ish.radiusThickness = 0.25f;

                var ivel = inhalePs.velocityOverLifetime;
                ivel.enabled = true;
                ivel.radial = -7.8f;

                var icol = inhalePs.colorOverLifetime;
                icol.enabled = true;
                icol.color = FadeGradient(SoulViolet, Color.white);

                var ir = inhalePs.GetComponent<ParticleSystemRenderer>();
                ir.sharedMaterial = VfxAssets.GlowAdditive;
                ir.renderMode = ParticleSystemRenderMode.Stretch;
                ir.velocityScale = 0.055f;
                ir.lengthScale = 1.8f;
                ir.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // 2. 몸·검 중심에 응축되는 밝은 코어
                var cGo = new GameObject("ChargeCore");
                cGo.transform.SetParent(transform, false);
                corePs = cGo.AddComponent<ParticleSystem>();
                var cm = corePs.main;
                cm.playOnAwake = false;
                cm.loop = true;
                cm.startLifetime = 0.35f;
                cm.startSpeed = 0.4f;
                cm.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
                cm.startColor = SoulViolet;
                cm.simulationSpace = ParticleSystemSimulationSpace.Local;
                cm.maxParticles = 24;

                var cem = corePs.emission;
                cem.rateOverTime = 24f;

                var csh = corePs.shape;
                csh.shapeType = ParticleSystemShapeType.Sphere;
                csh.radius = 0.4f;

                var ccol = corePs.colorOverLifetime;
                ccol.enabled = true;
                ccol.color = FadeGradient(Color.white, SoulViolet);

                var cr = corePs.GetComponent<ParticleSystemRenderer>();
                cr.sharedMaterial = VfxAssets.SparkAdditive;
                cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // AddComponent 직후 기본 playOnAwake로 시작된 재생을 즉시 정지 (차징 중에만 켜짐)
                inhalePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                corePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            public void SetCharging(bool active, bool phase3)
            {
                if (active)
                {
                    if (!playing)
                    {
                        playing = true;
                        var m = inhalePs.main;
                        m.startColor = phase3 ? EnemyVfx.DarkMagenta : SoulBright;
                        inhalePs.Play();
                        corePs.Play();
                    }
                }
                else if (playing)
                {
                    playing = false;
                    inhalePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    corePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
    }
}
