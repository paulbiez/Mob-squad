// Import settings for the images copied from art-source by Tools/sync-assets.mjs.
// The chick is pixel art: point filtering and no compression keep its pixels sharp.
using UnityEditor;
using UnityEngine;

namespace MobSquad.EditorTools
{
    public sealed class SpriteImportRules : AssetPostprocessor
    {
        private const string SpritesFolder = "Assets/MobSquad/Resources/Sprites/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpritesFolder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Point;
        }
    }
}
