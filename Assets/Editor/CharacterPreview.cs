using System.IO;
using TowerClimb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 3D 모델이 붙은 적 프리팹을 동작별로 몇 장면씩 렌더링해 PNG로 저장한다(M6 확인용).
/// 모델 폴더에 Candidates/*.fbx를 두면 후보 동작도 0.15초 간격으로 그리고, 손 궤적(모델 기준 높이·앞뒤)을
/// {이름}_hands.txt로 남긴다. 긴 VARCO 클립에서 쓸 구간(내려치는 순간 등)을 고를 때 쓴다.
/// 결과: 프로젝트 폴더/Library/CharacterPreview/*.png (Library는 git에 올라가지 않는다. Temp는 Unity가 종료할 때 지운다)
/// 에디터: Tools > TowerClimb > Render Character Previews
/// batchmode: -executeMethod CharacterPreview.RenderAll (-nographics 없이)
/// </summary>
public static class CharacterPreview
{
    static readonly string[] Prefabs = { "Assets/Prefabs/Enemy_Charger.prefab", "Assets/Prefabs/Enemy_Thrower.prefab", "Assets/Prefabs/Enemy_Bomber.prefab", "Assets/Prefabs/Enemy_ShieldBearer.prefab", "Assets/Prefabs/Elite_Berserker.prefab", "Assets/Prefabs/Elite_Mage.prefab", "Assets/Prefabs/Elite_Commander.prefab", "Assets/Prefabs/Boss_Golem.prefab", "Assets/Prefabs/Boss_GolemRe.prefab", "Assets/Prefabs/Boss_Knight.prefab", "Assets/Prefabs/Boss_KnightRe.prefab", "Assets/Prefabs/Boss_Archmage.prefab", "Assets/Prefabs/Boss_ArchmageRe.prefab", "Assets/Prefabs/Boss_Summoner.prefab", "Assets/Prefabs/Boss_Ghost.prefab", "Assets/Prefabs/Boss_Dragon.prefab", "Assets/Prefabs/Boss_LongswordKnight.prefab" };

    public static void BuildAndRender()
    {
        PrototypeSceneBuilder.BuildAll();
        RenderAll();
    }

    [MenuItem("Tools/TowerClimb/Render Character Previews")]
    public static void RenderAll()
    {
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/CharacterPreview"));
        Directory.CreateDirectory(outDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.27f, 0.3f);
        cam.fieldOfView = 35f;
        var rt = new RenderTexture(512, 512, 24);
        cam.targetTexture = rt;

        foreach (string path in Prefabs)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            var go = Object.Instantiate(prefab);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            var anim = go.GetComponentInChildren<EnemyAnimator>();
            if (anim == null) { Object.DestroyImmediate(go); continue; }
            GameObject model = anim.gameObject;

            void Shot(string label, AnimationClip clip, float t, float yaw, float flap = -1f, System.Action after = null)
            {
                if (clip == null) return;
                // 게임과 같이 골반 방향을 정면으로 고정한다(대기·달리기·공격만)
                model.transform.localRotation = Quaternion.identity;
                clip.SampleAnimation(model, t);
                anim.ApplyHiddenBones();
                foreach (var h in go.GetComponentsInChildren<HangFromBone>()) h.Apply();   // 매단 소품(등불)
                if (anim.hips != null && (clip == anim.idle || clip == anim.move || clip == anim.moveBack || clip == anim.moveLeft || clip == anim.moveRight || clip == anim.charge || (clip == anim.attack && anim.attackLocksHips) || System.Array.Exists(anim.extraAttacks, v => v.clip == clip && v.locksHips)))
                {
                    float y = EnemyAnimator.BodyYaw(model.transform, anim.hips, anim.idleHipsRelative, out bool ok);
                    if (ok) model.transform.localRotation = Quaternion.Euler(0f, -y, 0f);
                }
                else if (anim.hips != null && (clip == anim.hitLight || clip == anim.hitStrong || clip == anim.death))
                {
                    // 게임과 같이 경직·사망 동작은 첫 자세의 골반 방향으로 한 번 잡고 유지한다
                    clip.SampleAnimation(model, 0f);
                    float y = EnemyAnimator.BodyYaw(model.transform, anim.hips, anim.idleHipsRelative, out bool ok);
                    clip.SampleAnimation(model, t);
                    if (ok) model.transform.localRotation = Quaternion.Euler(0f, -y, 0f);
                }
                if (flap >= 0f) anim.ApplyWingPose(flap, go.transform.forward, true);
                after?.Invoke();   // 드래곤 날갯짓(게임에서는 공중에 있는 동안)
                float dist = Mathf.Max(4.5f, 3.8f * go.transform.localScale.y);
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                cam.transform.position = new Vector3(0f, 0.2f, 0f) + dir * dist + Vector3.up * 0.4f;
                cam.transform.LookAt(new Vector3(0f, 0f, 0f));
                // 편집 모드에서 SampleAnimation으로 뼈만 옮기면 스키닝이 갱신되지 않을 때가 있어 렌더마다 다시 계산하게 한다
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, $"{prefab.name}_{label}.png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            Shot("idle_front", anim.idle, 0f, 0f);
            Shot("idle_side", anim.idle, 0f, 90f);
            if (anim.attack != null)
            {
                float L = anim.attack.length, h = anim.attackHitTime;
                Shot("attack_hit", anim.attack, h, 35f);
                // 공격 클립 전체를 0.25초 간격으로
                float s0 = anim.attackStartTime;
                for (int i = 0; s0 + i * 0.1f <= Mathf.Min(L, h + 0.5f); i++) { float tt = s0 + i * 0.1f; Shot($"attack_t{tt:00.00}_a", anim.attack, tt, 0f); Shot($"attack_t{tt:00.00}_b", anim.attack, tt, 90f); }
            }
            // 추가 공격 동작: 클립 전체를 0.25초 간격으로(비스듬히), 타격 순간 한 장
            for (int k = 0; k < anim.extraAttacks.Length; k++)
            {
                var v = anim.extraAttacks[k];
                if (v.clip == null) continue;
                Shot($"atk{k + 1}_hit", v.clip, v.hitTime, 35f);
                for (float tt = 0f; tt <= v.clip.length; tt += 0.25f) Shot($"atk{k + 1}_t{tt:00.00}", v.clip, tt, 35f);
            }
            // 장검 기사 도약(Attack4)·충격파(Attack5): 검 끝을 땅 쪽으로 돌린 역수 파지(LongswordKnight.LateUpdate와 같은 계산)
            Transform grip = null;
            foreach (Transform tr in go.GetComponentsInChildren<Transform>(true)) if (tr.name == "LongswordGrip") grip = tr;
            var knight = go.GetComponent<TowerClimb.LongswordKnight>();
            if (grip != null && knight != null && anim.extraAttacks.Length > 3)
            {
                Quaternion baseRot = grip.localRotation;
                for (int which = 0; which < 2; which++)
                {
                    var v = anim.extraAttacks[2 + which];   // 2 = 도약(Anim 3), 3 = 충격파(Anim 4)
                    if (v.clip == null) continue;
                    for (int i = 0; i <= 8; i++)
                    {
                        float u = i / 8f;
                        float tt = which == 0 ? v.hitTime + knight.leapClipWindow * u : Mathf.Lerp(v.startTime, v.hitTime + 0.3f, u);
                        float tilt = which == 0 ? Mathf.Lerp(knight.plungeTilt.x, knight.plungeTilt.y, u)
                                                : Mathf.Lerp(knight.stompTilt.x, knight.stompTilt.y, Mathf.Clamp01((tt - v.startTime) / Mathf.Max(0.05f, v.hitTime - v.startTime)) * Mathf.Clamp01((tt - v.startTime) / Mathf.Max(0.05f, v.hitTime - v.startTime)));
                        System.Action plunge = () =>
                        {
                            Vector3 fwd = go.transform.forward;
                            Vector3 tip = (Vector3.down + fwd * tilt).normalized;
                            grip.rotation = Quaternion.LookRotation(tip, Vector3.Cross(fwd, Vector3.up));
                        };
                        string tag = which == 0 ? "reverse" : "stompgrip";
                        Shot($"{tag}_t{u:0.00}_a", v.clip, tt, 90f, after: plunge);
                        Shot($"{tag}_t{u:0.00}_b", v.clip, tt, 35f, after: plunge);
                    }
                }
                // 동작별 검 방향(LongswordKnight.BladeTarget과 같은 계산): blade_대기·걷기·종베기·횡베기·찌르기(돌진 = 타격 뒤)
                grip.localRotation = baseRot;
                float reach = TowerClimb.LongswordKnight.BladeReach(grip);
                Debug.Log($"[CharacterPreview] 장검 길이(쥔 점→끝) {reach:0.00} m");
                void BladeShots(string tag, TowerClimb.LongswordKnight.BladeMode mode, AnimationClip c, float t0, float t1, int n, float yaw)
                {
                    if (c == null) return;
                    for (int i = 0; i < n; i++)
                    {
                        float tt = n > 1 ? Mathf.Lerp(t0, t1, i / (float)(n - 1)) : t0;
                        System.Action set = () =>
                        {
                            Quaternion held = grip.parent.rotation * baseRot;
                            grip.rotation = TowerClimb.LongswordKnight.BladeTarget(mode, go.transform, grip.position, held, knight.holdTilt, knight.verticalHandY, knight.verticalMaxTilt, reach);
                        };
                        Shot($"blade_{tag}_{i}", c, tt, yaw, after: set);
                    }
                }
                var M = TowerClimb.LongswordKnight.BladeMode.Hold;
                BladeShots("idle", M, anim.idle, 0f, 0f, 1, 90f);
                BladeShots("idlefront", M, anim.idle, 0f, 0f, 1, 35f);
                BladeShots("walk", M, anim.move, 0f, anim.move != null ? anim.move.length * 0.5f : 0f, 2, 60f);
                BladeShots("vertical", TowerClimb.LongswordKnight.BladeMode.Vertical, anim.attack, 0f, 1.2f, 9, 90f);
                if (anim.extraAttacks.Length > 0) BladeShots("horizontal", TowerClimb.LongswordKnight.BladeMode.Horizontal, anim.extraAttacks[0].clip, 0.1f, 1.1f, 9, 0f);
                if (anim.extraAttacks.Length > 1) BladeShots("thrust", TowerClimb.LongswordKnight.BladeMode.Forward, anim.extraAttacks[1].clip, anim.extraAttacks[1].hitTime, anim.extraAttacks[1].hitTime + 0.4f, 3, 90f);
                if (anim.groggy != null) BladeShots("groggy", TowerClimb.LongswordKnight.BladeMode.Down, anim.groggy, 0f, anim.groggy.length, 6, 35f);
                if (anim.extraAttacks.Length > 5) BladeShots("charge", TowerClimb.LongswordKnight.BladeMode.Vertical, anim.extraAttacks[5].clip, 0.7f, 2.5f, 5, 90f);
                grip.localRotation = baseRot;
            }
            if (anim.move != null) for (int i = 0; i < 4; i++) Shot($"run_{i}", anim.move, anim.move.length * i / 4f, 0f);
            if (anim.moveBack != null) for (int i = 0; i < 4; i++) Shot($"back_{i}", anim.moveBack, anim.moveBack.length * i / 4f, 0f);
            if (anim.moveLeft != null) for (int i = 0; i < 4; i++) Shot($"left_{i}", anim.moveLeft, anim.moveLeft.length * i / 4f, 0f);
            if (anim.moveRight != null) for (int i = 0; i < 4; i++) Shot($"right_{i}", anim.moveRight, anim.moveRight.length * i / 4f, 0f);
            if (anim.hitLight != null) Shot("hitlight", anim.hitLight, anim.hitLight.length * 0.3f, 35f);
            if (anim.hitStrong != null) Shot("hitstrong", anim.hitStrong, anim.hitStrong.length * 0.3f, 35f);
            if (anim.hitLight != null) Shot("hitlight_front", anim.hitLight, anim.hitLight.length * 0.3f, 0f);
            if (anim.hitStrong != null) Shot("hitstrong_front", anim.hitStrong, anim.hitStrong.length * 0.3f, 0f);
            if (anim.death != null) Shot("death_end", anim.death, anim.death.length, 60f);
            if (anim.charge != null)
            {
                for (int i = 0; i < 4; i++) Shot($"charge_{i}", anim.charge, anim.charge.length * i / 4f, 90f);
                Shot("charge_front", anim.charge, anim.charge.length * 0.25f, 30f);
                if (anim.wingBonesLeft.Length > 0)
                    for (int i = 0; i < 4; i++) { Shot($"flap_{i}", anim.charge, 0f, 20f, anim.flapPeriod * i / 4f); Shot($"flap_side_{i}", anim.charge, 0f, 90f, anim.flapPeriod * i / 4f); }
            }
            if (anim.recoil != null) for (int i = 0; i < 3; i++) Shot($"recoil_{i}", anim.recoil, anim.recoil.length * (i + 1) / 4f, 90f);
            // 기본·추가 공격 손 궤적도 함께 기록해 정확한 시작·타격 구간을 고를 수 있게 한다
            {
                Transform rh0 = null, lh0 = null;
                foreach (Transform tr in model.GetComponentsInChildren<Transform>())
                {
                    if (tr.name == "RightHand") rh0 = tr;
                    if (tr.name == "LeftHand") lh0 = tr;
                }
                void DumpHandTrack(string trackName, AnimationClip c)
                {
                    if (c == null) return;
                    var sb0 = new System.Text.StringBuilder();
                    for (float tt = 0f; tt <= c.length; tt += 0.1f)
                    {
                        model.transform.localRotation = Quaternion.identity;
                        c.SampleAnimation(model, tt);
                        float y0 = 0f;
                        if (anim.hips != null)
                        {
                            y0 = EnemyAnimator.BodyYaw(model.transform, anim.hips, anim.idleHipsRelative, out bool ok0);
                            if (ok0) model.transform.localRotation = Quaternion.Euler(0f, -y0, 0f);
                        }
                        Vector3 r = rh0 != null ? go.transform.InverseTransformPoint(rh0.position) : Vector3.zero;
                        Vector3 l = lh0 != null ? go.transform.InverseTransformPoint(lh0.position) : Vector3.zero;
                        sb0.Append($"{tt:0.0}: R({r.y:0.00},{r.z:0.00}) L({l.y:0.00},{l.z:0.00}) yaw={y0:0}").AppendLine();
                    }
                    File.WriteAllText(Path.Combine(outDir, $"{prefab.name}_{trackName}_hands.txt"), sb0.ToString());
                }
                DumpHandTrack("attack", anim.attack);
                for (int k = 0; k < anim.extraAttacks.Length; k++) DumpHandTrack($"atk{k + 1}", anim.extraAttacks[k].clip);
            }
            // 후보 동작: 프리팹과 같은 모델 폴더의 Candidates/*.fbx를 0.15초 간격으로(골반 방향 고정 적용)
            string modelDir = AssetDatabase.GetAssetPath(anim.idle);
            if (!string.IsNullOrEmpty(modelDir))
            {
                string candDir = Path.GetDirectoryName(modelDir).Replace(Path.DirectorySeparatorChar, '/') + "/Candidates";
                if (AssetDatabase.IsValidFolder(candDir))
                {
                    // FBX 후보와 믹사모에서 구운 .anim 후보(MixamoRetarget)
                    var candFiles = new System.Collections.Generic.List<string>();
                    foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { candDir })) candFiles.Add(AssetDatabase.GUIDToAssetPath(guid));
                    foreach (string a in Directory.GetFiles(candDir, "*.anim")) candFiles.Add(a.Replace('\\', '/'));
                    foreach (string fbx in candFiles)
                    {
                        AnimationClip c = null;
                        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                            if (o is AnimationClip ac && !ac.name.StartsWith("__preview__")) c = ac;
                        if (c == null) continue;
                        string label = "cand_" + Path.GetFileNameWithoutExtension(fbx);
                        for (int i = 0; i * 0.15f <= c.length; i++)
                        {
                            model.transform.localRotation = Quaternion.identity;
                            float tt = i * 0.15f;
                            c.SampleAnimation(model, tt);
                            float y = anim.hips != null ? EnemyAnimator.BodyYaw(model.transform, anim.hips, anim.idleHipsRelative, out bool ok2) : 0f;
                            Shot($"{label}_{tt:00.00}_side", c, tt, 90f + y);
                            Shot($"{label}_{tt:00.00}_front", c, tt, y);
                        }
                        // 손 궤적(모델 기준 높이·앞뒤, m): 오른손/왼손
                        Transform rh = null, lh = null;
                        foreach (Transform tr in model.GetComponentsInChildren<Transform>())
                        {
                            if (tr.name == "RightHand") rh = tr;
                            if (tr.name == "LeftHand") lh = tr;
                        }
                        var sb = new System.Text.StringBuilder();
                        for (float tt = 0f; tt <= c.length; tt += 0.1f)
                        {
                            model.transform.localRotation = Quaternion.identity;
                            c.SampleAnimation(model, tt);
                            if (anim.hips != null)
                            {
                                float y2 = EnemyAnimator.BodyYaw(model.transform, anim.hips, anim.idleHipsRelative, out bool ok3);
                                if (ok3) model.transform.localRotation = Quaternion.Euler(0f, -y2, 0f);
                            }
                            Vector3 r = rh != null ? go.transform.InverseTransformPoint(rh.position) : Vector3.zero;
                            Vector3 l = lh != null ? go.transform.InverseTransformPoint(lh.position) : Vector3.zero;
                            sb.Append($"{tt:0.0}: R({r.y:0.00},{r.z:0.00}) L({l.y:0.00},{l.z:0.00}) X({r.x:0.00},{l.x:0.00})").AppendLine();
                        }
                        File.WriteAllText(Path.Combine(outDir, label + "_hands.txt"), sb.ToString());
                        Debug.Log($"[CharacterPreview] 후보 {label}: {c.length:0.00}s");
                    }
                }
            }

            Debug.Log($"[CharacterPreview] {prefab.name}: attack {(anim.attack != null ? anim.attack.length : 0f):0.00}s hit {anim.attackHitTime:0.00}s, run {(anim.move != null ? anim.move.length : 0f):0.00}s, back {(anim.moveBack != null ? anim.moveBack.length : 0f):0.00}s, left {(anim.moveLeft != null ? anim.moveLeft.length : 0f):0.00}s, right {(anim.moveRight != null ? anim.moveRight.length : 0f):0.00}s, death {(anim.death != null ? anim.death.length : 0f):0.00}s, hitL {(anim.hitLight != null ? anim.hitLight.length : 0f):0.00}s, hitS {(anim.hitStrong != null ? anim.hitStrong.length : 0f):0.00}s");
            Object.DestroyImmediate(go);
        }
        // 소품 외형: 앞(+Z 쪽에서)·옆(+X 쪽에서)·위에서 본 모습. 유령 손은 손가락이 +Z, 손바닥이 아래여야 한다
        foreach (string path in PropPrefabs)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            var go = Object.Instantiate(prefab);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            (string label, Vector3 dir)[] views = { ("front", Vector3.forward), ("side", Vector3.right), ("top", Vector3.up + Vector3.forward * 0.01f), ("persp", new Vector3(0.7f, 0.6f, 0.7f)) };
            foreach (var view in views)
            {
                cam.transform.position = view.dir.normalized * 3f;
                cam.transform.LookAt(Vector3.zero);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, $"{prefab.name}_{view.label}.png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            Object.DestroyImmediate(go);
        }
        // 45층 라이프코어: 뼈대 없는 결정 + 붉은 정육면체. 시각을 바꿔 가며 회전·흔들림·밝기를 비교한다
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Boss_LifeCore.prefab");
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab);
                go.transform.SetPositionAndRotation(new Vector3(0f, 2f, 0f), Quaternion.identity);
                var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.transform.localScale = Vector3.one * 2f;
                float[] times = { 0f, 1.4f, 2.6f, 4.1f };
                var vis = go.GetComponentInChildren<LifeCoreVisual>();
                Random.InitState(7);
                if (vis != null) vis.ResetMotion();
                float now = 0f;
                for (int i = 0; i < times.Length; i++)
                {
                    while (vis != null && now < times[i] - 1e-4f) { vis.Tick(0.05f); now += 0.05f; }
                    cam.transform.position = new Vector3(6f, 4.5f, 8f);
                    cam.transform.LookAt(new Vector3(0f, 1.8f, 0f));
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(outDir, $"Boss_LifeCore_t{i}.png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(go);
            }
        }
        Debug.Log("[CharacterPreview] 저장: " + outDir);
    }

    static readonly string[] PropPrefabs = { "Assets/Prefabs/Prop_GhostHand.prefab" };
}
