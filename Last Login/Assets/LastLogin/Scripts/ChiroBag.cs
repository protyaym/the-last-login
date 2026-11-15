using UnityEngine;

namespace LastLogin
{
    /// Chiro's bag: her leather laptop briefcase. She carries it from the first shot (GuidedTour.CarriedPose;
    /// instructions P25) -- the newspaper cutting comes out of it on the street -- and sets it down
    /// by Ren's desk when she sits. There, resting the gaze on it (or E) opens it: GuidedTour takes her
    /// laptop out onto the desk. Its flap lifts on a hinge.
    public class ChiroBag : Usable
    {
        public Transform flap;
        [Tooltip("Slack on the floor when it's set down; on her it's over her shoulder, not shown")]
        public GameObject strap;
        const float OpenAngle = -115f, FlapSeconds = 0.45f;
        float flapAt, flapTarget;

        public bool Opened { get; private set; }
        public override bool CanUse => !Opened && enabledForUse;
        /// (Not while she's carrying it.)
        [System.NonSerialized] public bool enabledForUse = true;
        public override void Use()
        {
            Opened = true; Flap(true);
            // its zip, then the flap back (the laptop comes out next)
            Sfx.CueAt("bag_zip", transform.position, 0.9f, 1f, 0f, 1f, 8f);
            Sfx.CueLater("bag_flap", 0.55f, 0.8f, transform.position);
        }

        /// The flap lifts, or drops shut, over a moment. (Its sound is the caller's: on the street
        /// the walk's, at the desk Use's.)
        public void Flap(bool open)
        {
            flapTarget = open ? 1f : 0f;
        }

        /// At once (editor snapshots, resets).
        public void SetFlap(float k)
        {
            flapAt = flapTarget = k;
            if (flap) flap.localRotation = Quaternion.Euler(OpenAngle * k * k * (3f - 2f * k), 0f, 0f);
        }

        void Update()
        {
            if (Mathf.Approximately(flapAt, flapTarget)) return;
            flapAt = Mathf.MoveTowards(flapAt, flapTarget, Time.deltaTime / FlapSeconds);
            if (flap) flap.localRotation = Quaternion.Euler(OpenAngle * flapAt * flapAt * (3f - 2f * flapAt), 0f, 0f);
        }

        /// Back to the start of the chapter.
        public void ResetBag() { Opened = false; SetFlap(0f); }
    }
}
