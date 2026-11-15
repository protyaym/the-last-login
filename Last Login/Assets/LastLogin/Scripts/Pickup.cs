using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// Something the player can pick up (E / click while aiming at it). Taking it opens the
    /// Inventory viewer; "Keep" puts it in the inventory and it stays out of the world.
    public class Pickup : MonoBehaviour
    {
        public string id = "item";
        public string displayName = "Item";
        [Tooltip("Typed transcript of the item (not shown in the viewer; for subtitles / accessibility)")]
        [TextArea] public string transcript;
        [Tooltip("Where it was found (not shown in the viewer)")]
        public string foundAt;
        [Tooltip("Opaque picture for the viewer and the inventory icon")]
        public Texture2D image;
        [Tooltip("Gaze assist: round it the eye pointer slows down and leans very slightly toward it (PlayerController)")]
        public bool gazeAssist;
        [Tooltip("Has a place in the world to go back to (the house key only lives in the inventory: no PUT BACK)")]
        public bool canPutBack = true;
        [Tooltip("Shown in the viewer as itself in 3D, turning under studio light (InspectStage), not as its flat picture (Ren's headset)")]
        public bool inspect3D;
        [Tooltip("The viewer's picture this much bigger (the open book: its page stays readable)")]
        public float viewSize = 1f;
        [Tooltip("The picture has its own shadow on a transparent ground (no blob shadow under it)")]
        public bool ownShadow;
        /// Just put back: the dwell won't pick it up again until the player looks away from it.
        [System.NonSerialized] public bool needsLookAway;

        /// The pickups in the world now (taken ones are disabled).
        public static readonly List<Pickup> All = new List<Pickup>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
