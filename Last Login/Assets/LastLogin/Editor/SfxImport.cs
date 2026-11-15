using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Import settings for the sound effects.
    ///
    /// Resources/Sfx (Tools/sfx_prepare.py, the 2026-11-13 library pass; the logos' scores and the
    /// failing PC still play from it): the long loops (the rain, Ren's PC) stream from disk instead
    /// of sitting decompressed in memory (3 minutes of stereo rain is ~37 MB as PCM -- this PC is
    /// short of RAM); the short ones decompress on load, so they start at once; the footsteps are
    /// mono (placed in 3D).
    ///
    /// Resources/SfxPack (the original build's mastered sound pack, 2026-11-14 -- its SfxImport.cs):
    /// every clip decompressed on load (a compressed or streamed loop can tick at its seam; these
    /// loops are made seamless and must stay so), Vorbis 0.85 on disk, preloaded, mono or stereo as
    /// mastered. The beds and hums carry nothing above 12 kHz, so they're kept at 24 kHz in memory.
    /// The score (2-5 minute stereo loops, ~200 MB decompressed) stays Vorbis 0.7 in memory,
    /// decoded as it plays (gapless on loop, unlike streaming).
    public class SfxImport : AssetPostprocessor
    {
        static readonly string[] Streamed = { "rain_wind", "computer_hum", "computer_boot" };
        static readonly string[] Narrow = { "amb_", "pc_fan", "crt_hum", "bulb_hum", "hdd_access", "elec_buzz" };

        public override uint GetVersion() => 3;

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (path.Contains("/Resources/SfxPack/")) { Pack(); return; }
            if (!path.Contains("/Resources/Sfx/")) return;
            var imp = (AudioImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var s = imp.defaultSampleSettings;
            bool streamed = System.Array.IndexOf(Streamed, name) >= 0;
            s.loadType = streamed ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            bool music = name.StartsWith("logo_");   // a composed cue: no ADPCM hiss
            s.compressionFormat = streamed || music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = music ? 0.9f : 0.7f;
            s.preloadAudioData = !streamed;
            imp.defaultSampleSettings = s;
            imp.forceToMono = name.StartsWith("step_");
            imp.loadInBackground = streamed;
        }

        void Pack()
        {
            var imp = (AudioImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.85f;
            s.preloadAudioData = true;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            foreach (var n in Narrow)
                if (name.StartsWith(n))
                {
                    s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                    s.sampleRateOverride = 24000;
                }
            if (name.StartsWith("music_"))
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.quality = 0.7f;
            }
            imp.defaultSampleSettings = s;
            imp.forceToMono = false;   // mono or stereo as mastered
            imp.loadInBackground = false;
        }
    }
}
