using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastLogin.Build
{
    /// Five square frames from the game for the exhibition's polaroid give-aways (user,
    /// 2026-11-14). Renders the built scene as it stands (no rebuild, nothing saved) ->
    /// Snapshots/polaroid/raw_*.png, 2400 px square. The polaroid itself (frame, chemistry,
    /// grain, caption) is made outside Unity by Tools/polaroid.ps1.
    /// Batch: -executeMethod LastLogin.Build.PolaroidShots.Run
    public static class PolaroidShots
    {
        const int Size = 2400;

        [MenuItem("The Last Login/Polaroid Frames")]
        public static void Menu() => Shoot();

        public static void Run()
        {
            try { EditorSceneManager.OpenScene(Builder.ScenePath); Shoot(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Shoot()
        {
            var lights = Object.FindAnyObjectByType<HouseLights>();
            var ren = GameObject.Find("Ren's door")?.GetComponent<Door>();
            var front = GameObject.Find("Front door")?.GetComponent<Door>();
            var basement = GameObject.Find("Basement door")?.GetComponent<Door>();
            var spill = Object.FindAnyObjectByType<DoorSpill>();
            float eyeH = Object.FindAnyObjectByType<PlayerController>().eyeHeight;
            string dir = "polaroid/";
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Snap.Dir, "polaroid"));

            void Pose(string name, Vector3 feet, float yaw, float pitch, float fov, bool rain = false)
            {
                var eye = feet + Vector3.up * eyeH;
                var d = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
                Snap.Shot(dir + name, eye, eye + d, fov, Size, Size, rain);
            }

            // 1 the house at dusk from the street, its lights on, the porch lamp lit, the sun going
            // down beside it (user's reference screenshot, 2026-11-14)
            if (lights) lights.SetLights(true);
            if (front) front.SetOpen(0f);
            Pose("raw_1_house", new Vector3(0.6f, 0.035f, 14.6f), 186f, 4f, 66f);

            // 2 the light under Ren's door, from the top of the stairs (power back on)
            if (lights) lights.SetLights(true);
            if (spill) foreach (var r in spill.parts) if (r) r.enabled = true;
            Pose("raw_2_rens_door", new Vector3(-0.30f, 3.217f, 0.05f), 222f, -20f, 62f);

            // 3 his room: the desk, the corkboard, the posters and polaroids
            if (ren) ren.SetOpen(1f);
            if (spill) foreach (var r in spill.parts) if (r) r.enabled = false;
            Pose("raw_3_rens_room", new Vector3(-2.40f, 3.23f, -0.80f), 284f, -9f, 72f);

            // 4 the dark: only his CRT, DOORWAY's prompt and Ren's question
            var term = Object.FindAnyObjectByType<Terminal>();
            var chairT = GameObject.Find("Ren's desk chair")?.transform;
            if (term && lights && chairT)
            {
                chairT.SetPositionAndRotation(new Vector3(-3.24f, chairT.position.y, 0.03f), Quaternion.Euler(0f, -90f, 0f));
                lights.SetLights(false); lights.blackout = true; lights.Apply();
                term.OnlyLight();
                term.Preview("DOORWAY  V2.0", "(C) 1992  R. SATO", "", "CHANNELS   14", "LINK       OPEN", "", "REN: Who is this?");
                var seatEye = new Vector3(-3.24f, chairT.position.y + 0.03f + Object.FindAnyObjectByType<PlayerController>().seatedEye, 0.03f);
                var from = seatEye + new Vector3(0.55f, 0.22f, -0.30f);
                Snap.Shot(dir + "raw_4_doorway", from, term.ScreenCentre + new Vector3(0f, -0.05f, 0f), 58f, Size, Size);
                term.EndPreview();
            }

            // 5 Dad's workshop in the basement (Route B), his work lamp on
            if (lights) lights.SetLights(true);
            if (basement) basement.SetOpen(1f);
            Pose("raw_5_workshop", new Vector3(-2.35f, -1.85f, -0.35f), 194f, -8f, 64f);
            Debug.Log("[Polaroid] five frames in Snapshots/polaroid");
        }
    }
}
