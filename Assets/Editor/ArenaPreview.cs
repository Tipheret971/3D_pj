using System.IO;
using TowerClimb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 6개 구역(1~50층 5개 실내 구역 + 51층 옥상)의 아레나를 플레이어 시점으로 렌더링해 PNG로 저장한다.
/// 결과: 프로젝트 폴더/Library/ArenaPreview/*.png
/// 에디터: Tools > TowerClimb > Render Arena Previews
/// batchmode: -executeMethod ArenaPreview.RenderAll
/// </summary>
public static class ArenaPreview
{
    public static void BuildAndRender()
    {
        PrototypeSceneBuilder.BuildAll();
        RenderAll();
    }

    [MenuItem("Tools/TowerClimb/Render Arena Previews")]
    public static void RenderAll()
    {
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/ArenaPreview"));
        Directory.CreateDirectory(outDir);

        var samples = new (string label, int floor, bool isBoss, float diameter, Vector3 camPos, Vector3 lookAt)[]
        {
            ("zone1_f1_normal", 1, false, 30f, new Vector3(0f, 1.8f, -10f), new Vector3(0f, 2.2f, 8f)),
            ("zone2_f15_boss", 15, true, 40f, new Vector3(0f, 1.8f, -14f), new Vector3(0f, 2.5f, 8f)),
            ("zone3_f25_boss", 25, true, 40f, new Vector3(0f, 1.8f, -14f), new Vector3(0f, 2.5f, 8f)),
            ("zone4_f35_dragon_open", 35, true, 40f, new Vector3(0f, 1.8f, -14f), new Vector3(0f, 2.5f, 8f)),
            ("zone5_f41_obelisk", 41, false, 30f, new Vector3(0f, 2.2f, -11f), new Vector3(0f, 4.4f, 6f)),
            ("zone5_f45_lifecore_open", 45, true, 40f, new Vector3(0f, 1.8f, -14f), new Vector3(0f, 2.5f, 8f)),
            ("zone6_f51_rooftop", 51, true, 40f, new Vector3(0f, 1.8f, -14f), new Vector3(0f, 6.5f, 12f)),
        };

        foreach (var s in samples)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.shadows = LightShadows.Soft;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            camGo.transform.position = s.camPos;
            camGo.transform.LookAt(s.lookAt);

            ArenaBuilder.Build(s.floor, s.isBoss, s.diameter);
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                ps.Simulate(1.5f, true, true);

            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(outDir, $"{s.label}.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Debug.Log($"[ArenaPreview] 렌더 완료: {s.label} ({ArenaBuilder.ZoneName(s.floor)})");
        }
        Debug.Log("[ArenaPreview] 저장: " + outDir);
    }
}
