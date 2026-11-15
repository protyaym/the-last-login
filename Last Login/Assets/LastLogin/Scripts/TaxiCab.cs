using System.Collections;
using UnityEngine;

namespace LastLogin
{
    /// The cab she has just got out of (Chapter 1's opening, instructions P2a): its kerb-side rear
    /// door stands open; it swings shut -- fast, off the frame a little -- with a thunk
    /// (`doorClose`: a placeholder, Tools/sfx_placeholder.py; replace the wav with a real one), and
    /// the car rocks on its springs. GuidedTour then drives it away.
    public class TaxiCab : MonoBehaviour
    {
        public Transform door;
        public Transform car;
        public float openAngle = 58f;
        public AudioClip doorClose;

        Quaternion closedRel, carRest;
        bool ready;
        AudioSource src;

        /// 1 = it stands open, 0 = shut. Applied round the cab's own up, about the door's hinge.
        public void SetDoor(float open)
        {
            if (!door) return;
            Ready();
            door.rotation = Quaternion.AngleAxis(-openAngle * open, transform.up) * transform.rotation * closedRel;
        }

        public bool DoorOpen { get; private set; }
        public bool DoorShut => !DoorOpen;

        public void OpenDoor() { SetDoor(1f); DoorOpen = true; }

        void Ready()
        {
            if (ready) return;
            ready = true;
            // read once, while the door is as built: shut
            closedRel = Quaternion.Inverse(transform.rotation) * door.rotation;
            if (car) carRest = car.localRotation;
        }

        /// Pushed shut: speeding up all the way to the frame, off it a hair; the sound on impact.
        public IEnumerator CloseDoor(float swing = 0.48f)
        {
            Ready();
            for (float t = 0; t < swing; t += Time.deltaTime)
            {
                float k = t / swing;
                SetDoor(1f - k * k);
                yield return null;
            }
            SetDoor(0f);
            DoorOpen = false;
            Thunk();
            StartCoroutine(Rock());
            const float Bounce = 0.14f;
            for (float t = 0; t < Bounce; t += Time.deltaTime)
            {
                SetDoor(0.03f * Mathf.Sin(Mathf.PI * t / Bounce));
                yield return null;
            }
            SetDoor(0f);
        }

        void Thunk()
        {
            if (!doorClose) { Debug.LogWarning("[TaxiCab] no door sound"); return; }
            if (!src)
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false; src.spatialBlend = 0.85f; src.minDistance = 4f; src.maxDistance = 40f;
            }
            src.PlayOneShot(doorClose);   // (the sound pack's taxi_door, as Audio/taxi_door_close.wav)
            Sfx.Report("taxi_door_close", 1f, transform.position, "one-shot");
        }

        // the car takes the blow on its springs: half a degree, gone in under a second
        IEnumerator Rock()
        {
            if (!car) yield break;
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                float roll = 0.55f * Mathf.Exp(-4.5f * t) * Mathf.Sin(2f * Mathf.PI * 2.3f * t);
                car.localRotation = Quaternion.AngleAxis(roll, Vector3.forward) * carRest;
                yield return null;
            }
            car.localRotation = carRest;
        }
    }
}
