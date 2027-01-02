#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 소리 파일 자리와 이름 규칙, 처음 가져올 때의 설정.
    /// - 배경 음악 Assets/Audio/Bgm: 쓰임새 이름 (title, map1·map2…, combat, elite, boss, victory, defeat).
    ///   메모리에 압축해 두고(Vorbis) 뒤에서 불러온다. 반복 구간 때문에 곡 안을 자주 옮겨 다니므로
    ///   스트리밍(탐색이 느림) 대신 CompressedInMemory.
    /// - 효과음 Assets/Audio/Sfx: SfxId 이름을 snake_case로 (click, node_choose, han_hit…). 짧으니 메모리에 풀어 둔다(ADPCM).
    /// 이미 가져온 파일은 건드리지 않는다 (직접 바꾼 설정 유지).
    /// </summary>
    public sealed class AudioImportSettings : AssetPostprocessor
    {
        public const string BgmFolder = "Assets/Audio/Bgm";
        public const string SfxFolder = "Assets/Audio/Sfx";
        const float BgmVorbisQuality = 0.6f;

        /// <summary>SfxId·필드 이름(CardPlay) → 파일 이름(card_play)</summary>
        public static string FileName(string pascal)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < pascal.Length; i++)
            {
                char c = pascal[i];
                if (char.IsUpper(c) && i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        void OnPreprocessAudio()
        {
            if (!assetImporter.importSettingsMissing) return;   // 처음 가져올 때만
            var importer = (AudioImporter)assetImporter;
            var s = importer.defaultSampleSettings;

            if (assetPath.StartsWith(BgmFolder + "/"))
            {
                importer.forceToMono = false;
                importer.loadInBackground = true;
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = BgmVorbisQuality;
                s.preloadAudioData = true;
            }
            else if (assetPath.StartsWith(SfxFolder + "/"))
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                s.preloadAudioData = true;
            }
            else return;

            importer.defaultSampleSettings = s;
        }
    }
}
#endif
