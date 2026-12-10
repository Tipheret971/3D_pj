using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 공용 적·보스 전투 이펙트 팩토리 (M6 이펙트 2단계).
    /// 페이즈 전환 보호막, 자폭체/장판/메테오 폭발, 마법 투사체·균열 잔상, 소환·사망 소멸, 지휘관 오라를 담당한다.
    /// CombatVfx.DestroyAll() 호출 시 함께 정리된다.
    /// </summary>
    public static class EnemyVfx
    {
        static readonly List<GameObject> Active = new List<GameObject>();

        // 흑마법 탑 다크판타지 팔레트 (05 12.10, 2026-12-10): 채도·밝기를 낮춘 깊은 보라·핏빛 진홍·그을린 불꽃.
        // 가산 이펙트는 흰색 대신 Core()로 만든 같은 계열의 옅은 색에서 시작하고, 큰 폭발 밑에는 검은 연기(AddVoidSmoke)를 깐다.
        public static readonly Color DarkPurple = new Color(0.44f, 0.14f, 0.74f, 1f);
        public static readonly Color DarkMagenta = new Color(0.58f, 0.10f, 0.36f, 1f);
        public static readonly Color FireOrange = new Color(0.92f, 0.36f, 0.08f, 1f);
        public static readonly Color FireRed = new Color(0.72f, 0.10f, 0.05f, 1f);
        public static readonly Color CommandAmber = new Color(0.92f, 0.52f, 0.14f, 1f);
        public static readonly Color DeathViolet = new Color(0.36f, 0.14f, 0.56f, 1f);
        /// <summary>검은 흑마법 연기 (알파 블렌드). 시작 / 끝 색.</summary>
        public static readonly Color VoidSmoke = new Color(0.06f, 0.02f, 0.09f, 0.80f);
        public static readonly Color VoidSmokeFade = new Color(0.02f, 0.01f, 0.03f, 0.40f);
        /// <summary>뼈·바위 먼지 (알파 블렌드). 시작 / 끝 색.</summary>
        public static readonly Color AshDust = new Color(0.30f, 0.27f, 0.24f, 0.70f);
        public static readonly Color AshDustFade = new Color(0.16f, 0.14f, 0.12f, 0.35f);

        /// <summary>가산 이펙트의 밝은 시작색: 흰색 대신 같은 계열을 조금 밝힌 색(네온·흰 섬광을 피한다).</summary>
        public static Color Core(Color c) => new Color(Mathf.Lerp(c.r, 1f, 0.35f), Mathf.Lerp(c.g, 1f, 0.30f), Mathf.Lerp(c.b, 1f, 0.35f), c.a);

        /// <summary>바닥 원 안에서 피어오르는 검은 흑마법 연기.</summary>
        public static void AddVoidSmoke(Transform parent, float radius, int count, float szMin, float szMax, float lMin = 0.6f, float lMax = 1.25f)
            => AddSmokePuff(parent, VoidSmoke, VoidSmokeFade, count, 0.4f, 1.8f, szMin, szMax, lMin, lMax, radius);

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
            var auto = go.AddComponent<EnemyVfxAutoDestroy>();
            auto.Init(life);
            Active.Add(go);
            return go;
        }

        static void Untrack(GameObject go) => Active.Remove(go);

        /// <summary>보스 페이즈 전환 보호막: 보스 크기에 맞춘 반투명 마력 구체 + 상승 입자 + 시작 파동.</summary>
        public static void SpawnPhaseBarrier(Boss boss, float duration)
        {
            if (boss == null) return;
            Bounds b = GetVisualBounds(boss.transform);
            float radius = Mathf.Clamp(b.extents.magnitude * 0.92f, 1.4f, 6.5f);
            Vector3 localCenter = boss.transform.InverseTransformPoint(b.center);

            var root = new GameObject("Vfx_PhaseBarrier");
            root.transform.SetParent(boss.transform, false);
            root.transform.localPosition = localCenter;
            Active.Add(root);

            // 1. 반투명 마력 보호막 구체
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "ShieldDome";
            Object.Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.localScale = Vector3.one * (radius * 2f);
            var mr = sphere.GetComponent<Renderer>();
            mr.sharedMaterial = VfxAssets.BarrierAdditive;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 2. 보호막 주위로 피어오르는 마력 입자
            var pGo = new GameObject("ShieldParticles");
            pGo.transform.SetParent(root.transform, false);
            var ps = pGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = DarkPurple;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 60;

            var em = ps.emission;
            em.rateOverTime = 36f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius * 0.98f;
            sh.radiusThickness = 0.08f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(DarkPurple), DarkPurple);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = VfxAssets.GlowAdditive;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();

            // 3. 전환 시작 바닥 파동 링
            Vector3 floorPos = new Vector3(boss.transform.position.x, 0.1f, boss.transform.position.z);
            var wave = CreateRoot("Vfx_PhaseWave", floorPos, Quaternion.identity, 0.7f);
            AddRing(wave.transform, DarkPurple, radius * 0.6f, radius * 2.8f, 0.45f, true);
            AddRing(wave.transform, Core(DarkPurple), radius * 0.3f, radius * 1.9f, 0.32f, true);
            AddVoidSmoke(wave.transform, radius * 0.8f, 16, 1.0f, 2.2f);

            var ctrl = root.AddComponent<PhaseBarrierAnim>();
            ctrl.Init(boss, mr, ps, duration, radius * 2f);
        }

        /// <summary>자폭체 폭발 이펙트: 화염 섬광·충격 링 + 썩은 살점 3D 파편 + 부패 혈무 연기.</summary>
        public static void SpawnBomberExplosion(Vector3 pos, float radius)
        {
            var root = CreateRoot("Vfx_BomberExplosion", pos + Vector3.up * 0.5f, Quaternion.identity, 1.35f);

            AddFlash(root.transform, Core(FireOrange), FireOrange, radius * 1.15f, 0.20f, VfxAssets.GlowAdditive);
            AddRing(root.transform, FireRed, radius * 0.3f, radius * 2.1f, 0.28f, true);
            AddSparks(root.transform, FireOrange, FireRed, 22, 4.5f, 10.5f, 0.12f, 0.26f, 0.25f, 0.50f, 1.0f);

            // 1. 썩은 살점 파편 (검붉은 피색 ~ 썩은 어두운 살점 랜덤 3D 덩어리)
            var fleshGo = new GameObject("RottenFleshChunks");
            fleshGo.transform.SetParent(root.transform, false);
            var fps = fleshGo.AddComponent<ParticleSystem>();
            var fm = fps.main;
            fm.playOnAwake = false;
            fm.loop = false;
            fm.duration = 1.1f;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 11.5f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            fm.startRotation3D = true;
            fm.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.42f, 0.07f, 0.08f, 1f),   // 검붉은 피·살점
                new Color(0.28f, 0.24f, 0.14f, 1f));  // 썩은 암갈·올리브 살점
            fm.gravityModifier = 1.85f;
            fm.simulationSpace = ParticleSystemSimulationSpace.World;
            fm.maxParticles = 44;

            var fem = fps.emission;
            fem.rateOverTime = 0f;
            fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });

            var fsh = fps.shape;
            fsh.shapeType = ParticleSystemShapeType.Sphere;
            fsh.radius = 0.45f;

            var frot = fps.rotationOverLifetime;
            frot.enabled = true;
            frot.separateAxes = true;
            frot.x = new ParticleSystem.MinMaxCurve(-9f, 9f);
            frot.y = new ParticleSystem.MinMaxCurve(-9f, 9f);
            frot.z = new ParticleSystem.MinMaxCurve(-9f, 9f);

            var fsz = fps.sizeOverLifetime;
            fsz.enabled = true;
            fsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.75f, 0.9f), new Keyframe(1f, 0f)));

            var fr = fps.GetComponent<ParticleSystemRenderer>();
            fr.renderMode = ParticleSystemRenderMode.Mesh;
            fr.mesh = VfxAssets.ChunkMesh;
            fr.sharedMaterial = VfxAssets.ChunkOpaque;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fps.Play();

            // 2. 탁한 검붉은 혈무·부패 연기
            AddSmokePuff(root.transform, new Color(0.32f, 0.06f, 0.08f, 0.85f), new Color(0.18f, 0.14f, 0.10f, 0.55f),
                14, 1.2f, 3.8f, 0.8f, 1.7f, 0.45f, 0.85f, 0.6f);
        }

        /// <summary>장판(`AoeZone`) 폭발 순간 바닥에서 솟아오르는 마력 기둥 + 충격 링.</summary>
        public static void SpawnZoneBurst(Vector3 groundPos, float radius, bool undodgeable)
        {
            Color mainCol = undodgeable ? DarkPurple : FireRed;
            Color subCol = undodgeable ? DarkMagenta : FireOrange;
            var root = CreateRoot("Vfx_ZoneBurst", groundPos + Vector3.up * 0.08f, Quaternion.identity, 0.75f);

            AddRing(root.transform, mainCol, radius * 0.65f, radius * 2.1f, 0.28f, true);

            // 바닥 원 안에서 위로 치솟는 마력 기둥 입자
            var go = new GameObject("PillarSparks");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.startColor = subCol;
            main.gravityModifier = -0.35f;
            main.maxParticles = 40;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(Mathf.RoundToInt(radius * 7f), 14, 34)) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.9f;
            sh.rotation = new Vector3(-90f, 0f, 0f); // 위(+Y)로 솟아오름

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(mainCol), mainCol);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 1.6f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();

            int puffs = Mathf.Clamp(Mathf.RoundToInt(radius * 3f), 6, 18);
            if (undodgeable) AddVoidSmoke(root.transform, radius * 0.8f, puffs, 0.7f, 1.6f, 0.5f, 0.95f);
            else AddSmokePuff(root.transform, new Color(0.16f, 0.05f, 0.04f, 0.7f), new Color(0.06f, 0.03f, 0.03f, 0.3f),
                puffs, 0.4f, 1.6f, 0.7f, 1.6f, 0.5f, 0.95f, radius * 0.8f);
        }

        /// <summary>메테오/화염비 착탄 대형 폭발: 피격 범위 전체에 화염과 불똥이 순간적으로 확 튄다.</summary>
        public static void SpawnMeteorImpact(Vector3 groundPos, float radius, bool darkFlame)
        {
            Color c1 = darkFlame ? DarkPurple : FireOrange;
            Color c2 = darkFlame ? DarkMagenta : FireRed;
            Color cCore = darkFlame ? Core(DarkPurple) : new Color(1f, 0.72f, 0.36f, 1f);
            var root = CreateRoot("Vfx_MeteorImpact", groundPos + Vector3.up * 0.12f, Quaternion.identity, 1.2f);

            // 중심 섬광 + 충격 링
            AddFlash(root.transform, cCore, c1, Mathf.Clamp(radius * 1.15f, 2.2f, 7.5f), 0.26f, VfxAssets.GlowAdditive);
            AddRing(root.transform, c1, radius * 0.35f, radius * 2.1f, 0.36f, true);
            AddRing(root.transform, cCore, radius * 0.15f, radius * 1.45f, 0.22f, true);

            // 1. 피격 범위 전체에서 순간적으로 확 솟아오르는 화염 구름
            var fireGo = new GameObject("MeteorRangeFire");
            fireGo.transform.SetParent(root.transform, false);
            var fps = fireGo.AddComponent<ParticleSystem>();
            var fm = fps.main;
            fm.playOnAwake = false;
            fm.loop = false;
            fm.duration = 0.55f;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9.5f);
            fm.startSize = new ParticleSystem.MinMaxCurve(Mathf.Clamp(radius * 0.22f, 0.8f, 2.2f), Mathf.Clamp(radius * 0.42f, 1.4f, 3.8f));
            fm.startColor = c1;
            fm.gravityModifier = -0.3f;
            int fireCount = Mathf.Clamp(Mathf.RoundToInt(radius * 6f), 20, 56);
            fm.maxParticles = fireCount + 4;

            var fem = fps.emission;
            fem.rateOverTime = 0f;
            fem.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)fireCount) });

            var fsh = fps.shape;
            fsh.shapeType = ParticleSystemShapeType.Circle;
            fsh.radius = radius * 0.92f;
            fsh.rotation = new Vector3(-90f, 0f, 0f);

            var fcol = fps.colorOverLifetime;
            fcol.enabled = true;
            fcol.color = FadeGradient(cCore, c2);

            var fsz = fps.sizeOverLifetime;
            fsz.enabled = true;
            fsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.3f, 1.15f), new Keyframe(1f, 0.25f)));

            var fr = fps.GetComponent<ParticleSystemRenderer>();
            fr.sharedMaterial = VfxAssets.GlowAdditive;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fps.Play();

            // 2. 피격 범위 전체에서 사방·위로 확 튀는 불똥(스파크)
            var sparkGo = new GameObject("MeteorRangeEmbers");
            sparkGo.transform.SetParent(root.transform, false);
            var sps = sparkGo.AddComponent<ParticleSystem>();
            var sm = sps.main;
            sm.playOnAwake = false;
            sm.loop = false;
            sm.duration = 0.85f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.85f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 16.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            sm.startColor = cCore;
            sm.gravityModifier = 1.4f;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            int emberCount = Mathf.Clamp(Mathf.RoundToInt(radius * 10f), 36, 95);
            sm.maxParticles = emberCount + 4;

            var sem = sps.emission;
            sem.rateOverTime = 0f;
            sem.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)emberCount) });

            var ssh = sps.shape;
            ssh.shapeType = ParticleSystemShapeType.Circle;
            ssh.radius = radius * 0.95f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);

            var svel = sps.velocityOverLifetime;
            svel.enabled = true;
            svel.radial = new ParticleSystem.MinMaxCurve(2.5f, 5.5f); // 바깥쪽으로도 확 퍼짐

            var scol = sps.colorOverLifetime;
            scol.enabled = true;
            scol.color = FadeGradient(cCore, c1);

            var sr = sps.GetComponent<ParticleSystemRenderer>();
            sr.sharedMaterial = VfxAssets.GlowAdditive;
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.05f;
            sr.lengthScale = 1.6f;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sps.Play();

            // 3. 불길이 지나간 자리의 그을음·흑염 연기
            int smoke = Mathf.Clamp(Mathf.RoundToInt(radius * 2.2f), 10, 26);
            float smin = Mathf.Clamp(radius * 0.25f, 1.0f, 2.6f), smax = Mathf.Clamp(radius * 0.45f, 1.8f, 4.2f);
            if (darkFlame) AddVoidSmoke(root.transform, radius * 0.75f, smoke, smin, smax, 0.7f, 1.3f);
            else AddSmokePuff(root.transform, new Color(0.14f, 0.08f, 0.06f, 0.75f), new Color(0.06f, 0.04f, 0.03f, 0.35f),
                smoke, 0.5f, 2.2f, smin, smax, 0.7f, 1.3f, radius * 0.75f);
        }

        /// <summary>메테오 낙하 바위에 붙이는 화염/흑염 꼬리 파티클.</summary>
        public static ParticleSystem AttachMeteorTrail(Transform rock, bool darkFlame, float size)
        {
            Color c1 = darkFlame ? DarkPurple : FireOrange;
            Color c2 = darkFlame ? DarkMagenta : FireRed;
            var go = new GameObject("MeteorTrail");
            go.transform.SetParent(rock, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.40f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.35f, size * 0.7f);
            main.startColor = c1;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var em = ps.emission;
            em.rateOverTime = 45f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(c1, c2);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>35층 드래곤 화염 비: 구체 대신 순수 화염·불똥·연기 덩어리가 낙하한다.</summary>
        public static void AttachFlameOrb(Transform parent, float size)
        {
            Color bright = new Color(1f, 0.78f, 0.35f, 1f);

            // 1. FlameCore (로컬 공간에서 타오르는 화염 코어)
            var coreGo = new GameObject("FlameCore");
            coreGo.transform.SetParent(parent, false);
            var cps = coreGo.AddComponent<ParticleSystem>();
            var cm = cps.main;
            cm.loop = true;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            cm.startSize = new ParticleSystem.MinMaxCurve(size * 0.85f, size * 1.35f);
            cm.startColor = bright;
            cm.simulationSpace = ParticleSystemSimulationSpace.Local;
            cm.maxParticles = 32;
            var cem = cps.emission;
            cem.rateOverTime = 30f;
            var csh = cps.shape;
            csh.shapeType = ParticleSystemShapeType.Sphere;
            csh.radius = size * 0.22f;
            var ccol = cps.colorOverLifetime;
            ccol.enabled = true;
            ccol.color = FadeGradient(bright, FireRed);
            var csz = cps.sizeOverLifetime;
            csz.enabled = true;
            csz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.85f), new Keyframe(0.5f, 1.05f), new Keyframe(1f, 0.2f)));
            var cr = cps.GetComponent<ParticleSystemRenderer>();
            cr.sharedMaterial = VfxAssets.GlowAdditive;
            cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cps.Play();

            // 2. FlameTail (월드 공간에서 낙하 궤적을 따라 남는 화염 불똥)
            var tailGo = new GameObject("FlameTail");
            tailGo.transform.SetParent(parent, false);
            var tps = tailGo.AddComponent<ParticleSystem>();
            var tm = tps.main;
            tm.loop = true;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.42f);
            tm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.6f);
            tm.startSize = new ParticleSystem.MinMaxCurve(size * 0.30f, size * 0.62f);
            tm.startColor = FireOrange;
            tm.simulationSpace = ParticleSystemSimulationSpace.World;
            tm.maxParticles = 70;
            var tem = tps.emission;
            tem.rateOverTime = 65f;
            var tsh = tps.shape;
            tsh.shapeType = ParticleSystemShapeType.Sphere;
            tsh.radius = size * 0.30f;
            var tcol = tps.colorOverLifetime;
            tcol.enabled = true;
            tcol.color = FadeGradient(FireOrange, FireRed);
            var tr = tps.GetComponent<ParticleSystemRenderer>();
            tr.sharedMaterial = VfxAssets.GlowAdditive;
            tr.renderMode = ParticleSystemRenderMode.Stretch;
            tr.velocityScale = 0.05f;
            tr.lengthScale = 1.8f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tps.Play();

            // 3. FlameSmoke (월드 공간 그을음 연기)
            var smokeGo = new GameObject("FlameSmoke");
            smokeGo.transform.SetParent(parent, false);
            var sps = smokeGo.AddComponent<ParticleSystem>();
            var sm = sps.main;
            sm.loop = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.58f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            sm.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 1.05f);
            sm.startColor = new Color(0.16f, 0.09f, 0.07f, 0.65f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 32;
            var sem = sps.emission;
            sem.rateOverTime = 24f;
            var ssh = sps.shape;
            ssh.shapeType = ParticleSystemShapeType.Sphere;
            ssh.radius = size * 0.25f;
            var scol = sps.colorOverLifetime;
            scol.enabled = true;
            scol.color = FadeGradient(new Color(0.16f, 0.09f, 0.07f, 0.65f), new Color(0.05f, 0.03f, 0.03f, 0f));
            var sr = sps.GetComponent<ParticleSystemRenderer>();
            sr.sharedMaterial = VfxAssets.SmokeAlpha;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sps.Play();
        }

        /// <summary>30층 흑마법 골렘 돌 폭발: 보라 흑염 폭발·이중 충격 링·검은 연기.</summary>
        public static void SpawnDarkRockBlast(Vector3 groundPos, float radius)
        {
            var root = CreateRoot("Vfx_DarkRockBlast", groundPos + Vector3.up * 0.08f, Quaternion.identity, 1.0f);
            AddFlash(root.transform, Core(DarkPurple), DarkPurple, radius * 1.15f, 0.22f, VfxAssets.GlowAdditive);
            AddRing(root.transform, DarkPurple, radius * 0.25f, radius * 2.15f, 0.30f, true);
            AddRing(root.transform, DarkMagenta, radius * 0.12f, radius * 1.60f, 0.22f, true);

            var psGo = new GameObject("DarkRockSparks");
            psGo.transform.SetParent(root.transform, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 10.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.startColor = DarkPurple;
            main.gravityModifier = -0.35f;
            main.maxParticles = 42;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(Mathf.RoundToInt(radius * 9f), 18, 38)) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.92f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(DarkPurple), DarkMagenta);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 1.6f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();

            AddVoidSmoke(root.transform, radius * 0.78f, Mathf.Clamp(Mathf.RoundToInt(radius * 3f), 8, 16), 0.7f, 1.6f, 0.5f, 0.95f);
        }
        /// <summary>어둠의 균열(`DarkRift`) 바닥 위에 피어오르는 보라 흑마법 불티·안개.</summary>
        public static void AttachDarkRiftParticles(Transform parent, float radius)
        {
            var go = new GameObject("RiftParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.08f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            main.startColor = DarkPurple;
            main.maxParticles = 50;

            var em = ps.emission;
            em.rateOverTime = Mathf.Clamp(radius * 7f, 14f, 36f);

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.92f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(DarkMagenta, DarkPurple);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>마법탄/어둠의 구체에 붙이는 발광 잔상 파티클. 반환된 ParticleSystem의 startColor를 바꿔 상태(패링 반사 등)를 바꿀 수 있다.</summary>
        public static ParticleSystem AttachOrbTrail(Transform orb, Color color, float size)
        {
            var go = new GameObject("OrbTrail");
            go.transform.SetParent(orb, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 0.95f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 45;

            var em = ps.emission;
            em.rateOverTime = 45f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = size * 0.25f;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>마법 투사체(어둠의 구체·흑염 X자 검기 등) 소멸·적중 시 스파크.</summary>
        public static void SpawnMagicImpact(Vector3 pos, Color color, float scale = 1f)
        {
            var root = CreateRoot("Vfx_MagicImpact", pos, Quaternion.identity, 0.55f);
            AddFlash(root.transform, Core(color), color, 0.9f * scale, 0.16f, VfxAssets.SparkAdditive);
            AddSparks(root.transform, Core(color), color, 14, 3.0f, 7.5f, 0.08f * scale, 0.18f * scale, 0.18f, 0.34f, 0.5f);
        }

        /// <summary>소환사 소환 지점 바닥 소환진 링 + 상승 마력 기둥 + 보라색 연기.</summary>
        public static void SpawnSummonPortal(Vector3 groundPos)
        {
            var root = CreateRoot("Vfx_SummonPortal", groundPos + Vector3.up * 0.08f, Quaternion.identity, 1.35f);
            AddRing(root.transform, DarkPurple, 0.4f, 2.6f, 0.45f, true);
            AddRing(root.transform, DarkMagenta, 0.2f, 1.7f, 0.32f, true);

            // 보라색 소환 연기 (뭉게뭉게 피어오름)
            AddSmokePuff(root.transform, new Color(0.20f, 0.06f, 0.34f, 0.85f), new Color(0.05f, 0.02f, 0.08f, 0.5f),
                18, 0.8f, 2.6f, 0.9f, 1.9f, 0.65f, 1.2f, 0.95f);

            var go = new GameObject("Rise");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = DarkPurple;
            main.maxParticles = 24;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.85f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(DarkPurple), DarkPurple);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 1.5f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>적 사망·소멸 시 흑마법 영혼 불티가 피어오르며 흩어지는 연출.</summary>
        public static void SpawnDeathDissolve(Vector3 pos, bool isBoss)
        {
            float scale = isBoss ? 2.2f : 1.0f;
            var root = CreateRoot("Vfx_DeathDissolve", pos + Vector3.up * (isBoss ? 1.5f : 0.9f), Quaternion.identity, isBoss ? 1.2f : 0.75f);

            if (isBoss)
            {
                AddFlash(root.transform, Core(DarkPurple), DarkPurple, 3.2f, 0.32f, VfxAssets.SparkAdditive);
                AddRing(root.transform, DarkPurple, 0.8f, 7.5f, 0.55f, true);
                AddVoidSmoke(root.transform, 1.4f, 18, 1.2f, 2.6f, 0.8f, 1.2f);
            }
            else AddVoidSmoke(root.transform, 0.45f, 6, 0.5f, 1.0f, 0.5f, 0.75f);

            var go = new GameObject("SoulEmbers");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f * scale, 3.5f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f * scale, 0.26f * scale);
            main.startColor = DeathViolet;
            main.gravityModifier = -0.35f; // 위로 흩어짐
            main.maxParticles = isBoss ? 48 : 20;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isBoss ? 42 : 16)) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = isBoss ? 1.2f : 0.45f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(DarkMagenta, DeathViolet);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>지휘관 발밑에 붙이는 은은한 주황 지휘 오라 파티클.</summary>
        public static ParticleSystem AttachCommanderAura(Transform commander)
        {
            var go = new GameObject("Vfx_CommanderAura");
            go.transform.SetParent(commander, false);
            go.transform.localPosition = Vector3.up * 0.15f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.20f);
            main.startColor = CommandAmber;
            main.maxParticles = 28;

            var em = ps.emission;
            em.rateOverTime = 16f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 1.0f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(CommandAmber), CommandAmber);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }


        /// <summary>
        /// 순수 이펙트로 타오르는 흑마법 구체 (엘리트 마법사 마법탄, 50층 어둠의 구체용).
        /// 어두운 흑마법 코어 연기 + 일렁이는 밝은 불꽃 + 튀는 불티 3개 레이어로 구성된다.
        /// </summary>
        public static DarkFlameOrbFx AttachDarkFlameOrb(Transform parent, float diameter, Color primaryColor, Color accentColor)
        {
            var ctrl = parent.gameObject.AddComponent<DarkFlameOrbFx>();
            ctrl.Init(diameter, primaryColor, accentColor);
            return ctrl;
        }

        /// <summary>
        /// 5층 골렘(자잘한 자갈 파편) / 30층 골렘(흑마법 스파크) 내려찍기 폭발 이펙트.
        /// </summary>
        public static void SpawnGolemSlamBurst(Vector3 center, float radius, bool reinforcedDarkMagic)
        {
            float visRadius = Mathf.Min(radius, 21f);
            var root = CreateRoot(reinforcedDarkMagic ? "Vfx_GolemReSlam" : "Vfx_GolemSlam",
                new Vector3(center.x, 0.08f, center.z), Quaternion.identity, 1.4f);

            if (reinforcedDarkMagic)
            {
                // 30층 골렘(re): 바닥 전체에서 보라 흑마법 스파크가 강렬하게 튐
                AddRing(root.transform, DarkPurple, 2.5f, visRadius * 2.0f, 0.42f, true);

                var spGo = new GameObject("DarkMagicSparks");
                spGo.transform.SetParent(root.transform, false);
                var ps = spGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.85f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.78f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 13.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
                main.startColor = DarkPurple;
                main.gravityModifier = 0.8f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 140;

                var em = ps.emission;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 125) });

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = visRadius;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var col = ps.colorOverLifetime;
                col.enabled = true;
                col.color = FadeGradient(Core(DarkPurple), DarkPurple);

                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = VfxAssets.GlowAdditive;
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.055f;
                r.lengthScale = 1.8f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ps.Play();

                // 보조 보라 번쩍 스파크
                var starGo = new GameObject("DarkMagicStars");
                starGo.transform.SetParent(root.transform, false);
                var sps = starGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.playOnAwake = false;
                sm.loop = false;
                sm.duration = 0.55f;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.50f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7.0f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
                sm.startColor = DarkMagenta;
                sm.maxParticles = 60;

                var sem = sps.emission;
                sem.rateOverTime = 0f;
                sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 52) });

                var ssh = sps.shape;
                ssh.shapeType = ParticleSystemShapeType.Circle;
                ssh.radius = visRadius;
                ssh.rotation = new Vector3(-90f, 0f, 0f);

                var scol = sps.colorOverLifetime;
                scol.enabled = true;
                scol.color = FadeGradient(Core(DarkMagenta), DarkMagenta);

                var sr = sps.GetComponent<ParticleSystemRenderer>();
                sr.sharedMaterial = VfxAssets.SparkAdditive;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sps.Play();

                AddVoidSmoke(root.transform, visRadius * 0.85f, 26, 1.4f, 2.8f, 0.6f, 1.1f);
            }
            else
            {
                // 5층 골렘: 바닥 전체에서 자잘한 자갈 파편이 사방으로 튀어오름
                AddRing(root.transform, new Color(0.46f, 0.40f, 0.34f, 0.7f), 2.5f, visRadius * 1.9f, 0.40f, true);

                var pebbleGo = new GameObject("Pebbles");
                pebbleGo.transform.SetParent(root.transform, false);
                var ps = pebbleGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 1.2f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(5.0f, 11.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.28f);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.42f, 0.39f, 0.35f, 1f),
                    new Color(0.62f, 0.58f, 0.52f, 1f));
                main.gravityModifier = 2.1f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 140;

                var em = ps.emission;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 130) });

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = visRadius;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-10f, 10f);
                rot.y = new ParticleSystem.MinMaxCurve(-10f, 10f);
                rot.z = new ParticleSystem.MinMaxCurve(-10f, 10f);

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 1f), new Keyframe(0.75f, 0.9f), new Keyframe(1f, 0f)));

                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = VfxAssets.ChunkMesh;
                r.sharedMaterial = VfxAssets.ChunkOpaque;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ps.Play();

                // 흙먼지 구름
                AddSmokePuff(root.transform, AshDust, AshDustFade,
                    24, 1.0f, 3.2f, 1.4f, 2.8f, 0.5f, 0.95f, visRadius * 0.85f);
            }
        }

        /// <summary>35층 드래곤 브레스용 빽빽하고 진한 다층 화염 스트림 생성.</summary>
        public static DragonBreathFx CreateDragonBreath(Transform parent)
        {
            var go = new GameObject("Vfx_DragonBreath");
            go.transform.SetParent(parent, false);
            var ctrl = go.AddComponent<DragonBreathFx>();
            ctrl.Init();
            return ctrl;
        }

        internal static void AddSmokePuff(Transform parent, Color c0, Color c1, int count, float sMin, float sMax,
            float szMin, float szMax, float lMin, float lMax, float radius)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lMax;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = c0;
            main.gravityModifier = -0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 4;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.6f), new GradientColorKey(c1, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(c0.a, 0.2f), new GradientAlphaKey(c1.a, 0.65f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.45f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.SmokeAlpha;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        // ── 내부 헬퍼 ─────────────────────────────────────────────────

        static Bounds GetVisualBounds(Transform root)
        {
            Bounds b = default;
            bool any = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return any ? b : new Bounds(root.position + Vector3.up * 1.2f, Vector3.one * 2f);
        }

        internal static Gradient FadeGradient(Color c0, Color c1)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.45f), new GradientColorKey(c1, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>섬광은 화면을 하얗게 날리지 않도록 최대 불투명도를 낮춘다.</summary>
        internal static Gradient FlashGradient(Color c0, Color c1)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.4f), new GradientColorKey(c1, 1f) },
                new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.4f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        internal static void AddFlash(Transform parent, Color c0, Color c1, float size, float duration, Material mat)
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
            col.color = FlashGradient(c0, c1);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1.1f), new Keyframe(1f, 0.1f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        internal static void AddRing(Transform parent, Color color, float startSize, float endSize, float duration, bool horizontal)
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
            col.color = FadeGradient(Core(color), color);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.RingAdditive;
            r.renderMode = horizontal ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        internal static void AddSparks(Transform parent, Color c0, Color c1, int count, float sMin, float sMax,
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
            sh.radius = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(c0, c1);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1.4f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        // ── 내부 보조 컴포넌트 ────────────────────────────────────────

        sealed class EnemyVfxAutoDestroy : MonoBehaviour
        {
            float dieAt;
            public void Init(float life) => dieAt = Time.time + life;
            void Update() { if (Time.time >= dieAt) Destroy(gameObject); }
            void OnDestroy() => Untrack(gameObject);
        }

        sealed class PhaseBarrierAnim : MonoBehaviour
        {
            Boss boss;
            Renderer dome;
            ParticleSystem ps;
            float duration, elapsed, baseScale;
            MaterialPropertyBlock mpb;

            public void Init(Boss b, Renderer r, ParticleSystem p, float dur, float scale)
            {
                boss = b; dome = r; ps = p; duration = Mathf.Max(0.2f, dur); baseScale = scale;
                mpb = new MaterialPropertyBlock();
            }

            void Update()
            {
                if (boss == null || boss.IsDead) { Destroy(gameObject); return; }
                elapsed += Time.deltaTime * Enemy.TimeScale;
                float t = Mathf.Clamp01(elapsed / duration);
                bool active = boss.Transitioning && t < 1f;

                float pulse = 1f + 0.03f * Mathf.Sin(Time.time * 12f);
                if (dome != null)
                {
                    dome.transform.localScale = Vector3.one * (baseScale * pulse);
                    float alpha = active ? (0.24f + 0.06f * Mathf.Sin(Time.time * 10f)) : Mathf.Max(0f, 0.24f * (1f - (elapsed - duration) / 0.25f));
                    Color c = new Color(0.30f, 0.09f, 0.52f, alpha * 1.4f);   // 짙은 보라 장막
                    mpb.SetColor("_BaseColor", c);
                    mpb.SetColor("_Color", c);
                    dome.SetPropertyBlock(mpb);
                }

                if (!active)
                {
                    if (ps != null && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    if (elapsed >= duration + 0.35f) Destroy(gameObject);
                }
            }

            void OnDestroy() => Untrack(gameObject);
        }

        /// <summary>순수 파티클로 타오르는 흑마법 구체 컨트롤러 (패링 반사 시 색상 변경 지원).</summary>
        public sealed class DarkFlameOrbFx : MonoBehaviour
        {
            ParticleSystem darkCorePs, flamePs, sparkPs;

            public void Init(float diameter, Color primary, Color accent)
            {
                float r = Mathf.Max(0.15f, diameter * 0.5f);

                // 1. 짙고 어두운 흑마법 코어 (Alpha-blend 연기 구름이 중심에 빽빽히 뭉쳐 타오름)
                darkCorePs = MakeLayer("DarkCore", VfxAssets.SmokeAlpha, true, 0.24f, 0.36f, 0.2f, 0.7f,
                    diameter * 0.85f, diameter * 1.25f, new Color(0.10f, 0.02f, 0.16f, 0.92f), r * 0.35f, 45f, false);

                // 2. 활활 타오르는 밝은 흑염 외곽 + 이동 잔상
                flamePs = MakeLayer("DarkFlame", VfxAssets.GlowAdditive, true, 0.20f, 0.34f, 0.4f, 1.4f,
                    diameter * 0.65f, diameter * 1.15f, primary, r * 0.45f, 65f, true);

                // 3. 주변으로 튀는 작은 흑마법 불티
                sparkPs = MakeLayer("DarkSparks", VfxAssets.SparkAdditive, true, 0.18f, 0.32f, 1.0f, 2.6f,
                    diameter * 0.18f, diameter * 0.34f, accent, r * 0.55f, 35f, true);

                SetColor(primary, accent, false);
            }

            public void SetColor(Color primary, Color accent, bool brightCore = true)
            {
                if (darkCorePs != null)
                {
                    var m = darkCorePs.main;
                    m.startColor = brightCore
                        ? new Color(primary.r * 0.45f, primary.g * 0.55f, primary.b * 0.7f, 0.85f)
                        : new Color(0.10f, 0.02f, 0.16f, 0.94f);
                }
                if (flamePs != null)
                {
                    var m = flamePs.main;
                    m.startColor = primary;
                    var col = flamePs.colorOverLifetime;
                    col.color = FadeGradient(accent, primary);
                }
                if (sparkPs != null)
                {
                    var m = sparkPs.main;
                    m.startColor = accent;
                }
            }

            ParticleSystem MakeLayer(string name, Material mat, bool loop, float lMin, float lMax,
                float sMin, float sMax, float szMin, float szMax, Color c, float radius, float rate, bool worldSpace)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = loop;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
                main.startSpeed = new ParticleSystem.MinMaxCurve(sMin, sMax);
                main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = c;
                main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
                main.maxParticles = 70;

                var em = ps.emission;
                em.rateOverTime = rate;

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = radius;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                col.color = FadeGradient(c, c);

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.85f), new Keyframe(0.4f, 1.05f), new Keyframe(1f, 0.15f)));

                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ps.Play();
                return ps;
            }
        }

        /// <summary>35층 드래곤 부채꼴 브레스: 범위 안을 빽빽하고 진한 화염·불똥으로 가득 채운다.</summary>
        public sealed class DragonBreathFx : MonoBehaviour
        {
            ParticleSystem denseBodyPs, brightFlamePs, emberPs;

            public void Init()
            {
                // 1. 빽빽하고 진한 화염 바탕 구름 (Alpha-Blend로 밀도감 확보)
                denseBodyPs = MakeStream("BreathDenseBody", VfxAssets.SmokeAlpha, 150f, 0.55f, 0.78f,
                    22f, 29f, 1.6f, 3.4f, new Color(0.70f, 0.14f, 0.03f, 0.90f), new Color(0.10f, 0.03f, 0.02f, 0.80f), false);   // 진한 불길이 검은 그을음으로 식는다

                // 2. 눈부시게 타오르는 밝은 주황·노랑 화염 (Additive로 열기·발광 강조)
                brightFlamePs = MakeStream("BreathBrightFlame", VfxAssets.GlowAdditive, 180f, 0.45f, 0.68f,
                    24f, 33f, 1.5f, 3.2f, new Color(1f, 0.66f, 0.28f, 1f), FireRed, false);

                // 3. 고속으로 날아가는 뜨거운 불똥
                emberPs = MakeStream("BreathEmbers", VfxAssets.GlowAdditive, 95f, 0.40f, 0.75f,
                    26f, 38f, 0.18f, 0.42f, new Color(1f, 0.72f, 0.40f, 1f), FireOrange, true);

                StopBreath();
            }

            public void PlayBreath(Vector3 origin, Quaternion rot, float coneAngleDeg, float range)
            {
                transform.SetPositionAndRotation(origin, rot);
                ConfigureStream(denseBodyPs, coneAngleDeg, range);
                ConfigureStream(brightFlamePs, coneAngleDeg, range);
                ConfigureStream(emberPs, coneAngleDeg * 1.05f, range);
                if (!denseBodyPs.isPlaying) denseBodyPs.Play();
                if (!brightFlamePs.isPlaying) brightFlamePs.Play();
                if (!emberPs.isPlaying) emberPs.Play();
            }

            public void UpdatePose(Vector3 origin, Quaternion rot, float coneAngleDeg, float range)
            {
                transform.SetPositionAndRotation(origin, rot);
                ConfigureStream(denseBodyPs, coneAngleDeg, range);
                ConfigureStream(brightFlamePs, coneAngleDeg, range);
                ConfigureStream(emberPs, coneAngleDeg * 1.05f, range);
            }

            public void StopBreath()
            {
                if (denseBodyPs != null && denseBodyPs.isPlaying) denseBodyPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (brightFlamePs != null && brightFlamePs.isPlaying) brightFlamePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (emberPs != null && emberPs.isPlaying) emberPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            void ConfigureStream(ParticleSystem ps, float coneAngleDeg, float range)
            {
                if (ps == null) return;
                float half = Mathf.Clamp(coneAngleDeg * 0.5f, 8f, 45f);
                var sh = ps.shape;
                sh.angle = half;
                // 사거리에 맞춰 수명 자동 조절 (속도 ~28 m/s 기준)
                float avgSpeed = 28f;
                float life = Mathf.Clamp(range / avgSpeed, 0.35f, 1.1f);
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.85f, life * 1.15f);
            }

            ParticleSystem MakeStream(string name, Material mat, float rate, float lMin, float lMax,
                float sMin, float sMax, float szMin, float szMax, Color c0, Color c1, bool stretch)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
                main.startSpeed = new ParticleSystem.MinMaxCurve(sMin, sMax);
                main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = c0;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 320;

                var em = ps.emission;
                em.rateOverTime = rate;

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 35f;
                sh.radius = 0.65f;
                // 부채꼴이 수평으로 넓게 퍼지고 위아래로는 바닥~4m를 꽉 채우도록 Y 스케일 압축
                sh.scale = new Vector3(1f, 0.32f, 1f);

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.55f), new GradientColorKey(c1, 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.95f, 0.65f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.45f), new Keyframe(0.5f, 1.15f), new Keyframe(1f, 1.55f)));

                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat;
                if (stretch)
                {
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.045f;
                    r.lengthScale = 1.6f;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return ps;
            }
        }
    }
}
