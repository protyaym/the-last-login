using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastLogin.Build
{
    /// The top of the basement stair seen from below, as Route B's climb sees it (user, 2026-11-14:
    /// a glitch at its top riser). The basement door open, as on Route B. -> Snapshots/x_basement_stair_top_*.png
    /// Batch: -executeMethod LastLogin.Build.StairShots.Run (the built scene; saves nothing).
    public static class StairShots
    {
        [MenuItem("The Last Login/Basement Stair Top Views")]
        public static void Menu() { EditorSceneManager.OpenScene(Builder.ScenePath); Shots(); }

        public static void Run()
        {
            try { EditorSceneManager.OpenScene(Builder.ScenePath); Shots(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void Shots()
        {
            var door = GameObject.Find("Basement door")?.GetComponent<Door>();
            float d0 = door ? door.open : 0f;
            if (door) door.SetOpen(1f);
            float GF = Interior.GF;
            // from the foot of the flight, looking up it (the user's picture)
            Snap.Shot("x_basement_stair_top_foot", new Vector3(-0.5f, -0.55f, 2.95f), new Vector3(-0.5f, GF - 0.1f, -0.5f), 68f);
            // half way up, nearer
            Snap.Shot("x_basement_stair_top_mid", new Vector3(-0.5f, -0.05f, 1.2f), new Vector3(-0.5f, GF, -0.5f), 60f);
            // a step below the top, close
            Snap.Shot("x_basement_stair_top_close", new Vector3(-0.42f, GF - 0.15f, 0.35f), new Vector3(-0.5f, GF - 0.05f, -0.5f), 60f);
            // from the side, the right stringer's top against the doorway
            Snap.Shot("x_basement_stair_top_side", new Vector3(-0.3f, GF - 0.05f, 0.25f), new Vector3(-0.1f, GF, -0.5f), 55f);
            if (door) door.SetOpen(d0);
        }
    }
}
