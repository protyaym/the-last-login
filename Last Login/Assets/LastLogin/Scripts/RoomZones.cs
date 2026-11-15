using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// Named areas of the house: what room the player is in, and teleport points.
    public class RoomZones : MonoBehaviour
    {
        [System.Serializable]
        public class Zone
        {
            public string name;
            public List<Bounds> boxes = new List<Bounds>();
            public Vector3 spawn;
            public float yaw;
        }

        public List<Zone> zones = new List<Zone>();

        public Zone Find(Vector3 p)
        {
            foreach (var z in zones)
                foreach (var b in z.boxes)
                    if (b.Contains(p)) return z;
            return null;
        }
    }
}
