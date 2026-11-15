using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    /// Renders views of the built scene to PNG files (works in batch mode), so every step of
    /// the build can be checked by looking at the picture.
    public static class Snap
    {
        /// The inventory overlay on top of the finished frame: its own camera (no post, no
        /// clear) renders the canvas into the same target, like the screen overlay in play mode.
        static void Overlay(LastLogin.Inventory ui, RenderTexture rt)
        {
            var go = new GameObject("SnapUICam");
            var uc = go.AddComponent<Camera>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            uc.clearFlags = CameraClearFlags.SolidColor; uc.backgroundColor = Color.black;
            uc.cullingMask = 1 << 5;
            uc.targetTexture = rt;
            // URP clears a base camera even with clear flags Nothing, so the finished frame goes
            // behind the UI as a full-screen backdrop (the play-mode overlay needs none of this)
            var frame = new RenderTexture(rt.width, rt.height, 0, rt.format);
            Graphics.Blit(rt, frame);
            ui.SetPreviewCamera(uc);
            var canvas = ui.GetComponentInChildren<Canvas>(true);
            var bg = new GameObject("SnapBackdrop", typeof(RectTransform)).AddComponent<UnityEngine.UI.RawImage>();
            bg.rectTransform.SetParent(canvas.transform, false);
            bg.rectTransform.SetAsFirstSibling();
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            bg.gameObject.layer = 5;
            bg.texture = frame;
            Canvas.ForceUpdateCanvases();
            uc.Render();
            Object.DestroyImmediate(bg.gameObject);
            ui.SetPreviewCamera(null);
            uc.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(frame);
        }

        public static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Snapshots"));

        /// rain: simulate the runtime rain around the camera for this shot (RainFX only builds
        /// its particles in play mode, so snapshots never showed it).
        /// The near clip plane of the next shots (a section through something: debugging views).
        public static float Near = 0.03f;

        public static void Shot(string name, Vector3 pos, Vector3 target, float fov = 60f, int w = 1600, int h = 900, bool rain = false, LastLogin.Inventory ui = null)
        {
            Directory.CreateDirectory(Dir);
            GameObject rainGo = null;
            if (rain)
            {
                rainGo = new GameObject("SnapRain");
                rainGo.transform.position = new Vector3(pos.x, 0, pos.z);
                var ps = RainFX.BuildParticles(rainGo.transform);
                ps.Simulate(2.5f, true, true);
            }
            var go = new GameObject("SnapCam");
            var cam = go.AddComponent<Camera>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.transform.position = pos;
            cam.transform.LookAt(target);
            cam.fieldOfView = fov;
            cam.nearClipPlane = Near;
            cam.farClipPlane = 400f;
            cam.allowHDR = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();   // second pass: temporal effects settle
            if (ui) Overlay(ui, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            if (rainGo) Object.DestroyImmediate(rainGo);
            Debug.Log("[Snap] " + name);
        }
    }
}
