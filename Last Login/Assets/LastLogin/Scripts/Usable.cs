using UnityEngine;

namespace LastLogin
{
    /// Something in the world the player uses by resting the gaze on it (or E / click), like a
    /// door or an item: the fuse box. PlayerController aims at it, the HUD shows its verb and
    /// label, the dwell calls Use.
    public abstract class Usable : MonoBehaviour
    {
        public string label = "Thing";
        public string verb = "Open";
        /// Can be used now (not while it is already in use, nor once it's done).
        public virtual bool CanUse => true;
        public abstract void Use();
    }
}
