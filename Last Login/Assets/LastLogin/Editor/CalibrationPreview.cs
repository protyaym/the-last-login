using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Snapshots of the eye calibration's street (Scripts/Tobii/GazeCalibration.cs) as the lights
    /// show it: the view from the front gate across the street at dusk, its nine lights lit
    /// (`x_calibration_lights`), and low, as they settle at the end (`x_calibration_title`). Not the
    /// 85 % black or the UI bulbs: those are play-mode overlays.
    ///   Unity.exe -batchmode -projectPath . -executeMethod LastLogin.Build.CalibrationPreview.Run -quit
    public static class CalibrationPreview
    {
        [MenuItem("The Last Login/Eye Calibration Preview")]
        public static void Run()
        {
            Builder.OpenScene();
            var gate = System.Array.Find(GuidedTour.Shots, s => s.name == "tour_0_cab");
            var eye = gate.feet + Vector3.up * 1.3f;   // PlayerController.eyeHeight
            var rot = Quaternion.Euler(-3f, -8f, 0f);   // GuidedTour: Place(gate, yaw -8, pitch up 3)
            var go = new GameObject("CalibrationPreviewCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 68f; cam.aspect = 1600f / 900f;
            go.transform.SetPositionAndRotation(eye, rot);
            var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/LastLogin/Generated/accent_glow.mat");
            var lamps = GazeCalibration.Lamp.Build(cam, glow, GazeCalibration.Order);
            var target = eye + rot * Vector3.forward * 10f;
            foreach (var l in lamps) l.Apply(1f, cam);
            Snap.Shot("x_calibration_lights", eye, target, 68f, 1600, 900, rain: true);
            foreach (var l in lamps) l.Apply(0.35f, cam);
            Snap.Shot("x_calibration_title", eye, target, 68f, 1600, 900, rain: true);
            foreach (var l in lamps) l.Destroy();
            var root = GameObject.Find("Street lights (calibration)");
            if (root) Object.DestroyImmediate(root);
            Object.DestroyImmediate(go);
        }
    }
}
