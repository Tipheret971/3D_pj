using System.IO;
using TowerClimb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 1인칭 검(SwordView) 자세를 1인칭 카메라(FOV 80, 플레이어와 같음)로 그려 PNG 한 장(4×3 칸)으로 저장한다(05 12.8 확인용).
/// 결과: 프로젝트 폴더/Library/SwordViewPreview.png
/// 에디터: Tools > TowerClimb > Render Sword View Preview
/// batchmode: -executeMethod SwordViewPreview.Render (-nographics 없이)
/// </summary>
public static class SwordViewPreview
{
    [MenuItem("Tools/TowerClimb/Render Sword View Preview")]
    public static void Render() => RenderShots(false);

    /// <summary>기본 자세만 칼날 축 회전 0·90·180·270°로 크게 그린다(손등 방향 고르기). Library/SwordViewPreview_Twist.png</summary>
    public static void RenderTwist() => RenderShots(true);

    static void RenderShots(bool onlyTwist)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prop_PlayerSword.prefab");
        if (prefab == null) { Debug.LogError("[SwordViewPreview] Prop_PlayerSword.prefab 없음 — Build All Scenes 먼저"); return; }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lightGo = new GameObject("Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);

        var cam = new GameObject("Cam").AddComponent<Camera>();
        cam.fieldOfView = 80f;
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.3f, 0.32f, 0.36f);

        var holder = new GameObject("SwordView");
        holder.transform.SetParent(cam.transform, false);
        var view = holder.AddComponent<SwordView>();   // 기본 자세 값만 읽는다(에디터에서는 Start가 돌지 않음)
        var model = Object.Instantiate(prefab, holder.transform);
        model.transform.localRotation = Quaternion.Euler(0f, PrototypeSceneBuilder.PlayerSwordTwist, 0f);

        // 1타·2타·3타는 판정 시작 0.10·0.10·0.20초 기준으로 준비 / 휘두르는 중 / 끝
        var shots = new (string name, SwordView.Pose pose)[]
        {
            ("rest", view.rest),
            ("1 windup", view.AttackPose(0, 0.05f, 0.10f, view.rest)),
            ("1 swing", view.AttackPose(0, 0.08f, 0.10f, view.rest)),
            ("1 end", view.AttackPose(0, 0.30f, 0.10f, view.rest)),
            ("2 windup", view.AttackPose(1, 0.05f, 0.10f, view.slash1End)),
            ("2 swing", view.AttackPose(1, 0.08f, 0.10f, view.slash1End)),
            ("2 end", view.AttackPose(1, 0.30f, 0.10f, view.slash1End)),
            ("3 windup", view.AttackPose(2, 0.15f, 0.20f, view.slash2End)),
            ("3 end", view.AttackPose(2, 0.50f, 0.20f, view.slash2End)),
            ("strike charge", view.strikeCharge),
            ("strike swing", SwordView.Pose.Lerp(view.strikeCharge, view.strikeRelease, 0.5f)),
            ("strike release", view.strikeRelease),
            ("parry", view.parryGuard),
            ("dash", view.dashPose),
            ("rest twist+90", view.rest), ("rest twist+180", view.rest), ("rest twist+270", view.rest),
        };

        if (onlyTwist) shots = System.Array.FindAll(shots, x => x.name.StartsWith("rest"));
        int w = onlyTwist ? 640 : 480, h = onlyTwist ? 360 : 270, cols = onlyTwist ? 2 : 4;
        int rows = (shots.Length + cols - 1) / cols;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
        var tile = new Texture2D(w, h, TextureFormat.RGB24, false);
        for (int i = 0; i < shots.Length; i++)
        {
            float extra = shots[i].name.Contains("twist+90") ? 90f : shots[i].name.Contains("twist+180") ? 180f : shots[i].name.Contains("twist+270") ? 270f : 0f;
            model.transform.localRotation = Quaternion.Euler(0f, PrototypeSceneBuilder.PlayerSwordTwist + extra, 0f);
            holder.transform.localPosition = shots[i].pose.pos;
            holder.transform.localRotation = shots[i].pose.Rot;
            cam.Render();
            RenderTexture.active = rt;
            tile.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tile.Apply();
            int cx = (i % cols) * w, cy = (rows - 1 - i / cols) * h;
            sheet.SetPixels(cx, cy, w, h, tile.GetPixels());
        }
        RenderTexture.active = null;
        cam.targetTexture = null;
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, onlyTwist ? "../Library/SwordViewPreview_Twist.png" : "../Library/SwordViewPreview.png"));
        File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        Debug.Log("[SwordViewPreview] " + outPath + " : " + string.Join(", ", System.Array.ConvertAll(shots, s => s.name)));
    }
}
