using UnityEngine;
using UnityEngine.Rendering;

namespace TowerClimb
{
    /// <summary>
    /// 층 번호(1~50층 + 옥상 51층)와 보스 여부에 맞춰 구역별 다크판타지 아레나를 런타임에 생성한다(04 4장).
    /// - 5개 실내 구역(10층 단위) + 옥상 야외 전용 구역(51층) = 총 6개 테마.
    /// - 프로시저럴 석재/타일 텍스처, 외벽 부벽·화로·포인트 라이트·수정·오벨리스크·옥상 보름달과 성가퀴를 조합한다.
    /// - 보스 층은 패턴 특성에 따라 개방형(20·35·45·51층, 기둥 없음)과 외곽 엄폐형(나머지 보스, 반지름 12.5 m)으로 나눈다.
    /// </summary>
    public static class ArenaBuilder
    {
        public struct ZoneTheme
        {
            public string name;
            public bool outdoor;
            public Color floorA, floorB;
            public Color wallA, wallB;
            public Color pillarColor;
            public Color trimColor;
            public Color accentGlow;
            public Color lightColor;
            public float lightIntensity;
            public Vector3 lightEuler;
            public Color ambientSky, ambientEquator, ambientGround;
            public Color fogColor;
            public float fogDensity;
            public Color skyColor;
            public float floorTileScale;
            public int pillarStyle; // 0: 석주, 1: 지하묘지 기둥, 2: 수정 기둥, 3: 파손 석주, 4: 심연 오벨리스크
        }

        static Texture2D floorTexCache, wallTexCache, bloodMoonTexCache, softDiscTexCache;
        static GameObject brazierPrefabCache, crystalPrefabCache, obeliskRelicPrefabCache;
        static bool propsLoaded;

        static void EnsurePropsLoaded()
        {
            if (!Application.isPlaying) propsLoaded = false;
            if (propsLoaded) return;
            propsLoaded = true;
            brazierPrefabCache = Resources.Load<GameObject>("ArenaProps/ArenaBrazier");
            crystalPrefabCache = Resources.Load<GameObject>("ArenaProps/ArenaCrystal");
            obeliskRelicPrefabCache = Resources.Load<GameObject>("ArenaProps/ArenaObeliskRelic");
        }

        /// <summary>층 번호에 해당하는 구역 번호(0~4: 1~50층, 5: 옥상 51층).</summary>
        public static int ZoneIndex(int floor)
        {
            if (ProgressionRules.IsRooftop(floor)) return 5;
            return Mathf.Clamp((floor - 1) / 10, 0, 4);
        }

        /// <summary>층 번호의 구역 이름.</summary>
        public static string ZoneName(int floor) => GetTheme(floor).name;

        /// <summary>보스 패턴상 중앙 시야와 넓은 회피 공간이 필요한 개방형 보스 층인지 여부.</summary>
        public static bool IsOpenBossArena(int floor) =>
            floor == 20 || floor == 35 || floor == 45 || ProgressionRules.IsRooftop(floor);

        public static ZoneTheme GetTheme(int floor)
        {
            switch (ZoneIndex(floor))
            {
                case 0: // 1~10층: 하층 석조 성채 (5층 골렘, 10층 쌍검 기사)
                    return new ZoneTheme
                    {
                        name = "하층 석조 성채",
                        outdoor = false,
                        floorA = new Color(0.28f, 0.30f, 0.34f),
                        floorB = new Color(0.20f, 0.22f, 0.26f),
                        wallA = new Color(0.22f, 0.24f, 0.28f),
                        wallB = new Color(0.15f, 0.17f, 0.20f),
                        pillarColor = new Color(0.32f, 0.33f, 0.36f),
                        trimColor = new Color(0.16f, 0.17f, 0.20f),
                        accentGlow = new Color(1.0f, 0.56f, 0.18f),   // 횃불 주황
                        lightColor = new Color(0.86f, 0.90f, 1.0f),
                        lightIntensity = 1.05f,
                        lightEuler = new Vector3(55f, -30f, 0f),
                        ambientSky = new Color(0.34f, 0.37f, 0.44f),
                        ambientEquator = new Color(0.24f, 0.25f, 0.30f),
                        ambientGround = new Color(0.16f, 0.16f, 0.18f),
                        fogColor = new Color(0.11f, 0.13f, 0.17f),
                        fogDensity = 0.012f,
                        skyColor = new Color(0.08f, 0.09f, 0.12f),
                        floorTileScale = 7f,
                        pillarStyle = 0,
                    };

                case 1: // 11~20층: 망자의 지하묘지 (15층 소환사, 20층 고스트)
                    return new ZoneTheme
                    {
                        name = "망자의 지하묘지",
                        outdoor = false,
                        floorA = new Color(0.21f, 0.26f, 0.25f),
                        floorB = new Color(0.14f, 0.18f, 0.18f),
                        wallA = new Color(0.17f, 0.22f, 0.21f),
                        wallB = new Color(0.11f, 0.15f, 0.15f),
                        pillarColor = new Color(0.24f, 0.29f, 0.27f),
                        trimColor = new Color(0.13f, 0.17f, 0.16f),
                        accentGlow = new Color(0.28f, 0.88f, 0.78f),  // 청록 영혼불
                        lightColor = new Color(0.76f, 0.92f, 0.90f),
                        lightIntensity = 0.95f,
                        lightEuler = new Vector3(58f, -20f, 0f),
                        ambientSky = new Color(0.26f, 0.36f, 0.36f),
                        ambientEquator = new Color(0.18f, 0.24f, 0.25f),
                        ambientGround = new Color(0.12f, 0.15f, 0.15f),
                        fogColor = new Color(0.08f, 0.13f, 0.14f),
                        fogDensity = 0.015f,
                        skyColor = new Color(0.06f, 0.10f, 0.11f),
                        floorTileScale = 6f,
                        pillarStyle = 1,
                    };

                case 2: // 21~30층: 흑마법 수정 회랑 (25층 대마법사, 30층 흑마법 골렘)
                    return new ZoneTheme
                    {
                        name = "흑마법 수정 회랑",
                        outdoor = false,
                        floorA = new Color(0.22f, 0.20f, 0.30f),
                        floorB = new Color(0.15f, 0.13f, 0.22f),
                        wallA = new Color(0.18f, 0.15f, 0.25f),
                        wallB = new Color(0.11f, 0.09f, 0.17f),
                        pillarColor = new Color(0.25f, 0.21f, 0.33f),
                        trimColor = new Color(0.13f, 0.10f, 0.20f),
                        accentGlow = new Color(0.68f, 0.30f, 1.0f),   // 보라 마력 수정
                        lightColor = new Color(0.86f, 0.82f, 1.0f),
                        lightIntensity = 0.98f,
                        lightEuler = new Vector3(52f, -40f, 0f),
                        ambientSky = new Color(0.32f, 0.26f, 0.44f),
                        ambientEquator = new Color(0.22f, 0.18f, 0.30f),
                        ambientGround = new Color(0.14f, 0.11f, 0.20f),
                        fogColor = new Color(0.11f, 0.08f, 0.18f),
                        fogDensity = 0.013f,
                        skyColor = new Color(0.08f, 0.06f, 0.14f),
                        floorTileScale = 8f,
                        pillarStyle = 2,
                    };

                case 3: // 31~40층: 잿빛 흑염 성채 (35층 드래곤, 40층 흑염 쌍검 기사)
                    return new ZoneTheme
                    {
                        name = "잿빛 흑염 성채",
                        outdoor = false,
                        floorA = new Color(0.24f, 0.21f, 0.21f),
                        floorB = new Color(0.15f, 0.13f, 0.13f),
                        wallA = new Color(0.19f, 0.16f, 0.16f),
                        wallB = new Color(0.12f, 0.10f, 0.10f),
                        pillarColor = new Color(0.25f, 0.21f, 0.21f),
                        trimColor = new Color(0.14f, 0.11f, 0.11f),
                        accentGlow = new Color(1.0f, 0.34f, 0.14f),   // 용암·화염 불씨
                        lightColor = new Color(1.0f, 0.84f, 0.74f),
                        lightIntensity = 1.02f,
                        lightEuler = new Vector3(50f, -35f, 0f),
                        ambientSky = new Color(0.38f, 0.26f, 0.24f),
                        ambientEquator = new Color(0.26f, 0.18f, 0.17f),
                        ambientGround = new Color(0.16f, 0.11f, 0.10f),
                        fogColor = new Color(0.16f, 0.09f, 0.08f),
                        fogDensity = 0.014f,
                        skyColor = new Color(0.12f, 0.06f, 0.06f),
                        floorTileScale = 7f,
                        pillarStyle = 3,
                    };

                case 4: // 41~50층: 심연의 성소 (45층 라이프코어, 50층 흑마법 대마법사)
                    return new ZoneTheme
                    {
                        name = "심연의 성소",
                        outdoor = false,
                        floorA = new Color(0.17f, 0.15f, 0.22f),
                        floorB = new Color(0.10f, 0.08f, 0.14f),
                        wallA = new Color(0.13f, 0.11f, 0.18f),
                        wallB = new Color(0.08f, 0.06f, 0.12f),
                        pillarColor = new Color(0.19f, 0.16f, 0.25f),
                        trimColor = new Color(0.10f, 0.08f, 0.15f),
                        accentGlow = new Color(0.84f, 0.20f, 0.72f),  // 심연 자홍·보라
                        lightColor = new Color(0.92f, 0.82f, 1.0f),
                        lightIntensity = 0.96f,
                        lightEuler = new Vector3(60f, -25f, 0f),
                        ambientSky = new Color(0.30f, 0.22f, 0.38f),
                        ambientEquator = new Color(0.20f, 0.15f, 0.26f),
                        ambientGround = new Color(0.13f, 0.09f, 0.17f),
                        fogColor = new Color(0.09f, 0.06f, 0.14f),
                        fogDensity = 0.013f,
                        skyColor = new Color(0.06f, 0.04f, 0.10f),
                        floorTileScale = 8f,
                        pillarStyle = 4,
                    };

                default: // 51층 옥상: 밤하늘 결투장 (최종 보스 장검 기사)
                    return new ZoneTheme
                    {
                        name = "탑의 정상 · 밤하늘 결투장",
                        outdoor = true,
                        floorA = new Color(0.26f, 0.28f, 0.34f),
                        floorB = new Color(0.18f, 0.20f, 0.26f),
                        wallA = new Color(0.22f, 0.24f, 0.30f),
                        wallB = new Color(0.15f, 0.17f, 0.22f),
                        pillarColor = new Color(0.28f, 0.30f, 0.36f),
                        trimColor = new Color(0.16f, 0.18f, 0.24f),
                        accentGlow = new Color(0.78f, 0.24f, 0.26f),   // 붉은 달빛·은빛
                        lightColor = new Color(0.90f, 0.70f, 0.70f),
                        lightIntensity = 1.05f,
                        lightEuler = new Vector3(36f, 180f, 0f),      // 북쪽 붉은 달에서 비추는 역광
                        ambientSky = new Color(0.28f, 0.18f, 0.24f),
                        ambientEquator = new Color(0.22f, 0.16f, 0.20f),
                        ambientGround = new Color(0.12f, 0.11f, 0.14f),
                        fogColor = new Color(0.08f, 0.05f, 0.07f),
                        fogDensity = 0.011f,
                        skyColor = new Color(0.05f, 0.03f, 0.05f),
                        floorTileScale = 9f,
                        pillarStyle = 0,
                    };
            }
        }

        /// <summary>
        /// 기존 임시 "Arena" 오브젝트를 교체하고, 지정한 층의 테마·크기·기둥 배치로 새 아레나를 만든다.
        /// </summary>
        public static GameObject Build(int floor, bool isBoss, float diameter)
        {
            var old = GameObject.Find("Arena");
            if (old != null)
            {
                if (Application.isPlaying) Object.Destroy(old);
                else Object.DestroyImmediate(old);
            }

            EnsurePropsLoaded();
            ZoneTheme theme = GetTheme(floor);
            float radius = diameter * 0.5f;
            int zone = ZoneIndex(floor);

            var root = new GameObject("Arena");

            Material floorMat = MakeStoneMat("ArenaFloor", GetFloorTex(), theme.floorA, theme.floorB, theme.floorTileScale * (diameter / 30f), theme.outdoor ? 0.58f : 0.22f);
            Material wallMat = MakeStoneMat("ArenaWall", GetWallTex(), theme.wallA, theme.wallB, 2f, 0.18f);
            Material pillarMat = MakeStoneMat("ArenaPillar", GetWallTex(), theme.pillarColor, theme.trimColor, 1.5f, 0.24f);
            Material trimMat = MakeSolidMat("ArenaTrim", theme.trimColor, 0.25f);
            Material glowMat = MakeEmissiveMat("ArenaGlow", theme.accentGlow, 2.2f);

            BuildFloor(root.transform, radius, floorMat, trimMat, glowMat, zone, theme.outdoor);

            if (theme.outdoor)
                BuildRooftopPerimeter(root.transform, radius, wallMat, pillarMat, trimMat, glowMat, theme);
            else
                BuildIndoorPerimeter(root.transform, isBoss, radius, wallMat, pillarMat, trimMat, glowMat, theme, zone);

            BuildPillars(root.transform, floor, isBoss, radius, pillarMat, trimMat, glowMat, theme, zone);
            BuildAtmosphere(root.transform, radius, theme, zone);
            ApplyLighting(theme);

            return root;
        }

        static void BuildFloor(Transform root, float radius, Material floorMat, Material trimMat, Material glowMat, int zone, bool outdoor)
        {
            float diameter = radius * 2f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Floor";
            floor.transform.SetParent(root, false);
            floor.transform.localScale = new Vector3(diameter + 1.4f, 0.5f, diameter + 1.4f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            DestroyCollider(floor);
            floor.AddComponent<MeshCollider>();
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // 외곽 석조 단차 테두리(시각적 마감, 콜라이더 없음)
            BuildRing(root, "FloorOuterRim", radius - 0.15f, 0.45f, 0.04f, 0.02f, 36, trimMat);

            // 구역별 바닥 장식 링(공격 예고 장판 y=0.02~0.03 아래인 y=0.009에 배치해 z-fighting 방지)
            BuildRing(root, "FloorInnerRing", radius * 0.42f, 0.24f, 0.008f, 0.008f, 32, trimMat);
            if (zone == 2 || zone == 4)
            {
                // 3구역 수정 회랑 · 5구역 심연 성소: 은은한 마법진 발광 링
                Material dimGlow = MakeEmissiveMat("FloorRuneGlow", glowMat.GetColor("_BaseColor") * 0.45f, 0.7f);
                BuildRing(root, "FloorRuneRing", radius * 0.42f, 0.08f, 0.008f, 0.010f, 32, dimGlow);
                if (zone == 4) BuildRing(root, "FloorRuneRingOuter", radius * 0.72f, 0.08f, 0.008f, 0.010f, 36, dimGlow);
            }
            else if (zone == 3)
            {
                // 4구역 흑염 성채: 바닥 가장자리 붉은 균열 띠
                Material dimLava = MakeEmissiveMat("FloorLavaGlow", glowMat.GetColor("_BaseColor") * 0.4f, 0.65f);
                BuildRing(root, "FloorLavaRing", radius * 0.86f, 0.09f, 0.008f, 0.010f, 36, dimLava);
            }
            else if (outdoor)
            {
                // 옥상: 중앙 석판 문양 링
                BuildRing(root, "RooftopCenterRing", 3.5f, 0.20f, 0.008f, 0.008f, 24, trimMat);
            }
        }

        static void BuildIndoorPerimeter(Transform root, bool isBoss, float radius, Material wallMat, Material pillarMat, Material trimMat, Material glowMat, ZoneTheme theme, int zone)
        {
            const int segments = 24;
            float wallHeight = isBoss ? 18f : 11f;
            float wallRadius = radius + 0.6f;
            float segWidth = 2f * wallRadius * Mathf.Sin(Mathf.PI / segments) + 0.35f;

            var wallRoot = new GameObject("Walls").transform;
            wallRoot.SetParent(root, false);

            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Quaternion rot = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);

                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Wall" + i;
                wall.transform.SetParent(wallRoot, false);
                wall.transform.position = dir * wallRadius + Vector3.up * (wallHeight * 0.5f);
                wall.transform.rotation = rot;
                wall.transform.localScale = new Vector3(segWidth, wallHeight, 0.8f);
                wall.GetComponent<Renderer>().sharedMaterial = wallMat;

                // 짝수 구간마다 돌출 석주 부벽(콜라이더 없이 시각 전용 — 벽 따라 미끄러질 때 걸리지 않게)
                if (i % 2 == 0)
                {
                    var buttress = CreateVisualCube("Buttress" + i, wallRoot,
                        dir * (radius + 0.05f) + Vector3.up * (wallHeight * 0.5f),
                        rot, new Vector3(1.1f, wallHeight, 0.75f), pillarMat);
                    CreateVisualCube("ButtressBase" + i, wallRoot,
                        dir * (radius - 0.05f) + Vector3.up * 0.35f,
                        rot, new Vector3(1.45f, 0.7f, 1.0f), trimMat);
                    CreateVisualCube("ButtressCap" + i, wallRoot,
                        dir * (radius - 0.05f) + Vector3.up * (wallHeight - 0.4f),
                        rot, new Vector3(1.45f, 0.8f, 1.0f), trimMat);

                    // 3구역(수정 회랑)·5구역(심연 성소): 부벽 앞 바닥에 마력 수정 군집 (wallRoot에 붙여 비균일 스케일 왜곡 방지)
                    if (zone == 2 || zone == 4)
                        AddCrystalCluster(wallRoot, dir * (radius - 0.62f), rot, glowMat, theme.accentGlow, zone == 4 ? 0.95f : 1.15f);
                }
            }

            // 상단 석조 코니스 링 & 어두운 천장 캡 (탑 내부 밀폐감)
            BuildRing(wallRoot, "UpperCornice", radius - 0.1f, 0.9f, 0.7f, wallHeight - 0.35f, 24, trimMat);
            var ceiling = CreateVisualCube("CeilingCap", wallRoot, new Vector3(0f, wallHeight + 0.4f, 0f),
                Quaternion.identity, new Vector3((radius + 2f) * 2f, 0.8f, (radius + 2f) * 2f), trimMat);
            ceiling.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // 벽면 화로(Brazier) 6개: 석조 받침 + VARCO 3D 고딕 화로 + 포인트 라이트 + 불꽃 파티클
            for (int i = 0; i < 6; i++)
            {
                float a = (30f + i * 60f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Quaternion rot = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                Vector3 pos = dir * (radius - 0.58f) + Vector3.up * 2.55f;

                BuildBrazier(wallRoot, "Brazier" + i, pos, rot, trimMat, glowMat, theme.accentGlow,
                    lightRange: radius * 0.95f, lightIntensity: 1.6f, wallBracket: true);
            }
        }

        static void BuildRooftopPerimeter(Transform root, float radius, Material wallMat, Material pillarMat, Material trimMat, Material glowMat, ZoneTheme theme)
        {
            const int segments = 24;
            float wallRadius = radius + 0.6f;
            float segWidth = 2f * wallRadius * Mathf.Sin(Mathf.PI / segments) + 0.35f;

            var wallRoot = new GameObject("RooftopWalls").transform;
            wallRoot.SetParent(root, false);

            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Quaternion rot = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);

                // 투명 경계 콜라이더(높이 6 m, 추락·이탈 방지)
                var barrier = new GameObject("Wall" + i);
                barrier.transform.SetParent(wallRoot, false);
                barrier.transform.position = dir * wallRadius + Vector3.up * 3f;
                barrier.transform.rotation = rot;
                var box = barrier.AddComponent<BoxCollider>();
                box.size = new Vector3(segWidth, 6f, 0.8f);

                // 낮은 석조 흉벽 (높이 1.05 m — 야외 밤하늘이 탁 트이게 보임)
                CreateVisualCube("Parapet" + i, wallRoot,
                    dir * (radius + 0.35f) + Vector3.up * 0.52f,
                    rot, new Vector3(segWidth, 1.05f, 0.65f), wallMat);

                // 성가퀴(배틀먼트 톱니 돌기)
                if (i % 2 == 0)
                {
                    CreateVisualCube("Merlon" + i, wallRoot,
                        dir * (radius + 0.35f) + Vector3.up * 1.38f,
                        rot, new Vector3(segWidth * 0.58f, 0.72f, 0.7f), pillarMat);
                }
            }

            // 아레나 바깥쪽 풍화된 부서진 기둥 잔해 6개 (밤하늘 실루엣 연출, 전투 방해 없음)
            float[] heights = { 6.2f, 4.1f, 7.5f, 5.0f, 3.6f, 6.8f };
            for (int i = 0; i < 6; i++)
            {
                float a = (25f + i * 60f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Quaternion rot = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                float h = heights[i];
                CreateVisualCube("RuinedSpire" + i, wallRoot,
                    dir * (radius + 2.4f) + Vector3.up * (h * 0.5f - 1.5f),
                    rot, new Vector3(1.5f, h, 1.5f), pillarMat);
            }

            // 은빛 달빛 화로 4개 (옥상 바닥 위에 직접 배치)
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Quaternion rot = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                BuildBrazier(wallRoot, "MoonBrazier" + i, dir * (radius - 0.65f), rot, trimMat, glowMat, theme.accentGlow,
                    lightRange: 20f, lightIntensity: 2.4f, wallBracket: false);
            }

            // 북쪽(보스 뒤편) 밤하늘에 흐릿하고 붉은 달 + 붉은 후광 + 앞을 스치는 밤구름 베일
            Vector3 moonPos = new Vector3(0f, 36f, 78f);
            Material moonMat = MakeTransparentEmissiveMat("BloodMoon", new Color(0.76f, 0.14f, 0.12f, 0.78f), new Color(0.88f, 0.16f, 0.12f) * 1.15f);
            if (moonMat.HasProperty("_BaseMap")) moonMat.SetTexture("_BaseMap", GetBloodMoonTex());
            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = "BloodMoon";
            DestroyCollider(moon);
            moon.transform.SetParent(wallRoot, false);
            moon.transform.position = moonPos;
            moon.transform.localScale = Vector3.one * 13.5f;
            var mr = moon.GetComponent<Renderer>();
            mr.sharedMaterial = moonMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // 흐릿한 붉은 후광 2겹 + 앞쪽 어두운 구름 베일 2장 (Quad 기본 앞면 -Z가 남쪽 카메라를 향하므로 identity)
            Quaternion faceSouth = Quaternion.identity;
            CreateMoonQuad(wallRoot, "BloodMoonHaloInner", moonPos + new Vector3(0f, 0f, -1.5f), faceSouth, new Vector3(25f, 25f, 1f),
                new Color(0.85f, 0.14f, 0.12f, 0.42f));
            CreateMoonQuad(wallRoot, "BloodMoonHaloOuter", moonPos + new Vector3(0f, 0f, 2.0f), faceSouth, new Vector3(48f, 48f, 1f),
                new Color(0.58f, 0.09f, 0.10f, 0.24f));
            CreateMoonQuad(wallRoot, "BloodMoonVeilA", moonPos + new Vector3(-2.5f, 1.2f, -8.0f), faceSouth * Quaternion.Euler(0f, 0f, -8f),
                new Vector3(26f, 5.5f, 1f), new Color(0.06f, 0.03f, 0.05f, 0.36f));
            CreateMoonQuad(wallRoot, "BloodMoonVeilB", moonPos + new Vector3(3.0f, -2.0f, -8.2f), faceSouth * Quaternion.Euler(0f, 0f, 6f),
                new Vector3(22f, 4.2f, 1f), new Color(0.06f, 0.03f, 0.05f, 0.32f));
        }

        static void BuildPillars(Transform root, int floor, bool isBoss, float radius, Material pillarMat, Material trimMat, Material glowMat, ZoneTheme theme, int zone)
        {
            if (isBoss && IsOpenBossArena(floor)) return;

            var pillarRoot = new GameObject("Pillars").transform;
            pillarRoot.SetParent(root, false);

            float dist = isBoss ? 12.5f : (zone == 1 || zone == 3 || zone == 4 ? 8.2f : 8.0f);
            float[] angles;
            if (!isBoss && zone == 1) angles = new[] { 55f, 125f, 235f, 305f };       // 2구역: 중앙 통로가 넓은 배치
            else if (!isBoss && zone == 4) angles = new[] { 50f, 130f, 230f, 310f };  // 5구역: 오벨리스크 배치
            else angles = new[] { 45f, 135f, 225f, 315f };

            float[] brokenHeights = { 3.2f, 5.1f, 3.8f, 4.6f };

            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(a) * dist, 0f, Mathf.Cos(a) * dist);
                Quaternion rot = Quaternion.Euler(0f, angles[i], 0f);

                float height = theme.pillarStyle == 3 ? brokenHeights[i % brokenHeights.Length]
                             : theme.pillarStyle == 4 ? 5.6f : 4.6f;

                // 단일 깔끔한 충돌체(이동·투사체 걸림 방지)
                var holder = new GameObject("Pillar" + i);
                holder.transform.SetParent(pillarRoot, false);
                holder.transform.position = pos;
                holder.transform.rotation = rot;
                var col = holder.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, height * 0.5f, 0f);
                col.size = new Vector3(1.25f, height, 1.25f);

                // 하단 받침대(Plinth)
                CreateVisualCube("Base", holder.transform, new Vector3(0f, 0.25f, 0f), Quaternion.identity, new Vector3(1.5f, 0.5f, 1.5f), trimMat);

                if (theme.pillarStyle == 4)
                {
                    // 5구역: 뾰족한 심연 오벨리스크 + 반투명 부유·회전 성물
                    CreateVisualCube("Shaft", holder.transform, new Vector3(0f, height * 0.45f, 0f), Quaternion.identity, new Vector3(1.05f, height * 0.8f, 1.05f), pillarMat);
                    CreateVisualCube("Band", holder.transform, new Vector3(0f, height * 0.55f, 0f), Quaternion.identity, new Vector3(1.16f, 0.14f, 1.16f), glowMat);
                    AddObeliskRelic(holder.transform, new Vector3(0f, height + 0.72f, 0f), theme.accentGlow);
                }
                else
                {
                    // 기둥 몸통
                    CreateVisualCube("Shaft", holder.transform, new Vector3(0f, height * 0.5f, 0f), Quaternion.identity, new Vector3(1.15f, height, 1.15f), pillarMat);

                    // 파손 석주(4구역)는 상단 주두 없이 기울어진 파편 조각, 나머지는 주두 마감
                    if (theme.pillarStyle == 3)
                    {
                        CreateVisualCube("BrokenTop", holder.transform, new Vector3(0.12f, height + 0.15f, -0.08f),
                            Quaternion.Euler(14f, 25f, -18f), new Vector3(0.85f, 0.5f, 0.85f), pillarMat);
                        CreateVisualCube("EmberCrack", holder.transform, new Vector3(0f, 1.2f, 0f), Quaternion.identity, new Vector3(1.19f, 0.08f, 1.19f), glowMat);
                    }
                    else
                    {
                        CreateVisualCube("Cap", holder.transform, new Vector3(0f, height - 0.2f, 0f), Quaternion.identity, new Vector3(1.48f, 0.42f, 1.48f), trimMat);
                    }

                    if (theme.pillarStyle == 2)
                        AddCrystalCluster(holder.transform, new Vector3(0f, 1.5f, 0.58f), Quaternion.Euler(28f, 0f, 0f), glowMat, theme.accentGlow, 0.72f);
                    else if (theme.pillarStyle == 1)
                        CreateVisualCube("CryptBand", holder.transform, new Vector3(0f, 2.2f, 0f), Quaternion.identity, new Vector3(1.22f, 0.12f, 1.22f), glowMat);
                }
            }
        }

        static void BuildBrazier(Transform parent, string name, Vector3 pos, Quaternion rot, Material trimMat, Material glowMat, Color lightColor, float lightRange, float lightIntensity, bool wallBracket)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            if (wallBracket)
            {
                // 벽면 화로용 석조 받침 브래킷
                CreateVisualCube("Bracket", go.transform, new Vector3(0f, -0.14f, 0.25f), Quaternion.identity, new Vector3(0.85f, 0.28f, 1.05f), trimMat);
            }

            float flameY;
            if (brazierPrefabCache != null)
            {
                var visual = Object.Instantiate(brazierPrefabCache, go.transform, false);
                visual.name = "BrazierMesh";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                // 그릇 상단 중앙에 구역 색 발광 불씨
                var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ember.name = "Ember";
                DestroyCollider(ember);
                ember.transform.SetParent(go.transform, false);
                ember.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                ember.transform.localScale = new Vector3(0.38f, 0.16f, 0.38f);
                var er = ember.GetComponent<Renderer>();
                er.sharedMaterial = glowMat;
                er.shadowCastingMode = ShadowCastingMode.Off;
                flameY = 0.86f;
            }
            else
            {
                // 프리팹 미생성 시 프리미티브 폴백
                CreateVisualCube("Bowl", go.transform, new Vector3(0f, 0.22f, 0f), Quaternion.identity, new Vector3(0.75f, 0.35f, 0.75f), trimMat);
                CreateVisualCube("Ember", go.transform, new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(0.55f, 0.12f, 0.55f), glowMat);
                flameY = 0.50f;
            }

            // 포인트 라이트 (그림자 끔으로 프레임 유지)
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, flameY + 0.28f, -0.35f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lightColor;
            l.range = lightRange;
            l.intensity = lightIntensity;
            l.shadows = LightShadows.None;

            // 은은한 불꽃/영혼불 파티클 (Play 모드에서만 재생)
            if (Application.isPlaying)
            {
                var psGo = new GameObject("FlameFx");
                psGo.transform.SetParent(go.transform, false);
                psGo.transform.localPosition = new Vector3(0f, flameY, 0f);
                var ps = psGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
                main.startColor = new Color(lightColor.r, lightColor.g, lightColor.b, 0.75f);
                main.maxParticles = 18;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.rateOverTime = 12f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.22f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var colLife = ps.colorOverLifetime;
                colLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(lightColor, 0.45f), new GradientColorKey(lightColor * 0.35f, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0f, 1f) });
                colLife.color = grad;

                var sizeLife = ps.sizeOverLifetime;
                sizeLife.enabled = true;
                sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.9f, 1f, 0.1f));

                var pr = ps.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = VfxAssets.GlowAdditive;
            }
        }

        static void BuildAtmosphere(Transform root, float radius, ZoneTheme theme, int zone)
        {
            if (theme.outdoor) BuildRooftopRain(root, radius);
            if (!Application.isPlaying) return;

            // 공중 부유 먼지·불티·마력 파편 파티클 (시야를 가리지 않는 아주 약한 밀도)
            var go = new GameObject("AmbientDust");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, 3.5f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            Color c = theme.accentGlow;
            main.startColor = new Color(c.r, c.g, c.b, 0.45f);
            main.maxParticles = 60;
            main.gravityModifier = zone == 3 ? -0.06f : -0.02f; // 4구역은 불티가 위로 천천히 상승

            var emission = ps.emission;
            emission.rateOverTime = 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 1.7f, 6f, radius * 1.7f);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = VfxAssets.GlowAdditive;
        }

        static void BuildRooftopRain(Transform root, float radius)
        {
            // 1. 빗줄기 (사선으로 빠르게 떨어지는 비)
            var rainGo = new GameObject("RainStreaks");
            rainGo.transform.SetParent(root, false);
            rainGo.transform.position = new Vector3(0f, 16f, 0f);
            var rps = rainGo.AddComponent<ParticleSystem>();
            var rm = rps.main;
            rm.loop = true;
            rm.prewarm = true;
            rm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 0.90f);
            rm.startSpeed = 0f;
            rm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.08f);
            rm.startColor = new Color(0.80f, 0.78f, 0.84f, 0.38f);
            rm.maxParticles = 700;
            rm.simulationSpace = ParticleSystemSimulationSpace.World;

            var rem = rps.emission;
            rem.rateOverTime = 520f;

            var rsh = rps.shape;
            rsh.shapeType = ParticleSystemShapeType.Box;
            rsh.scale = new Vector3(radius * 2.2f, 2f, radius * 2.2f);

            var rvel = rps.velocityOverLifetime;
            rvel.enabled = true;
            rvel.space = ParticleSystemSimulationSpace.World;
            rvel.x = new ParticleSystem.MinMaxCurve(-2.2f, -1.4f);
            rvel.y = new ParticleSystem.MinMaxCurve(-32f, -26f);
            rvel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var rpr = rps.GetComponent<ParticleSystemRenderer>();
            rpr.sharedMaterial = VfxAssets.TrailAlpha;
            rpr.renderMode = ParticleSystemRenderMode.Stretch;
            rpr.velocityScale = 0.045f;
            rpr.lengthScale = 2.5f;
            rpr.shadowCastingMode = ShadowCastingMode.Off;

            // 2. 바닥 빗방울 튀김
            var splashGo = new GameObject("RainSplashes");
            splashGo.transform.SetParent(root, false);
            splashGo.transform.position = new Vector3(0f, 0.06f, 0f);
            var sps = splashGo.AddComponent<ParticleSystem>();
            var sm = sps.main;
            sm.loop = true;
            sm.prewarm = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            sm.gravityModifier = 0.8f;
            sm.startColor = new Color(0.76f, 0.76f, 0.82f, 0.28f);
            sm.maxParticles = 200;

            var sem = sps.emission;
            sem.rateOverTime = 160f;

            var ssh = sps.shape;
            ssh.shapeType = ParticleSystemShapeType.Circle;
            ssh.radius = radius * 0.95f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);

            var spr = sps.GetComponent<ParticleSystemRenderer>();
            spr.sharedMaterial = VfxAssets.GlowAdditive;
            spr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void CreateMoonQuad(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Color color)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            DestroyCollider(quad);
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos;
            quad.transform.rotation = rot;
            quad.transform.localScale = scale;

            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Transparent");
            var mat = new Material(s) { name = name + " (runtime)" };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", GetSoftDiscTex());
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);

            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Texture2D GetBloodMoonTex()
        {
            if (bloodMoonTexCache != null) return bloodMoonTexCache;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.07f + 3.1f, y * 0.07f + 7.4f) * 0.65f
                            + Mathf.PerlinNoise(x * 0.18f + 11.2f, y * 0.18f + 2.8f) * 0.35f;
                    float v = Mathf.Lerp(0.42f, 1.0f, n);
                    px[y * N + x] = new Color(v, v * 0.85f, v * 0.85f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            bloodMoonTexCache = tex;
            return tex;
        }

        static Texture2D GetSoftDiscTex()
        {
            if (softDiscTexCache != null) return softDiscTexCache;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            float half = (N - 1) * 0.5f;
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, 2.2f);
                    px[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            softDiscTexCache = tex;
            return tex;
        }

        static void ApplyLighting(ZoneTheme theme)
        {
            // 주 방향광 조정
            Light dirLight = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { dirLight = l; break; }
            if (dirLight != null)
            {
                dirLight.color = theme.lightColor;
                dirLight.intensity = theme.lightIntensity;
                dirLight.transform.rotation = Quaternion.Euler(theme.lightEuler);
            }

            // 환경광 (3색 Trilight) 및 안개
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = theme.ambientSky;
            RenderSettings.ambientEquatorColor = theme.ambientEquator;
            RenderSettings.ambientGroundColor = theme.ambientGround;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = theme.fogColor;
            RenderSettings.fogDensity = theme.fogDensity;

            // 카메라 배경(실내 어두운 배경 / 옥상 깊은 밤하늘)
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = theme.skyColor;
            }
        }

        static void AddCrystalCluster(Transform parent, Vector3 localPos, Quaternion localRot, Material glowMat, Color accentGlow, float scale)
        {
            var cluster = new GameObject("CrystalCluster").transform;
            cluster.SetParent(parent, false);
            cluster.localPosition = localPos;
            cluster.localRotation = localRot;

            if (crystalPrefabCache != null)
            {
                var visual = Object.Instantiate(crystalPrefabCache, cluster, false);
                visual.name = "CrystalMesh";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * scale;

                // 구역별 발광 색감 보정(3구역 보라 / 5구역 자홍)
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_EmissionColor", accentGlow * 0.65f);
                foreach (var r in visual.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(mpb);
                return;
            }

            CreateVisualCube("C0", cluster, new Vector3(0f, 0.55f, 0f) * scale, Quaternion.Euler(18f, 10f, 12f), new Vector3(0.26f, 1.1f, 0.26f) * scale, glowMat);
            CreateVisualCube("C1", cluster, new Vector3(0.24f, 0.40f, 0.05f) * scale, Quaternion.Euler(10f, 35f, -26f), new Vector3(0.18f, 0.72f, 0.18f) * scale, glowMat);
            CreateVisualCube("C2", cluster, new Vector3(-0.22f, 0.37f, -0.04f) * scale, Quaternion.Euler(-12f, -20f, 28f), new Vector3(0.17f, 0.64f, 0.17f) * scale, glowMat);
        }

        static void AddObeliskRelic(Transform parent, Vector3 localPos, Color accentGlow)
        {
            GameObject relic;
            if (obeliskRelicPrefabCache != null)
            {
                relic = Object.Instantiate(obeliskRelicPrefabCache, parent, false);
                relic.name = "FloatingRelic";
                relic.transform.localPosition = localPos;
                relic.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Material fallbackMat = MakeTransparentEmissiveMat("ObeliskRelicFallback", new Color(accentGlow.r, accentGlow.g, accentGlow.b, 0.55f), accentGlow * 1.1f);
                relic = CreateVisualCube("FloatingRelic", parent, localPos, Quaternion.Euler(45f, 45f, 45f), Vector3.one * 0.62f, fallbackMat);
                relic.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var floater = relic.AddComponent<FloatingRelic>();
            floater.bobAmplitude = 0.14f;
            floater.bobPeriod = 3.2f;
            floater.rotateSpeedY = 28f;
        }

        static Material MakeTransparentEmissiveMat(string name, Color baseColor, Color emission)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            var mat = new Material(s) { name = name + " (runtime)" };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.7f);
            return mat;
        }

        static void BuildRing(Transform parent, string name, float radius, float width, float height, float y, int segments, Material mat)
        {
            var ring = new GameObject(name).transform;
            ring.SetParent(parent, false);
            float segLen = 2f * radius * Mathf.Sin(Mathf.PI / segments) + width * 0.35f;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var seg = CreateVisualCube("S" + i, ring,
                    new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius),
                    Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f),
                    new Vector3(segLen, height, width), mat);
                seg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static GameObject CreateVisualCube(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            DestroyCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void DestroyCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }

        // ---- 프로시저럴 석재 텍스처 & URP Lit 재질 ----

        static Material MakeStoneMat(string name, Texture2D tex, Color bright, Color dark, float tiling, float smoothness)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            var mat = new Material(s) { name = name + " (runtime)" };
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            }
            // 밝은 색을 BaseColor로 두고 텍스처 명암으로 석재 줄눈·질감을 살린다
            Color tint = Color.Lerp(dark, bright, 0.72f) * 1.25f;
            tint.a = 1f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        static Material MakeSolidMat(string name, Color color, float smoothness)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            var mat = new Material(s) { name = name + " (runtime)" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        static Material MakeEmissiveMat(string name, Color color, float intensity)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            var mat = new Material(s) { name = name + " (runtime)" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.5f);
            return mat;
        }

        /// <summary>바닥용 석판 타일 텍스처(256×256, 줄눈 + 미세한 돌 노이즈).</summary>
        static Texture2D GetFloorTex()
        {
            if (floorTexCache != null) return floorTexCache;
            const int N = 256;
            const int tiles = 4;
            int step = N / tiles;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 8 };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                int ty = y / step;
                int ly = y % step;
                int offsetX = (ty % 2) * (step / 2);
                for (int x = 0; x < N; x++)
                {
                    int sx = (x + offsetX) % N;
                    int tx = sx / step;
                    int lx = sx % step;
                    bool seam = lx < 3 || ly < 3;
                    float tileHash = Hash01(tx + ty * 17);
                    float grain = Hash01(x * 7 + y * 31) * 0.10f + Hash01((x / 4) * 13 + (y / 4) * 29) * 0.08f;
                    float v = seam ? 0.42f : 0.72f + tileHash * 0.14f + grain;
                    v = Mathf.Clamp01(v);
                    px[y * N + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            floorTexCache = tex;
            return tex;
        }

        /// <summary>벽·기둥용 석재 블록 텍스처(256×256, 가로 긴 돌벽돌 패턴).</summary>
        static Texture2D GetWallTex()
        {
            if (wallTexCache != null) return wallTexCache;
            const int N = 256;
            const int rows = 8;
            const int cols = 4;
            int rh = N / rows;
            int cw = N / cols;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 8 };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                int r = y / rh;
                int ly = y % rh;
                int offX = (r % 2) * (cw / 2);
                for (int x = 0; x < N; x++)
                {
                    int sx = (x + offX) % N;
                    int c = sx / cw;
                    int lx = sx % cw;
                    bool seam = lx < 3 || ly < 2;
                    float blockHash = Hash01(c * 23 + r * 41);
                    float grain = Hash01(x * 11 + y * 19) * 0.09f;
                    float v = seam ? 0.36f : 0.68f + blockHash * 0.18f + grain;
                    v = Mathf.Clamp01(v);
                    px[y * N + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            wallTexCache = tex;
            return tex;
        }

        static float Hash01(int n)
        {
            n = (n << 13) ^ n;
            return 1f - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f * 0.5f;
        }
    }
}
