namespace LastLogin
{
    /// A button drawn on Ren's CRT (Terminal's windows: Copy / Delete): a hit box on the glass over
    /// the drawn button, used by resting the gaze on it (or E) like anything else in the room.
    public class ScreenButton : Usable
    {
        public System.Action pressed;
        public bool live;
        public override bool CanUse => live;
        public override void Use() { if (live) pressed?.Invoke(); }
    }
}
