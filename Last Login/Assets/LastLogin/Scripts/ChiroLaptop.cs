using UnityEngine;

namespace LastLogin
{
    /// Chiro's laptop (Chapter 1's end): out of her bag onto Ren's desk, its lid opening. Resting
    /// the gaze on it (or E) brings up its back panel close up (Inventory.ShowCable, CablePuzzle):
    /// plugged into the port the cable fits, the cable runs from it to Ren's PC (`cable`).
    public class ChiroLaptop : Usable
    {
        [Tooltip("The lid's hinge (rotates about its local x: 0 shut, openAngle open)")]
        public Transform lid;
        public float openAngle = 105f;
        [Tooltip("The cable from its back to Ren's PC: shown once it's plugged in")]
        public GameObject cable;
        [Tooltip("Its screen: dark until Ren's files are on it, then he types (Chapter 1's last line)")]
        public LaptopScreen display;
        [Tooltip("Its back panel close up, and the cable's plug (Editor/LaptopArt)")]
        public Texture2D panelArt, plugArt;

        public bool Connected { get; private set; }
        public override bool CanUse => !Connected && !Inventory.Open;

        public override void Use()
        {
            if (!CanUse) return;
            if (Inventory.Instance) Inventory.Instance.ShowCable("Connect the laptop", panelArt, plugArt, Plugged);
            else Plugged();
        }

        void Plugged()
        {
            Connected = true;
            if (cable) cable.SetActive(true);
        }

        /// The lid 0 (shut) .. 1 (open).
        public void SetLid(float open01)
        {
            if (lid) lid.localRotation = Quaternion.Euler(-openAngle * Mathf.SmoothStep(0f, 1f, open01), 0f, 0f);
        }

        /// The lid at `degrees` open, not eased (a hand opening it can take it a little past openAngle).
        public void SetLidAngle(float degrees)
        {
            if (lid) lid.localRotation = Quaternion.Euler(-degrees, 0f, 0f);
        }

        /// Back to the start of the chapter: in the bag, shut, unplugged.
        public void ResetLaptop()
        {
            Connected = false;
            if (cable) cable.SetActive(false);
            SetLid(0f);
        }
    }
}
