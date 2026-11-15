using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastLogin.Build
{
    /// Ten police scene photographs of the Sato house for the exhibition's wall (user, 2026-11-14:
    /// "10 random crime scene photos of police from Ren's house ... 2 pictures in 1 A4"): the
    /// Sheriff's Office, the morning after Ren went missing (Tuesday, July 14, 1992) -- daylight, the
    /// house lights on, the photographer's flash. Renders the built scene as it stands (nothing
    /// saved) -> Snapshots/crimescene/raw_NN.png, 3:2 like a 35 mm frame. What only belongs to
    /// 1999 is hidden for the shots (the cab, Chiro's bag and laptop, Dad's note to her, the photo
    /// lying face down). The prints and the A4 sheets: Tools/crimescene.ps1 (Tools/CrimeScene.cs).
    /// Batch: -executeMethod LastLogin.Build.CrimeSceneShots.Run
    public static class CrimeSceneShots
    {
        const int W = 3000, H = 2000;

        [MenuItem("The Last Login/Crime Scene Photos")]
        public static void Menu() { Shoot(); }

        public static void Run()
        {
            try { EditorSceneManager.OpenScene(Builder.ScenePath); Shoot(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static Vector3 Centre(string name)
        {
            var go = GameObject.Find(name);
            if (!go) { Debug.LogWarning("[CrimeScene] missing " + name); return Vector3.zero; }
            var c = go.GetComponentInChildren<Collider>();
            if (c) return c.bounds.center;
            var r = go.GetComponentInChildren<Renderer>();
            return r ? r.bounds.center : go.transform.position;
        }

        static void Shoot()
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Snap.Dir, "crimescene"));
            var lights = Object.FindAnyObjectByType<HouseLights>();
            var ren = GameObject.Find("Ren's door")?.GetComponent<Door>();
            var front = GameObject.Find("Front door")?.GetComponent<Door>();
            var spill = Object.FindAnyObjectByType<DoorSpill>();
            float r0 = ren ? ren.open : 0f, f0 = front ? front.open : 0f;

            // 1999 only: hidden while shooting, put back after
            var hidden = new List<GameObject>();
            foreach (var n in new[] { "Chiro's bag", "Chiro's laptop", "Laptop cable", "Secret_DadNote", "Clue_FamilyPhoto", "Taxi", "Cab" })
            {
                var go = GameObject.Find(n);
                if (go && go.activeSelf) { go.SetActive(false); hidden.Add(go); }
            }
            foreach (var t in Object.FindObjectsByType<TaxiCab>(FindObjectsSortMode.None))
                if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); hidden.Add(t.gameObject); }

            Builder.SetDay(true);
            if (lights) { lights.SetLights(true); lights.Apply(); }
            if (spill) foreach (var r in spill.parts) if (r) r.enabled = false;

            // the photographer's flash: a broad spot from just over the lens
            var flashGo = new GameObject("Police flash");
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot; flash.spotAngle = 95f; flash.innerSpotAngle = 40f;
            flash.color = new Color(1f, 0.97f, 0.92f); flash.shadows = LightShadows.Soft;
            flash.renderingLayerMask = ~(1 << 5);   // everything but the item viewer's stage
            DeskLayer.Lights(flash);

            void Shot(string name, Vector3 eye, Vector3 at, float fov, float strength = 1.6f, float range = 7f)
            {
                flashGo.transform.position = eye + Vector3.up * 0.08f;
                flashGo.transform.rotation = Quaternion.LookRotation(at - eye);
                flash.intensity = strength; flash.range = range;
                Snap.Shot("crimescene/" + name, eye, at, fov, W, H);
            }

            const float GF = Interior.GF, UF = Interior.UF;

            // 1 the front door from the porch: no sign of forced entry
            if (front) front.SetOpen(0f);
            Shot("raw_01", new Vector3(0.55f, GF + 1.05f, 4.55f), new Vector3(0.05f, GF + 1.0f, 3.27f), 50f, 1.4f, 6f);

            // 2 the front hall from the door, the stair up to the bedrooms
            if (front) front.SetOpen(1f);
            Shot("raw_02", new Vector3(0.35f, GF + 1.55f, 3.05f), new Vector3(-0.55f, GF + 1.35f, 0.4f), 62f, 1.2f, 8f);

            // 3 the landing: the door to his room, as found -- shut, his name on it
            if (ren) ren.SetOpen(0f);
            Shot("raw_03", new Vector3(-0.20f, UF + 1.55f, 0.15f), Centre("Ren's door") + new Vector3(0f, -0.1f, 0f), 55f, 1.4f, 6f);

            // 4 his room from the doorway
            if (ren) ren.SetOpen(1f);
            Shot("raw_04", new Vector3(-0.05f, UF + 1.6f, -0.95f), new Vector3(-3.6f, UF + 0.7f, -0.2f), 66f, 1.6f, 9f);

            // 5 the desk: his computer, its screen lit with no picture
            Shot("raw_05", new Vector3(-2.35f, UF + 1.55f, -0.75f), new Vector3(-4.0f, UF + 0.95f, 0.05f), 58f, 1.6f, 6f);

            // 6 the note stuck on the monitor's bezel
            var note = Centre("Hint_StickyNote");
            Shot("raw_06", note + new Vector3(0.55f, 0.18f, -0.12f), note, 32f, 1.2f, 4f);

            // 7 the headset on the desk
            var hs = Centre("Clue_Headset");
            Shot("raw_07", hs + new Vector3(0.62f, 0.52f, -0.35f), hs, 38f, 1.2f, 4f);

            // 8 his drawing of it, pinned on the corkboard
            var dr = Centre("Clue_HeadsetDrawing");
            Shot("raw_08", dr + new Vector3(0.75f, 0.02f, -0.05f), dr, 36f, 1.2f, 4f);

            // 9 the calendar: July 1992, the days crossed off, the 13th ringed
            var cal = Centre("Hint_CalendarJuly1992");
            Shot("raw_09", cal + new Vector3(0.95f, 0.05f, -0.15f), cal, 34f, 1.2f, 4f);

            // 10 the book on his shelf
            var bk = Centre("Item_CreamBook");
            Shot("raw_10", bk + new Vector3(0.0f, 0.12f, 0.0f) + (new Vector3(-2.6f, bk.y, -0.6f) - bk).normalized * 0.75f, bk, 40f, 1.2f, 4f);

            Object.DestroyImmediate(flashGo);
            Builder.SetDay(false);
            if (ren) ren.SetOpen(r0);
            if (front) front.SetOpen(f0);
            if (spill) foreach (var r in spill.parts) if (r) r.enabled = true;
            foreach (var go in hidden) if (go) go.SetActive(true);
            Debug.Log("[CrimeScene] ten frames in Snapshots/crimescene");
        }
    }
}
