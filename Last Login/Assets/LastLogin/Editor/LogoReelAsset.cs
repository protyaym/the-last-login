using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace LastLogin.Build
{
    /// Keeps `Resources/LogoReel.asset` (the logos before the title, LogoIntro) pointing at the
    /// videos in `Assets/Logos` (LogoReel.Names, in order). Made on every editor load if it's
    /// missing or out of step; menu The Last Login > Make Logo Reel does it by hand.
    public static class LogoReelAsset
    {
        const string Path = "Assets/LastLogin/Resources/LogoReel.asset";

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += () => Make(false);

        [MenuItem("The Last Login/Make Logo Reel")]
        public static void MakeNow() => Make(true);

        public static void Make(bool log)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var clips = new System.Collections.Generic.List<VideoClip>();
            foreach (var n in LogoReel.Names)
            {
                var c = AssetDatabase.LoadAssetAtPath<VideoClip>($"{LogoReel.Folder}/{n}.mp4");
                if (c) clips.Add(c);
                else Debug.LogWarning($"[LogoReel] missing {LogoReel.Folder}/{n}.mp4");
            }
            var reel = AssetDatabase.LoadAssetAtPath<LogoReel>(Path);
            bool same = reel && reel.clips != null && reel.clips.Length == clips.Count;
            for (int i = 0; same && i < clips.Count; i++) same = reel.clips[i] == clips[i];
            if (same) { if (log) Debug.Log("[LogoReel] up to date"); return; }
            if (!reel)
            {
                reel = ScriptableObject.CreateInstance<LogoReel>();
                reel.clips = clips.ToArray();
                AssetDatabase.CreateAsset(reel, Path);
            }
            else { reel.clips = clips.ToArray(); EditorUtility.SetDirty(reel); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[LogoReel] {clips.Count} logos -> {Path}");
        }
    }
}
