using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastLogin.Build
{
    /// Drives a CharacterController (same size as the player) along routes through the house
    /// and reports any leg where it gets stuck. Doors are opened first.
    /// Batch: -executeMethod LastLogin.Build.WalkTest.Run
    public static class WalkTest
    {
        static readonly (string name, Vector3[] pts)[] Routes =
        {
            ("street -> porch -> front hall", new[] { new Vector3(0.3f, 0.1f, 11.5f), new Vector3(0f, 0.1f, 6.2f), new Vector3(0f, 0.7f, 4.2f), new Vector3(0f, 0.7f, 3.0f), new Vector3(0.45f, 0.7f, 2.2f) }),
            ("hall -> up the stairs -> landing", new[] { new Vector3(0.3f, 0.7f, 2.9f), new Vector3(-0.5f, 0.7f, 2.85f), new Vector3(-0.5f, 3.3f, -0.8f), new Vector3(-0.2f, 3.3f, -1.05f) }),
            ("landing -> Ren's room -> desk", new[] { new Vector3(-0.2f, 3.3f, -1.05f), new Vector3(-1.4f, 3.3f, -1.0f), new Vector3(-2.3f, 3.3f, -0.8f), new Vector3(-3.1f, 3.3f, -0.55f) }),
            ("landing -> Chiro's room", new[] { new Vector3(0.35f, 3.3f, -0.4f), new Vector3(0.35f, 3.3f, 0.5f), new Vector3(1.3f, 3.3f, 0.5f), new Vector3(2.0f, 3.3f, 1.0f) }),
            ("landing -> parents' room", new[] { new Vector3(0.3f, 3.3f, -1.0f), new Vector3(1.3f, 3.3f, -1.0f), new Vector3(2.2f, 3.3f, -1.15f) }),
            ("landing -> bathroom", new[] { new Vector3(0.0f, 3.3f, -1.0f), new Vector3(0.0f, 3.3f, -1.75f), new Vector3(0.0f, 3.3f, -2.1f) }),
            ("hall -> up the stairs (wall side)", new[] { new Vector3(0.3f, 0.7f, 2.9f), new Vector3(-1.0f, 0.7f, 2.75f), new Vector3(-1.0f, 3.3f, -0.8f), new Vector3(-0.4f, 3.3f, -1.05f) }),
            ("stairs back down", new[] { new Vector3(-0.5f, 3.3f, -0.8f), new Vector3(-0.5f, 0.7f, 2.9f), new Vector3(0.12f, 0.7f, 2.9f), new Vector3(0.2f, 0.7f, 2.1f) }),
            ("hall -> back hall -> kitchen", new[] { new Vector3(0.45f, 0.7f, 1.5f), new Vector3(0.4f, 0.7f, -1.2f), new Vector3(1.5f, 0.7f, -1.2f), new Vector3(2.2f, 0.7f, -2.1f) }),
            ("kitchen -> nook", new[] { new Vector3(1.5f, 0.7f, -1.5f), new Vector3(1.2f, 0.7f, -2.05f) }),
            ("hall -> den", new[] { new Vector3(0.45f, 0.7f, 1.0f), new Vector3(1.6f, 0.7f, 1.0f), new Vector3(2.4f, 0.7f, 0.8f) }),
            ("back hall -> living & dining", new[] { new Vector3(0.0f, 0.7f, -1.0f), new Vector3(-1.75f, 0.7f, -0.85f), new Vector3(-1.75f, 0.7f, 0.25f), new Vector3(-2.4f, 0.7f, 0.25f) }),
            ("back hall -> basement -> workshop", new[] { new Vector3(-0.5f, 0.7f, -1.1f), new Vector3(-0.5f, 0.7f, -0.7f), new Vector3(-0.5f, -1.75f, 2.9f), new Vector3(-1.3f, -1.75f, 2.35f), new Vector3(-2.4f, -1.75f, 1.9f) }),
            ("workshop -> laundry", new[] { new Vector3(-1.3f, -1.75f, 2.35f), new Vector3(-0.5f, -1.75f, 2.9f), new Vector3(0.6f, -1.75f, 2.9f), new Vector3(2.8f, -1.75f, 1.2f) }),
            ("back hall -> back door -> porch", new[] { new Vector3(-0.67f, 0.7f, -1.2f), new Vector3(-0.67f, 0.7f, -2.6f), new Vector3(-0.9f, 0.7f, -2.95f) }),
            ("kitchen -> side door -> yard", new[] { new Vector3(3.6f, 0.7f, -1.2f), new Vector3(4.7f, 0.7f, -1.2f), new Vector3(6.0f, 0.1f, -1.2f) }),
        };

        public static void Run()
        {
            try
            {
                EditorSceneManager.OpenScene(Builder.ScenePath);
                var report = Test();
                Debug.Log(report);
                System.IO.File.WriteAllText(System.IO.Path.Combine(Snap.Dir, "walktest.txt"), report);
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static string Test()
        {
            // open every door fully: rotate the hinge by its open angle from the closed pose
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) d.SetOpen(1f);
            var player = GameObject.Find("Player");
            var body = player.GetComponent<CharacterController>();
            player.SetActive(false);
            var go = new GameObject("WalkProbe");
            var cc = go.AddComponent<CharacterController>();
            cc.height = body.height; cc.radius = body.radius; cc.center = body.center; cc.stepOffset = body.stepOffset; cc.slopeLimit = body.slopeLimit; cc.skinWidth = body.skinWidth;
            Physics.SyncTransforms();
            var sb = new StringBuilder($"WALK TEST (capsule {cc.height:0.00} m, r {cc.radius:0.00} m: the player's)\n");
            int fails = 0;
            foreach (var (name, pts) in Routes)
            {
                cc.enabled = false; go.transform.position = pts[0]; cc.enabled = true; Physics.SyncTransforms();
                // settle onto the floor
                for (int i = 0; i < 30; i++) cc.Move(Vector3.down * 0.05f);
                bool ok = true; string where = "";
                for (int k = 1; k < pts.Length && ok; k++)
                {
                    Vector3 target = pts[k];
                    int steps = 0, stuck = 0;
                    var trace = new StringBuilder();
                    float best = float.MaxValue;
                    while (steps++ < 1200)
                    {
                        Vector3 p = go.transform.position;
                        Vector3 d = new Vector3(target.x - p.x, 0, target.z - p.z);
                        float dist = d.magnitude;
                        if (dist < 0.18f) break;
                        var flags = cc.Move(d.normalized * Mathf.Min(0.04f, dist));
                        flags |= cc.Move(Vector3.down * 0.07f);
                        if (stuck > 50 && stuck < 54) trace.AppendLine($"    {Fmt(go.transform.position)} flags={flags}");
                        if (dist < best - 0.002f) { best = dist; stuck = 0; }
                        else if (++stuck > 60)
                        {
                            ok = false;
                            var c = go.transform.position + cc.center;
                            string hitName = "?";
                            var cols = Physics.OverlapCapsule(c + Vector3.up * (cc.height / 2 - cc.radius), c - Vector3.up * (cc.height / 2 - cc.radius), cc.radius + 0.06f, ~0, QueryTriggerInteraction.Ignore);
                            var names = new List<string>();
                            foreach (var col in cols) if (col != cc) names.Add(col.name);
                            if (names.Count > 0) hitName = string.Join(", ", names);
                            // exact contacts: a capsule collider at the same pose, penetration against each overlap
                            var probe = new GameObject("pen").AddComponent<CapsuleCollider>();
                            probe.transform.position = go.transform.position; probe.center = cc.center; probe.height = cc.height; probe.radius = cc.radius + cc.skinWidth + 0.005f;
                            foreach (var col in cols)
                                if (col != cc && Physics.ComputePenetration(probe, probe.transform.position, Quaternion.identity, col, col.transform.position, col.transform.rotation, out var pd, out var pdist))
                                    hitName += $" | pen {col.name} dir={Fmt(pd)} d={pdist:0.000}";
                            Object.DestroyImmediate(probe.gameObject);
                            Vector3 dir = new Vector3(target.x - go.transform.position.x, 0, target.z - go.transform.position.z).normalized;
                            if (Physics.CapsuleCast(c + Vector3.up * (cc.height / 2 - cc.radius), c - Vector3.up * (cc.height / 2 - cc.radius), cc.radius * 0.98f, dir, out var hit, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                                hitName += $" | blocked by {hit.collider.name} at {Fmt(hit.point)} n={Fmt(hit.normal)}";
                            where = $"leg {k}: stuck at {Fmt(go.transform.position)} heading to {Fmt(target)} ({dist:0.00} m short), touching: {hitName}\n{trace}";
                            break;
                        }
                    }
                    if (ok && Mathf.Abs(go.transform.position.y - (target.y - 0.1f)) > 0.45f && target.y > -5)
                    {
                        // reached in plan but on the wrong level (fell through / didn't climb)
                        ok = false; where = $"leg {k}: wrong height {go.transform.position.y:0.00} (expected ~{target.y - 0.1f:0.00})";
                    }
                }
                sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}{(ok ? "" : "  -> " + where)}");
                if (!ok) fails++;
            }
            sb.AppendLine(fails == 0 ? "ALL ROUTES WALKABLE" : $"{fails} route(s) blocked");
            Object.DestroyImmediate(go);
            if (player) player.SetActive(true);
            return sb.ToString();
        }

        static string Fmt(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";
    }
}
