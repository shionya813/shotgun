// Editor-only: sets import options for the exported art and audio the first time Unity sees them.
// - the sprite sheet stays full size, uncompressed and crisp (frame rects in sheet_frames.json expect that)
// - music stays compressed in memory (streaming isn't supported in web builds), loaded up front
using UnityEditor;
using UnityEngine;

namespace Shotgun.EditorTools
{
    public class ShotgunImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("ShotgunPort/Resources/Sprites/") && !assetPath.Contains("ShotgunPort/Resources/UI/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("ShotgunPort/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.loadType = assetPath.Contains("/Music/") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = true;   // load with the game, not on first play
            ai.defaultSampleSettings = s;
        }
    }
}
