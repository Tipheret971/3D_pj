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
    const string TitleScenePath = "Assets/Scenes/Title.unity";
    const string PrepareScenePath = "Assets/Scenes/Prepare.unity";
    const string ArenaScenePath = "Assets/Scenes/Proto_Arena.unity";
    const string FloorScenePath = "Assets/Scenes/Floor_Tower.unity";
    const string ConfigPath = "Assets/Data/PlayerConfig.asset";

    [MenuItem("Tools/TowerClimb/Build All Scenes")]
    public static void BuildAll()
    {
        BuildTitleScene();
        BuildPrepareScene();
        BuildArenaProps();
        BuildArenaScene();
        BuildFloorScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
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

    static void BuildTitleScene()
    {
        Prepare(out _);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
        camGo.AddComponent<AudioListener>();

        new GameObject("TitleScreen").AddComponent<TitleScreen>();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), TitleScenePath);
        Debug.Log("[PrototypeSceneBuilder] 씬 생성 완료: " + TitleScenePath);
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
        var aoeMat = MakeTransparentMaterial("AoeZoneMarker", Color.white);   // 색·투명도는 AttackPalette가 장판마다 입힌다(05 12.9)

        var chargerPrefab = MakeEnemyPrefab<Charger>("Enemy_Charger", chargerMat, 30, 8, null, displayName: "돌격병", model: "Charger",
            // 공격 = VARCO two_hand_attack(32초) 중 양손을 머리 위로 들었다 앞으로 내려치는 4.1~4.6초 구간(타격 4.6초는 4.9초까지 자동 탐색, 05 12.6)
            attackStart: 4.1f, attackSearchEnd: 4.9f, attackFollowThrough: 0.35f);
        // 투척병 = 해골 궁수(04 0.1). 투사체는 화살 모양(뼈 색)
        var arrowMat = MakeMaterial("Arrow", new Color(0.85f, 0.78f, 0.6f));
        var throwerPrefab = MakeEnemyPrefab<Thrower>("Enemy_Thrower", throwerMat, 20, 6, arrowMat, displayName: "투척병", model: "Thrower",
            // 공격 = shoot_bow(5.1초) 중 활을 들어 당기는 0.5초부터 시위를 놓는 순간(약 1.55초)까지. 몸을 틀고 쏘므로 골반 고정은 끈다
            attackStart: 0.5f, attackSearchEnd: 1.7f, attackFollowThrough: 0.4f, attackLocksHips: false);
        // 화살 3D 외형(2026-12-09, 05 12.6): 낡은 나무 화살대·녹슨 촉·해진 검은 깃. 길이 0.9 m(예전 막대와 같음). 없으면 막대
        throwerPrefab.arrowVisualPrefab = MakePropVisualPrefab("Prop_Arrow", "ArrowProp", 0.9f, true);
        PrefabUtility.SavePrefabAsset(throwerPrefab.gameObject);
        // 자폭체 (04 3.1, 05 6.3): HP 15, 폭발 20. 작게 만든다
        var bomberPrefab = MakeEnemyPrefab<Bomber>("Enemy_Bomber", bomberMat, 15, 20, null, scale: 0.8f, displayName: "자폭체", model: "Bomber",
            // 공격(폭발 예고) = hit_body_shake(6.4초) 중 팔을 들며 몸을 떠는 0.5~1.3초. 코드가 몸을 부풀린다. 터지면 바로 사라지므로 여운 없음
            attackStart: 0.5f, attackSearchEnd: 1.3f, attackFollowThrough: 0f);
        bomberPrefab.blastMaterial = bomberMat;   // 폭발 구체는 예전 몸 색(노랑)
        PrefabUtility.SavePrefabAsset(bomberPrefab.gameObject);
        // 엘리트 (04 3.2, 05 6.3): 잡몹 기본 HP의 9배, 공격력 12~15
        // 광전사 = 양손 도끼를 든 언데드 거한(04 0.1). 공격 동작 셋: 정면 = two_hand_attack 내려찍기(돌격병과 같은 구간),
        // 광역 = spinning_slash(Attack2), 돌진 준비 = stomp_angry(Attack3). Berserker가 SelectAttackAnim으로 고른다 (05 12.6)
        var berserkerPrefab = MakeEnemyPrefab<Berserker>("Elite_Berserker", berserkerMat, 270, 14, null, EnemyKind.Elite, 1.3f, "광전사", model: "Berserker",
            // 손이 가장 빠른 때(4.6초)보다 도끼날이 앞으로 내려오는 4.8초를 타격 시점으로 둔다
            attackStart: 4.1f, attackSearchEnd: 5.0f, attackFollowThrough: 0.3f, attackHit: 4.8f,
            // 광역 회전 베기는 뛰어올라 한 바퀴 도는 동작이라 골반 고정을 끈다(켜면 회전이 지워진다). 돌진 준비는 발을 들어 구르는 0~1.15초
            extraAttacks: new[] { new AttackSpec("Attack2", 0.3f, 2.0f, 0.4f, locksHips: false), new AttackSpec("Attack3", 0f, 1.4f, 0f) });
        // 마법사 = 떠다니는 망령 술사(04 0.1). 무릎 아래를 없애고 띄워 출렁인다(MakeFloating). 이동 동작 없이 대기 동작으로 떠다닌다.
        // 공격 동작 셋: 마법탄 = palm_magic(기본), 장판 = magic_ground_attack_1(Attack2), 순간이동 = gather_hands_magic(Attack3). Mage가 SelectAttackAnim으로 고른다 (05 12.6)
        var magePrefab = MakeEnemyPrefab<Mage>("Elite_Mage", mageMat, 180, 12, null, EnemyKind.Elite, 1.3f, "마법사", model: "Mage",
            attackFollowThrough: 0.3f,
            extraAttacks: new[] { new AttackSpec("Attack2", 0f, 0f, 0.3f), new AttackSpec("Attack3", 0f, 0f, 0.2f) });
        magePrefab.aoeMaterial = aoeMat;
        magePrefab.projectileMaterial = MakeMaterial("MageOrb", new Color(0.75f, 0.4f, 1f));
        PrefabUtility.SavePrefabAsset(magePrefab.gameObject);
        // 11층부터 (04 8.10): 방패병(잡몹, HP 45·공격 10), 지휘관(엘리트, HP 120·공격 없음). 방패·깃발은 스크립트가 붙인다
        var shieldBearerPrefab = MakeEnemyPrefab<ShieldBearer>("Enemy_ShieldBearer",
            MakeMaterial("EnemyShieldBearer", new Color(0.35f, 0.45f, 0.6f)), 45, 10, null, displayName: "방패병", model: "ShieldBearer",
            // 방패병 = 큰 방패를 든 해골 병사(04 0.1). 공격(방패 돌진) = push(5.1초) 중 두 손으로 미는 0.8~2.5초.
            // 방패는 따로 만든 소품(ShieldProp)을 정면 0.6 m에 고정한다(미는 손끝이 방패 뒤에 가려지는 거리)
            attackStart: 0.8f, attackSearchEnd: 2.5f, attackFollowThrough: 0.3f);
        var commanderPrefab = MakeEnemyPrefab<Commander>("Elite_Commander",
            // 지휘관 = 등불을 든 해골 사제(04 0.1). 공격하지 않으므로 공격 동작 없음. 걷기·뒷걸음·게걸음으로 거리를 유지한다 (05 12.6)
            MakeMaterial("EliteCommander", new Color(0.75f, 0.65f, 0.3f)), 120, 0, null, EnemyKind.Elite, 1.3f, "지휘관", model: "Commander");
        // 5층 보스 문지기 골렘 (04 3.3, 7.5): 크기 4.4배(플레이테스트: 2.2배는 골렘답지 않게 작음). 3D 모델 = 보라 균열이 빛나는 거친 바위 골렘(04 0.1).
        // 공격 동작: 펀치 = two_hand_attack 중 한 팔 내려치기 구간(기본), 돌 던지기 = two_hand_attack 중 머리 위로 들어 내던지는 구간(Attack2), 내려찍기 = gorilla_pound_attack(Attack3).
        // Golem이 SelectAttackAnim으로 고른다 (05 12.6)
        var golemMat = MakeMaterial("BossGolem", new Color(0.45f, 0.42f, 0.38f));
        var golemPrefab = MakeEnemyPrefab<Golem>("Boss_Golem", golemMat, 900, 20, null, EnemyKind.Boss, 4.4f, "바위 골렘", model: "Golem",
            // 펀치 = two_hand_attack(32초) 중 오른팔 하나를 머리 뒤로 크게 치켜들었다가(20.0~20.2초) 앞으로 내려치는 19.6~20.35초. 자동으로 찾은 타격(20.23초)은 팔이 아직 위에 있어 직접 지정
            // (플레이테스트: 복싱 펀치는 사람 같고, werewolf_anger_swing_1은 팔을 든 채 시작해 예고 동안 준비 동작이 없음)
            attackStart: 19.6f, attackSearchEnd: 20.6f, attackFollowThrough: 0.4f, attackHit: 20.35f, extraAttacks: GolemAttacks(false));
        golemPrefab.groggyMax = 300f;   // 플레이테스트 2026-12-09: 500이면 다섯 판 모두 0번(05 8.4.1 기록) → 300
        golemPrefab.rockMaterial = MakeMaterial("GolemRock", new Color(0.35f, 0.3f, 0.25f));
        golemPrefab.markerMaterial = aoeMat;
        golemPrefab.rockVisualPrefab = MakePropVisualPrefab("Prop_GolemRock", "GolemRockProp", 1f, false);
        PrefabUtility.SavePrefabAsset(golemPrefab.gameObject);

        // 10층 보스 쌍검 기사 (04 3.3, 7.7): 크기 1.5배, 2페이즈는 HP 25%. 3D 모델 = 경갑 + 찢어진 망토의 언데드 쌍검 기사(04 0.1)
        var knightMat = MakeMaterial("BossKnight", new Color(0.25f, 0.28f, 0.4f));
        var knightPrefab = MakeEnemyPrefab<Knight>("Boss_Knight", knightMat, 800, 14, null, EnemyKind.Boss, 1.5f, "세뇌된 쌍검 기사", model: "Knight",
            // 정면 찌르기 = forward_sword_stab(6.0초) 중 오른손을 허리 뒤로 당기는 0.95초부터 정면으로 길게 찌르는 1.80초 구간
            attackStart: 0.95f, attackSearchEnd: 1.95f, attackFollowThrough: 0.35f, attackHit: 1.80f, extraAttacks: KnightAttacks(false));
        knightPrefab.phase2Threshold = 0.25f;
        knightPrefab.swordMaterial = MakeMaterial("KnightSword", new Color(0.85f, 0.85f, 0.9f));
        knightPrefab.swordVisualPrefab = MakeSwordVisualPrefab("Prop_KnightSword", "KnightSwordProp", 0.87f);
        knightPrefab.markerMaterial = MakeTransparentMaterial("KnightMarker", new Color(0.9f, 0.85f, 1f, 0.35f));
        knightPrefab.markerFillMaterial = MakeTransparentMaterial("MarkerFillTransparent", Color.white);   // 안쪽 원도 반투명(05 12.9)
        PrefabUtility.SavePrefabAsset(knightPrefab.gameObject);

        // 15층 보스 소환사 (04 8.1, 7.10): 크기 1.4배, 페이즈 전환 없음. 패링할 공격이 없어 그로기 게이지를 작게(3타·일격만)
        var summonerMat = MakeMaterial("BossSummoner", new Color(0.2f, 0.12f, 0.3f));
        // 3D 모델 = 가면 쓴 의식 사제(04 0.1). 빈손으로 주문을 거는 동작만 쓴다. 소환 = 기본 공격, 장판 = Attack2 (05 12.6)
        var summonerPrefab = MakeEnemyPrefab<Summoner>("Boss_Summoner", summonerMat, 700, 15, null, EnemyKind.Boss, 1.4f, "소환사", model: "Summoner",
            // 소환 = spell_cast73(17초) 중 한 손을 하늘로 높이 치켜드는 1.5~2.5초(예고 1초)
            attackStart: 1.5f, attackSearchEnd: 2.7f, attackFollowThrough: 0.8f, attackHit: 2.5f, extraAttacks: SummonerAttacks());
        summonerPrefab.phase2Threshold = 0f;
        summonerPrefab.groggyMax = 80f;   // 플레이테스트 2026-12-09: 200이면 한 판에 0~1번(05 8.4.1 기록) → 80
        summonerPrefab.aoeMaterial = aoeMat;
        PrefabUtility.SavePrefabAsset(summonerPrefab.gameObject);

        // 20층 보스 고스트 (04 8.2, 7.11): 반투명 몸, 크기 1.3배. HP 30%에서 나타난다(페이즈 전환). 그로기 게이지 없음
        var ghostPrefab = MakeEnemyPrefab<Ghost>("Boss_Ghost", MakeTransparentMaterial("BossGhost", new Color(0.6f, 0.7f, 0.9f, 0.55f)),
            1200, 16, null, EnemyKind.Boss, 1.3f, "고스트", model: "Ghost",   // 플레이테스트: HP 600 → 1200
            attackStart: GhostAttackStart, attackSearchEnd: GhostAttackEnd, attackFollowThrough: 0.2f, attackHit: GhostAttackHit, extraAttacks: GhostAttacks());
        ghostPrefab.phase2Threshold = 0.3f;
        ghostPrefab.markerMaterial = MakeTransparentMaterial("GhostMarker", new Color(1f, 1f, 1f, 0.4f));
        ghostPrefab.handMaterial = MakeTransparentMaterial("GhostHand", new Color(0.85f, 0.9f, 1f, 0.75f));
        ghostPrefab.cloneMaterial = MakeTransparentMaterial("GhostClone", new Color(0.85f, 0.95f, 1f, 0.6f));
        // 3D 외형 (M6-8, 05 12.6): 거대한 유령 손 소품, 분신은 본체 모델을 더 밝고 투명하게
        ghostPrefab.handVisualPrefab = MakePropVisualPrefab("Prop_GhostHand", "GhostHandProp", 1f, false, GhostHandPropRotation);
        var ghostClone = MakeEnemyPrefab<GhostPart>("Boss_GhostClone", ghostPrefab.cloneMaterial, 1, 0, null, EnemyKind.Boss, 1.3f, "분신", model: "Ghost",
            attackStart: GhostAttackStart, attackSearchEnd: GhostAttackEnd, attackFollowThrough: 0.2f, attackHit: GhostAttackHit);
        if (ghostClone.GetComponentInChildren<EnemyAnimator>() != null)
        {
            var cloneSkin = MakeMaterial("Char_GhostClone", Color.white);
            cloneSkin.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Char_Ghost.mat"));
            MakeGhostly(cloneSkin, new Color(1f, 1f, 1f, 0.45f));
            EditorUtility.SetDirty(cloneSkin);
            SetModelMaterial(ghostClone, cloneSkin);
            ghostPrefab.clonePrefab = AssetDatabase.LoadAssetAtPath<GhostPart>("Assets/Prefabs/Boss_GhostClone.prefab");
        }
        PrefabUtility.SavePrefabAsset(ghostPrefab.gameObject);

        // 25층 보스 마법사 (04 8.3, 7.12): 크기 1.5배, 2페이즈 HP 35%. 화살 패링은 게이지가 없어 게이지를 작게
        var archmagePrefab = MakeEnemyPrefab<Archmage>("Boss_Archmage", MakeMaterial("BossArchmage", new Color(0.18f, 0.08f, 0.28f)),
            1000, 18, null, EnemyKind.Boss, 1.5f, "마녀", model: "Archmage",
            // 마법 화살 = staff_cast12(18초) 중 지팡이를 등 뒤로 휘둘러 올렸다가(2.4초) 앞으로 내지르는 3.0초. 예고(0.6초)가 짧아 내지르기 직전만 쓴다
            attackStart: 2.4f, attackSearchEnd: 3.2f, attackFollowThrough: 0.4f, attackHit: 3.0f, extraAttacks: ArchmageAttacks(false));
        archmagePrefab.phase2Threshold = 0.35f;
        archmagePrefab.groggyMax = 200f;
        archmagePrefab.arrowOutSpeedMultiplier = 1f / 3f;   // 플레이테스트 2026-12-09: 부채꼴 얼음 화살 속도 1/3
        archmagePrefab.arrowReturnPhase2 = true;            // 2페이즈: 잠시 뒤 플레이어 위치로 원래 속도로 되돌아온다   // 플레이테스트 2026-12-09: 300이면 한 판에 0번(05 8.4.1 기록) → 200
        archmagePrefab.effectMaterial = MakeTransparentMaterial("ArchmageEffect", new Color(1f, 1f, 1f, 0.45f));
        archmagePrefab.arrowMaterial = MakeMaterial("MagicArrow", new Color(0.8f, 0.45f, 1f));
        archmagePrefab.rockMaterial = MakeMaterial("MeteorRock", new Color(0.45f, 0.18f, 0.1f));
        // 3D 외형(05 12.6): 마법 화살 = 얼음 창(길이 1.4 m, 임의), 메테오 = 용암 균열 바위. 50층은 보라 균열이 더해진 따로 만든 모델
        archmagePrefab.arrowVisualPrefab = MakePropVisualPrefab("Prop_IceSpear", "IceSpearProp", 1.4f, true);
        archmagePrefab.meteorVisualPrefab = MakePropVisualPrefab("Prop_Meteor", "MeteorProp", 1f, false);
        PrefabUtility.SavePrefabAsset(archmagePrefab.gameObject);

        // 30층 보스 골렘(re) (04 8.4, 7.13): 5층 골렘과 같은 클래스에 흑마법 강화 옵션을 켠다. 크기 4.8배(플레이테스트: 2.4 → 4.8), 2페이즈 HP 50%
        // 3D 모델 = 흑마법 강화판(검은 바위·보라 결정, 04 0.1). 동작은 5층과 같고 사슬 = magic_pull(Attack4), 균열 = magic_ground_slam(Attack5)을 더한다
        var golemReMat = MakeMaterial("BossGolemRe", new Color(0.25f, 0.2f, 0.3f));
        var golemRePrefab = MakeEnemyPrefab<Golem>("Boss_GolemRe", golemReMat, 1400, 22, null, EnemyKind.Boss, 4.8f, "침식된 바위 골렘", model: "GolemRe",
            // 펀치 = two_hand_attack(32초) 중 오른팔 하나를 머리 뒤로 크게 치켜들었다가(20.0~20.2초) 앞으로 내려치는 19.6~20.35초. 자동으로 찾은 타격(20.23초)은 팔이 아직 위에 있어 직접 지정
            // (플레이테스트: 복싱 펀치는 사람 같고, werewolf_anger_swing_1은 팔을 든 채 시작해 예고 동안 준비 동작이 없음)
            attackStart: 19.6f, attackSearchEnd: 20.6f, attackFollowThrough: 0.4f, attackHit: 20.35f, extraAttacks: GolemAttacks(true));
        golemRePrefab.phase2Threshold = 0.5f;
        golemRePrefab.rockMaterial = MakeMaterial("GolemRock", new Color(0.35f, 0.3f, 0.25f));
        golemRePrefab.markerMaterial = aoeMat;
        golemRePrefab.darkMaterial = MakeMaterial("GolemDark", new Color(0.35f, 0.1f, 0.5f));
        golemRePrefab.punchHits = 2;
        golemRePrefab.rockBlastRadius = 2.5f;
        golemRePrefab.slamBurstsPhase1 = 2;
        golemRePrefab.slamBurstsPhase2 = 3;
        golemRePrefab.chainEnabled = true;
        golemRePrefab.rockVisualPrefab = MakePropVisualPrefab("Prop_GolemReRock", "GolemReRockProp", 1f, false);
        golemRePrefab.chainSegmentLength = 1.5f;
        golemRePrefab.chainSegmentPrefab = MakePropVisualPrefab("Prop_GolemReChain", "GolemReChainProp", golemRePrefab.chainSegmentLength, true);
        golemRePrefab.riftEnabled = true;
        PrefabUtility.SavePrefabAsset(golemRePrefab.gameObject);

        // 35층 보스 드래곤 (04 8.5, 7.14): 플레이어의 5.4배(플레이테스트로 3배의 1.8배), 2페이즈 HP 50%
        var dragonPrefab = MakeEnemyPrefab<Dragon>("Boss_Dragon", MakeMaterial("BossDragon", new Color(0.45f, 0.1f, 0.08f)),
            1440, 31, null, EnemyKind.Boss, 5.4f, "본 드래곤",   // 플레이테스트 2026-12-09: HP 1600 → 1440 (-10%)
            model: "Dragon",   // 공격력 24 → 31 (플레이테스트: 전체 피해 1.3배). 크기 3배의 1.8배 = 5.4배(플레이테스트 2026-12-08)
            attackStart: DragonAttackStart, attackSearchEnd: DragonAttackEnd, attackFollowThrough: 0.4f, attackHit: DragonAttackHit, extraAttacks: DragonAttacks());
        dragonPrefab.phase2Threshold = 0.5f;
        dragonPrefab.flyHeight = 5.5f;
        dragonPrefab.effectMaterial = MakeTransparentMaterial("DragonEffect", new Color(1f, 1f, 1f, 0.45f));
        dragonPrefab.fireMaterial = MakeMaterial("DragonFireball", new Color(1f, 0.45f, 0.1f));
        PrefabUtility.SavePrefabAsset(dragonPrefab.gameObject);

        // 40층 보스 쌍검 기사(re) (04 8.6, 7.15): 10층 기사와 같은 클래스에 강화 옵션. 2페이즈 HP 50%, 전환 4초 검무. 3D 모델 = 흑염 강화판(04 0.1)
        var knightRePrefab = MakeEnemyPrefab<Knight>("Boss_KnightRe", MakeMaterial("BossKnightRe", new Color(0.12f, 0.08f, 0.18f)),
            1800, 28, null, EnemyKind.Boss, 1.5f, "침식된 쌍검 기사", model: "KnightRe",
            attackStart: 0.95f, attackSearchEnd: 1.95f, attackFollowThrough: 0.35f, attackHit: 1.80f, extraAttacks: KnightAttacks(true));
        knightRePrefab.phase2Threshold = 0.5f;
        knightRePrefab.transitionTime = 4f;
        knightRePrefab.phase2Multiplier = 1.3f;
        knightRePrefab.backSlashCount = 3;
        knightRePrefab.markerFillTime = 1.5f;
        knightRePrefab.twinSwords = true;
        knightRePrefab.crossWaveEnabled = true;
        knightRePrefab.spinEnabled = true;
        knightRePrefab.swordDance = true;
        knightRePrefab.swordMaterial = MakeMaterial("KnightReSword", new Color(0.35f, 0.15f, 0.5f));
        knightRePrefab.swordVisualPrefab = MakeSwordVisualPrefab("Prop_KnightReSword", "KnightReSwordProp", 0.87f);
        knightRePrefab.crossMaterial = MakeMaterial("KnightCross", new Color(0.3f, 0.05f, 0.45f));
        knightRePrefab.markerMaterial = knightPrefab.markerMaterial;
        knightRePrefab.markerFillMaterial = knightPrefab.markerFillMaterial;
        PrefabUtility.SavePrefabAsset(knightRePrefab.gameObject);

        // 45층 보스 라이프코어 (04 8.7, 7.16): 맵 중앙 고정, 2페이즈 HP 25%. 패링할 공격이 없어 그로기 게이지를 작게
        var lifeCorePrefab = MakeEnemyPrefab<LifeCore>("Boss_LifeCore", MakeMaterial("BossLifeCore", new Color(0.55f, 0.05f, 0.15f)),
            2600, 24, null, EnemyKind.Boss, 2f, "라이프코어");   // 플레이테스트: HP 2000 → 2600 (×1.3)
        lifeCorePrefab.phase2Threshold = 0.25f;
        lifeCorePrefab.groggyMax = 240f;   // 플레이테스트: 300 → 240 (-20%)
        lifeCorePrefab.effectMaterial = MakeTransparentMaterial("LifeCoreEffect", new Color(1f, 1f, 1f, 0.45f));
        PrefabUtility.SavePrefabAsset(lifeCorePrefab.gameObject);

        // 50층 보스 마법사(re) (04 8.8, 7.17): 25층 대마법사와 같은 클래스에 50층 옵션.
        // HP 70%에 골렘(re), 40%에 쌍검 기사(re)를 최대 HP 50%로 불러내고, 기사를 처치하면 2페이즈(HP 기준 전환은 쓰지 않음).
        var archmageRePrefab = MakeEnemyPrefab<Archmage>("Boss_ArchmageRe", MakeMaterial("BossArchmageRe", new Color(0.1f, 0.03f, 0.16f)),
            1000, 18, null, EnemyKind.Boss, 1.5f, "침식된 마녀", model: "ArchmageRe",
            attackStart: 2.4f, attackSearchEnd: 3.2f, attackFollowThrough: 0.4f, attackHit: 3.0f, extraAttacks: ArchmageAttacks(true));
        archmageRePrefab.phase2Threshold = 0f;
        archmageRePrefab.groggyMax = 300f;
        archmageRePrefab.summonBosses = true;
        archmageRePrefab.darkOrbs = true;
        archmageRePrefab.effectMaterial = archmagePrefab.effectMaterial;
        archmageRePrefab.arrowMaterial = archmagePrefab.arrowMaterial;
        archmageRePrefab.rockMaterial = archmagePrefab.rockMaterial;
        archmageRePrefab.arrowVisualPrefab = MakePropVisualPrefab("Prop_IceSpearRe", "IceSpearReProp", 1.4f, true);
        archmageRePrefab.meteorVisualPrefab = MakePropVisualPrefab("Prop_MeteorRe", "MeteorReProp", 1f, false);
        archmageRePrefab.orbMaterial = MakeMaterial("DarkOrb", new Color(0.3f, 0.05f, 0.45f));
        PrefabUtility.SavePrefabAsset(archmageRePrefab.gameObject);

        // 옥상 최종 보스 장검 기사 (04 8.9, 7.18): 3페이즈(HP 50% 공격력 +30%, 20% 모든 공격 패링 불가)
        var longswordPrefab = MakeEnemyPrefab<LongswordKnight>("Boss_LongswordKnight", MakeMaterial("BossLongsword", new Color(0.55f, 0.55f, 0.6f)),
            2500, 26, null, EnemyKind.Boss, 1.8f, "???", model: "LongswordKnight",
            attackStart: LongswordAttackStart, attackSearchEnd: LongswordAttackEnd, attackFollowThrough: 0.6f, attackHit: LongswordAttackHit, extraAttacks: LongswordAttacks());
        longswordPrefab.phase2Threshold = 0.5f;
        longswordPrefab.phase3Threshold = 0.2f;
        longswordPrefab.swordMaterial = MakeMaterial("Longsword", new Color(0.9f, 0.9f, 0.95f));
        longswordPrefab.effectMaterial = MakeTransparentMaterial("LongswordEffect", new Color(1f, 1f, 1f, 0.4f));
        PrefabUtility.SavePrefabAsset(longswordPrefab.gameObject);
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
        runner.shieldBearerPrefab = shieldBearerPrefab;
        runner.commanderPrefab = commanderPrefab;
        runner.golemPrefab = golemPrefab;
        runner.knightPrefab = knightPrefab;
        runner.summonerPrefab = summonerPrefab;
        runner.ghostPrefab = ghostPrefab;
        runner.archmagePrefab = archmagePrefab;
        runner.golemRePrefab = golemRePrefab;
        runner.dragonPrefab = dragonPrefab;
        runner.knightRePrefab = knightRePrefab;
        runner.lifeCorePrefab = lifeCorePrefab;
        runner.archmageRePrefab = archmageRePrefab;
        runner.longswordKnightPrefab = longswordPrefab;
        runnerGo.AddComponent<FloorHud>();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), FloorScenePath);
        Debug.Log("[PrototypeSceneBuilder] 씬 생성 완료: " + FloorScenePath);
    }

    static T MakeEnemyPrefab<T>(string name, Material mat, int hp, int damage, Material projectileMat,
        EnemyKind kind = EnemyKind.Minion, float scale = 1f, string displayName = "", string model = null,
        float attackStart = 0f, float attackSearchEnd = -1f, float attackFollowThrough = 0.6f, bool attackLocksHips = true,
        AttackSpec[] extraAttacks = null, float attackHit = -1f) where T : Enemy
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
        if (model != null) AttachCharacterModel(go, model, attackStart, attackSearchEnd, attackFollowThrough, attackLocksHips, extraAttacks, attackHit);
        // 방패병: 모델이 있으면 방패도 3D 소품으로 정면에 붙인다(없으면 ShieldBearer가 판자 방패를 만든다)
        if (enemy is ShieldBearer && model != null) AttachProp(go, "ShieldProp", "Shield", new Vector3(0f, 0.05f, 0.6f), 1.45f);
        // 광전사: VARCO 3D가 T자세 메시에서 도끼를 빼 버려 도끼를 따로 만들어 오른손 뼈에 붙인다(대기 자세에서 날이 앞 아래를 향하게)
        if (enemy is Berserker && model != null) AttachHandProp(go, "AxeProp", "RightHand", 1.6f, 0.25f, new Vector3(0f, -0.7f, 0.7f));
        // 마법사: 떠다니는 망령이라 무릎 아래를 없애고 띄워 천천히 출렁인다(사용자 결정)
        if (enemy is Mage && model != null) MakeFloating(go, 0.1f, 0.06f, 2.6f, "LeftLeg", "RightLeg");
        // 고스트·분신: 드레스 자락이 발을 덮은 채 떠서 천천히 출렁인다. 이동 동작 없이 대기 동작으로 미끄러지듯 움직인다(05 12.6)
        if ((enemy is Ghost || enemy is GhostPart) && model != null) MakeFloating(go, 0.25f, 0.08f, 3f);
        // 드래곤: 무거운 걷기(dragon_heavy_walk). 걸음 폭이 몸 크기에 비례
        if (enemy is Dragon && model != null)
        {
            var da = go.GetComponentInChildren<EnemyAnimator>();
            if (da != null) da.moveClipSpeed = 1.1f * scale;
            if (da != null) SetupWingFlap(da);
        }
        // 지휘관: 왼손에 등불을 매단다(늘 수직, 주황 빛). 걷기 동작이라 원래 속도의 기준을 1.5 m/s로
        if (enemy is Commander && model != null)
        {
            AttachHangingProp(go, "LanternProp", "LeftHand", 0.45f, new Color(1f, 0.6f, 0.2f));
            var ca = go.GetComponentInChildren<EnemyAnimator>();
            if (ca != null) ca.moveClipSpeed = 1.5f;
        }

        // 라이프코어: 꼭짓점을 세운 거친 보라 광물 정육면체 + 붉은 반투명 정육면체 하나, 접근 제한 벽(사용자 결정, 04 0.1·7.16)
        if (enemy is LifeCore) AttachLifeCoreModel(go);

        // 골렘: 무거운 걷기(gorilla_heavy_walk). 걸음 폭이 몸 크기에 비례하므로 원래 속도의 기준도 배율에 비례(2.2배일 때 2.5 m/s)
        if (enemy is Golem && model != null)
        {
            var ga = go.GetComponentInChildren<EnemyAnimator>();
            if (ga != null) ga.moveClipSpeed = 2.5f * scale / 2.2f;
        }
        // 쌍검 기사: 양손 손가락 뼈(HandLoRA_Bip01_R/L_Finger*) 기준으로 손바닥 안에 단검(기존 절반 크기 0.58 m)을 역수로 쥐게 한다
        if (enemy is Knight && model != null)
        {
            string swordProp = model == "KnightRe" ? "KnightReSwordProp" : "KnightSwordProp";
            AttachHandProp(go, swordProp, "RightHand", 0.58f, 0.13f, new Vector3(0.1f, -0.1f, -0.98f), "RightSword", useFingerGrip: true, reverseGrip: true);
            AttachHandProp(go, swordProp, "LeftHand", 0.58f, 0.13f, new Vector3(-0.1f, -0.1f, -0.98f), "LeftSword", useFingerGrip: true, reverseGrip: true);
        }
        // 장검 기사: 오른손에 양손 장검(키 2 m 기준 1.5 m)을 코등이 바로 아래에서 쥔다. 왼손은 양손검 동작이 자루 아래쪽으로 가져온다(05 12.6)
        if (enemy is LongswordKnight && model != null)
        {
            AttachHandProp(go, "LongswordProp", "RightHand", 1.5f, 0.17f, Vector3.up, "Longsword", useFingerGrip: true, gripPivot: "LongswordGrip");   // 도약 때 역수로 돌려 쥔다
            // 이동은 걷기(사용자 결정). 믹사모 걷기는 키 1.8 m에서 약 1.5 m/s → 키 2 m 기준 약 1.6 m/s로 임의. 걸음 폭이 몸 크기에 비례하므로 크기 배율을 곱한다
            var la = go.GetComponentInChildren<EnemyAnimator>();
            if (la != null) { la.moveClipSpeed = 1.6f * scale; la.moveDirClipSpeed = 1.4f * scale; }
        }
        // 대마법사: 오른손에 긴 지팡이(키 2 m 기준 2.1 m, 아래에서 62% 지점)를 쥔다. 대기 동작(staff_idle)이 지팡이를 세워 든 자세라 그 자세에서 지팡이를 수직으로 맞추면
        // 다른 지팡이 동작도 같은 손 기준 각도를 따른다(손가락 뼈 기준 파지는 펼친 손에서 축이 흔들려 쓰지 않음, 05 12.6)
        // 이동은 걷기(feminine_walk, 키 2 m에서 약 1.4 m/s로 임의)라 원래 속도의 기준을 1.4 m/s × 크기 배율로 (걸음 폭이 몸 크기에 비례)
        // 소환사: 걷기(walk_looping)·뒷걸음·게걸음. 이동 1.5 m/s라 지휘관처럼 원래 속도 기준 1.5 m/s
        if (enemy is Summoner && model != null)
        {
            var sa = go.GetComponentInChildren<EnemyAnimator>();
            if (sa != null) sa.moveClipSpeed = 1.5f;
        }
        if (enemy is Archmage && model != null)
        {
            string staffProp = model == "ArchmageRe" ? "ArchmageReStaffProp" : "ArchmageStaffProp";
            AttachHandProp(go, staffProp, "RightHand", 2.1f, 0.62f, Vector3.up, "Staff", palmPivot: true);
            var ma = go.GetComponentInChildren<EnemyAnimator>();
            if (ma != null) ma.moveClipSpeed = 1.4f * scale;
            // 플레이테스트(사용자 요청 2026-12-08): 모델 방향을 시계방향으로 15° 돌린다
            if (ma != null) ma.yawOffset = 15f;
        }

        string path = "Assets/Prefabs/" + name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<T>();
    }

    // ---- 3D 캐릭터 모델 (M6, 05 12.6) ----

    const string CharacterRoot = "Assets/Art/Characters/";
    const float CharacterHeight = 2f;   // CharacterController 높이에 맞춘다

    /// <summary>
    /// Assets/Art/Characters/{model}/{model}_Idle.fbx가 있으면 캡슐 대신 그 모델을 붙이고 EnemyAnimator에 클립을 넣는다.
    /// 동작 파일: _Idle, _Run, _Attack, _HitLight, _HitStrong, _Death, (선택) _Back·_Left·_Right(뒷걸음·게걸음). 없으면 캡슐 그대로 둔다.
    /// 모델 키는 CharacterController 높이(2 m)에 맞추고 발을 바닥에 둔다(캡슐 중심이 원점이라 y = -1).
    /// </summary>
    /// <summary>추가 공격 동작: {model}_{file}.fbx의 start부터 재생하고 searchEnd까지에서 손이 가장 빠른 순간을 타격으로 본다 (05 12.6)</summary>
    struct AttackSpec
    {
        public string file; public float start, searchEnd, followThrough, hit; public bool locksHips;
        public AttackSpec(string file, float start, float searchEnd, float followThrough, bool locksHips = true, float hit = -1f)
        { this.file = file; this.start = start; this.searchEnd = searchEnd; this.followThrough = followThrough; this.locksHips = locksHips; this.hit = hit; }
    }

    /// <summary>쌍검 기사 추가 공격 동작(05 12.6). Attack2 = X자 베기/검기, Attack3 = 칼 던지기, Attack4 = 돌진 준비, Attack5 = 뒤 내려치기, (re만) Attack6 = 쌍검 회오리</summary>
    static AttackSpec[] KnightAttacks(bool re)
    {
        var list = new System.Collections.Generic.List<AttackSpec>
        {
            // X자 베기·흑염 검기 = dual_sword_attack07(7.7초) 중 양손 쌍검을 머리 위로 교차해 들었다가(3.5~3.6초) 동시에 X자로 베어 내리는 3.20~4.00초
            new AttackSpec("Attack2", 3.20f, 4.15f, 0.35f, hit: 4.00f),
            // 칼 던지기 = forward_throw(12.4초) 중 오른팔을 뒤로 크게 젖혔다가 앞으로 뿌리는 0.80~1.50초
            new AttackSpec("Attack3", 0.80f, 1.65f, 0.35f, hit: 1.50f),
            // 돌진 준비 = fast_sword_dodge04(13.5초) 중 몸을 낮춰 도약 자세로 웅크리는 3.85~4.35초
            new AttackSpec("Attack4", 3.85f, 4.45f, 0.05f, hit: 4.35f),
            // 순간이동 뒤 내려치기 = forward_sword_stab(6.0초) 후반부 양손 검을 나란히 머리 위로 높이 들었다가(3.1초) 정면으로 찍어 내리는 2.60~3.50초
            new AttackSpec("Attack5", 2.60f, 3.65f, 0.40f, hit: 3.50f),
        };
        if (re)
        {
            // 쌍검 회오리 = spin_dual_attack04(7.1초) 중 양팔을 좌우 수평으로 크게 벌려 회전 베기를 하는 0.40~1.30초 (회전 유지를 위해 골반 고정 끔)
            list.Add(new AttackSpec("Attack6", 0.40f, 1.45f, 3.0f, locksHips: false, hit: 1.30f));
        }
        return list.ToArray();
    }

    /// <summary>골렘 추가 공격 동작(05 12.6). Attack2 = 돌 던지기, Attack3 = 내려찍기, (re만) Attack4 = 사슬, Attack5 = 균열</summary>
    static AttackSpec[] GolemAttacks(bool re)
    {
        var list = new System.Collections.Generic.List<AttackSpec>
        {
            // 돌 던지기 = two_hand_attack(32초) 중 두 손을 머리 위로 드는 3.4초부터 앞으로 내던지는 4.6초 무렵(플레이테스트: 야구공 던지기는 사람 같음)
            new AttackSpec("Attack2", 3.4f, 4.75f, 0.4f),
            // 내려찍기 = gorilla_pound_attack(6.4초): 두 팔을 드는 1.5초부터, 두 주먹이 땅에 닿는 2.6초 무렵. 두 번째 내려치기(4초) 전에 끊는다
            new AttackSpec("Attack3", 1.5f, 2.9f, 0.5f),
        };
        if (re)
        {
            // 사슬 = magic_pull(7.4초): 팔을 뻗는 1.1초에 사슬을 쏘고, 끌어당기는 자세를 1초 이어 간다
            list.Add(new AttackSpec("Attack4", 0.25f, 1.3f, 1.0f));
            // 균열 = magic_ground_slam(7.6초): 팔을 드는 2초부터 땅을 치는 4.4초 무렵
            list.Add(new AttackSpec("Attack5", 2.0f, 4.8f, 0.5f));
        }
        return list.ToArray();
    }

    /// <summary>소환사 추가 공격 동작(05 12.6). Attack2 = 장판</summary>
    // 고스트 돌진 예고 = zombie_roar 중 두 손을 얼굴로 모았다(2.9초) 앞으로 몸을 내미는(3.3초) 구간. 예고가 끝나면 바로 돌진 동작(Charge)으로 (05 12.6)
    const float GhostAttackStart = 2.6f, GhostAttackEnd = 3.6f, GhostAttackHit = 3.3f;
    /// <summary>유령 손 소품(FBX) 방향 보정: 손가락이 +Z, 손바닥이 아래로 오게 돌린다</summary>
    static readonly Quaternion GhostHandPropRotation = Quaternion.identity;

    /// <summary>고스트 추가 동작: Attack2 = 3단계 등장(zombie_roar 전체, 몸을 웅크렸다 두 팔을 들며 포효)</summary>
    // 드래곤 (M6-9, 05 12.6): Attack = 첫째 앞발(ground_smash_roar 두 앞발을 높이 들었다 땅을 내려찍음 0.4~1.1초), Attack6 = 둘째 앞발(같은 클립의 두 번째 내려찍기 1.5~2.2초), Attack2 = 브레스(dragon_fire_breath_1, 뒤로 젖혔다 머리를 내밂),
    // Attack3 = 포효(dragon_roar, 웅크렸다 일어서며 포효), Attack4 = 꼬리 휩쓸기(turn43, 몸을 틀며 꼬리를 휘두름), Attack5 = 착지(dragon_landing_1, 1초에 땅에 닿음)
    const float DragonAttackStart = 0.4f, DragonAttackEnd = 1.3f, DragonAttackHit = 1.1f;
    static AttackSpec[] DragonAttacks() => new[]
    {
        new AttackSpec("Attack2", 0.5f, 2.2f, 0.4f, hit: 1.4f),
        new AttackSpec("Attack3", 6.5f, 8.5f, 1.0f, hit: 8.0f),
        new AttackSpec("Attack4", 0.9f, 2.2f, 0.5f, hit: 1.8f),
        new AttackSpec("Attack5", 0.5f, 1.9f, 0.9f, hit: 1.0f),
        new AttackSpec("Attack", 1.5f, 2.4f, 0.5f, hit: 2.2f),   // Attack6 = 둘째 앞발: 같은 클립의 두 번째 들어 올려 내려찍기
    };

    // 옥상 장검 기사 (M6-11, 05 12.6): 모든 동작이 양손 대검(사용자 결정). 동작은 사용자가 믹사모에서 고른 클립을 MixamoRetarget으로 구운 .anim.
    // Attack = 종베기(vertical 1.7초): 검을 머리 위로 치켜들었다가(0~0.6초) 몸을 숙이며 0.85초에 앞으로 내려친다
    const float LongswordAttackStart = 0.0f, LongswordAttackEnd = 1.2f, LongswordAttackHit = 0.85f;
    /// <summary>장검 기사 추가 동작(LongswordKnight.Anim* 순서). Attack2 = 횡베기, Attack3 = 돌진 찌르기, Attack4 = 도약, Attack5 = 충격파,
    /// Attack6 = 반격 태세(낮춘 자세 유지), Attack7 = 차징(치켜든 자세 유지), Attack8 = 회전베기(클립이 몸을 한 바퀴 돌린다),
    /// Attack9 = 차징 종베기(차징 클립의 내려치기), Attack10 = 반격 발동 회전베기(회전베기를 돌기 시작한 순간부터)</summary>
    static AttackSpec[] LongswordAttacks() => new[]
    {
        // 횡베기 = horizontal(1.27초): 검을 들어 올려 옆으로 젖혔다가 0.7초에 몸 앞을 가로질러 벤다
        new AttackSpec("Attack2", 0.1f, 1.0f, 0.5f, hit: 0.7f),
        // 돌진 찌르기 = thrust(1.77초): 몸을 낮춰 검을 뒤로 뺐다가(0.1~0.8초) 1.15초에 내지른다(돌진은 그 뒤)
        new AttackSpec("Attack3", 0.1f, 1.4f, 0.5f, hit: 1.15f),
        // 도약 = great sword jump attack(2.1초): 웅크렸다가 0.5초에 뛰어오르고, 체공 동안 0.5~1.2초(머리 위로 든 검을 땅으로 내려찍기)를 늘려 재생한다
        new AttackSpec("Attack4", 0.1f, 0.7f, 0.6f, hit: 0.5f),
        // 충격파 = stomp(2.97초): 검을 머리 위로 들어(0.3~1.4초) 1.75초에 땅에 내려찍고 꽂은 채 웅크린다
        new AttackSpec("Attack5", 0.25f, 2.0f, 0.6f, hit: 1.75f),
        // 반격 태세 = counter(1.4초, 거의 정지): 낮춘 자세를 반격 태세 동안 유지
        new AttackSpec("Attack6", 0.0f, 0.5f, 0.25f, hit: 0.2f),
        // 차징 = charge(4.8초): 검을 머리 위로 치켜든 0.65초부터 자세를 차징 동안 유지
        new AttackSpec("Attack7", 0.3f, 1.0f, 0.25f, hit: 0.65f),
        // 회전베기 = spin(1.73초): 0.05~0.93초에 몸을 한 바퀴 돌리며 0.85초에 벤다. 클립이 직접 돌아서 골반 방향을 고정하지 않는다
        new AttackSpec("Attack8", 0.0f, 1.2f, 0.6f, locksHips: false, hit: 0.85f),
        // 차징 종베기 = charge 클립의 1.5초(검을 더 뒤로 젖힘)부터 2.3초에 내려친다
        new AttackSpec("Attack7", 1.5f, 2.6f, 0.6f, hit: 2.3f),
        // 반격 발동 = 회전베기 클립을 돌기 시작한 순간(0.02초)부터 LongswordKnight.counterSpinClipWindow만큼
        new AttackSpec("Attack8", 0.0f, 0.5f, 0.6f, locksHips: false, hit: 0.02f),
    };

    static AttackSpec[] GhostAttacks() => new[] { new AttackSpec("Attack2", 2.0f, 3.6f, 2.5f, hit: 2.2f) };

    static AttackSpec[] SummonerAttacks() => new[]
    {
        // 장판 = magic_ground_attack_1(3.3초) 중 무릎을 꿇고 땅에 손을 짚는 1.25초. 장판은 예고가 없어 StrikeFollowAnim으로 이 순간부터 0.8초만 보인다
        new AttackSpec("Attack2", 0.5f, 1.5f, 0.8f, hit: 1.25f),
    };

    /// <summary>대마법사 추가 공격 동작(05 12.6). Attack2 = 메테오, Attack3 = 파동, Attack4 = 배리어, (re만) Attack5 = 어둠의 구체</summary>
    static AttackSpec[] ArchmageAttacks(bool re)
    {
        var list = new System.Collections.Generic.List<AttackSpec>
        {
            // 메테오 = staff_attack06(15초) 중 낮게 든 지팡이(3.5초)를 하늘로 곧게 치켜드는 4.0초, 치켜든 자세를 1초 이어 간다
            new AttackSpec("Attack2", 3.5f, 4.2f, 1.0f, hit: 4.0f),
            // 파동 = magic_ground_slam(7.6초) 중 머리 위로 든 지팡이(3.5초)를 땅으로 내려치는 4.3초
            new AttackSpec("Attack3", 3.5f, 4.5f, 0.5f, hit: 4.3f),
            // 배리어 = staff_cast15(27초) 중 두 팔을 머리 위로 드는 4.0~5.0초. 그 뒤 26초까지 팔을 든 채 주문을 외는 구간을 배리어 동안 StrikeFollowAnim으로 늘려 재생한다
            new AttackSpec("Attack4", 4.0f, 5.2f, 0.5f, hit: 5.0f),
        };
        // 어둠의 구체 = staff_cast09(6.3초) 중 지팡이를 옆으로 감았다가(2.4초) 앞으로 내지르는 3.3초
        if (re) list.Add(new AttackSpec("Attack5", 2.4f, 3.5f, 0.6f, hit: 3.3f));
        return list.ToArray();
    }

    static void AttachCharacterModel(GameObject go, string model, float attackStart, float attackSearchEnd, float attackFollowThrough, bool attackLocksHips,
        AttackSpec[] extraAttacks = null, float attackHit = -1f)
    {
        string dir = CharacterRoot + model + "/" + model;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "_Idle.fbx");
        if (source == null)
        {
            Debug.LogWarning("[PrototypeSceneBuilder] 모델 없음, 캡슐 사용: " + dir + "_Idle.fbx");
            return;
        }

        // 캡슐 모양과 코를 없애고 모델만 보이게 한다
        Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        var nose = go.transform.Find("Nose");
        if (nose != null) Object.DestroyImmediate(nose.gameObject);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Model";
        inst.transform.SetParent(go.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        // 키를 CharacterController 높이(로컬 2 m)에 맞춘다. RendererBounds는 월드 크기라 부모 배율(자폭체 0.8 등)로 나눠 로컬로 바꾼다
        float s = go.transform.lossyScale.y;
        Bounds b = RendererBounds(inst);
        float k = b.size.y > 0.01f ? CharacterHeight * s / b.size.y : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        inst.transform.localPosition = new Vector3(0f, -CharacterHeight * 0.5f - (b.min.y - go.transform.position.y) / s, 0f);
        var skinMat = MakeCharacterMaterial(model);
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.updateWhenOffscreen = true;
            if (skinMat != null)
            {
                var ms = new Material[smr.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = skinMat;
                smr.sharedMaterials = ms;
            }
        }

        var animator = inst.GetComponent<Animator>();
        if (animator == null) animator = inst.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var anim = inst.AddComponent<EnemyAnimator>();
        anim.idle = LoadClip(dir + "_Idle.fbx");
        anim.move = LoadClip(dir + "_Run.fbx");
        anim.moveBack = LoadClip(dir + "_Back.fbx");
        anim.moveLeft = LoadClip(dir + "_Left.fbx");
        anim.moveRight = LoadClip(dir + "_Right.fbx");
        anim.attack = LoadClip(dir + "_Attack.fbx");
        anim.hitLight = LoadClip(dir + "_HitLight.fbx");
        anim.hitStrong = LoadClip(dir + "_HitStrong.fbx");
        anim.death = LoadClip(dir + "_Death.fbx");
        anim.groggy = LoadClip(dir + "_Groggy.fbx");     // 선택: 보스 그로기(장검 기사)
        anim.charge = LoadClip(dir + "_Charge.fbx");     // 선택: 돌진(광전사)
        anim.recoil = LoadClip(dir + "_Recoil.fbx");     // 선택: 돌진 뒤 충돌 경직
        if (anim.attack != null)
        {
            // 공격 클립의 쓸 구간: attackStart부터 재생하고, 그 뒤 attackSearchEnd까지에서 손이 가장 빠른 순간을 타격으로 본다
            anim.attackStartTime = Mathf.Clamp(attackStart, 0f, anim.attack.length);
            float end = attackSearchEnd > attackStart ? Mathf.Min(attackSearchEnd, anim.attack.length) : anim.attack.length * 0.85f;
            float from = attackSearchEnd > attackStart ? attackStart : anim.attack.length * 0.15f;
            // attackHit > 0이면 그 시점을 그대로 쓴다(손에 든 무기 끝이 손보다 늦게 닿는 동작)
            anim.attackHitTime = attackHit > 0f ? Mathf.Min(attackHit, anim.attack.length) : FindStrikeTime(inst, anim.attack, from, end);
            anim.attackFollowThrough = attackFollowThrough;
            anim.attackLocksHips = attackLocksHips;
        }
        if (extraAttacks != null)
        {
            var list = new System.Collections.Generic.List<EnemyAnimator.AttackVariant>();
            foreach (var spec in extraAttacks)
            {
                var clip = LoadClip(dir + "_" + spec.file + ".fbx");
                var v = new EnemyAnimator.AttackVariant { clip = clip, followThrough = spec.followThrough, locksHips = spec.locksHips };
                if (clip != null)
                {
                    v.startTime = Mathf.Clamp(spec.start, 0f, clip.length);
                    float end = spec.searchEnd > spec.start ? Mathf.Min(spec.searchEnd, clip.length) : clip.length * 0.85f;
                    v.hitTime = spec.hit > 0f ? Mathf.Min(spec.hit, clip.length) : FindStrikeTime(inst, clip, v.startTime, end);
                    Debug.Log($"[PrototypeSceneBuilder] 추가 공격: {model}_{spec.file} 구간 {v.startTime:0.00}~{v.hitTime:0.00}s / {clip.length:0.00}s");
                }
                list.Add(v);
            }
            anim.extraAttacks = list.ToArray();
        }

        // 몸 방향 고정용 기준: 대기 동작 첫 프레임의 골반 회전(모델 기준). 05 12.6
        anim.hips = FindNamed(inst.transform, "Hips");
        anim.head = FindNamed(inst.transform, "Head");   // 엘리트 HP 바 높이 기준(05 11장)
        if (anim.hips != null && anim.idle != null)
        {
            anim.idle.SampleAnimation(inst, 0f);
            anim.idleHipsRelative = Quaternion.Inverse(inst.transform.rotation) * anim.hips.rotation;
        }
        float YawOf(AnimationClip c, float t)
        {
            if (c == null || anim.hips == null) return 0f;
            c.SampleAnimation(inst, t);
            return EnemyAnimator.BodyYaw(inst.transform, anim.hips, anim.idleHipsRelative, out _);
        }
        float runYaw = anim.move != null ? YawOf(anim.move, anim.move.length * 0.5f) : 0f;
        float atkStart = YawOf(anim.attack, anim.attackStartTime), atkHit = YawOf(anim.attack, anim.attackHitTime);
        anim.idle?.SampleAnimation(inst, 0f);
        // 발을 바닥에 맞춘다: T자세 경계 상자로 놓으면 대기 자세에서 발이 0.15~0.28 m(모델 기준) 떠 있었다(플레이테스트, 지휘관).
        // 대기 자세 첫 프레임의 실제 가장 낮은 정점을 캡슐 아래 끝(바닥)에 둔다
        if (anim.idle != null)
        {
            anim.idle.SampleAnimation(inst, 0f);
            float minY = float.MaxValue;
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                smr.BakeMesh(m, true);
                foreach (var v in m.vertices) minY = Mathf.Min(minY, smr.transform.TransformPoint(v).y);
                Object.DestroyImmediate(m);
            }
            float floorY = go.transform.position.y - CharacterHeight * 0.5f * s;
            if (minY < float.MaxValue) inst.transform.localPosition -= new Vector3(0f, (minY - floorY) / s, 0f);
        }
        Debug.Log($"[PrototypeSceneBuilder] 모델 연결: {model} 배율 {k:0.###}, 공격 구간 {anim.attackStartTime:0.00}~{anim.attackHitTime:0.00}s / {(anim.attack != null ? anim.attack.length : 0f):0.00}s, " +
                  $"골반 방향(대기 대비) 달리기 {runYaw:0}° 공격 시작 {atkStart:0}° 타격 {atkHit:0}° — 게임에서는 매 프레임 이만큼 반대로 돌린다");
    }

    /// <summary>
    /// 움직이지 않는 3D 소품(Assets/Art/Characters/{prop}/{prop}.fbx)을 적 루트의 자식으로 붙인다. 모델 골반 보정의 영향을 받지 않는다.
    /// 가장 얇은 축이 앞뒤(z)가 되게 돌리고, 높이를 height(로컬 m)에 맞춰 localPos에 중심을 둔다. 파일이 없으면 아무것도 하지 않는다.
    /// </summary>
    static void AttachProp(GameObject go, string prop, string childName, Vector3 localPos, float height)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        if (source == null) return;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = childName;
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        Quaternion importRot = inst.transform.localRotation;   // FBX 루트의 축 보정 회전은 그대로 둔다
        inst.transform.SetParent(go.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = importRot;
        inst.transform.localScale = Vector3.one;
        // 가장 얇은 축을 z로
        Bounds b = RendererBounds(inst);
        if (b.size.x < b.size.z) inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * importRot;
        float s = go.transform.lossyScale.y;
        b = RendererBounds(inst);
        float k = b.size.y > 0.01f ? height * s / b.size.y : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        Vector3 centerLocal = go.transform.InverseTransformPoint(b.center);
        inst.transform.localPosition = localPos - centerLocal;
        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }
        Debug.Log($"[PrototypeSceneBuilder] 소품 연결: {prop} 배율 {k:0.###}, 회전 {inst.transform.localEulerAngles.y:0}°");
    }

    /// <summary>
    /// 무기 소품(Assets/Art/Characters/{prop}/{prop}.fbx, 세로로 선 모양이고 머리가 위)을 모델의 손 뼈에 붙인다. 동작을 따라 움직인다.
    /// 길이를 length(로컬 m)에 맞추고, 아래에서 gripFromBottom 비율 지점을 손에 둔다. 대기 동작 첫 자세에서 자루 → 머리 방향이 headDirLocal(적 기준)이 되게 돌린다.
    /// </summary>
    /// <summary>
    /// 손에 매다는 소품(지휘관 등불): 소품의 맨 위 가운데가 손 뼈에 오도록 매달고, HangFromBone이 매 프레임 손 위치를 따라가며 수직을 유지한다.
    /// 소품 가운데에 점광원을 둔다(lightColor). 소품 파일은 Assets/Art/Characters/{prop}/{prop}.fbx (05 12.6)
    /// </summary>
    static void AttachHangingProp(GameObject go, string prop, string boneName, float height, Color lightColor)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        var anim = go.GetComponentInChildren<EnemyAnimator>();
        if (source == null || anim == null) { Debug.LogWarning("[PrototypeSceneBuilder] 소품 없음: " + prop); return; }
        var bone = FindNamed(anim.transform, boneName);
        if (bone == null) { Debug.LogWarning("[PrototypeSceneBuilder] 뼈 없음: " + boneName); return; }
        anim.idle?.SampleAnimation(anim.gameObject, 0f);

        var hang = new GameObject(prop + "Hang").transform;
        hang.SetParent(go.transform, false);
        var follow = hang.gameObject.AddComponent<HangFromBone>();
        follow.anchor = bone;
        follow.facing = go.transform;
        follow.Apply();

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = prop;
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        Quaternion importRot = inst.transform.localRotation;   // FBX 루트의 축 보정 회전은 그대로 둔다
        inst.transform.SetParent(hang, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = importRot;
        inst.transform.localScale = Vector3.one;
        Bounds b = RendererBounds(inst);
        float k = b.size.y > 0.01f ? height * go.transform.lossyScale.y / b.size.y : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        // 맨 위 가운데(고리)를 손 뼈에 둔다
        inst.transform.position += hang.position - new Vector3(b.center.x, b.max.y, b.center.z);
        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }

        var lightGo = new GameObject(prop + "Light");
        lightGo.transform.SetParent(hang, false);
        lightGo.transform.position = RendererBounds(inst).center;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lightColor;
        light.range = 3f;
        light.intensity = 1.2f;   // 3이면 로브가 하얗게 날아가 보였다
        light.shadows = LightShadows.None;
        Debug.Log($"[PrototypeSceneBuilder] 매단 소품: {prop} → {boneName}, 배율 {k:0.###}");
    }

    /// <summary>떠다니는 적: 이름이 같은 뼈(자식까지)를 매 프레임 크기 0으로 줄이고, 모델을 height만큼 띄워 amplitude·period로 출렁인다 (05 12.6)</summary>
    /// <summary>드래곤 날갯짓(05 12.6): 날개 팔 뼈(위팔·아래팔·손)를 EnemyAnimator에 넣는다</summary>
    static void SetupWingFlap(EnemyAnimator anim)
    {
        string[] names = { "Arm", "ForeArm", "Hand" };
        Transform[] Bones(string side, Transform root) => System.Array.ConvertAll(names, n => FindNamed(root, side + n));
        anim.wingBonesLeft = Bones("Left", anim.transform);
        anim.wingBonesRight = Bones("Right", anim.transform);
        if (System.Array.Exists(anim.wingBonesLeft, b => b == null) || System.Array.Exists(anim.wingBonesRight, b => b == null))
            Debug.LogWarning("[PrototypeSceneBuilder] 날개 뼈를 다 찾지 못함: " + anim.name);
    }

    static void MakeFloating(GameObject go, float height, float amplitude, float period, params string[] hideBones)
    {
        var anim = go.GetComponentInChildren<EnemyAnimator>();
        if (anim == null) return;
        var list = new System.Collections.Generic.List<Transform>();
        foreach (string n in hideBones)
        {
            var b = FindNamed(anim.transform, n);
            if (b != null) list.Add(b);
            else Debug.LogWarning("[PrototypeSceneBuilder] 뼈 없음: " + n);
        }
        anim.hiddenBones = list.ToArray();
        anim.hoverHeight = height;
        anim.hoverAmplitude = amplitude;
        anim.hoverPeriod = period;
    }

    static void AttachHandProp(GameObject go, string prop, string boneName, float length, float gripFromBottom, Vector3 headDirLocal, string childName = null, bool useFingerGrip = false, bool reverseGrip = false, bool palmPivot = false, string gripPivot = null)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        var anim = go.GetComponentInChildren<EnemyAnimator>();
        if (source == null || anim == null) return;
        var bone = FindNamed(anim.transform, boneName);
        if (bone == null) { Debug.LogWarning("[PrototypeSceneBuilder] 뼈 없음: " + boneName); return; }
        anim.idle?.SampleAnimation(anim.gameObject, 0f);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = string.IsNullOrEmpty(childName) ? prop : childName;
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        Quaternion importRot = inst.transform.localRotation;   // FBX 루트의 축 보정 회전은 그대로 둔다
        inst.transform.SetParent(go.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = importRot;
        inst.transform.localScale = Vector3.one;
        Bounds b = RendererBounds(inst);
        float k = b.size.y > 0.01f ? length * go.transform.lossyScale.y / b.size.y : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        // 자루 중심선: 날이 한쪽으로 튀어나와 경계 상자 중심은 자루에서 벗어나므로, 맨 아래 15% 정점의 평균(자루 끝)을 쓴다
        Vector3 axisPoint = b.center;
        var mf = inst.GetComponentInChildren<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            float limit = b.min.y + b.size.y * 0.15f;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v);
                if (w.y <= limit) { sum += w; n++; }
            }
            if (n > 0) axisPoint = sum / n;
        }
        // 자루 아래 끝과 머리 쪽 끝(소품 기준) → 손에 쥘 지점
        Vector3 bottom = inst.transform.InverseTransformPoint(new Vector3(axisPoint.x, b.min.y, axisPoint.z));
        Vector3 top = inst.transform.InverseTransformPoint(new Vector3(axisPoint.x, b.max.y, axisPoint.z));
        Vector3 grip = Vector3.Lerp(bottom, top, gripFromBottom);
        // 날이 튀어나온 쪽(자루 → 경계 상자 중심, 수평). 직검처럼 좌우 대칭인 무기는 코등이·날 폭이 더 넓은 수평 축을 날 평면으로 쓴다
        Vector3 bladeSrc = b.center - axisPoint; bladeSrc.y = 0f;
        float horizMax = Mathf.Max(b.size.x, b.size.z);
        if (bladeSrc.magnitude < horizMax * 0.2f) bladeSrc = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;

        // 쥐는 방향: 손가락 뼈(VARCO humanoid-fingers: HandLoRA_Bip01_R/L_Finger0 = 엄지, Finger2 = 가운뎃손가락)가 있고 useFingerGrip이면
        // 손바닥 가운데(손목~가운뎃손가락 마디 70%)에 자루를 두고, 엄지 쪽에서 손가락 방향으로 약 25° 기울인 자연스러운 검 파지 각도로 쥔다.
        // 광전사는 기존 플레이테스트 방향(대체 경로)을 유지하기 위해 useFingerGrip = false를 쓴다.
        string sideTag = boneName.Contains("Left") ? "Bip01_L_" : "Bip01_R_";
        Transform thumb = useFingerGrip ? (FindBoneEndingWith(anim.transform, sideTag + "Finger02") ?? FindBoneEndingWith(anim.transform, sideTag + "Finger0")) : null;
        Transform middle = (useFingerGrip || palmPivot) ? FindBoneEndingWith(anim.transform, sideTag + "Finger2") : null;
        Vector3 handlePivot = bone.position;
        Vector3 headDir, bladeDir;
        if (useFingerGrip && thumb != null && middle != null)
        {
            Vector3 finger = (middle.position - bone.position).normalized;
            Vector3 t = thumb.position - bone.position;
            Vector3 thumbOrtho = (t - Vector3.Dot(t, finger) * finger).normalized;
            // 열린 손 메시의 엄지(Finger02)는 손바닥 안쪽으로 약 27° 오므라져 있어 손등 방향(outward)으로 보정한다.
            Vector3 outward = (boneName.Contains("Left") ? Vector3.Cross(finger, thumbOrtho) : Vector3.Cross(thumbOrtho, finger)).normalized;
            if (reverseGrip)
            {
                // 역수 파지: 칼날이 새끼손가락 쪽(-thumbOrtho)으로 뻗고 폼멜이 엄지 쪽으로 나오며, 몸·전완 갑옷에 닿지 않게 바깥쪽(+outward)과 손가락 쪽으로 약간 연다
                Vector3 pinkyDir = Vector3.ProjectOnPlane(-thumbOrtho - outward * 0.30f, finger).normalized;
                headDir = Vector3.Slerp(pinkyDir, finger, 0.08f).normalized;
            }
            else
            {
                Vector3 palmThumb = (thumbOrtho + outward * 0.65f).normalized;
                headDir = Vector3.Slerp(palmThumb, finger, 0.25f).normalized;
            }
            bladeDir = finger;
            handlePivot = Vector3.Lerp(bone.position, middle.position, 0.7f);   // 손바닥 안쪽 주먹 중심
        }
        else
        {
            headDir = go.transform.TransformDirection(headDirLocal.normalized);
            bladeDir = -go.transform.forward;
            // palmPivot: 방향은 대기 자세 기준 headDirLocal(몸 기준)로 두고 쥐는 점만 손바닥 가운데로 (지팡이: 대기 동작이 지팡이를 세워 든 자세일 때)
            if (palmPivot && middle != null) handlePivot = Vector3.Lerp(bone.position, middle.position, 0.7f);
        }
        Quaternion from = Quaternion.LookRotation(bladeSrc.normalized, Vector3.up);
        Quaternion to = Quaternion.LookRotation(Vector3.ProjectOnPlane(bladeDir, headDir).normalized, headDir);
        inst.transform.rotation = to * Quaternion.Inverse(from) * inst.transform.rotation;
        inst.transform.position += handlePivot - inst.transform.TransformPoint(grip);
        if (!string.IsNullOrEmpty(gripPivot))
        {
            // 쥔 점에 축(로컬 +Z = 검 끝 방향, +Y = 손가락 쪽)을 두고 소품을 그 아래에 둔다. 장검 기사 도약에서 이 축을 돌려 검 끝을 땅으로 향한다(역수 파지)
            var pivot = new GameObject(gripPivot).transform;
            pivot.SetPositionAndRotation(handlePivot, Quaternion.LookRotation(headDir, bladeDir));
            pivot.SetParent(bone, true);
            inst.transform.SetParent(pivot, true);
        }
        else inst.transform.SetParent(bone, true);
        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }
        Debug.Log($"[PrototypeSceneBuilder] 무기 연결: {prop} → {boneName}, 배율 {k:0.###}, 원본 크기 {b.size / k}");
    }

    /// <summary>
    /// 던지는 칼(ThrownSword·UpSword)용 3D 외형 프리팹을 만든다. 세로(+Y 칼끝)로 선 검 FBX를 +Z(진행 방향)로 눕히고 길이를 worldLength(m)에 맞춘다.
    /// 파일이 없으면 null을 돌려줘 기존 막대 상자 대체 외형을 쓴다.
    /// </summary>
    static GameObject MakeSwordVisualPrefab(string prefabName, string prop, float worldLength)
        => MakePropVisualPrefab(prefabName, prop, worldLength, true);

    /// <summary>
    /// 날아가는 소품(칼·돌·사슬)용 3D 외형 프리팹. layDown이면 세로(+Y)로 선 FBX를 +Z(진행 방향)로 눕히고 Z 길이를 worldSize에 맞춘다.
    /// 아니면 그대로 두고 가장 긴 변을 worldSize에 맞춘다(돌). 가운데를 원점에 둔다. 파일이 없으면 null(기존 대체 외형).
    /// </summary>
    /// <summary>
    /// 45층 라이프코어 외형(04 0.1, 05 12.6, 사용자 결정 2026-12-09): 캡슐 대신 거친 보라 광물 정육면체 결정(LifeCoreCrystal, 뼈대 없는 소품 모델)을
    /// 꼭짓점이 위·아래를 향하게 세우고, 같은 자리에 붉은 반투명 정육면체 하나를 겹친다. 움직임은 LifeCoreVisual(세로축 회전·위아래 흔들림, 붉은 정육면체 1초마다 축 회전).
    /// 결정 한 변은 로컬 1.2(크기 2배라 2.4 m), 가운데가 캡슐 가운데보다 0.3(0.6 m) 높아 아래 꼭짓점이 바닥에서 약 0.5 m 뜬다.
    /// 접근 제한: 몸에 부딪치지 못하게 보이지 않는 원기둥 벽(KeepOut, 반지름 1.2 = 2.4 m, 높이 20 m)을 둔다. 플레이어 검(사거리 2.5 m)은 벽 표면까지 재서 닿는다.
    /// 모델 파일이 없어도 접근 제한은 둔다.
    /// </summary>
    static void AttachLifeCoreModel(GameObject go)
    {
        // 접근 제한 벽: 보스 자식 콜라이더라 플레이어 공격(OverlapSphere → 부모의 IDamageable)과 검기 통과 규칙은 몸과 같다
        var keep = new GameObject("KeepOut");
        keep.transform.SetParent(go.transform, false);
        var keepCol = keep.AddComponent<CapsuleCollider>();
        keepCol.radius = 1.2f;
        keepCol.height = 10f;
        keepCol.direction = 1;

        const string prop = "LifeCoreCrystal";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        if (source == null) { Debug.LogWarning("[PrototypeSceneBuilder] 라이프코어 모델 없음 — 캡슐 유지"); return; }
        Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        var nose = go.transform.Find("Nose");
        if (nose != null) Object.DestroyImmediate(nose.gameObject);
        var cc = go.GetComponent<CharacterController>();
        if (cc != null) cc.radius = 0.75f;

        const float edge = 1.2f;
        var root = new GameObject("Model").transform;
        root.SetParent(go.transform, false);
        var pivot = new GameObject("Pivot").transform;
        pivot.SetParent(root, false);
        pivot.localPosition = new Vector3(0f, 0.3f, 0f);
        // 꼭짓점이 위·아래로: 정육면체 대각선 (1, 1, 1)을 세로(0, 1, 0)로 돌린다
        var tilt = new GameObject("Tilt").transform;
        tilt.SetParent(pivot, false);
        tilt.localRotation = Quaternion.FromToRotation(new Vector3(1f, 1f, 1f).normalized, Vector3.up);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Crystal";
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        Quaternion importRot = inst.transform.localRotation;
        inst.transform.SetParent(tilt, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = importRot;
        inst.transform.localScale = Vector3.one;
        // 크기·가운데는 tilt 기준 로컬 좌표로 잰다(세운 뒤 월드 경계 상자는 대각선이라 크다).
        // 튀어나온 결정 조각은 빼고 몸통으로 재려고, 축마다 가운데에서 정점까지 거리의 90% 지점을 몸통 반 변으로 본다
        Bounds full = MeshLocalBounds(inst, tilt);
        float measured = MeshBodyEdge(inst, tilt, full.center, 0.9f);
        float s = go.transform.lossyScale.y;
        inst.transform.localScale = Vector3.one * (measured > 0.01f ? edge / measured : 1f);
        inst.transform.localPosition -= MeshLocalBounds(inst, tilt).center;
        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
        {
            mat.SetFloat("_Smoothness", 0.15f);   // 거친 광물
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }
        }

        // 결정 안쪽의 보라 빛
        var lightGo = new GameObject("CoreLight");
        lightGo.transform.SetParent(pivot, false);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.75f, 0.3f, 1f);
        light.range = 6f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;

        // 붉은 반투명 정육면체 하나: 결정과 같은 축으로 겹치고, LifeCoreVisual이 1초마다 축 하나로 돌린다
        var red = GameObject.CreatePrimitive(PrimitiveType.Cube);
        red.name = "RedCube";
        Object.DestroyImmediate(red.GetComponent<Collider>());
        red.transform.SetParent(tilt, false);
        red.transform.localScale = Vector3.one * edge * 1.1f;
        var rr = red.GetComponent<Renderer>();
        rr.sharedMaterial = MakeTransparentMaterial("LifeCoreAfterimage", new Color(1f, 0.12f, 0.1f, 0.2f));
        rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var vis = root.gameObject.AddComponent<LifeCoreVisual>();
        vis.pivot = pivot;
        vis.redCube = red.transform;
        Bounds placed = MeshLocalBounds(inst, go.transform);
        Debug.Log($"[PrototypeSceneBuilder] 라이프코어 모델 연결: 몸통 {measured:0.##} → 한 변 {edge * s:0.##} m, 조각 포함 높이 {(placed.min.y + 1f) * s:0.##}~{(placed.max.y + 1f) * s:0.##} m, 가로 반폭 {Mathf.Max(placed.extents.x, placed.extents.z) * s:0.##} m");
    }

    /// <summary>frame 기준으로 center에서 축마다 정점까지 거리의 quantile 지점 × 2 중 가장 큰 값(튀어나온 조각을 뺀 몸통 한 변)</summary>
    static float MeshBodyEdge(GameObject inst, Transform frame, Vector3 center, float quantile)
    {
        var xs = new System.Collections.Generic.List<float>(); var ys = new System.Collections.Generic.List<float>(); var zs = new System.Collections.Generic.List<float>();
        foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 p = frame.InverseTransformPoint(mf.transform.TransformPoint(v)) - center;
                xs.Add(Mathf.Abs(p.x)); ys.Add(Mathf.Abs(p.y)); zs.Add(Mathf.Abs(p.z));
            }
        }
        if (xs.Count == 0) return 0f;
        float Q(System.Collections.Generic.List<float> l) { l.Sort(); return l[Mathf.Clamp(Mathf.RoundToInt(quantile * (l.Count - 1)), 0, l.Count - 1)]; }
        return 2f * Mathf.Max(Q(xs), Q(ys), Q(zs));
    }

    /// <summary>소품 메시 정점들을 frame 기준 로컬 좌표로 옮겨 잰 경계 상자</summary>
    static Bounds MeshLocalBounds(GameObject inst, Transform frame)
    {
        bool any = false;
        var b = new Bounds();
        foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 p = frame.InverseTransformPoint(mf.transform.TransformPoint(v));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    /// <summary>
    /// 손에 쥐는 소품 프리팹(1인칭 검). 세로로 선 모델(칼끝 +Y)을 높이 length m로 맞추고,
    /// 아래에서 grip 비율 높이·가로 가운데를 원점(쥔 곳)으로 옮긴다. 모델 파일이 없으면 null.
    /// </summary>
    public static GameObject MakeHeldPropPrefab(string prefabName, string prop, float length, float grip)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        if (source == null) return null;

        var root = new GameObject(prefabName);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Mesh";
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        inst.transform.SetParent(root.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localScale = Vector3.one;
        Bounds b = RendererBounds(inst);
        float k = b.size.y > 0.01f ? length / b.size.y : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        inst.transform.position -= new Vector3(b.center.x, b.min.y + b.size.y * grip, b.center.z);

        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/" + prefabName + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// <summary>
    /// 아레나 장식용 VARCO 3D 소품 3종(화로, 마력 수정 군집, 5구역 오벨리스크 부유 성물)을
    /// Resources/ArenaProps/ 아래 프리팹으로 만든다. ArenaBuilder가 런타임에 로드한다(04 4장).
    /// </summary>
    [MenuItem("Tools/TowerClimb/Build Arena Props")]
    public static void BuildArenaProps()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/ArenaProps");

        MakeArenaPropPrefab("ArenaBrazier", "ArenaBrazierProp",
            targetHeight: 0.90f, centerPivot: false, transparent: false,
            tint: null, emission: null, castShadows: true);

        MakeArenaPropPrefab("ArenaCrystal", "ArenaCrystalProp",
            targetHeight: 1.45f, centerPivot: false, transparent: false,
            tint: null, emission: new Color(0.55f, 0.22f, 0.90f) * 0.55f, castShadows: true);

        MakeArenaPropPrefab("ArenaObeliskRelic", "ArenaObeliskRelicProp",
            targetHeight: 1.05f, centerPivot: true, transparent: true,
            tint: new Color(0.96f, 0.72f, 1.0f, 0.54f),
            emission: new Color(0.84f, 0.20f, 0.72f) * 0.95f, castShadows: false);

        AssetDatabase.SaveAssets();
    }

    static GameObject MakeArenaPropPrefab(string prefabName, string prop, float targetHeight, bool centerPivot,
        bool transparent, Color? tint, Color? emission, bool castShadows)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        if (source == null) return null;

        var root = new GameObject(prefabName);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Mesh";
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        foreach (var col in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);

        inst.transform.SetParent(root.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localScale = Vector3.one;
        Bounds b = RendererBounds(inst);
        float k = b.size.y > 0.01f ? targetHeight / b.size.y : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        inst.transform.position -= centerPivot
            ? b.center
            : new Vector3(b.center.x, b.min.y, b.center.z);

        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
        {
            if (transparent)
            {
                MakeGhostly(mat, tint ?? new Color(0.95f, 0.75f, 1f, 0.55f));
                mat.SetFloat("_Smoothness", 0.72f);
            }
            else if (tint.HasValue)
            {
                mat.SetColor("_BaseColor", tint.Value);
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);

            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
                if (!castShadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        string path = "Assets/Resources/ArenaProps/" + prefabName + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("[PrototypeSceneBuilder] 아레나 소품 프리팹 생성: " + path);
        return prefab;
    }

    static GameObject MakePropVisualPrefab(string prefabName, string prop, float worldSize, bool layDown, Quaternion? extraRotation = null)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRoot + prop + "/" + prop + ".fbx");
        if (source == null) return null;

        var root = new GameObject(prefabName);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Mesh";
        Object.DestroyImmediate(inst.GetComponent<Animator>());
        Quaternion importRot = inst.transform.localRotation;
        inst.transform.SetParent(root.transform, false);
        inst.transform.localPosition = Vector3.zero;
        if (layDown) inst.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * importRot;   // +Y(끝) → +Z(앞)
        else if (extraRotation.HasValue) inst.transform.localRotation = extraRotation.Value * importRot;   // 유령 손: 손가락 +Z, 손바닥 아래
        inst.transform.localScale = Vector3.one;
        Bounds b = RendererBounds(inst);
        float measured = layDown ? b.size.z : Mathf.Max(b.size.x, b.size.y, b.size.z);
        float k = measured > 0.01f ? worldSize / measured : 1f;
        inst.transform.localScale = Vector3.one * k;
        b = RendererBounds(inst);
        inst.transform.position -= b.center;

        var mat = MakeCharacterMaterial(prop);
        if (mat != null)
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }

        string path = "Assets/Prefabs/" + prefabName + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// <summary>{model}_BaseColor.png(필수)와 {model}_Normal.png로 URP Lit 재질을 만든다. Materials/Char_{model}.mat</summary>
    static Material MakeCharacterMaterial(string model)
    {
        string dir = CharacterRoot + model + "/" + model;
        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "_BaseColor.png");
        if (baseTex == null) return null;
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "_Normal.png");
        var mat = MakeMaterial("Char_" + model, Color.white);
        mat.SetTexture("_BaseMap", baseTex);
        mat.SetFloat("_Smoothness", 0.25f);
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }
        // 20층 고스트(본체·유령 손): 반투명 (05 12.6)
        if (model.StartsWith("Ghost")) MakeGhostly(mat, new Color(0.85f, 0.92f, 1f, 0.6f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>
    /// URP Lit 재질을 반투명(알파 블렌딩)으로 바꾼다. 몸이 자기 자신과 겹쳐 비치는 얼룩을 막으려고 깊이는 쓴다(ZWrite 1).
    /// 알파는 _BaseColor의 a. Enemy가 맞을 때 번쩍임·SetBaseAlpha로 이 색을 바꾼다.
    /// </summary>
    static void MakeGhostly(Material mat, Color tint)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 1);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", tint);
    }

    /// <summary>프리팹 안 모델(SkinnedMeshRenderer)의 재질을 모두 mat으로 바꾼다 (고스트 분신)</summary>
    static void SetModelMaterial(Component prefab, Material mat)
    {
        string path = AssetDatabase.GetAssetPath(prefab.gameObject);
        var root = PrefabUtility.LoadPrefabContents(path);
        foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var ms = new Material[smr.sharedMaterials.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = mat;
            smr.sharedMaterials = ms;
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static Transform FindNamed(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
            if (t.name == name) return t;
        return null;
    }

    static Transform FindBoneEndingWith(Transform root, string suffix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
            if (t.name.EndsWith(suffix)) return t;
        return null;
    }

    static Bounds RendererBounds(GameObject root)
    {
        var rs = root.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static AnimationClip LoadClip(string path)
    {
        // 같은 이름의 .anim(믹사모에서 구운 동작, MixamoRetarget)이 있으면 그것을 쓴다
        string anim = Path.ChangeExtension(path, ".anim");
        if (File.Exists(anim)) path = anim;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
        if (File.Exists(path)) Debug.LogWarning("[PrototypeSceneBuilder] 클립 없음: " + path);
        return null;
    }

    /// <summary>
    /// 공격 클립에서 오른손(없으면 왼손)이 가장 빨리 움직이는 시점을 타격 시점으로 본다.
    /// 클립 앞 15%와 뒤 15%는 빼고 찾는다.
    /// </summary>
    static float FindStrikeTime(GameObject inst, AnimationClip clip, float from, float to)
    {
        Transform hand = FindBone(inst.transform, "right", "hand") ?? FindBone(inst.transform, "r_", "hand")
                      ?? FindBone(inst.transform, "hand", "r") ?? FindBone(inst.transform, "hand", "");
        if (hand == null) return (from + to) * 0.5f;

        const float step = 1f / 60f;
        float best = (from + to) * 0.5f, bestSpeed = -1f;
        clip.SampleAnimation(inst, from);
        Vector3 prev = hand.position;
        for (float t = from + step; t <= to; t += step)
        {
            clip.SampleAnimation(inst, t);
            float speed = (hand.position - prev).magnitude;
            prev = hand.position;
            if (speed > bestSpeed) { bestSpeed = speed; best = t; }
        }
        clip.SampleAnimation(inst, 0f);
        return best;
    }

    static Transform FindBone(Transform root, string a, string b)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains(a) && n.Contains(b) && !n.Contains("index") && !n.Contains("thumb") && !n.Contains("middle")
                && !n.Contains("ring") && !n.Contains("pinky") && !n.Contains("left") && !n.Contains("l_")) return t;
        }
        return null;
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

        // 1인칭 검(장갑 손 + 수수한 강철 장검, 사용자 결정 2026-12-09, 05 12.8). 모델이 없으면 아무것도 그리지 않는다
        var swordGo = new GameObject("SwordView");
        swordGo.transform.SetParent(camGo.transform, false);
        var swordView = swordGo.AddComponent<SwordView>();
        swordView.modelPrefab = MakeHeldPropPrefab("Prop_PlayerSword", "PlayerSwordProp", PlayerSwordLength, PlayerSwordGrip);
        swordView.modelTwist = PlayerSwordTwist;
    }

    // 1인칭 검 프리팹: 전체 길이(칼끝~손잡이 끝, m), 쥔 곳(아래에서부터 길이 비율), 칼날 축 회전(손등 방향). 임의 값
    public const float PlayerSwordLength = 0.95f;
    public const float PlayerSwordGrip = 0.2f;
    public const float PlayerSwordTwist = 90f;   // 손목 덮개가 카메라 쪽(팔에서 이어지는 방향)을 보게(미리보기로 고름)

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
