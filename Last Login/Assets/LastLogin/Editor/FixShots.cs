using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastLogin.Build
{
    /// Views of the 2026-11-14 fixes in the built scene: the fuse box's door with its caution sign,
    /// Ren's bigger sticky note on his monitor, his door's handle from the landing.
    /// -> Snapshots/x_fix_*.png. Batch: -executeMethod LastLogin.Build.FixShots.Run (saves nothing).
    public static class FixShots
    {
        [MenuItem("The Last Login/Exhibition Fix Views")]
        public static void Menu() { EditorSceneManager.OpenScene(Builder.ScenePath); Shots(); }

        public static void Run()
        {
            try { EditorSceneManager.OpenScene(Builder.ScenePath); Shots(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void Shots()
        {
            var fuse = GameObject.Find("Fuse box");
            if (fuse)
            {
                var leaf = GameObject.Find("Fuse box door leaf");
                var c = (leaf ? leaf.GetComponent<Renderer>() : fuse.GetComponentInChildren<Renderer>()).bounds.center;
                var f = fuse.transform.forward;
                Snap.Shot("x_fix_fusebox", c + f * 1.1f + Vector3.up * 0.15f + fuse.transform.right * 0.35f, c, 55f);
                Snap.Shot("x_fix_fusebox_close", c + f * 0.55f + Vector3.up * 0.05f, c, 50f);
            }
            var note = GameObject.Find("Hint_StickyNote");
            if (note)
            {
                var c = note.GetComponent<Collider>().bounds.center;
                var eye = new Vector3(-2.665f, 3.23f + 1.3f, -0.649f);   // the user's spot by the desk
                Snap.Shot("x_fix_sticky_desk", eye, c + new Vector3(0f, 0.12f, 0f), 60f);
                var mon = GameObject.Find("Ren's computer (monitor)");
                var at = mon ? mon.transform.position + Vector3.up * 0.2f : c;
                Snap.Shot("x_fix_sticky_close", at + (eye - at).normalized * 0.75f, at + Vector3.down * 0.03f, 50f);
            }
            // the item viewer: the route choice (and the basement rested on), the open book, the headset in 3D
            var inv = Object.FindAnyObjectByType<Inventory>();
            if (inv)
            {
                var hall = new Vector3(0.45f, 0.645f + 1.3f, 2.6f);
                var hallAt = hall + Quaternion.Euler(17.8f, 139.6f, 0f) * Vector3.forward;
                inv.ShowChoice(GuidedTour.ChoiceHeading, GuidedTour.ChoiceRen.button, GuidedTour.ChoiceRen.line, GuidedTour.ChoicePicture("ren"), GuidedTour.ChoiceRenTime,
                    GuidedTour.ChoiceBasement.button, GuidedTour.ChoiceBasement.line, GuidedTour.ChoicePicture("basement"), GuidedTour.ChoiceBasementTime, null);
                Snap.Shot("x_fix_route_choice", hall, hallAt, 68f, ui: inv);
                inv.PreviewHover(1, 0.55f);
                Snap.Shot("x_fix_route_choice_hover", hall, hallAt, 68f, ui: inv);
                inv.Choose(0);
                var deskEye = new Vector3(-2.665f, 3.23f + 1.3f, -0.649f);
                var deskAt = deskEye + Quaternion.Euler(6.9f, 282f, 0f) * Vector3.forward;
                var book = GameObject.Find("Item_CreamBook")?.GetComponent<Pickup>();
                if (book) { inv.PickUp(book); Snap.Shot("x_fix_book_viewer", deskEye, deskAt, 68f, ui: inv); inv.PutBack(); }
                var helmet = GameObject.Find("Clue_Headset")?.GetComponent<Pickup>();
                if (helmet) { inv.PickUp(helmet); InspectStage.RenderNow(0f); Snap.Shot("x_fix_headset_viewer", deskEye, deskAt, 68f, ui: inv); inv.PutBack(); }
                inv.ShowPuzzle("Fuse Box", null);
                Snap.Shot("x_fix_fuse_puzzle", hall, hallAt, 68f, ui: inv);
            }
            // Ren's room from his doorway, his door open: the carpet by the chair (the scorch mark is gone)
            var rensDoor = GameObject.Find("Ren's door")?.GetComponent<Door>();
            if (rensDoor)
            {
                float was = rensDoor.open;
                rensDoor.SetOpen(1f);
                var eye = new Vector3(0.016f, 3.20f + 1.3f, -0.964f);
                Snap.Shot("x_fix_rens_room_doorway", eye, eye + Quaternion.Euler(8.5f, 267.9f, 0f) * Vector3.forward, 68f);
                rensDoor.SetOpen(was);
            }
            var drawing = GameObject.Find("Clue_HeadsetDrawing");
            if (drawing)
            {
                var c = drawing.GetComponent<Renderer>().bounds.center;
                Snap.Shot("x_fix_headset_drawing", c + drawing.transform.forward * 0.55f, c, 50f);
            }
            var door = GameObject.Find("Ren's door")?.GetComponent<Door>();
            if (door)
            {
                var h = door.HandlePoint;
                var eye = new Vector3(0.016f, 3.20f + 1.3f, -0.964f);
                Snap.Shot("x_fix_rens_door", eye + (h - eye).normalized * 0.4f + Vector3.up * 0.05f, h + Vector3.up * 0.35f, 60f);
                Debug.Log($"[FixShots] Ren's door handle at {h}, reach {door.handleRadius} m");
            }
        }
    }
}
