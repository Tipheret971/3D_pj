using System.IO;
using TowerClimb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 시험 씬을 만든다.
///  - Assets/Scenes/Proto_Arena.unity : 훈련장(허수아비와 시험 적). 조작감 확인용
///  - Assets/Scenes/Floor_Tower.unity : 층 도전(돌격병·투척병 웨이브, 클리어·실패, 제한 시간)
/// 에디터: Tools > TowerClimb > Build All Scenes
/// batchmode: -executeMethod PrototypeSceneBuilder.BuildAll
/// 다시 실행하면 씬을 처음부터 새로 만든다. PlayerConfig 등 이미 있는 에셋은 그대로 둔다.
/// </summary>
public static class PrototypeSceneBuilder
{
    const string PrepareScenePath = "Assets/Scenes/Prepare.unity";
    const string ArenaScenePath = "Assets/Scenes/Proto_Arena.unity";
    const string FloorScenePath = "Assets/Scenes/Floor_Tower.unity";
    const string ConfigPath = "Assets/Data/PlayerConfig.asset";

    [MenuItem("Tools/TowerClimb/Build All Scenes")]
    public static void BuildAll()
    {
        BuildPrepareScene();
        BuildArenaScene();
        BuildFloorScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(PrepareScenePath, true),
            new EditorBuildSettingsScene(FloorScenePath, true),
            new EditorBuildSettingsScene(ArenaScenePath, true),
        };
        AssetDatabase.SaveAssets();
    }

    // 예전 이름 호환
    public static void Build() => BuildAll();

    static void Prepare(out PlayerConfig config)
    {
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Prefabs");
        config = LoadOrCreateConfig();
    }

    static void NewBaseScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.sun = light;
    }

    static void BuildPrepareScene()
    {
        Prepare(out PlayerConfig config);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f);
        camGo.AddComponent<AudioListener>();

        var go = new GameObject("PrepareScreen");
        go.AddComponent<PrepareScreen>().config = config;

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), PrepareScenePath);
        Debug.Log("[PrototypeSceneBuilder] 씬 생성 완료: " + PrepareScenePath);
    }

    static void BuildArenaScene()
    {
        Prepare(out PlayerConfig config);
        var minionMat = MakeMaterial("EnemyMinion", new Color(0.9f, 0.55f, 0.2f));
        var eliteMat = MakeMaterial("EnemyElite", new Color(0.6f, 0.3f, 0.8f));
        var bossMat = MakeMaterial("EnemyBoss", new Color(0.5f, 0.1f, 0.1f));

        NewBaseScene();
        BuildArena();
        BuildPlayer(config, autoRevive: true);
        BuildEnemies(minionMat, eliteMat, bossMat);
        new GameObject("ReturnToPrepare").AddComponent<ReturnToPrepare>();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ArenaScenePath);
        Debug.Log("[PrototypeSceneBuilder] 씬 생성 완료: " + ArenaScenePath);
    }

    static void BuildFloorScene()
    {
        Prepare(out PlayerConfig config);
        var chargerMat = MakeMaterial("EnemyCharger", new Color(0.9f, 0.55f, 0.2f));
        var throwerMat = MakeMaterial("EnemyThrower", new Color(0.2f, 0.7f, 0.7f));
        var projectileMat = MakeMaterial("Projectile", new Color(1f, 0.85f, 0.2f));

        var bomberMat = MakeMaterial("EnemyBomber", new Color(0.95f, 0.85f, 0.25f));
        var berserkerMat = MakeMaterial("EliteBerserker", new Color(0.55f, 0.1f, 0.15f));
        var mageMat = MakeMaterial("EliteMage", new Color(0.4f, 0.25f, 0.7f));
        var aoeMat = MakeMaterial("AoeZone", new Color(0.6f, 0.3f, 0.9f));

        var chargerPrefab = MakeEnemyPrefab<Charger>("Enemy_Charger", chargerMat, 30, 8, null, displayName: "돌격병");
        var throwerPrefab = MakeEnemyPrefab<Thrower>("Enemy_Thrower", throwerMat, 20, 6, projectileMat, displayName: "투척병");
        // 자폭체 (04 3.1, 05 6.3): HP 15, 폭발 20. 작게 만든다
        var bomberPrefab = MakeEnemyPrefab<Bomber>("Enemy_Bomber", bomberMat, 15, 20, null, scale: 0.8f, displayName: "자폭체");
        // 엘리트 (04 3.2, 05 6.3): 잡몹 기본 HP의 9배, 공격력 12~15
        var berserkerPrefab = MakeEnemyPrefab<Berserker>("Elite_Berserker", berserkerMat, 270, 14, null, EnemyKind.Elite, 1.3f, "광전사");
        var magePrefab = MakeEnemyPrefab<Mage>("Elite_Mage", mageMat, 180, 12, null, EnemyKind.Elite, 1.3f, "마법사");
        magePrefab.aoeMaterial = aoeMat;
        magePrefab.projectileMaterial = MakeMaterial("MageOrb", new Color(0.75f, 0.4f, 1f));
        PrefabUtility.SavePrefabAsset(magePrefab.gameObject);
        // 5층 보스 문지기 골렘 (04 3.3, 7.5): 크기 2.2배
        var golemMat = MakeMaterial("BossGolem", new Color(0.45f, 0.42f, 0.38f));
        var golemPrefab = MakeEnemyPrefab<Golem>("Boss_Golem", golemMat, 900, 20, null, EnemyKind.Boss, 2.2f, "문지기 골렘");
        golemPrefab.rockMaterial = MakeMaterial("GolemRock", new Color(0.35f, 0.3f, 0.25f));
        PrefabUtility.SavePrefabAsset(golemPrefab.gameObject);

        // 10층 보스 쌍검 기사 (04 3.3, 7.7): 크기 1.5배, 2페이즈는 HP 25%
        var knightMat = MakeMaterial("BossKnight", new Color(0.25f, 0.28f, 0.4f));
        var knightPrefab = MakeEnemyPrefab<Knight>("Boss_Knight", knightMat, 800, 14, null, EnemyKind.Boss, 1.5f, "쌍검 기사");
        knightPrefab.phase2Threshold = 0.25f;
        knightPrefab.swordMaterial = MakeMaterial("KnightSword", new Color(0.85f, 0.85f, 0.9f));
        knightPrefab.markerMaterial = MakeTransparentMaterial("KnightMarker", new Color(0.9f, 0.85f, 1f, 0.35f));
        knightPrefab.markerFillMaterial = MakeMaterial("KnightMarkerFill", new Color(0.25f, 0.1f, 0.45f));
        PrefabUtility.SavePrefabAsset(knightPrefab.gameObject);
        AssetDatabase.SaveAssets();

        NewBaseScene();
        BuildArena();
        BuildPlayer(config, autoRevive: false);

        var runnerGo = new GameObject("FloorRunner");
        var runner = runnerGo.AddComponent<FloorRunner>();
        runner.chargerPrefab = chargerPrefab;
        runner.throwerPrefab = throwerPrefab;
        runner.bomberPrefab = bomberPrefab;
        runner.berserkerPrefab = berserkerPrefab;
        runner.magePrefab = magePrefab;
        runner.golemPrefab = golemPrefab;
        runner.knightPrefab = knightPrefab;
        runnerGo.AddComponent<FloorHud>();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), FloorScenePath);
        Debug.Log("[PrototypeSceneBuilder] 씬 생성 완료: " + FloorScenePath);
    }

    static T MakeEnemyPrefab<T>(string name, Material mat, int hp, int damage, Material projectileMat,
        EnemyKind kind = EnemyKind.Minion, float scale = 1f, string displayName = "") where T : Enemy
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.localScale = Vector3.one * scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;

        // 캡슐 기본 콜라이더 대신 CharacterController로 움직인다 (기둥·벽에 막히고 미끄러짐)
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var cc = go.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = Vector3.zero;

        var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nose.name = "Nose";
        Object.DestroyImmediate(nose.GetComponent<Collider>());
        nose.transform.SetParent(go.transform, false);
        nose.transform.localPosition = new Vector3(0f, 0.5f, 0.5f);
        nose.transform.localScale = new Vector3(0.25f, 0.25f, 0.4f);
        nose.GetComponent<Renderer>().sharedMaterial = mat;

        var enemy = go.AddComponent<T>();
        enemy.baseMaxHp = hp;
        enemy.baseAttackDamage = damage;
        enemy.kind = kind;
        enemy.displayName = displayName;
        if (enemy is Thrower thrower) thrower.projectileMaterial = projectileMat;

        string path = "Assets/Prefabs/" + name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<T>();
    }

    static void BuildArena()
    {
        var floorMat = MakeMaterial("Floor", new Color(0.35f, 0.36f, 0.4f));
        var wallMat = MakeMaterial("Wall", new Color(0.2f, 0.2f, 0.25f));
        var pillarMat = MakeMaterial("Pillar", new Color(0.5f, 0.45f, 0.4f));
        var root = new GameObject("Arena").transform;

        // 지름 30m 원형 바닥. 실린더 기본 콜라이더(캡슐)는 납작한 바닥에 맞지 않아 메시 콜라이더로 바꾼다.
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "Floor";
        floor.transform.SetParent(root);
        floor.transform.localScale = new Vector3(30f, 0.5f, 30f);
        floor.transform.position = new Vector3(0f, -0.5f, 0f);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.AddComponent<MeshCollider>();
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        // 둘레 벽
        const int segments = 24;
        const float radius = 15.6f;
        float width = 2f * radius * Mathf.Sin(Mathf.PI / segments) + 0.3f;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall" + i;
            wall.transform.SetParent(root);
            wall.transform.position = new Vector3(Mathf.Sin(a) * radius, 2f, Mathf.Cos(a) * radius);
            wall.transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            wall.transform.localScale = new Vector3(width, 4f, 0.6f);
            wall.GetComponent<Renderer>().sharedMaterial = wallMat;
        }

        // 엄폐물 기둥 4개
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad;
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "Pillar" + i;
            pillar.transform.SetParent(root);
            pillar.transform.position = new Vector3(Mathf.Sin(a) * 8f, 2f, Mathf.Cos(a) * 8f);
            pillar.transform.localScale = new Vector3(1.2f, 4f, 1.2f);
            pillar.GetComponent<Renderer>().sharedMaterial = pillarMat;
        }
    }

    static void BuildPlayer(PlayerConfig config, bool autoRevive)
    {
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.1f, -10f);

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        player.AddComponent<GameInput>();
        var stats = player.AddComponent<PlayerStats>();
        stats.config = config;
        player.AddComponent<PlayerHealth>().autoRevive = autoRevive;
        player.AddComponent<PlayerCombat>();
        player.AddComponent<PlayerParry>();
        player.AddComponent<PlayerStrike>();
        player.AddComponent<PlayerTriggers>();
        player.AddComponent<PlayerPassives>();
        var controller = player.AddComponent<PlayerController>();
        player.AddComponent<PrototypeHud>();
        player.AddComponent<AbilityHud>();

        var pivot = new GameObject("CameraPivot").transform;
        pivot.SetParent(player.transform, false);
        pivot.localPosition = new Vector3(0f, 1.6f, 0f);
        controller.cameraPivot = pivot;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot, false);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 80f;
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraShake>();
    }

    static void BuildEnemies(Material minionMat, Material eliteMat, Material bossMat)
    {
        var root = new GameObject("Enemies").transform;

        // 공격하지 않는 허수아비 (수치 확인용) + 공격하는 잡몹
        MakeEnemy(root, "Dummy", EnemyKind.Minion, 30, 0f, 8, new Vector3(-5f, 0f, 2f), 1f, minionMat);
        MakeEnemy(root, "Minion_A", EnemyKind.Minion, 30, 3f, 8, new Vector3(0f, 0f, 4f), 1f, minionMat);
        MakeEnemy(root, "Minion_B", EnemyKind.Minion, 30, 3.5f, 8, new Vector3(5f, 0f, 2f), 1f, minionMat);
        // 엘리트: 잡몹 HP의 약 9배, 공격력 12~15
        MakeEnemy(root, "Elite", EnemyKind.Elite, 270, 4f, 14, new Vector3(-6f, 0f, 9f), 1.4f, eliteMat);
        // 보스(시험용): 일반·3타로는 경직하지 않는다
        MakeEnemy(root, "Boss", EnemyKind.Boss, 800, 5f, 25, new Vector3(6f, 0f, 9f), 2.2f, bossMat);
    }

    static void MakeEnemy(Transform parent, string name, EnemyKind kind, int hp, float attackInterval,
        int damage, Vector3 pos, float scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.localScale = Vector3.one * scale;
        go.transform.position = new Vector3(pos.x, scale, pos.z);   // 캡슐 절반 높이 = 1 * scale
        go.GetComponent<Renderer>().sharedMaterial = mat;

        // 바라보는 방향을 알 수 있게 코를 단다
        var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nose.name = "Nose";
        Object.DestroyImmediate(nose.GetComponent<Collider>());
        nose.transform.SetParent(go.transform, false);
        nose.transform.localPosition = new Vector3(0f, 0.5f, 0.5f);
        nose.transform.localScale = new Vector3(0.25f, 0.25f, 0.4f);
        nose.GetComponent<Renderer>().sharedMaterial = mat;

        var enemy = go.AddComponent<TestEnemy>();
        enemy.kind = kind;
        enemy.baseMaxHp = hp;
        enemy.attackInterval = attackInterval;
        enemy.baseAttackDamage = damage;
        enemy.respawnDelay = 1.5f;
        enemy.attackRadius = 2.5f * Mathf.Max(1f, scale * 0.8f);
    }

    static PlayerConfig LoadOrCreateConfig()
    {
        var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<PlayerConfig>();
        AssetDatabase.CreateAsset(config, ConfigPath);
        return config;
    }

    static Material MakeMaterial(string name, Color color)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    /// <summary>반투명 재질 (URP Unlit, 알파 블렌딩). 쌍검 기사의 따라다니는 장판 등.</summary>
    static Material MakeTransparentMaterial(string name, Color color)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetFloat("_Surface", 1f);   // Transparent
        mat.SetFloat("_Blend", 0f);     // Alpha
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
