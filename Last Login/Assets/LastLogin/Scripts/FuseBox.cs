using UnityEngine;

namespace LastLogin
{
    /// The hall's fuse box (Chapter 1, the power is off). Using it swings its little door open
    /// and brings up its task (Inventory.ShowPuzzle -> FusePuzzle: the fuse, the room levers); solved,
    /// the house's power comes back with an uneasy flicker (HouseLights.PowerOn). Closing the
    /// puzzle unsolved (Esc) leaves it to be opened again. Solved, its door still stands open
    /// and using it again shuts it (instructions P10: the player does it, or it stands in the way
    /// of the stair's view).
    public class FuseBox : Usable
    {
        public Door door;
        public HouseLights lights;
        public bool Solved { get; private set; }
        bool opening;

        /// Solved and its door shut (the walk won't go up the stairs before that).
        public bool Closed => Solved && (!door || door.target < 0.5f);

        public override bool CanUse => !opening && !Inventory.Open && (!Solved || !Closed);

        void Start()
        {
            if (!lights) lights = FindAnyObjectByType<HouseLights>();
            if (door) door.locked = true;   // opens through Use only (the dwell skips locked doors)
        }

        public override void Use()
        {
            if (!CanUse) return;
            if (Solved) { door.target = 0f; return; }   // shutting it, the job done
            opening = true;
            if (door) door.target = 1f;
            Invoke(nameof(ShowPuzzle), door ? door.seconds * 0.7f : 0f);   // the puzzle once the door is open
        }

        void ShowPuzzle()
        {
            opening = false;
            if (Inventory.Instance) Inventory.Instance.ShowPuzzle("Fuse Box", Solve);
            else Solve();
        }

        /// The task is done (every room switched on): power back on.
        public void Solve()
        {
            if (Solved) return;
            Solved = true;
            verb = "Close";
            if (lights) lights.PowerOn();
        }

        /// Already fixed (the room keys jump past it): shut, solved, no flicker -- the caller
        /// switches the lights on.
        public void SetSolved()
        {
            Solved = true; opening = false; verb = "Close";
            CancelInvoke();
            if (door) door.SetOpen(0f);
        }

        /// Back to the start of the chapter: closed, unsolved.
        public void ResetBox()
        {
            Solved = false; opening = false; verb = "Open";
            CancelInvoke();
            if (door) door.SetOpen(0f);
        }
    }
}
