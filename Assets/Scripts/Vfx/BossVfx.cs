using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 보스별 시그니처 이펙트 팩토리 (M6 이펙트 3·4단계, 05 12.10).
    /// 옥상 장검 기사(갑옷 틈 영혼·차징 기 흡수·차징 종베기·맵 전체 회전베기·반격·도약),
    /// 대마법사(배리어 오라/파괴/맵 폭발/회복·얼음 창 파편), 고스트(유령 안개·돌풍·영체 폭발), 라이프코어(하늘 레이저·빛 벽·구역 폭발·배리어),
    /// 보스 공용(검 궤적, 그림자 순간이동, 쌍검 회오리, 땅 충격, 드래곤 꼬리·포효)을 담당한다.
    /// 톤은 다크판타지: 흰 섬광 대신 같은 계열의 옅은 색(EnemyVfx.Core)에서 시작하고 큰 효과 밑에는 검은 연기를 깐다.
    /// CombatVfx.DestroyAll() 호출 시 함께 정리된다.
    /// </summary>
    public static class BossVfx
    {
        static readonly List<GameObject> Active = new List<GameObject>();

        public static readonly Color SoulViolet = new Color(0.46f, 0.16f, 0.80f, 1f);
        public static readonly Color SoulBright = new Color(0.66f, 0.40f, 0.94f, 1f);
        public static readonly Color GhostMist = new Color(0.46f, 0.58f, 0.66f, 0.50f);
        public static readonly Color GhostWisp = new Color(0.58f, 0.72f, 0.80f, 1f);
        public static readonly Color HealGreen = new Color(0.30f, 0.62f, 0.42f, 1f);   // 생기를 빨아들이는 탁한 녹색
        /// <summary>10층 쌍검 기사 검 궤적: 푸른 안광에 맞춘 차가운 강철빛</summary>
        public static readonly Color ColdSteel = new Color(0.30f, 0.46f, 0.70f, 1f);
        public static readonly Color IceBlue = new Color(0.50f, 0.68f, 0.82f, 1f);
        public static readonly Color CoreCrimson = new Color(0.66f, 0.08f, 0.24f, 1f);  // 라이프코어 붉은 정육면체 레이저

        /// <summary>보스 아레나 반지름(20 m)보다 조금 넓은 맵 전체 효과 반지름.</summary>
        public const float ArenaFxRadius = 22f;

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

        static Transform Child(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static void Untrack(GameObject go) => Active.Remove(go);

        static Color Core(Color c) => EnemyVfx.Core(c);
        static Gradient FadeGradient(Color c0, Color c1) => EnemyVfx.FadeGradient(c0, c1);
        static void AddFlash(Transform p, Color c0, Color c1, float size, float duration, Material mat) => EnemyVfx.AddFlash(p, c0, c1, size, duration, mat);
        static void AddRing(Transform p, Color c, float s0, float s1, float duration, bool horizontal) => EnemyVfx.AddRing(p, c, s0, s1, duration, horizontal);
        static void AddSparks(Transform p, Color c0, Color c1, int count, float sMin, float sMax, float szMin, float szMax, float lMin, float lMax, float gravity)
            => EnemyVfx.AddSparks(p, c0, c1, count, sMin, sMax, szMin, szMax, lMin, lMax, gravity);
        static void AddVoidSmoke(Transform p, float radius, int count, float szMin, float szMax, float lMin = 0.6f, float lMax = 1.25f)
            => EnemyVfx.AddVoidSmoke(p, radius, count, szMin, szMax, lMin, lMax);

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

        /// <summary>차징(5초) 동안 주변에서 보라 기가 빨려 들어가는 집중 이펙트.</summary>
        public static KnightChargeFx AttachKnightCharge(Transform knight)
        {
            var go = new GameObject("Vfx_KnightCharge");
            go.transform.SetParent(knight, false);
            go.transform.localPosition = Vector3.up * 0.4f;
            var ctrl = go.AddComponent<KnightChargeFx>();
            ctrl.Init();
            return ctrl;
        }

        /// <summary>일격으로 차징을 파훼했을 때 터지는 황금·청백 파훼 충격파 (플레이어 쪽 성공이라 플레이어 색을 쓴다).</summary>
        public static void SpawnChargeBreak(Vector3 chest)
        {
            var root = CreateRoot("Vfx_ChargeBreak", chest, Quaternion.identity, 0.95f);
            AddFlash(root.transform, Core(CombatVfx.StrikeGold), CombatVfx.StrikeGold, 3.2f, 0.25f, VfxAssets.SparkAdditive);
            AddRing(root.transform, CombatVfx.StrikeGold, 0.5f, 7.5f, 0.35f, false);
            AddRing(root.transform, CombatVfx.ParryCyan, 0.4f, 6.0f, 0.30f, true);
            AddSparks(root.transform, CombatVfx.StrikeGold, CombatVfx.ParryCyan, 36, 5.5f, 14.0f, 0.14f, 0.32f, 0.32f, 0.65f, 0.5f);
            // 흩어지는 검은 기운 (모으던 흑마법이 깨져 흩어짐)
            AddVoidSmoke(root.transform, 0.9f, 14, 0.9f, 1.9f, 0.5f, 0.9f);
        }

        /// <summary>차징 종베기: 맵 끝(40 m)까지 바닥과 공중을 가르며 쇄도하는 거대한 수직 검광.</summary>
        public static void SpawnChargeVerticalSlash(Vector3 feetPos, Vector3 forward, float length, float width, bool phase3)
        {
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(forward);
            var root = CreateRoot("Vfx_ChargeVerticalSlash", feetPos + Vector3.up * 0.12f, rot, 1.4f);

            Color cMain = phase3 ? EnemyVfx.DarkMagenta : SoulViolet;
            Color cCore = Core(phase3 ? EnemyVfx.DarkPurple : SoulBright);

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
            var ps = MakeBurst(root.transform, "SlashGroundTrail", new Vector3(0f, 0.25f, length * 0.45f), 95, 0.8f,
                0.35f, 0.75f, 4.5f, 11.0f, 0.22f, 0.55f, cMain, 0.8f, VfxAssets.GlowAdditive, true);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(width * 0.9f, 0.4f, length * 0.9f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(3.5f, 8.5f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            colLife.color = FadeGradient(cCore, cMain);
            ps.Play();

            // 3. 갈라진 자리에서 피어오르는 검은 기운
            AddBoxSmoke(root.transform, new Vector3(0f, 0.2f, length * 0.45f), new Vector3(width * 0.8f, 0.3f, length * 0.9f),
                34, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 1.2f, 2.6f, 0.6f, 1.2f);
        }

        /// <summary>차징 뒤 맵 전체 회전베기: 보스 중심에서 맵 끝까지 360° 휩쓰는 초대형 검기 폭풍.</summary>
        public static void SpawnArenaSpinSlash(Vector3 feetPos, float arenaRadius, bool phase3)
        {
            var root = CreateRoot("Vfx_ArenaSpinSlash", feetPos + Vector3.up * 1.3f, Quaternion.identity, 1.4f);
            Color cMain = phase3 ? EnemyVfx.DarkMagenta : SoulViolet;
            Color cSub = phase3 ? EnemyVfx.DarkPurple : SoulBright;

            // 다중 수평 검광 충격파 링
            AddRing(root.transform, Core(cSub), 2.0f, arenaRadius * 2.1f, 0.36f, true);
            AddRing(root.transform, cMain, 2.5f, arenaRadius * 2.25f, 0.48f, true);
            AddRing(root.transform, cSub, 1.5f, arenaRadius * 1.85f, 0.42f, true);
            AddFlash(root.transform, Core(cSub), cMain, 5.0f, 0.28f, VfxAssets.SparkAdditive);

            // 360° 사방으로 휘몰아치는 검기 폭풍 스파크
            var ps = MakeBurst(root.transform, "SpinStormSparks", Vector3.zero, 125, 0.9f,
                0.40f, 0.85f, 18f, 38f, 0.24f, 0.52f, cSub, 0f, VfxAssets.GlowAdditive, true);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 1.2f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(cSub), cMain);
            ps.Play();

            // 휩쓸려 퍼지는 검은 기운
            var smoke = Child(root.transform, "SpinSoot", Vector3.down * 1.2f);
            EnemyVfx.AddSmokePuff(smoke, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 30, 6f, 14f, 1.6f, 3.2f, 0.6f, 1.1f, 2.5f);
        }

        /// <summary>장검 기사 반격 발동 폭발 (반지름 10 m 강렬한 보라 원형 검기 폭발).</summary>
        public static void SpawnCounterBlast(Vector3 feetPos, float radius)
        {
            var root = CreateRoot("Vfx_CounterBlast", feetPos + Vector3.up * 1.1f, Quaternion.identity, 1.2f);
            AddFlash(root.transform, Core(SoulBright), EnemyVfx.DarkPurple, 4.0f, 0.25f, VfxAssets.SparkAdditive);
            AddRing(root.transform, Core(SoulViolet), 1.0f, radius * 2.05f, 0.28f, true);
            AddRing(root.transform, EnemyVfx.DarkPurple, 1.4f, radius * 2.15f, 0.38f, true);
            AddSparks(root.transform, SoulBright, EnemyVfx.DarkPurple, 55, 8.0f, 20.0f, 0.16f, 0.36f, 0.30f, 0.62f, 0.35f);
            var smoke = Child(root.transform, "CounterSoot", Vector3.down);
            EnemyVfx.AddSmokePuff(smoke, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 24, 4f, 9f, 1.2f, 2.6f, 0.5f, 1.0f, 1.5f);
        }

        /// <summary>장검 기사 도약 내려찍기 착지 충격.</summary>
        public static void SpawnLeapSlam(Vector3 feetPos, float radius)
        {
            var root = CreateRoot("Vfx_LeapSlam", feetPos + Vector3.up * 0.12f, Quaternion.identity, 1.2f);
            AddRing(root.transform, SoulViolet, 0.6f, radius * 2.2f, 0.32f, true);
            AddSparks(root.transform, SoulBright, EnemyVfx.DarkPurple, 26, 4.0f, 10.5f, 0.12f, 0.26f, 0.26f, 0.55f, 1.2f);
            AddDebris(root.transform, 14, 0.08f, 0.22f, 4f, 9f, new Color(0.10f, 0.07f, 0.12f, 1f), new Color(0.24f, 0.20f, 0.26f, 1f), radius * 0.5f);
            AddVoidSmoke(root.transform, radius * 0.7f, 14, 0.9f, 2.0f, 0.5f, 1.0f);
        }

        // ================= 2. 보스 공용: 검 궤적·그림자 순간이동·회오리·땅 충격 =================

        /// <summary>
        /// 검 소품에 검 궤적을 단다. 칼끝이 minSpeed(m/s)보다 빠르게 움직일 때만 리본이 남는다(휘두를 때만 보임).
        /// 리본은 두 겹: 검은 기운(알파 블렌드) 위에 어둡게 빛나는 날 끝(가산). 손잡이·칼끝은 메시 경계에서 자동으로 찾는다.
        /// </summary>
        public static BladeTrailFx AttachBladeTrail(Transform blade, Color edge, float minSpeed = 7f, float life = 0.16f)
        {
            if (blade == null) return null;
            var existing = blade.GetComponent<BladeTrailFx>();
            if (existing != null) return existing;
            if (!TryBladeEnds(blade, out Vector3 baseLocal, out Vector3 tipLocal)) return null;
            var fx = blade.gameObject.AddComponent<BladeTrailFx>();
            fx.Init(baseLocal, tipLocal, edge, minSpeed, life);
            return fx;
        }

        static bool TryBladeEnds(Transform blade, out Vector3 baseLocal, out Vector3 tipLocal)
        {
            baseLocal = tipLocal = Vector3.zero;
            Bounds lb;
            Transform src;
            var mf = blade.GetComponentInChildren<MeshFilter>(true);
            if (mf != null && mf.sharedMesh != null) { lb = mf.sharedMesh.bounds; src = mf.transform; }
            else
            {
                var smr = blade.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr == null) return false;
                lb = smr.localBounds;
                src = smr.transform;
            }
            // 메시 경계 상자의 꼭짓점 8개를 검 루트 좌표로 옮겨 가장 긴 축(칼날 방향)을 찾는다
            Bounds bb = default;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = blade.InverseTransformPoint(src.TransformPoint(c));
                if (i == 0) bb = new Bounds(p, Vector3.zero); else bb.Encapsulate(p);
            }
            Vector3 size = bb.size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            Vector3 half = Vector3.zero;
            half[axis] = bb.extents[axis];
            Vector3 e1 = bb.center + half, e2 = bb.center - half;
            // 쥔 곳(부모: 손 뼈 또는 쥐는 축)에서 먼 쪽이 칼끝
            Vector3 grip = blade.parent != null ? blade.parent.position : blade.position;
            bool e1Tip = (blade.TransformPoint(e1) - grip).sqrMagnitude >= (blade.TransformPoint(e2) - grip).sqrMagnitude;
            tipLocal = e1Tip ? e1 : e2;
            Vector3 hilt = e1Tip ? e2 : e1;
            baseLocal = Vector3.Lerp(hilt, tipLocal, 0.3f);   // 자루·코등이는 빼고 날 부분만
            return true;
        }

        /// <summary>그림자 순간이동: 사라지거나 나타나는 자리에 검은 연기 기둥 + 위로 흩어지는 불티 + 바닥 고리.</summary>
        public static void SpawnShadowBlink(Vector3 feet, float height, Color glow)
        {
            var root = CreateRoot("Vfx_ShadowBlink", new Vector3(feet.x, feet.y + 0.05f, feet.z), Quaternion.identity, 1.5f);
            AddRing(root.transform, glow, 0.3f, 3.0f, 0.32f, true);
            EnemyVfx.AddSmokePuff(root.transform, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 18, 1.4f, 4.2f, 0.7f, 1.6f, 0.45f, 0.95f, 0.55f);
            AddVoidSmoke(root.transform, 0.9f, 10, 0.9f, 1.8f, 0.5f, 1.0f);
            var mid = Child(root.transform, "Embers", Vector3.up * (height * 0.5f));
            AddSparks(mid, Core(glow), glow, 18, 1.2f, 4.0f, 0.07f, 0.16f, 0.35f, 0.75f, -0.6f);
        }

        /// <summary>
        /// 땅 충격: 고리 + 튀는 파편 + 먼지(바위·뼈) 또는 검은 연기와 불티(흑마법).
        /// 골렘 펀치·던진 돌, 쌍검 기사 마지막 내려찍기, 장검 기사 충격파, 드래곤 앞발·착지에 쓴다.
        /// </summary>
        public static void SpawnGroundImpact(Vector3 ground, float radius, ImpactStyle style, Color glow)
        {
            radius = Mathf.Max(0.5f, radius);
            var root = CreateRoot("Vfx_GroundImpact", new Vector3(ground.x, ground.y + 0.08f, ground.z), Quaternion.identity, 1.5f);
            int chunks = Mathf.Clamp(Mathf.RoundToInt(radius * 9f), 10, 44);
            float chunkMin = Mathf.Clamp(radius * 0.04f, 0.06f, 0.16f), chunkMax = Mathf.Clamp(radius * 0.10f, 0.14f, 0.40f);
            int puffs = Mathf.Clamp(Mathf.RoundToInt(radius * 4f), 8, 30);
            float pMin = Mathf.Clamp(radius * 0.25f, 0.7f, 2.4f), pMax = Mathf.Clamp(radius * 0.5f, 1.4f, 4.2f);

            switch (style)
            {
                case ImpactStyle.Dark:
                    AddRing(root.transform, glow, radius * 0.3f, radius * 2.1f, 0.32f, true);
                    AddSparks(root.transform, Core(glow), glow, Mathf.Clamp(chunks, 14, 36), radius * 0.8f + 3f, radius * 1.6f + 7f, 0.10f, 0.24f, 0.28f, 0.6f, 1.0f);
                    AddDebris(root.transform, chunks, chunkMin, chunkMax, 3.5f, 9f, new Color(0.08f, 0.06f, 0.10f, 1f), new Color(0.22f, 0.18f, 0.24f, 1f), radius * 0.5f);
                    AddVoidSmoke(root.transform, radius * 0.75f, puffs, pMin, pMax, 0.55f, 1.15f);
                    break;
                case ImpactStyle.Bone:
                    AddRing(root.transform, new Color(0.42f, 0.36f, 0.30f, 0.8f), radius * 0.3f, radius * 2.0f, 0.36f, true);
                    AddDebris(root.transform, chunks, chunkMin, chunkMax, 3.5f, 9f, new Color(0.52f, 0.48f, 0.40f, 1f), new Color(0.30f, 0.28f, 0.25f, 1f), radius * 0.6f);
                    EnemyVfx.AddSmokePuff(root.transform, EnemyVfx.AshDust, EnemyVfx.AshDustFade, puffs, 0.6f, 2.4f, pMin, pMax, 0.6f, 1.25f, radius * 0.8f);
                    if (glow.a > 0.01f) AddSparks(root.transform, Core(glow), glow, 14, 3f, 8f, 0.08f, 0.18f, 0.25f, 0.5f, 1.2f);
                    break;
                default:   // Stone
                    AddRing(root.transform, new Color(0.40f, 0.35f, 0.30f, 0.8f), radius * 0.3f, radius * 2.0f, 0.34f, true);
                    AddDebris(root.transform, chunks, chunkMin, chunkMax, 4f, 10f, new Color(0.40f, 0.37f, 0.33f, 1f), new Color(0.22f, 0.21f, 0.19f, 1f), radius * 0.5f);
                    EnemyVfx.AddSmokePuff(root.transform, EnemyVfx.AshDust, EnemyVfx.AshDustFade, puffs, 0.6f, 2.4f, pMin, pMax, 0.55f, 1.1f, radius * 0.8f);
                    if (glow.a > 0.01f)
                    {
                        AddSparks(root.transform, Core(glow), glow, 16, 3f, 8f, 0.08f, 0.18f, 0.25f, 0.5f, 1.0f);
                        AddVoidSmoke(root.transform, radius * 0.5f, puffs / 2, pMin, pMax, 0.5f, 1.0f);
                    }
                    break;
            }
        }

        public enum ImpactStyle { Stone, Dark, Bone }

        /// <summary>쌍검 회오리·검무: 보스를 따라다니며 도는 검은 기운 소용돌이 + 검광 줄기. Play/Stop으로 켠다.</summary>
        public static BladeVortexFx AttachBladeVortex(Transform owner, float radius, Color glow)
        {
            var go = new GameObject("Vfx_BladeVortex");
            Active.Add(go);
            var fx = go.AddComponent<BladeVortexFx>();
            fx.Init(owner, radius, glow);
            return fx;
        }

        /// <summary>40층 페이즈 전환 검무: 피격 범위 전체 허공에 번쩍이는 칼날 스크래치 참격.</summary>
        public static void SpawnDanceScratch(Vector3 center, float radius, Color glow)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(1.5f, Mathf.Max(2f, radius * 0.96f));
            Vector3 pos = center + new Vector3(Mathf.Cos(ang) * dist, Random.Range(0.45f, 3.1f), Mathf.Sin(ang) * dist);
            Quaternion rot = Random.rotation;
            var root = CreateRoot("Vfx_DanceScratch", pos, rot, 0.32f);
            root.AddComponent<VfxDanceScratch>().Init(glow);
        }

        // ================= 3. 대마법사·라이프코어 배리어 / 폭발 / 레이저 =================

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
            col.color = FadeGradient(Core(color), color);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>배리어 파괴 시 사방으로 산산조각 나는 마력 파편·섬광 (플레이어가 깬 것이라 패링 색을 섞는다).</summary>
        public static void SpawnBarrierShatter(Vector3 center, float radius)
        {
            var root = CreateRoot("Vfx_BarrierShatter", center, Quaternion.identity, 1.1f);
            AddFlash(root.transform, Core(CombatVfx.ParryCyan), EnemyVfx.DarkPurple, radius * 2.0f, 0.22f, VfxAssets.SparkAdditive);
            AddRing(root.transform, CombatVfx.ParryCyan, radius * 0.8f, radius * 3.2f, 0.30f, false);
            AddSparks(root.transform, CombatVfx.ParryCyan, EnemyVfx.DarkPurple, 38, 5.5f, 13.5f, 0.14f, 0.30f, 0.32f, 0.65f, 1.3f);
            EnemyVfx.AddSmokePuff(root.transform, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 16, 2f, 5f, 0.8f, 1.8f, 0.5f, 1.0f, radius * 0.5f);
        }

        /// <summary>대마법사 2페이즈·라이프코어 배리어 시간 초과 맵 전체 마력 폭발.</summary>
        public static void SpawnArenaMagicBlast(Vector3 center, float radius)
        {
            var root = CreateRoot("Vfx_ArenaMagicBlast", new Vector3(center.x, 0.3f, center.z), Quaternion.identity, 1.6f);
            AddFlash(root.transform, Core(EnemyVfx.DarkPurple), EnemyVfx.DarkPurple, 6.0f, 0.32f, VfxAssets.GlowAdditive);
            AddRing(root.transform, Core(EnemyVfx.DarkPurple), 1.5f, radius * 2.1f, 0.42f, true);
            AddRing(root.transform, EnemyVfx.DarkPurple, 2.0f, radius * 2.2f, 0.55f, true);
            AddSparks(root.transform, EnemyVfx.DarkMagenta, EnemyVfx.DarkPurple, 70, 10f, 24f, 0.20f, 0.45f, 0.40f, 0.85f, 0.6f);
            // 맵을 덮으며 퍼지는 검은 연기
            EnemyVfx.AddSmokePuff(root.transform, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 44, 8f, 18f, 2.0f, 4.2f, 0.7f, 1.4f, 3f);
            AddVoidSmoke(root.transform, radius * 0.75f, 36, 2.0f, 4.0f, 0.8f, 1.4f);
        }

        /// <summary>대마법사 1페이즈 배리어 회복 시 솟아오르는 탁한 녹색 생기 흡수 입자.</summary>
        public static void SpawnHealBurst(Vector3 pos)
        {
            var root = CreateRoot("Vfx_HealBurst", pos + Vector3.up * 0.4f, Quaternion.identity, 0.95f);
            AddRing(root.transform, HealGreen, 0.5f, 3.4f, 0.42f, true);
            AddSparks(root.transform, Core(HealGreen), HealGreen, 26, 2.2f, 5.5f, 0.14f, 0.28f, 0.40f, 0.80f, -0.6f);
        }

        /// <summary>라이프코어 하늘 레이저 기둥 낙하: 하늘에서 내리꽂는 붉은 빛 기둥 + 착탄 충격 + 검은 연기.</summary>
        public static void SpawnLaserStrike(Vector3 groundPos, float radius)
        {
            var root = CreateRoot("Vfx_LaserStrike", groundPos + Vector3.up * 0.12f, Quaternion.identity, 1.1f);
            const float beamHeight = 16f;
            // 빛 기둥: 엇갈린 두 장 + 가는 코어
            for (int i = 0; i < 2; i++)
                MakeBeamQuad(root.transform, new Vector3(0f, beamHeight * 0.5f, 0f), Quaternion.Euler(0f, i * 90f, 0f),
                    radius * 1.5f, beamHeight, CoreCrimson, 0.32f);
            MakeBeamQuad(root.transform, new Vector3(0f, beamHeight * 0.5f, 0f), Quaternion.Euler(0f, 45f, 0f),
                radius * 0.45f, beamHeight, Core(CoreCrimson), 0.22f);

            AddFlash(root.transform, Core(CoreCrimson), EnemyVfx.DarkMagenta, radius * 1.6f, 0.22f, VfxAssets.SparkAdditive);
            AddRing(root.transform, EnemyVfx.DarkPurple, radius * 0.4f, radius * 2.2f, 0.30f, true);
            AddSparks(root.transform, Core(CoreCrimson), EnemyVfx.DarkPurple, 24, 4.5f, 11.0f, 0.14f, 0.28f, 0.25f, 0.55f, 0.8f);
            AddVoidSmoke(root.transform, radius * 0.7f, 10, 0.8f, 1.8f, 0.5f, 1.0f);
        }

        /// <summary>
        /// 라이프코어 빛 기둥: 코어에서 맵 끝까지 뻗는 붉은 빛의 벽(세운 면 + 바닥 선 + 위로 솟는 불티).
        /// center는 벽 가운데 바닥, dir은 벽이 뻗는 방향.
        /// </summary>
        public static void SpawnLaserWall(Vector3 center, Vector3 dir, float length, float width, float height)
        {
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            var root = CreateRoot("Vfx_LaserWall", new Vector3(center.x, 0.05f, center.z), Quaternion.LookRotation(dir), 1.0f);

            // 세운 빛의 면: 가로(U)가 높이, 세로(V)가 길이
            MakeBeamQuad(root.transform, new Vector3(0f, height * 0.5f, 0f), Quaternion.LookRotation(Vector3.right, Vector3.forward),
                height, length, CoreCrimson, 0.38f);
            // 바닥에 그어진 밝은 선: 가로가 폭
            MakeBeamQuad(root.transform, new Vector3(0f, 0.04f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.forward),
                width * 1.3f, length, Core(CoreCrimson), 0.38f);

            // 벽을 따라 위로 솟는 불티
            int count = Mathf.Clamp(Mathf.RoundToInt(length * 2.5f), 20, 70);
            var ps = MakeBurst(root.transform, "WallSparks", Vector3.zero, count, 0.3f, 0.3f, 0.6f, 0f, 0f, 0.12f, 0.26f,
                Core(CoreCrimson), -0.2f, VfxAssets.GlowAdditive, true);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(width * 0.8f, 0.2f, length);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(8f, 16f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(CoreCrimson), EnemyVfx.DarkPurple);
            ps.Play();

            AddBoxSmoke(root.transform, Vector3.zero, new Vector3(width, 0.2f, length), Mathf.Clamp(count / 2, 10, 30),
                EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 0.8f, 1.8f, 0.4f, 0.9f);
        }

        /// <summary>
        /// 라이프코어 바닥 구역이 터질 때 구역 모양(도넛·부채꼴 메시) 그대로 솟는 불티 + 검은 연기.
        /// zone은 MeshFilter를 가진 구역 표시 오브젝트.
        /// </summary>
        public static void SpawnZoneMeshBurst(GameObject zone, Color glow)
        {
            if (zone == null) return;
            var mf = zone.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            Transform zt = zone.transform;
            var root = CreateRoot("Vfx_ZoneMeshBurst", zt.position, zt.rotation, 1.1f);
            root.transform.localScale = zt.lossyScale;

            Vector3 size = Vector3.Scale(mf.sharedMesh.bounds.size, zt.lossyScale);
            float area = Mathf.Max(1f, size.x * size.z);
            int sparks = Mathf.Clamp(Mathf.RoundToInt(area * 0.35f), 16, 110);

            var ps = MakeBurst(root.transform, "ZoneSparks", Vector3.zero, sparks, 0.3f, 0.25f, 0.55f, 0f, 0f, 0.14f, 0.30f,
                Core(glow), -0.3f, VfxAssets.GlowAdditive, true);
            ConfigureMeshShape(ps, mf.sharedMesh);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(4f, 9f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(glow), glow);
            ps.Play();

            var smoke = MakeBurst(root.transform, "ZoneSoot", Vector3.zero, Mathf.Clamp(sparks / 3, 6, 36), 0.9f, 0.5f, 0.95f, 0f, 0f, 1.0f, 2.2f,
                EnemyVfx.VoidSmoke, -0.15f, VfxAssets.SmokeAlpha, false);
            ConfigureMeshShape(smoke, mf.sharedMesh);
            var svel = smoke.velocityOverLifetime;
            svel.enabled = true;
            svel.space = ParticleSystemSimulationSpace.World;
            svel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            svel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var scol = smoke.colorOverLifetime;
            scol.enabled = true;
            scol.color = SmokeGradient(EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade);
            smoke.Play();
        }

        static void ConfigureMeshShape(ParticleSystem ps, Mesh mesh)
        {
            var main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Shape;   // 구역 크기는 따르고 입자 크기는 그대로
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Mesh;
            sh.meshShapeType = ParticleSystemMeshShapeType.Triangle;
            sh.mesh = mesh;
        }

        /// <summary>대마법사 얼음 창이 땅·벽에 부딪혀 산산조각: 얼음 파편 + 서리 안개 (50층은 보라 흑빙).</summary>
        public static void SpawnIceShatter(Vector3 pos, bool dark)
        {
            Color glow = dark ? EnemyVfx.DarkPurple : IceBlue;
            var root = CreateRoot("Vfx_IceShatter", pos, Quaternion.identity, 1.0f);
            AddFlash(root.transform, Core(glow), glow, 0.9f, 0.14f, VfxAssets.SparkAdditive);
            AddSparks(root.transform, Core(glow), glow, 10, 2.5f, 6f, 0.05f, 0.12f, 0.18f, 0.35f, 1.2f);
            AddDebris(root.transform, 10, 0.05f, 0.13f, 2.5f, 6f,
                dark ? new Color(0.30f, 0.20f, 0.42f, 1f) : new Color(0.62f, 0.72f, 0.80f, 1f),
                dark ? new Color(0.12f, 0.08f, 0.18f, 1f) : new Color(0.34f, 0.44f, 0.54f, 1f), 0.15f);
            EnemyVfx.AddSmokePuff(root.transform,
                dark ? new Color(0.16f, 0.08f, 0.26f, 0.6f) : new Color(0.50f, 0.60f, 0.68f, 0.45f),
                dark ? new Color(0.04f, 0.02f, 0.06f, 0.2f) : new Color(0.20f, 0.25f, 0.30f, 0.15f),
                5, 0.3f, 1.0f, 0.5f, 1.0f, 0.4f, 0.8f, 0.2f);
        }

        // ================= 4. 20층 고스트: 안개·돌풍·영체 폭발 =================

        /// <summary>고스트 본체(또는 유령 손) 주변에 은은히 피어오르는 서늘한 유령 안개.</summary>
        public static ParticleSystem AttachGhostMist(Transform ghost, float radius = 0.65f)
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.75f * radius / 0.65f, 1.45f * radius / 0.65f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = GhostMist;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;

            var em = ps.emission;
            em.rateOverTime = 14f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(GhostMist, 0f), new GradientColorKey(new Color(0.10f, 0.12f, 0.16f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.SmokeAlpha;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>고스트 바람 패턴 발동 시 레인 끝까지 휩쓰는 고속 유령 돌풍 줄기 + 차가운 안개.</summary>
        public static void SpawnGhostWind(Vector3 laneMid, Vector3 laneDir, float width, float length = 42f)
        {
            laneDir.y = 0f;
            laneDir = laneDir.sqrMagnitude > 0.0001f ? laneDir.normalized : Vector3.forward;
            Vector3 startPos = laneMid - laneDir * (length * 0.5f) + Vector3.up * 1.1f;
            Quaternion rot = Quaternion.LookRotation(laneDir);
            var root = CreateRoot("Vfx_GhostWind", startPos, rot, 1.6f);

            // 판정은 레인 전체라서 줄기도 레인 끝까지 간다: 수명 = 길이 / 속도
            const float speedMin = 36f, speedMax = 44f;
            float life = length / ((speedMin + speedMax) * 0.5f);

            var ps = MakeBurst(root.transform, "WindStreaks", Vector3.zero, 80, 0.35f, life * 0.95f, life * 1.05f, speedMin, speedMax, 0.28f, 0.62f,
                new Color(0.62f, 0.74f, 0.82f, 0.7f), 0f, VfxAssets.GlowAdditive, true);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(width * 0.9f, 1.8f, 2.0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(Core(GhostWisp), GhostMist);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.velocityScale = 0.07f;
            r.lengthScale = 2.4f;
            ps.Play();

            // 레인을 따라 밀려가는 차가운 안개
            var mist = MakeBurst(root.transform, "WindMist", Vector3.zero, 32, 0.4f, life * 0.95f, life * 1.1f, speedMin * 0.85f, speedMax * 0.85f, 1.0f, 2.0f,
                new Color(0.36f, 0.44f, 0.52f, 0.5f), 0f, VfxAssets.SmokeAlpha, false);
            var msh = mist.shape;
            msh.shapeType = ParticleSystemShapeType.Box;
            msh.scale = new Vector3(width * 0.9f, 1.4f, 2.0f);
            var mcol = mist.colorOverLifetime;
            mcol.enabled = true;
            mcol.color = SmokeGradient(new Color(0.36f, 0.44f, 0.52f, 0.5f), new Color(0.10f, 0.12f, 0.16f, 0.2f));
            mist.Play();
        }

        /// <summary>고스트 큰 장판·분신 자폭: 차가운 영체가 터지며 흩어지는 안개·넋 불티·고리.</summary>
        public static void SpawnSpectralBurst(Vector3 ground, float radius)
        {
            var root = CreateRoot("Vfx_SpectralBurst", new Vector3(ground.x, ground.y + 0.1f, ground.z), Quaternion.identity, 1.6f);
            AddRing(root.transform, GhostWisp, radius * 0.3f, radius * 2.1f, 0.4f, true);
            AddRing(root.transform, SoulViolet, radius * 0.2f, radius * 1.5f, 0.3f, true);
            int puffs = Mathf.Clamp(Mathf.RoundToInt(radius * 4f), 10, 34);
            EnemyVfx.AddSmokePuff(root.transform, new Color(0.34f, 0.42f, 0.50f, 0.6f), new Color(0.08f, 0.10f, 0.14f, 0.25f),
                puffs, 0.8f, 3.2f, Mathf.Clamp(radius * 0.3f, 0.9f, 2.6f), Mathf.Clamp(radius * 0.55f, 1.6f, 4.0f), 0.8f, 1.5f, radius * 0.8f);
            AddVoidSmoke(root.transform, radius * 0.4f, puffs / 2, 0.8f, 1.8f, 0.6f, 1.1f);
            var mid = Child(root.transform, "Wisps", Vector3.up * 1.0f);
            AddSparks(mid, Core(GhostWisp), SoulViolet, Mathf.Clamp(puffs * 2, 20, 60), 2f, 6f + radius, 0.08f, 0.2f, 0.5f, 1.1f, -0.7f);
        }

        // ================= 5. 35층 드래곤: 꼬리·포효 =================

        /// <summary>드래곤 꼬리 휩쓸기: 몸 둘레로 휘몰아치는 뼛가루 먼지 고리 + 튀는 파편.</summary>
        public static void SpawnTailSweep(Vector3 feet, float radius)
        {
            var root = CreateRoot("Vfx_TailSweep", new Vector3(feet.x, feet.y + 0.1f, feet.z), Quaternion.identity, 1.5f);
            AddRing(root.transform, new Color(0.42f, 0.34f, 0.28f, 0.8f), radius * 0.5f, radius * 2.1f, 0.38f, true);
            var ps = MakeBurst(root.transform, "TailDust", Vector3.zero, 40, 0.5f, 0.7f, 1.3f, 3f, 7f, 1.2f, 2.6f,
                EnemyVfx.AshDust, -0.1f, VfxAssets.SmokeAlpha, false);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.85f;
            sh.radiusThickness = 0.2f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);   // 꼬리가 도는 방향으로 휩쓸림
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = SmokeGradient(EnemyVfx.AshDust, EnemyVfx.AshDustFade);
            ps.Play();
            AddDebris(root.transform, 18, 0.10f, 0.26f, 4f, 9f, new Color(0.52f, 0.48f, 0.40f, 1f), new Color(0.28f, 0.26f, 0.23f, 1f), radius * 0.8f);
        }

        /// <summary>드래곤 포효(피어): 입에서 퍼지는 불길 섞인 충격 고리 + 검은 연기, 발밑에서 맵으로 퍼지는 먼지 고리.</summary>
        public static void SpawnRoarWave(Vector3 mouth, Vector3 feet, Vector3 facing)
        {
            facing.y = 0f;
            Quaternion rot = facing.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(facing.normalized) : Quaternion.identity;
            var root = CreateRoot("Vfx_RoarWave", mouth, rot, 1.6f);
            AddRing(root.transform, EnemyVfx.FireRed, 1.0f, 9f, 0.45f, false);
            AddRing(root.transform, EnemyVfx.DarkMagenta, 0.6f, 14f, 0.65f, false);
            AddSparks(root.transform, Core(EnemyVfx.FireOrange), EnemyVfx.FireRed, 30, 6f, 14f, 0.10f, 0.22f, 0.35f, 0.75f, 0.3f);
            EnemyVfx.AddSmokePuff(root.transform, EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade, 18, 3f, 8f, 1.2f, 2.6f, 0.6f, 1.2f, 0.8f);

            var ground = CreateRoot("Vfx_RoarGround", new Vector3(feet.x, feet.y + 0.1f, feet.z), Quaternion.identity, 1.6f);
            AddRing(ground.transform, new Color(0.40f, 0.30f, 0.24f, 0.8f), 4f, ArenaFxRadius * 2f, 0.9f, true);
            EnemyVfx.AddSmokePuff(ground.transform, EnemyVfx.AshDust, EnemyVfx.AshDustFade, 30, 6f, 14f, 1.4f, 3.0f, 0.7f, 1.3f, 4f);
        }

        // ================= 내부 헬퍼 =================

        static Gradient SmokeGradient(Color c0, Color c1)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.6f), new GradientColorKey(c1, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(c0.a, 0.2f), new GradientAlphaKey(c1.a, 0.65f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>한 번 터지는 파티클 시스템의 공통 설정. shape·속도·색 변화는 호출한 쪽에서 더 정한다.</summary>
        static ParticleSystem MakeBurst(Transform parent, string name, Vector3 localPos, int count, float duration,
            float lMin, float lMax, float sMin, float sMax, float szMin, float szMax, Color color, float gravity, Material mat, bool stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = Mathf.Max(0.05f, duration);
            main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 4;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.05f;
                r.lengthScale = 1.8f;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>상자 영역에서 천천히 피어오르는 연기(검 경로·빛 벽 밑).</summary>
        static void AddBoxSmoke(Transform parent, Vector3 localPos, Vector3 boxScale, int count, Color c0, Color c1,
            float szMin, float szMax, float lMin, float lMax)
        {
            var ps = MakeBurst(parent, "BoxSmoke", localPos, count, lMax, lMin, lMax, 0.3f, 1.4f, szMin, szMax, c0, -0.2f, VfxAssets.SmokeAlpha, false);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxScale;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = SmokeGradient(c0, c1);
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.45f)));
            ps.Play();
        }

        /// <summary>튀는 3D 파편(바위·뼈·흑요석) — 불투명 덩어리 메시가 돌며 떨어진다.</summary>
        static void AddDebris(Transform parent, int count, float szMin, float szMax, float sMin, float sMax, Color c0, Color c1, float radius)
        {
            var ps = MakeBurst(parent, "Debris", Vector3.zero, count, 1.2f, 0.6f, 1.1f, sMin, sMax, szMin, szMax, c0, 2.0f, VfxAssets.ChunkOpaque, false);
            var main = ps.main;
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Hemisphere;
            sh.radius = Mathf.Max(0.1f, radius);
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-10f, 10f);
            rot.y = new ParticleSystem.MinMaxCurve(-10f, 10f);
            rot.z = new ParticleSystem.MinMaxCurve(-10f, 10f);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 0.9f), new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = VfxAssets.ChunkMesh;
            ps.Play();
        }

        static Mesh unitQuad;

        /// <summary>가운데가 원점인 1×1 사각형 (로컬 XY 평면, U = X, V = Y).</summary>
        static Mesh UnitQuad
        {
            get
            {
                if (unitQuad != null) return unitQuad;
                unitQuad = new Mesh { name = "Vfx_UnitQuad" };
                unitQuad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
                unitQuad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                unitQuad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                unitQuad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                unitQuad.RecalculateNormals();
                unitQuad.RecalculateBounds();
                return unitQuad;
            }
        }

        /// <summary>빛 기둥 면: sizeU(밝은 코어가 가운데인 가로) × sizeV(길이), life 동안 가늘어지며 사라진다.</summary>
        static void MakeBeamQuad(Transform parent, Vector3 localPos, Quaternion localRot, float sizeU, float sizeV, Color color, float life)
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(sizeU, sizeV, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = UnitQuad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = VfxAssets.BeamAdditive;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<BeamFade>().Init(color, life);
        }

        // ================= 내부 보조 컴포넌트 =================

        sealed class BossVfxAutoDestroy : MonoBehaviour
        {
            float dieAt;
            public void Init(float life) => dieAt = Time.time + life;
            void Update() { if (Time.time >= dieAt) Destroy(gameObject); }
            void OnDestroy() => Untrack(gameObject);
        }

        sealed class BeamFade : MonoBehaviour
        {
            Color color;
            float life, elapsed, width;
            Renderer rend;
            MaterialPropertyBlock mpb;

            public void Init(Color c, float lifeSec)
            {
                color = c;
                life = Mathf.Max(0.05f, lifeSec);
                width = transform.localScale.x;
                rend = GetComponent<Renderer>();
                mpb = new MaterialPropertyBlock();
                Apply(0f);
            }

            void Update()
            {
                elapsed += Time.deltaTime * Enemy.TimeScale;
                float t = Mathf.Clamp01(elapsed / life);
                Apply(t);
                if (t >= 1f) Destroy(gameObject);
            }

            void Apply(float t)
            {
                // 처음 10%는 확 굵어졌다가, 이후 가늘어지며 사라진다
                float grow = t < 0.1f ? Mathf.Lerp(0.4f, 1.15f, t / 0.1f) : Mathf.Lerp(1.15f, 0.2f, (t - 0.1f) / 0.9f);
                Vector3 s = transform.localScale;
                s.x = width * grow;
                transform.localScale = s;
                float a = 1f - t * t;
                Color c = new Color(color.r * 1.6f, color.g * 1.6f, color.b * 1.6f, a);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                rend.SetPropertyBlock(mpb);
            }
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
                Color c = new Color(color.r * 1.5f, color.g * 1.5f, color.b * 1.5f, a);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                rend.SetPropertyBlock(mpb);
            }
        }

        /// <summary>
        /// 검 궤적 리본: 매 프레임 날 시작점·칼끝의 월드 위치를 기록해 최근 life초 동안의 띠를 그린다.
        /// 검은 기운(알파) + 어둡게 빛나는 날 끝(가산) 두 겹. 리본 오브젝트는 검에 붙이지 않고 월드에 둔다(검 배율 영향 없음).
        /// </summary>
        public sealed class BladeTrailFx : MonoBehaviour
        {
            struct Sample { public Vector3 a, b; public float t; }

            readonly List<Sample> samples = new List<Sample>();
            Vector3 baseLocal, tipLocal, lastTip;
            float minSpeed, life, clock;
            bool hasLast, emitting;
            Color edge;
            Mesh mesh;
            GameObject glowGo, shadowGo;
            Renderer bladeRenderer;
            const float TeleportJump = 4f;   // 한 프레임에 칼끝이 이보다 멀리 가면 순간이동으로 보고 띠를 끊는다
            Vector3[] verts = new Vector3[0];
            Vector2[] uvs = new Vector2[0];
            Color[] cols = new Color[0];
            int[] tris = new int[0];

            /// <summary>true면 속도와 관계없이 궤적을 남기지 않는다.</summary>
            public bool Suppressed { get; set; }

            public void Init(Vector3 baseL, Vector3 tipL, Color edgeColor, float minSpd, float lifeSec)
            {
                baseLocal = baseL;
                tipLocal = tipL;
                edge = edgeColor;
                minSpeed = minSpd;
                life = Mathf.Max(0.05f, lifeSec);
                bladeRenderer = GetComponentInChildren<Renderer>(true);
                mesh = new Mesh { name = "Vfx_BladeTrail" };
                mesh.MarkDynamic();
                shadowGo = MakeRibbon("BladeTrail_Shadow", VfxAssets.TrailAlpha, new Color(0.05f, 0.02f, 0.07f, 0.75f));
                glowGo = MakeRibbon("BladeTrail_Edge", VfxAssets.TrailAdditive, new Color(edge.r * 1.3f, edge.g * 1.3f, edge.b * 1.3f, 0.9f));
            }

            GameObject MakeRibbon(string name, Material mat, Color c)
            {
                var go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                mr.SetPropertyBlock(mpb);
                go.SetActive(false);
                return go;
            }

            void LateUpdate()
            {
                float dt = Time.deltaTime * Enemy.TimeScale;
                if (dt <= 0f) return;
                clock += dt;
                Vector3 a = transform.TransformPoint(baseLocal);
                Vector3 b = transform.TransformPoint(tipLocal);
                float jump = hasLast ? (b - lastTip).magnitude : 0f;
                float speed = jump / dt;
                lastTip = b;
                hasLast = true;

                // 숨은 동안(쌍검 기사 사라짐)이나 순간이동한 프레임에는 띠를 끊는다
                bool hidden = bladeRenderer != null && !bladeRenderer.enabled;
                if (hidden || jump > TeleportJump) { samples.Clear(); emitting = false; Rebuild(); return; }

                bool emit = !Suppressed && speed >= minSpeed;
                if (emit)
                {
                    if (!emitting) samples.Clear();   // 새로 휘두르기 시작: 예전 띠와 잇지 않는다
                    samples.Add(new Sample { a = a, b = b, t = clock });
                }
                emitting = emit;
                while (samples.Count > 0 && clock - samples[0].t > life) samples.RemoveAt(0);
                Rebuild();
            }

            void Rebuild()
            {
                int n = samples.Count;
                bool show = n >= 2;
                if (glowGo.activeSelf != show) { glowGo.SetActive(show); shadowGo.SetActive(show); }
                if (!show) return;
                if (verts.Length != n * 2)
                {
                    verts = new Vector3[n * 2];
                    uvs = new Vector2[n * 2];
                    cols = new Color[n * 2];
                    tris = new int[(n - 1) * 6];
                }
                for (int i = 0; i < n; i++)
                {
                    float age = Mathf.Clamp01((clock - samples[i].t) / life);
                    float u = n == 1 ? 0f : i / (float)(n - 1);
                    verts[i * 2] = samples[i].a;
                    verts[i * 2 + 1] = samples[i].b;
                    uvs[i * 2] = new Vector2(u, 0.15f);
                    uvs[i * 2 + 1] = new Vector2(u, 0.95f);
                    float alpha = 1f - age;
                    cols[i * 2] = new Color(1f, 1f, 1f, alpha * 0.5f);
                    cols[i * 2 + 1] = new Color(1f, 1f, 1f, alpha);
                    if (i < n - 1)
                    {
                        int ti = i * 6, v = i * 2;
                        tris[ti] = v; tris[ti + 1] = v + 1; tris[ti + 2] = v + 3;
                        tris[ti + 3] = v; tris[ti + 4] = v + 3; tris[ti + 5] = v + 2;
                    }
                }
                mesh.Clear();
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
            }

            void OnDisable()
            {
                samples.Clear();
                emitting = false;
                hasLast = false;
                if (glowGo != null) glowGo.SetActive(false);
                if (shadowGo != null) shadowGo.SetActive(false);
            }

            void OnDestroy()
            {
                if (glowGo != null) Destroy(glowGo);
                if (shadowGo != null) Destroy(shadowGo);
                if (mesh != null) Destroy(mesh);
            }
        }

        /// <summary>쌍검 회오리·검무 소용돌이: 대상을 따라다니며(회전은 따르지 않음) 검은 기운과 검광 줄기가 돈다.</summary>
        public sealed class BladeVortexFx : MonoBehaviour
        {
            Transform target;
            ParticleSystem smokePs, streakPs;
            bool playing;

            public void Init(Transform owner, float radius, Color glow)
            {
                target = owner;
                smokePs = MakeLayer("VortexSoot", VfxAssets.SmokeAlpha, radius, 46f, 0.5f, 0.9f, 1.0f, 2.2f, EnemyVfx.VoidSmoke, false, 3.5f);
                var col = smokePs.colorOverLifetime;
                col.enabled = true;
                col.color = SmokeGradient(EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade);

                streakPs = MakeLayer("VortexStreaks", VfxAssets.GlowAdditive, radius * 0.85f, 60f, 0.25f, 0.45f, 0.14f, 0.3f, glow, true, 6f);
                var scol = streakPs.colorOverLifetime;
                scol.enabled = true;
                scol.color = FadeGradient(Core(glow), glow);
                Stop();
            }

            ParticleSystem MakeLayer(string name, Material mat, float radius, float rate, float lMin, float lMax, float szMin, float szMax,
                Color color, bool stretch, float orbit)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 0.9f;
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = color;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 120;

                var em = ps.emission;
                em.rateOverTime = rate;

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = radius;
                sh.radiusThickness = 0.35f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.orbitalY = new ParticleSystem.MinMaxCurve(orbit * 0.8f, orbit * 1.2f);
                vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat;
                if (stretch)
                {
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.08f;
                    r.lengthScale = 2.2f;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return ps;
            }

            void LateUpdate()
            {
                if (target == null) { Destroy(gameObject); return; }
                Vector3 p = target.position;
                transform.position = new Vector3(p.x, 0f, p.z);
            }

            public void Play()
            {
                if (playing) return;
                playing = true;
                LateUpdate();
                smokePs.Play();
                streakPs.Play();
            }

            public void Stop()
            {
                playing = false;
                if (smokePs != null) smokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (streakPs != null) streakPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            void OnDestroy() => Untrack(gameObject);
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
            ParticleSystem inhalePs, corePs, sootPs;
            bool playing;

            public void Init()
            {
                // 1. 주변 반경 6.2 m에서 중심으로 맹렬히 빨려 들어가는 기 입자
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
                icol.color = FadeGradient(SoulViolet, Core(SoulBright));

                var ir = inhalePs.GetComponent<ParticleSystemRenderer>();
                ir.sharedMaterial = VfxAssets.GlowAdditive;
                ir.renderMode = ParticleSystemRenderMode.Stretch;
                ir.velocityScale = 0.055f;
                ir.lengthScale = 1.8f;
                ir.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // 2. 몸·검 중심에 응축되는 코어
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
                ccol.color = FadeGradient(Core(SoulViolet), SoulViolet);

                var cr = corePs.GetComponent<ParticleSystemRenderer>();
                cr.sharedMaterial = VfxAssets.SparkAdditive;
                cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // 3. 발밑에서 빨려 올라가는 검은 기운 (알파 연기)
                var sGo = new GameObject("ChargeSoot");
                sGo.transform.SetParent(transform, false);
                sootPs = sGo.AddComponent<ParticleSystem>();
                var sm = sootPs.main;
                sm.playOnAwake = false;
                sm.loop = true;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
                sm.startSpeed = 0f;
                sm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                sm.startColor = EnemyVfx.VoidSmoke;
                sm.simulationSpace = ParticleSystemSimulationSpace.Local;
                sm.maxParticles = 60;

                var sem = sootPs.emission;
                sem.rateOverTime = 34f;

                var ssh = sootPs.shape;
                ssh.shapeType = ParticleSystemShapeType.Circle;
                ssh.radius = 4.5f;
                ssh.radiusThickness = 0.4f;
                ssh.rotation = new Vector3(-90f, 0f, 0f);

                var svel = sootPs.velocityOverLifetime;
                svel.enabled = true;
                svel.radial = -3.5f;
                svel.orbitalY = 1.5f;
                svel.y = 0.6f;

                var scol = sootPs.colorOverLifetime;
                scol.enabled = true;
                scol.color = SmokeGradient(EnemyVfx.VoidSmoke, EnemyVfx.VoidSmokeFade);

                var sr = sootPs.GetComponent<ParticleSystemRenderer>();
                sr.sharedMaterial = VfxAssets.SmokeAlpha;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // AddComponent 직후 기본 playOnAwake로 시작된 재생을 즉시 정지 (차징 중에만 켜짐)
                inhalePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                corePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                sootPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
                        sootPs.Play();
                    }
                }
                else if (playing)
                {
                    playing = false;
                    inhalePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    corePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    sootPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        sealed class VfxDanceScratch : MonoBehaviour
        {
            struct Layer
            {
                public Transform tr;
                public Renderer rend;
                public Color color;
                public float maxLen;
                public float baseWidth;
            }

            const float GrowTime = 0.045f;
            const float TotalTime = 0.24f;

            Layer[] layers;
            MaterialPropertyBlock mpb;
            float elapsed;

            public void Init(Color glow)
            {
                mpb = new MaterialPropertyBlock();
                bool cross = Random.value < 0.35f;
                layers = new Layer[cross ? 4 : 2];

                Color outer = new Color(glow.r, glow.g, glow.b, 1f);
                Color core = Color.Lerp(outer, Color.white, 0.65f);
                float len1 = Random.Range(1.6f, 3.1f);
                layers[0] = MakeSlash("ScratchOuter_0", 0f, outer, len1, 0.13f);
                layers[1] = MakeSlash("ScratchCore_0", 0f, core, len1 * 0.92f, 0.05f);

                if (cross)
                {
                    float ang = Random.Range(55f, 115f) * (Random.value < 0.5f ? 1f : -1f);
                    float len2 = Random.Range(1.5f, 2.8f);
                    layers[2] = MakeSlash("ScratchOuter_1", ang, outer, len2, 0.13f);
                    layers[3] = MakeSlash("ScratchCore_1", ang, core, len2 * 0.92f, 0.05f);
                }

                Apply(0.1f, 1f, 1f);
            }

            Layer MakeSlash(string name, float angleZ, Color col, float len, float width)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = name;
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = VfxAssets.GlowAdditive;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return new Layer { tr = go.transform, rend = r, color = col, maxLen = len, baseWidth = width };
            }

            void Update()
            {
                elapsed += Time.deltaTime;
                if (elapsed >= TotalTime) { Destroy(gameObject); return; }

                float lenScale, widthScale, alpha;
                if (elapsed < GrowTime)
                {
                    float g = Mathf.Clamp01(elapsed / GrowTime);
                    lenScale = Mathf.Lerp(0.1f, 1f, 1f - (1f - g) * (1f - g));
                    widthScale = Mathf.Lerp(1.25f, 1f, g);
                    alpha = 1f;
                }
                else
                {
                    float f = Mathf.Clamp01((elapsed - GrowTime) / (TotalTime - GrowTime));
                    lenScale = Mathf.Lerp(1f, 1.06f, f);
                    widthScale = Mathf.Lerp(1f, 0.12f, f);
                    alpha = 1f - f * f;
                }

                Apply(lenScale, widthScale, alpha);
            }

            void Apply(float lenScale, float widthScale, float alpha)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    var l = layers[i];
                    if (l.tr == null) continue;
                    l.tr.localScale = new Vector3(l.maxLen * lenScale, l.baseWidth * widthScale, 1f);
                    Color c = new Color(l.color.r, l.color.g, l.color.b, alpha);
                    mpb.SetColor("_BaseColor", c);
                    mpb.SetColor("_Color", c);
                    l.rend.SetPropertyBlock(mpb);
                }
            }
        }
    }
}
