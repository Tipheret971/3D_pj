using UnityEditor;
using UnityEngine;

namespace TowerClimb.EditorTools
{
    /// <summary>
    /// Resources/UI/ 폴더의 UI 텍스처가 9-slice 및 아이콘 렌더링 시 압축 노이즈나 밉맵 블러 없이
    /// 선명하게 유지되도록 임포트 설정을 자동화한다.
    /// </summary>
    public class UiAssetPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/UI/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
