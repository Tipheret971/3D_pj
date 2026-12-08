using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Art/Characters 아래 VARCO 3D FBX의 임포트 설정(M6).
/// 파일 하나에 모델과 애니메이션 하나가 들어 있다(VARCO Animate 결과). 이름 규칙: {적}_{동작}.fbx, 예: Charger_Idle.fbx.
/// 같은 리그라 Generic으로 가져와도 뼈 경로가 같아 다른 파일의 클립을 그대로 틀 수 있다.
/// 이름이 _Idle·_Run·_Walk·_Back·_Left·_Right로 끝나는 클립은 반복 재생한다. 위치 이동은 코드가 하므로 루트 모션은 쓰지 않는다.
/// </summary>
public class CharacterImportSettings : AssetPostprocessor
{
    const string Root = "Assets/Art/Characters/";
    const float Fps = 30f;   // VARCO FBX 프레임 속도

    // 설정을 바꾸면 올려서 캐릭터 FBX를 모두 다시 가져오게 한다
    public override uint GetVersion() => 1;

    // 반복 클립 중 앞뒤에 서 있는 구간이 있는 것(서 있다 → 걷기 → 멈춤)은 걷는 구간만 잘라 쓴다(초, 원본 기준).
    // 시작과 끝의 발 자세가 같아지도록 걸음 주기 단위로 골랐다(05 12.6). 파일 이름 → (시작, 끝)
    static readonly System.Collections.Generic.Dictionary<string, (float start, float end)> LoopRanges = new()
    {
        { "Thrower_Back", (1.1f, 3.9f) },
        { "Thrower_Left", (1.1f, 2.55f) },
        { "Thrower_Right", (1.9f, 4.0f) },
    };

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
    }

    // FBX에 들어 있는 텍스처는 Unity가 재질에 이어 주지 않아(흰색으로 보임) 따로 꺼내 둔다:
    // {적}_BaseColor.png, {적}_Normal.png. 재질은 PrototypeSceneBuilder가 만든다.
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 2048;
        if (assetPath.EndsWith("_Normal.png")) importer.textureType = TextureImporterType.NormalMap;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (ModelImporter)assetImporter;
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool loop = file.EndsWith("_Idle") || file.EndsWith("_Run") || file.EndsWith("_Walk")
                 || file.EndsWith("_Back") || file.EndsWith("_Left") || file.EndsWith("_Right") || file.EndsWith("_Charge");

        // 늘 파일의 기본 클립(전체 길이)에서 시작한다. .meta에 저장된 clipAnimations를 쓰면 같은 이름으로 FBX를 바꿔 넣었을 때
        // 예전 클립의 길이(프레임 범위)가 그대로 남는다(골렘 돌 던지기 교체 때 3.4초로 잘림)
        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        bool trim = LoopRanges.TryGetValue(file, out var range);
        foreach (var c in clips)
        {
            if (trim)
            {
                c.firstFrame = Mathf.Round(range.start * Fps);
                c.lastFrame = Mathf.Round(range.end * Fps);
            }
            c.loopTime = loop;
            c.loopPose = false;
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
    }
}
