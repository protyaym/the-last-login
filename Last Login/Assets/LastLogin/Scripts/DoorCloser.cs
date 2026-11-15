using System.Collections;
using UnityEngine;

namespace LastLogin
{
    /// An optional thing for the player (user: "an option to close the main door after Chiro enters
    /// the house ... no effect on the game story"): once she is inside, the front door can be
    /// closed by resting the gaze on it (or E), any time during the walk -- the walk allows it
    /// alongside whatever its task is (GuidedTour.Optional). She slams it (user: "smash the door a
    /// little, not gently"): the leaf speeds up as it swings, hits the frame, bounces back a few
    /// degrees twice and settles; it stays shut, and the story goes on the same (her own easing it
    /// to ajar is skipped when it's already shut).
    public class DoorCloser : Usable
    {
        public Door door;
        /// Set by the walk: she's inside, and the walk isn't moving the door itself.
        public bool allowed;
        [Tooltip("The swing from wide open to the frame, seconds (shorter from part open)")]
        public float swing = 0.42f;
        [Tooltip("The first bounce off the frame, as a fraction of the door's full swing (95 deg: ~4 deg)")]
        public float bounce = 0.045f;

        bool slamming;
        public bool Slamming => slamming;

        public override bool CanUse => allowed && door && !slamming && door.target > 0.02f;

        public override void Use()
        {
            if (!CanUse) return;
            StartCoroutine(Slam());
        }

        /// The swing in the angle's own terms (Door eases `open` with a smoothstep; these are
        /// the eased fractions of its full angle, converted back).
        IEnumerator Slam()
        {
            slamming = true;
            float e0 = Eased(door.open);
            float d = swing * Mathf.Sqrt(Mathf.Max(e0, 0.05f));   // a shove: from part open it's quicker
            // flung shut: from rest, speeding up all the way to the frame (ease-in)
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = t / d;
                door.SetOpen(Uneased(e0 * (1f - k * k)));
                yield return null;
            }
            // off the frame and back: two quick, dying bounces (a slammed door's rattle)
            float[] amp = { bounce * Mathf.Clamp01(e0 * 1.5f), bounce * 0.3f * Mathf.Clamp01(e0 * 1.5f) };
            float[] len = { 0.16f, 0.1f };
            for (int b = 0; b < amp.Length; b++)
                for (float t = 0; t < len[b]; t += Time.deltaTime)
                {
                    door.SetOpen(Uneased(amp[b] * Mathf.Sin(Mathf.PI * t / len[b])));
                    yield return null;
                }
            door.SetOpen(0f);
            slamming = false;
        }

        static float Eased(float o) => o * o * (3f - 2f * o);
        static float Uneased(float e) => 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * Mathf.Clamp01(e)) / 3f);
    }
}
