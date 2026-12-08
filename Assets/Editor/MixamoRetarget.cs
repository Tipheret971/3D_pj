using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 믹사모 동작을 VARCO 모델 뼈대로 옮겨 Generic .anim으로 굽는다(M6-11, 05 12.6).
/// VARCO 리그(Hips, Spine, Spine1, Spine2, LeftArm …)와 믹사모 리그(mixamorig:Hips …)에 각각 Humanoid 아바타를 만들고,
/// 프레임마다 믹사모 자세를 HumanPose로 읽어 VARCO 뼈대에 씌운 뒤 뼈 회전을 기록한다.
/// 결과는 VARCO FBX 동작과 같은 Generic 클립이라 EnemyAnimator·골반 방향 고정·미리보기를 그대로 쓴다.
/// 원본: Assets/Art/MixamoSource/*.fbx(저장소에 넣지 않음, mixamo_download에서 복사). 손가락은 옮기지 않는다(모델 기본 자세 유지).
/// </summary>
public static class MixamoRetarget
{
    const string SourceDir = "Assets/Art/MixamoSource";
    const float Fps = 30f;

    // VARCO·믹사모 공통 뼈 이름(믹사모는 "mixamorig:" 접두사) → Humanoid 이름
    static readonly Dictionary<string, string> BoneMap = new()
    {
        { "Hips", "Hips" }, { "Spine", "Spine" }, { "Spine1", "Chest" }, { "Spine2", "UpperChest" }, { "Neck", "Neck" }, { "Head", "Head" },
        { "LeftShoulder", "LeftShoulder" }, { "LeftArm", "LeftUpperArm" }, { "LeftForeArm", "LeftLowerArm" }, { "LeftHand", "LeftHand" },
        { "RightShoulder", "RightShoulder" }, { "RightArm", "RightUpperArm" }, { "RightForeArm", "RightLowerArm" }, { "RightHand", "RightHand" },
        { "LeftUpLeg", "LeftUpperLeg" }, { "LeftLeg", "LeftLowerLeg" }, { "LeftFoot", "LeftFoot" }, { "LeftToeBase", "LeftToes" },
        { "RightUpLeg", "RightUpperLeg" }, { "RightLeg", "RightLowerLeg" }, { "RightFoot", "RightFoot" }, { "RightToeBase", "RightToes" },
    };

    static string Key(string boneName)
    {
        int i = boneName.LastIndexOf(':');
        return i >= 0 ? boneName.Substring(i + 1) : boneName;
    }

    /// <summary>root 아래 뼈대로 Humanoid 아바타를 만든다. reference가 있으면 그 오브젝트의 현재(T자세) 로컬 값을 기준 자세로 쓴다.</summary>
    static Avatar BuildAvatar(GameObject root, GameObject reference)
    {
        var human = new List<HumanBone>();
        var skeleton = new List<SkeletonBone>();
        var refByKey = new Dictionary<string, Transform>();
        foreach (Transform t in (reference != null ? reference : root).GetComponentsInChildren<Transform>(true))
            refByKey[t == (reference != null ? reference : root).transform ? "<root>" : Key(t.name)] = t;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            Transform r = t;
            if (reference != null) refByKey.TryGetValue(t == root.transform ? "<root>" : Key(t.name), out r);
            if (r == null) r = t;
            skeleton.Add(new SkeletonBone { name = t.name, position = r.localPosition, rotation = r.localRotation, scale = r.localScale });
            if (t != root.transform && BoneMap.TryGetValue(Key(t.name), out string h))
                human.Add(new HumanBone { boneName = t.name, humanName = h, limit = new HumanLimit { useDefaultValues = true } });
        }
        var desc = new HumanDescription
        {
            human = human.ToArray(), skeleton = skeleton.ToArray(),
            upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
            armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
        };
        var avatar = AvatarBuilder.BuildHumanAvatar(root, desc);
        if (!avatar.isValid || !avatar.isHuman) Debug.LogError("[MixamoRetarget] 아바타를 만들지 못함: " + root.name);
        return avatar;
    }

    /// <summary>VARCO FBX의 기본 뼈 자세는 팔을 내린 자세라 Humanoid 기준(T자세)으로 못 쓴다. 메시 바인드 포즈(T자세로 만든 메시)로 뼈를 되돌린다.</summary>
    static void ApplyBindPose(GameObject g)
    {
        var world = new Dictionary<Transform, Matrix4x4>();
        foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var bp = smr.sharedMesh != null ? smr.sharedMesh.bindposes : null;
            if (bp == null) continue;
            for (int i = 0; i < smr.bones.Length && i < bp.Length; i++)
                if (smr.bones[i] != null && !world.ContainsKey(smr.bones[i]))
                    world[smr.bones[i]] = smr.transform.localToWorldMatrix * bp[i].inverse;
        }
        var list = new List<Transform>(world.Keys);
        int Depth(Transform t) { int d = 0; while (t.parent != null) { t = t.parent; d++; } return d; }
        list.Sort((a, b) => Depth(a).CompareTo(Depth(b)));
        foreach (var t in list)
        {
            var m = world[t];
            t.SetPositionAndRotation(m.GetPosition(), m.rotation);
        }
    }

    static AnimationClip FirstClip(string path)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
        return null;
    }

    /// <summary>믹사모 FBX 하나를 VARCO 모델(modelFbx, T자세 뼈대) 기준 Generic 클립으로 구워 outPath(.anim)에 저장한다.</summary>
    public static AnimationClip Bake(string sourceFbx, string modelFbx, string outPath, bool loop, GameObject yBotReference = null, float from = 0f, float to = -1f)
    {
        var clip = FirstClip(sourceFbx);
        var srcAsset = AssetDatabase.LoadAssetAtPath<GameObject>(sourceFbx);
        var dstAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelFbx);
        if (clip == null || srcAsset == null || dstAsset == null) { Debug.LogError("[MixamoRetarget] 파일 없음: " + sourceFbx); return null; }

        var src = Object.Instantiate(srcAsset);
        var dst = Object.Instantiate(dstAsset);
        try
        {
            foreach (var a in src.GetComponentsInChildren<Animator>()) a.avatar = null;
            var srcAvatar = BuildAvatar(src, yBotReference);
            var dstRef = Object.Instantiate(dstAsset);
            ApplyBindPose(dstRef);
            var dstAvatar = BuildAvatar(dst, dstRef);
            Object.DestroyImmediate(dstRef);
            var srcH = new HumanPoseHandler(srcAvatar, src.transform);
            var dstH = new HumanPoseHandler(dstAvatar, dst.transform);
            var pose = new HumanPose();

            var bones = new List<Transform>();
            foreach (Transform t in dst.GetComponentsInChildren<Transform>(true))
                if (t != dst.transform && BoneMap.ContainsKey(Key(t.name))) bones.Add(t);
            Transform hips = bones.Find(b => b.name == "Hips");
            var curves = new Dictionary<string, AnimationCurve>();
            AnimationCurve C(string key) { if (!curves.TryGetValue(key, out var c)) curves[key] = c = new AnimationCurve(); return c; }

            // 자르기: from~to 구간만 0초부터 다시 시작하는 클립으로 굽는다(to < 0이면 끝까지)
            float end = to > from ? Mathf.Min(to, clip.length) : clip.length;
            from = Mathf.Clamp(from, 0f, end);
            int frames = Mathf.Max(1, Mathf.RoundToInt((end - from) * Fps));
            for (int f = 0; f <= frames; f++)
            {
                float t = f / Fps;
                clip.SampleAnimation(src, Mathf.Min(from + t, end));
                srcH.GetHumanPose(ref pose);
                // 제자리: 몸 수평 이동은 코드가 한다(VARCO 클립도 루트 XZ 고정)
                pose.bodyPosition = new Vector3(0f, pose.bodyPosition.y, 0f);
                dstH.SetHumanPose(ref pose);
                foreach (var b in bones)
                {
                    string path = AnimationUtility.CalculateTransformPath(b, dst.transform);
                    Quaternion q = b.localRotation;
                    C(path + "|x").AddKey(t, q.x); C(path + "|y").AddKey(t, q.y); C(path + "|z").AddKey(t, q.z); C(path + "|w").AddKey(t, q.w);
                    if (b == hips)
                    {
                        Vector3 p = b.localPosition;
                        C(path + "|px").AddKey(t, p.x); C(path + "|py").AddKey(t, p.y); C(path + "|pz").AddKey(t, p.z);
                    }
                }
            }

            var outClip = new AnimationClip { name = Path.GetFileNameWithoutExtension(outPath), frameRate = Fps };
            foreach (var kv in curves)
            {
                int bar = kv.Key.LastIndexOf('|');
                string path = kv.Key.Substring(0, bar), comp = kv.Key.Substring(bar + 1);
                string prop = comp.StartsWith("p") ? "m_LocalPosition." + comp.Substring(1) : "m_LocalRotation." + comp;
                AnimationUtility.SetEditorCurve(outClip, EditorCurveBinding.FloatCurve(path, typeof(Transform), prop), kv.Value);
            }
            outClip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(outClip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(outClip, settings);

            if (File.Exists(outPath)) AssetDatabase.DeleteAsset(outPath);
            AssetDatabase.CreateAsset(outClip, outPath);
            Debug.Log($"[MixamoRetarget] {Path.GetFileName(sourceFbx)} → {outPath} ({clip.length:0.00}s 중 {from:0.00}~{end:0.00}s)");
            return outClip;
        }
        finally
        {
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(dst);
        }
    }

    static GameObject YBotReference()
    {
        var y = AssetDatabase.LoadAssetAtPath<GameObject>(SourceDir + "/Y Bot.fbx");
        return y != null ? Object.Instantiate(y) : null;
    }

    /// <summary>batchmode: MixamoSource의 모든 동작을 장검 기사 후보(LongswordKnight/Candidates/mx_*.anim)로 굽는다.</summary>
    public static void BakeLongswordCandidates()
    {
        const string model = "Assets/Art/Characters/LongswordKnight/LongswordKnight_Idle.fbx";
        const string outDir = "Assets/Art/Characters/LongswordKnight/Candidates";
        if (!AssetDatabase.IsValidFolder(outDir)) AssetDatabase.CreateFolder("Assets/Art/Characters/LongswordKnight", "Candidates");
        var yBot = YBotReference();
        // 기준 자세 점검: 두 뼈대 모두 T자세여야 한다(왼 위팔 방향이 수평 옆)
        var knight = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        ApplyBindPose(knight);
        foreach (var g in new[] { knight, yBot })
        {
            if (g == null) continue;
            Transform arm = null, fore = null;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            {
                if (Key(t.name) == "LeftArm") arm = t;
                if (Key(t.name) == "LeftForeArm") fore = t;
            }
            if (arm != null && fore != null) Debug.Log($"[MixamoRetarget] 기준 자세 {g.name}: 왼 위팔 방향 {(fore.position - arm.position).normalized}");
        }
        Object.DestroyImmediate(knight);
        try
        {
            string dir = CandidateSubDir != null ? SourceDir + "/" + CandidateSubDir : SourceDir;
            foreach (string f in Directory.GetFiles(dir, "*.fbx"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (name == "Y Bot") continue;
                string safe = (CandidateSubDir != null ? "u_" : "mx_") + name.Replace(' ', '_').Replace("(", "").Replace(")", "");
                Bake(f.Replace('\\', '/'), model, $"{outDir}/{safe}.anim", false, yBot);
            }
        }
        finally { if (yBot != null) Object.DestroyImmediate(yBot); }
        AssetDatabase.SaveAssets();
    }

    static string CandidateSubDir;

    /// <summary>batchmode: 사용자가 받아 온 동작(MixamoSource/User, mixamo_download에서 복사)만 후보(Candidates/u_*.anim)로 굽는다.</summary>
    public static void BakeUserCandidates()
    {
        CandidateSubDir = "User";
        try { BakeLongswordCandidates(); } finally { CandidateSubDir = null; }
    }

    /// <summary>batchmode: 고른 믹사모 동작을 최종 이름(LongswordKnight_{동작}.anim)으로 굽는다. 목록은 LongswordPicks.</summary>
    public static void BakeLongswordFinal()
    {
        const string model = "Assets/Art/Characters/LongswordKnight/LongswordKnight_Idle.fbx";
        var yBot = YBotReference();
        try
        {
            foreach (var (src, dst, loop, from, to) in LongswordPicks)
                Bake($"{SourceDir}/{src}.fbx", model, $"Assets/Art/Characters/LongswordKnight/LongswordKnight_{dst}.anim", loop, yBot, from, to);
        }
        finally { if (yBot != null) Object.DestroyImmediate(yBot); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>장검 기사에 쓰는 믹사모 동작(원본 파일 이름 → 동작 이름, 자를 구간 from~to초, to < 0이면 끝까지). 05 12.6
    /// User/ = 사용자가 고른 동작(mixamo_download에서 복사). 경직·도약은 아직 great sword 묶음.</summary>
    static readonly (string src, string dst, bool loop, float from, float to)[] LongswordPicks =
    {
        ("User/Idle", "Idle", true, 0f, -1f),
        ("User/Walk forward", "Run", true, 0f, -1f),       // 이동(앞): 걷기. 슬롯 이름은 다른 적과 같은 Run
        ("User/Walk back", "Back", true, 0f, -1f),
        ("User/Walk left", "Left", true, 0f, -1f),
        ("User/Walk right", "Right", true, 0f, -1f),
        ("great sword impact (3)", "HitLight", false, 0f, -1f),
        ("great sword impact (2)", "HitStrong", false, 0f, -1f),
        ("User/death", "Death", false, 0f, -1f),
        ("User/stun", "Groggy", true, 0f, -1f),            // 그로기: 휘청이는 동작 반복(검은 LongswordKnight가 아래로 늘어뜨림)
        ("User/vertical", "Attack", false, 0f, -1f),        // 종베기: 검을 머리 위로 치켜들었다가 몸을 숙이며 앞으로 내려친다
        ("User/horizontal", "Attack2", false, 0f, -1f),     // 횡베기
        ("User/thrust", "Attack3", false, 0f, -1f),         // 찌르며 돌진: 몸을 낮춰 검을 뒤로 뺐다가 내지른다
        ("great sword jump attack", "Attack4", false, 0f, -1f),   // 도약(역수 파지는 LongswordKnight)
        ("User/stomp", "Attack5", false, 0f, -1f),          // 충격파: 검을 머리 위로 들었다가 땅에 내려찍는다(검 끝 아래 고정은 LongswordKnight)
        ("User/counter", "Attack6", true, 0f, -1f),         // 반격 태세: 낮춘 자세 유지
        ("User/charge", "Attack7", false, 0f, -1f),         // 차징(치켜든 자세 유지)과 차징 종베기
        ("User/spin", "Attack8", false, 0f, -1f),           // 회전베기: 몸을 한 바퀴 돌리며 벤다(클립이 직접 돈다). 반격 발동도 이 동작
    };
}

/// <summary>믹사모 원본은 Generic으로 가져오고 재질은 만들지 않는다(MixamoRetarget이 굽는 데만 쓴다).</summary>
public class MixamoSourceImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Art/MixamoSource/")) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }
}
