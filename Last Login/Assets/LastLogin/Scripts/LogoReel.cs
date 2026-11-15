using UnityEngine;
using UnityEngine.Video;

namespace LastLogin
{
    /// The logos played before the title (LogoIntro), in order: `Resources/LogoReel.asset`, made by
    /// the editor (`Editor/LogoReelAsset.cs`) from `Names` in `Folder` -- the videos stay where the
    /// user put them; the asset only points at them, so a player build takes them in.
    public class LogoReel : ScriptableObject
    {
        public const string Folder = "Assets/Logos";
        /// The order (user, 2026-11-13): the studio's, then the game's.
        public static readonly string[] Names = { "IlluminatiGames_Logo_4x3_1080p60", "TheLastLogin_MotionLogo_4x3_clean_1440x1080p60" };   // (the game's: the revised, clean cut, 2026-11-13; same timing as the first)

        public VideoClip[] clips;

        /// The reel (null: none -- the title comes straight up).
        public static VideoClip[] Load()
        {
            var reel = Resources.Load<LogoReel>("LogoReel");
            if (reel && reel.clips != null && reel.clips.Length > 0) return reel.clips;
#if UNITY_EDITOR
            // (the asset not made yet: straight from the folder)
            var list = new System.Collections.Generic.List<VideoClip>();
            foreach (var n in Names)
            {
                var c = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>($"{Folder}/{n}.mp4");
                if (c) list.Add(c);
            }
            if (list.Count > 0) return list.ToArray();
#endif
            return null;
        }
    }
}
