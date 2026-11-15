// The prototype's two eye calibration tests (LastLogin_Tobii_Pack/reference/CalibrationTests.cs),
// adapted: the tracker stand-in is this game's TobiiGaze.Simulated (read through TrackerFeed), the
// SetUp is SmokeTests' (no title, no logos, no real tracker), and the calibration ends under the
// title's black here (the logos play on black after it), not over the dim street.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CalibrationTests
{
    [SetUp]
    public void NoTitle()
    {
        Runtime("StartScreen").GetField("Skip").SetValue(null, true);
        Runtime("LogoIntro").GetField("Skip").SetValue(null, true);
        Runtime("Cutscene").GetField("Skip").SetValue(null, true);   // no cutscenes (CutscenesOpenAndCloseTheVisit has them)
        Runtime("TobiiGaze").GetField("Disabled").SetValue(null, true);   // the real ET5 must not steer the simulated player
        Runtime("GuidedTour").GetField("PresetRoute").SetValue(null, null);
    }

    [TearDown]
    public void Clean()
    {
        Runtime("TobiiGaze").GetField("Simulated").SetValue(null, null);
        var gc = Runtime("GazeCalibration");
        gc.GetField("AllowTobii").SetValue(null, true);
        gc.GetField("TobiiStandIn").SetValue(null, null);
        gc.GetField("Fit").SetValue(null, null);   // the next tests' gaze maps as before
        gc.GetField("Last").SetValue(null, null);
        gc.GetProperty("Ran").SetValue(null, false);
        Runtime("StartScreen").GetField("Skip").SetValue(null, true);
        Runtime("PlayerController").GetField("GazeOverride").SetValue(null, null);
    }

    /// The eye calibration the player doesn't notice (Scripts/Tobii/GazeCalibration.cs): with the
    /// title up and a tracker (here a simulated player whose gaze lands off by a shift, a stretch
    /// and a bend, with a little jitter), the street's nine lights come on one by one, each
    /// captured as the eye settles on it; the correction found takes the gaze back onto where the
    /// player looks (within a fraction of the screen), it's judged good, and START appears only
    /// after it. Tobii's own program is never opened in a test.
    [UnityTest]
    public IEnumerator EyeCalibrationFindsTheCorrection()
    {
        var gc = Runtime("GazeCalibration"); var ss = Runtime("StartScreen");
        ss.GetField("Skip").SetValue(null, false);
        gc.GetField("AllowTobii").SetValue(null, false);
        var rnd = new System.Random(3);
        Vector2 Distort(Vector2 px)   // what this player's tracker reports when they look at screen point px
        {
            float x = px.x / Screen.width, y = 1f - px.y / Screen.height;
            float j() => (float)(rnd.NextDouble() - 0.5) * 0.006f;
            return new Vector2(0.04f + 0.9f * x + 0.03f * x * x + j(), 0.06f + 0.86f * y + 0.02f * x * y + j());
        }
        System.Func<Vector2?> sim = () =>
        {
            var t = (Vector2?)gc.GetProperty("CurrentTarget").GetValue(null);
            return Distort(t ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
        };
        Runtime("TobiiGaze").GetField("Simulated").SetValue(null, sim);
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        bool Busy() => (bool)gc.GetProperty("Busy").GetValue(null);
        Assert.IsTrue(Busy(), "the calibration runs before the title");
        var title = ss.GetProperty("Instance").GetValue(null);
        bool Ready() => (bool)ss.GetProperty("Ready").GetValue(title);
        bool readyEarly = false;
        for (float t = 0; t < 60f && Busy(); t += Time.unscaledDeltaTime) { readyEarly |= Ready(); yield return null; }
        Assert.IsFalse(Busy(), "it finishes");
        Assert.IsFalse(readyEarly, "START waits for the lights");
        var last = gc.GetField("Last").GetValue(null);
        var rt = last.GetType();
        Assert.AreEqual(9, (int)rt.GetField("captured").GetValue(last), "all nine lights caught the eye");
        Assert.IsTrue((bool)rt.GetField("good").GetValue(last), $"judged good (median {(float)rt.GetField("looMedian").GetValue(last) * 100f:0.0}%)");
        var fit = gc.GetField("Fit").GetValue(null);
        var map = fit.GetType().GetMethod("Map");
        foreach (var probe in new[] { new Vector2(0.3f, 0.6f), new Vector2(0.75f, 0.25f), new Vector2(0.5f, 0.5f) })
        {
            var px = new Vector2(probe.x * Screen.width, probe.y * Screen.height);
            var back = (Vector2)map.Invoke(fit, new object[] { Distort(px) });
            Assert.That(Vector2.Distance(back, px) / Screen.height, Is.LessThan(0.02f), $"the corrected gaze lands where they look ({probe})");
        }
        Assert.IsTrue((bool)ss.GetProperty("Holding").GetValue(null), "then the title waits for START");
        yield return Until(Ready, 3f);
        Assert.IsTrue(Ready(), "START comes up after the lights");
    }

    /// The user's blank screen (2026-11-14): a poor first round hands over to Tobii's calibration,
    /// and the street had stayed black after it -- the second round's lights ran unseen. Here a
    /// player whose first round is poor (each light off by its own random amount), Tobii's screen
    /// stood in for, then a good round: the street must be back (dimmed) while the lights are
    /// followed, the bright bulbs up over the title's black, and the title must come.
    [UnityTest]
    public IEnumerator EyeCalibrationComesBackAfterTobii()
    {
        var gc = Runtime("GazeCalibration"); var ss = Runtime("StartScreen");
        ss.GetField("Skip").SetValue(null, false);
        gc.GetField("AllowTobii").SetValue(null, true);
        bool tobiiDone = false; int tobiiRuns = 0; float veilInTobii = 0f;
        IEnumerator StandIn()
        {
            tobiiRuns++;
            veilInTobii = (float)gc.GetProperty("Veil").GetValue(null);
            yield return new WaitForSecondsRealtime(1f);
            tobiiDone = true;
        }
        gc.GetField("TobiiStandIn").SetValue(null, (System.Func<IEnumerator>)StandIn);
        var rnd = new System.Random(5);
        var off = new System.Collections.Generic.Dictionary<Vector2, Vector2>();
        System.Func<Vector2?> sim = () =>
        {
            var t = (Vector2?)gc.GetProperty("CurrentTarget").GetValue(null) ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var d = Vector2.zero;
            if (!tobiiDone)   // before Tobii's calibration: each light read off by its own 6-14 %
            {
                if (!off.TryGetValue(t, out d))
                {
                    float a = (float)(rnd.NextDouble() * 6.283), r = 0.06f + (float)rnd.NextDouble() * 0.08f;
                    off[t] = d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                }
            }
            return new Vector2(t.x / Screen.width + d.x, 1f - t.y / Screen.height + d.y);
        };
        Runtime("TobiiGaze").GetField("Simulated").SetValue(null, sim);
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        bool Busy() => (bool)gc.GetProperty("Busy").GetValue(null);
        Assert.IsTrue(Busy(), "the calibration runs before the title");
        yield return Until(() => tobiiDone, 60f);
        Assert.IsTrue(tobiiDone, "the poor first round hands over to Tobii's calibration");
        Assert.That(veilInTobii, Is.GreaterThan(0.95f), "dark during Tobii's screen");
        float worst = 0f, bulbsUp = 0f, titleBlack = 0f; int lit = 0, order = 0, titleOrder = 0;
        for (float t = 0; t < 90f && Busy(); t += Time.unscaledDeltaTime)
        {
            if (gc.GetProperty("CurrentTarget").GetValue(null) != null)
            {
                worst = Mathf.Max(worst, (float)gc.GetProperty("Veil").GetValue(null));
                var b = GameObject.Find("Calibration bulbs");
                if (b)
                {
                    bulbsUp = Mathf.Max(bulbsUp, b.GetComponent<CanvasGroup>().alpha); lit = Mathf.Max(lit, b.transform.childCount);
                    order = b.GetComponent<Canvas>().sortingOrder;
                }
                var black = ss.GetField("black", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ss.GetProperty("Instance").GetValue(null)) as UnityEngine.UI.Image;
                if (black)
                {
                    titleBlack = Mathf.Max(titleBlack, black.color.a);
                    titleOrder = black.canvas.rootCanvas.sortingOrder;
                }
            }
            yield return null;
        }
        Assert.IsFalse(Busy(), "it finishes");
        Assert.AreEqual(1, tobiiRuns, "Tobii's calibration once");
        Assert.That(worst, Is.LessThan(0.9f), $"the street is back (LightsVeil 0.85, not black) while the second round's lights are followed (black {worst:0.00})");   // (the prototype's 0.7 dated from LightsVeil 0.62)
        Assert.That(titleBlack, Is.LessThan(0.9f).And.GreaterThan(0.5f), $"the title's black is the street's veil meanwhile ({titleBlack:0.00})");
        Assert.That(bulbsUp, Is.GreaterThan(0.95f), "the bright bulbs are up over the dimmed street");
        Assert.That(order, Is.GreaterThan(titleOrder), $"the bulbs' canvas ({order}) over the title's ({titleOrder})");
        Assert.That(lit, Is.GreaterThanOrEqualTo(18), "a glow and a core per light");
        var last = gc.GetField("Last").GetValue(null);
        var rt = last.GetType();
        Assert.AreEqual(9, (int)rt.GetField("captured").GetValue(last), "all nine lights caught the eye after Tobii");
        Assert.IsTrue((bool)rt.GetField("good").GetValue(last), "and the second round is good");
        Assert.IsTrue((bool)ss.GetProperty("Holding").GetValue(null), "then the title waits for START");
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.That((float)gc.GetProperty("Veil").GetValue(null), Is.GreaterThan(0.99f), "the street back under the title's black (the logos play on black)");
        var ti = ss.GetProperty("Instance").GetValue(null);
        Assert.IsTrue((bool)ss.GetProperty("Ready").GetValue(ti), "START is up, not a blank screen");
    }

    static IEnumerator Until(System.Func<bool> done, float unscaledSeconds)
    {
        float end = Time.unscaledTime + unscaledSeconds;
        while (!done() && Time.unscaledTime < end) yield return null;
    }

    static System.Type Runtime(string name) => System.AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("LastLogin." + name)).First(t => t != null);
}
