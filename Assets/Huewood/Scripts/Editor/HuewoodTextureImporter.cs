using UnityEditor;
using UnityEngine;

namespace Huewood.EditorTools
{
    // Tự chỉnh thông số cho hình được thêm vào project, để không phải sửa tay từng file
    public class HuewoodTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing) return; // chỉ lần đầu, sau đó bạn sửa tay thoải mái
            var importer = (TextureImporter)assetImporter;

            // Hình trong game: pixel art 16 điểm mỗi ô, đọc được để tính bản xám
            if (assetPath.StartsWith("Assets/Huewood/Art/"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = Huewood.Game.ArtPair.PixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.isReadable = true;
            }
            // Logo và hình giao diện: giữ nguyên tỉ lệ
            else if (assetPath.StartsWith("Assets/Huewood/Resources/"))
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
            }
        }
    }
}
