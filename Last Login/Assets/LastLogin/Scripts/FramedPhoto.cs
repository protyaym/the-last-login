using UnityEngine;

namespace LastLogin
{
    /// A framed photo the player picks up and looks at closely (the family photo lying face
    /// down on the hall table). With its Pickup, Inventory opens it in its own viewer
    /// (PhotoView): a thin film of dust on the glass, wiped off where the eyes go; once a
    /// little has come off, a question answered by resting the gaze on someone in the picture;
    /// then it is put back where it was found.
    public class FramedPhoto : MonoBehaviour
    {
        [Tooltip("The framed picture, opaque (FamilyPhotoArt)")]
        public Texture2D picture;
        [Tooltip("The glass inside the frame, 0..1 of the picture (x0, y0, x1, y1)")]
        public Vector4 glass;
        [Tooltip("The print's window in the mat, 0..1 of the picture (x0, y0, x1, y1)")]
        public Vector4 window;
        [Tooltip("How much of the print's dust comes off before the question (a little)")]
        [Range(0f, 1f)] public float wipeEnough = 0.35f;
        [Tooltip("Asked once the glass is clear enough")]
        public string question = "Point out your brother";
        public Person[] people;

        [System.Serializable]
        public class Person
        {
            public string name;
            [Tooltip("Centre and radii of an ellipse round them, 0..1 of the picture")]
            public Vector2 centre, radii;
            [Tooltip("The one the question asks for")]
            public bool answer;
            [Tooltip("Chiro's line when they're pointed out")]
            public string line;
            [Tooltip("The picture out of focus round them (alpha: clear over them, soft everywhere else)")]
            public Texture2D soft;
        }

        /// The right person has been pointed out.
        [System.NonSerialized] public bool answered;
        /// What is left of the dust on the glass (0..1 per cell), kept between pickups.
        [System.NonSerialized] public float[] dust;

        /// Back to the start of the chapter: dusty, not yet looked at.
        public void ResetPhoto() { answered = false; dust = null; }
    }
}
