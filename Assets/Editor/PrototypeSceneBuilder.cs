using System.IO;
using TowerClimb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 시험용 아레나 씬(Assets/Scenes/Proto_Arena.unity)을 만든다.
/// 에디터: Tools > TowerClimb > Build Prototype Arena
/// batchmode: -executeMethod PrototypeSceneBuilder.Build
/// 다시 실행하면 씬을 처음부터 새로 만든다. PlayerConfig 에셋은 이미 있으면 그대로 둔다.
/// </summary>
public static class PrototypeSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Proto_Arena.unity";
    const string ConfigPath = "Assets/Data/PlayerConfig.asset";

    [MenuItem("Tools/TowerClimb/Build Prototype Arena")]
    public static void Build()
    {
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Materials");

        PlayerConfig config = LoadOrCreateConfig();

        var floorMat = MakeMaterial("Floor", new Color(0.35f, 0.36f, 0.4f));
        var wallMat = MakeMaterial("Wall", new Color(0.2f, 0.2f, 0.25f));
        var pillarMat = MakeMaterial("Pillar", new Color(0.5f, 0.45f, 0.4f));
        var minionMat = MakeMaterial("EnemyMinion", new Color(0.9f, 0.55f, 0.2f));
        var eliteMat = MakeMaterial("EnemyElite", new Color(0.6f, 0.3f, 0.8f));
        var bossMat = MakeMaterial("EnemyBoss", new Color(0.5f, 0.1f, 0.1f));

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.sun = light;

        BuildArena(floorMat, wallMat, pillarMat);
        BuildPlayer(config);
        BuildEnemies(minionMat, eliteMat, bossMat);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[PrototypeSceneBuilder] 씬 생성 완료: " + ScenePath);
    }

    static void BuildArena(Material floorMat, Material wallMat, Material pillarMat)
    {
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

    static void BuildPlayer(PlayerConfig config)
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
        player.AddComponent<PlayerHealth>();
        player.AddComponent<PlayerCombat>();
        var controller = player.AddComponent<PlayerController>();
        player.AddComponent<PrototypeHud>();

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
        enemy.maxHp = hp;
        enemy.attackInterval = attackInterval;
        enemy.attackDamage = damage;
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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
