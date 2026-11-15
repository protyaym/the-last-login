using UnityEditor;
using UnityEditor.SceneManagement;

namespace LastLogin.Build
{
    /// Starts an audio audit from the command line (a GUI editor: the scripted gaze needs a Game
    /// view; batch mode has no mouse and the player won't run):
    ///   Unity.exe -projectPath . -executeMethod LastLogin.Build.AudioAuditRun.Run -audioAudit <dir> [-tourRoute B]
    /// It opens the house and presses Play; AudioAudit records the whole chapter as AuditPlayer
    /// plays it, then closes the editor. Analyse: Blender's python -I Tools/audio_audit.py <dir>.
    /// Don't click into the editor while it runs.
    public static class AudioAuditRun
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(Builder.ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
