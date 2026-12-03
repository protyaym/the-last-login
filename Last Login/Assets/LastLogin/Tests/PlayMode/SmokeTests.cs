using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// Play-mode smoke test for the house simulator: the scene runs, the player stands on the
/// ground, and the lighting modes and every door work without errors. (Runtime scripts live
/// in Assembly-CSharp, so they are driven by name through SendMessage.)
public class SmokeTests
{
    static System.Type Runtime(string name) => System.AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("LastLogin." + name)).First(t => t != null);

    /// Every test starts in the chapter: no title (StartScreen), except where a test asks for it.
    [SetUp]
    public void NoTitle()
    {
        Runtime("StartScreen").GetField("Skip").SetValue(null, true);
        Runtime("LogoIntro").GetField("Skip").SetValue(null, true);   // no logos before the title (LogoIntroPlaysBeforeTheTitle has them)
        Runtime("Cutscene").GetField("Skip").SetValue(null, true);   // no cutscenes (CutscenesOpenAndCloseTheVisit has them)
        Runtime("TobiiGaze").GetField("Disabled").SetValue(null, true);   // a real eye tracker must not steer the scripted gazes
        Runtime("GuidedTour").GetField("PresetRoute").SetValue(null, null);   // no route picked: Route A
        Runtime("DevPause").GetField("Guest").SetValue(null, false);   // the developer (whatever The Last Login > Play as Guest says)
    }

    /// The title (user: a start button, selectable with the eye tracker): the chapter waits behind it;
    /// a glance at START doesn't start it, a 2 s rest brings up the two routes (user: "after start
    /// give 2 further options - A and B"); the chapter still waits; a gaze left where START was picks
    /// neither; a 2 s rest on ROUTE B picks it, and the chapter begins on the street, set for Route B.
    /// (The route buttons are behind StartScreen.RouteOnTitle since the hall chooses the route; this
    /// test keeps them working.)
    [UnityTest]
    public IEnumerator StartButtonStartsTheChapterByGaze()
    {
        var onTitle = Runtime("StartScreen").GetField("RouteOnTitle");
        onTitle.SetValue(null, true);
        try { yield return StartAndRoutes(); }
        finally { onTitle.SetValue(null, false); }
    }

    /// The title as built now: a 2 s rest on START begins the chapter at once, no route picked
    /// (the hall picks it: Dad's note).
    [UnityTest]
    public IEnumerator StartAloneBeginsTheChapter()
    {
        var t = Runtime("StartScreen");
        t.GetField("Skip").SetValue(null, false);
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(1f);
        bool Holding() => (bool)t.GetProperty("Holding").GetValue(null);
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        try
        {
            Assert.IsTrue(Holding(), "the title is up");
            var start = (Vector2)t.GetProperty("StartCentre").GetValue(t.GetProperty("Instance").GetValue(null));
            gaze.SetValue(null, (Vector2?)start);
            yield return new WaitForSecondsRealtime(2.6f);
            gaze.SetValue(null, null);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(Holding(), "START alone began the chapter");
            Assert.IsNull(Runtime("GuidedTour").GetField("PresetRoute").GetValue(null), "no route from the title");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The logos before the title (user, 2026-11-13; LogoIntro): the set comes on, the studio's logo,
    /// it eases to black, the game's logo comes up and settles -- and stays as the title, START
    /// coming up under it. A gaze resting on START all the while presses nothing until START is
    /// up; then it starts the chapter, the logo going with the title. Pictures of each moment:
    /// Snapshots/ui_logo_*.png.
    [UnityTest]
    public IEnumerator LogoIntroPlaysBeforeTheTitle()
    {
        var t = Runtime("StartScreen");
        var li = Runtime("LogoIntro");
        t.GetField("Skip").SetValue(null, false);
        li.GetField("Skip").SetValue(null, false);
        var gaze = Runtime("PlayerController").GetField("GazeOverride");
        try
        {
            SceneManager.LoadScene("SatoHouse");
            yield return null;
            yield return null;
            bool Playing() => (bool)li.GetProperty("Playing").GetValue(null);
            bool Holding() => (bool)t.GetProperty("Holding").GetValue(null);
            Assert.IsTrue(Playing(), "the logos come first");
            var intro = li.GetProperty("Instance").GetValue(null);
            string Stage() => intro == null ? "done" : (string)li.GetProperty("Stage").GetValue(intro);
            var start = (Vector2)t.GetProperty("StartCentre").GetValue(t.GetProperty("Instance").GetValue(null));
            gaze.SetValue(null, (Vector2?)start);
            var seen = new System.Collections.Generic.List<string>();
            var shot = new System.Collections.Generic.HashSet<string>();
            System.IO.Directory.CreateDirectory("Snapshots");
            float end = Time.realtimeSinceStartup + 40f, at = 0f; string last = "";
            var drifts = new System.Collections.Generic.List<float>();
            var drifts2 = new System.Collections.Generic.List<float>();
            var played = (System.Collections.Generic.List<string>)Runtime("Sfx").GetField("Played").GetValue(null);
            while (Playing() && Time.realtimeSinceStartup < end)
            {
                string s = Stage();
                if (s != last) { seen.Add(s); last = s; at = Time.realtimeSinceStartup; }
                float into = Time.realtimeSinceStartup - at;
                // a picture a moment: the line of light, each logo well in, the static, the title's coming
                string name = s == "on" && into > 0.1f ? "on" : s == "logo 1" && into > 3.5f ? "logo1" : s == "change" && into > 0.55f ? "change"
                            : s == "logo 2" && into > 3.0f ? "logo2" : null;
                if (name != null && shot.Add(name)) ScreenCapture.CaptureScreenshot($"Snapshots/ui_logo_{name}.png");
                if (s == "logo 1" && into > 1f) drifts.Add((float)li.GetProperty("ScoreDrift").GetValue(intro));
                if (s == "logo 2" && into > 0.8f) drifts2.Add((float)li.GetProperty("ScoreDrift").GetValue(intro));
                Assert.IsTrue(Holding(), "the title waits under the logos");
                yield return null;
            }
            if (Stage() != last) seen.Add(Stage());
            Debug.Log("[LogoIntroPlaysBeforeTheTitle] " + string.Join(" > ", seen));
            Assert.IsFalse(Playing(), "the logos end");
            CollectionAssert.AreEqual(new[] { "lead", "on", "logo 1", "change", "logo 2", "title" }, seen);
            Assert.AreEqual(2, (int)li.GetProperty("Started").GetValue(intro));
            CollectionAssert.Contains(played, "logo_illuminati", "the studio logo has its sound");
            CollectionAssert.Contains(played, "logo_lastlogin", "the game's logo has its sound");
            var lastScore = li.GetField("score", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(intro) as AudioSource;
            Assert.IsTrue(lastScore && lastScore.isPlaying && lastScore.clip.name == "logo_lastlogin", "its sound plays on under the held title");
            drifts.Sort();
            float median = drifts[drifts.Count / 2];
            Debug.Log($"[LogoIntroPlaysBeforeTheTitle] the logo's sound against its picture: offset {(float)li.GetProperty("ScoreOffset").GetValue(intro) * 1000f:0} ms taken out; after, median {median * 1000f:0} ms, {drifts[0] * 1000f:0} to {drifts[drifts.Count - 1] * 1000f:0}");
            Assert.That(Mathf.Abs(median), Is.LessThan(0.025f), "lined up on the picture (AudioSource.time is read in ~20 ms steps)");
            drifts2.Sort();
            float median2 = drifts2[drifts2.Count / 2];
            Debug.Log($"[LogoIntroPlaysBeforeTheTitle] the game logo's sound against its picture: median {median2 * 1000f:0} ms, {drifts2[0] * 1000f:0} to {drifts2[drifts2.Count - 1] * 1000f:0}");
            Assert.That(Mathf.Abs(median2), Is.LessThan(0.025f), "the game logo's sound lined up on its picture too");
            Assert.IsTrue((bool)li.GetProperty("TitleUp").GetValue(null), "the game's logo stays, as the title");
            var title = t.GetProperty("Instance").GetValue(null);
            bool Ready() => (bool)t.GetProperty("Ready").GetValue(title);
            Assert.IsFalse(Ready(), "START comes up under it first");
            yield return Until(Ready, 3f);
            Assert.IsTrue(Holding(), "START not pressed by the gaze that rested there through the logos");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_logo_title.png");
            yield return null;
            Assert.IsTrue((bool)li.GetProperty("TitleUp").GetValue(null), "the logo holds under START");
            var under = (Vector2)t.GetProperty("StartCentre").GetValue(title);
            Assert.That(under.y, Is.LessThan(Screen.height * 0.3f), "START sits under the logo (its foot ~0.37 of the height from the bottom)");
            // the gaze still on START: it starts the chapter, and the logo goes with the title
            gaze.SetValue(null, (Vector2?)under);
            yield return Until(() => !Holding(), 4f);
            Assert.IsFalse(Holding(), "START by the gaze begins the chapter");
            Assert.IsFalse((bool)li.GetProperty("TitleUp").GetValue(null), "the logo is gone with the title");
        }
        finally
        {
            gaze.SetValue(null, null);
            t.GetField("Skip").SetValue(null, true);
            li.GetField("Skip").SetValue(null, true);
        }
    }

    IEnumerator StartAndRoutes()
    {
        var t = Runtime("StartScreen");
        t.GetField("Skip").SetValue(null, false);
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(1f);
        bool Holding() => (bool)t.GetProperty("Holding").GetValue(null);
        var tour = Of("GuidedTour").Single();
        string Beat() => (string)tour.GetType().GetProperty("BeatName").GetValue(tour);
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        try
        {
            Assert.IsTrue(Holding(), "the title is up");
            Assert.AreNotEqual("Arrival", Beat(), "the chapter waits");
            var start = (Vector2)t.GetProperty("StartCentre").GetValue(t.GetProperty("Instance").GetValue(null));
            gaze.SetValue(null, (Vector2?)start);
            var title = t.GetProperty("Instance").GetValue(null);
            bool Routes() => (bool)t.GetProperty("ChoosingRoute").GetValue(title);
            yield return new WaitForSecondsRealtime(0.3f);   // (the dwell is 2/3 s since 2026-11-11)
            Assert.IsTrue(Holding() && !Routes(), "a glance isn't enough");
            yield return new WaitForSecondsRealtime(1f);
            yield return Until(Routes, 2f);
            Assert.IsTrue(Routes(), "resting on START brings up the two routes");
            Assert.IsTrue(Holding(), "the chapter still waits for a route");
            yield return new WaitForSecondsRealtime(3f);   // the gaze still where START was
            Assert.IsTrue(Holding(), "a gaze where START was picks neither route");
            var b = (Vector2)t.GetProperty("RouteBCentre").GetValue(title);
            var a = (Vector2)t.GetProperty("RouteACentre").GetValue(title);
            Assert.That(Vector2.Distance(a, start), Is.GreaterThan(60f), "ROUTE A stands clear of where START was");
            gaze.SetValue(null, (Vector2?)b);
            yield return Until(() => !Holding(), 3f);
            Assert.IsFalse(Holding(), "resting on ROUTE B starts the game");
            Assert.AreEqual("B", Runtime("GuidedTour").GetField("PresetRoute").GetValue(null), "set for Route B");
            yield return Until(() => Beat() == "Arrival" || Beat() == "Taxi door" || Beat() == "Step away", 2f);
            CollectionAssert.Contains(new[] { "Arrival", "Taxi door", "Step away" }, Beat(), "on the street");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The CRT size preview (user, 2026-11-13: "I want to see the problem myself first"): F8's
    /// "CRT size" shrinks the picture to the booth CRT's real 32 x 24 cm on this monitor, with the
    /// CRT's view and colour; back to Auto, the Game view is as it was.
    [UnityTest]
    public IEnumerator CrtSizePreviewShrinksThePicture()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return null;
        var dp = Runtime("DisplayProfile");
        var tg = Runtime("TobiiGaze");
        var choice = dp.GetNestedType("Choice");
        var choose = dp.GetMethod("Choose");
        Vector2Int px = default; Rect pic = default;
        try
        {
            choose.Invoke(null, new[] { System.Enum.Parse(choice, "CrtSize") });
            float end = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                px = (Vector2Int)dp.GetProperty("CrtSizePixels").GetValue(null);
                var args = new object[] { null, null };
                if ((bool)tg.GetMethod("PictureOnDesktop").Invoke(null, args)) pic = (Rect)args[0];
                if (px.x > 0 && Mathf.Abs(pic.width - px.x) <= Mathf.Max(2f, px.x * 0.005f)) break;
            }
            Debug.Log($"[CrtSize] {dp.GetProperty("CrtSizeNote").GetValue(null)}; the picture on the desktop {pic}; game {Screen.width}x{Screen.height}");
            Assert.That(px.x, Is.InRange(600, 2000), "the CRT's 32 cm in this monitor's pixels");
            Assert.AreEqual(4f / 3f, px.x / (float)px.y, 0.01f, "4:3");
            Assert.That(Mathf.Abs(pic.width - px.x), Is.LessThanOrEqualTo(Mathf.Max(2f, px.x * 0.005f)), "the picture on the screen is the CRT's size");
            Assert.AreEqual("Crt", dp.GetProperty("Current").GetValue(null).ToString(), "with the CRT's view and colour");
        }
        finally { choose.Invoke(null, new[] { System.Enum.Parse(choice, "Auto") }); }
        yield return null;
        yield return null;
    }

    static MonoBehaviour[] Of(string type) =>
        Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name == type).ToArray();

    /// Inventory.ViewSeconds(p): how long a picked-up item stays in the viewer before it goes back.
    static float Inventory_ViewSeconds(MonoBehaviour pickup) =>
        (float)pickup.GetType().Assembly.GetType("LastLogin.Inventory").GetMethod("ViewSeconds").Invoke(null, new object[] { pickup })
        + 0.42f;   // (+ the viewer's opening, OpenTime)

    [UnityTest]
    public IEnumerator HouseSceneRunsCleanly()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(2f);

        var player = GameObject.Find("Player");
        Assert.IsNotNull(player, "player missing");
        float y = player.transform.position.y;
        Assert.That(y, Is.InRange(-0.3f, 0.6f), $"player should stand on the front walk, is at y={y}");
        Assert.IsNotNull(Camera.main, "no main camera");

        var lights = Of("HouseLights").Single();
        lights.SendMessage("SetLights", false);
        yield return null;
        lights.SendMessage("SetDay", true);
        yield return null;
        lights.SendMessage("SetTorch", true);
        yield return new WaitForSeconds(0.5f);
        lights.SendMessage("SetDay", false);
        lights.SendMessage("SetLights", true);

        var doors = Of("Door");
        Assert.That(doors.Length, Is.EqualTo(10), "doors missing (9 in the house, and the fuse box's)");
        foreach (var d in doors) d.SendMessage("Toggle");
        yield return new WaitForSeconds(1.5f);
        foreach (var d in doors) d.SendMessage("Toggle");
        yield return new WaitForSeconds(1.5f);

        // Ren's note: pick up -> viewer -> Keep -> one item in the inventory, gone from the desk
        var note = Of("Pickup").Single(p => p.name == "Hint_StickyNote");
        var inv = Of("Inventory").Single();
        inv.SendMessage("PickUp", note);
        yield return null;
        Assert.IsFalse(note.gameObject.activeSelf, "the note should leave the monitor when picked up");
        inv.SendMessage("Primary");
        yield return null;
        var kept = inv.GetType().GetField("items").GetValue(inv) as System.Collections.ICollection;
        Assert.That(kept, Has.Count.EqualTo(1), "Keep should put the note in the inventory");
        inv.SendMessage("Review", note);
        yield return null;
        inv.SendMessage("Primary");
        Assert.That(kept, Has.Count.EqualTo(1), "reviewing must not add it twice");
        // PUT BACK from the inventory: out of the tray, back on the monitor
        inv.SendMessage("Review", note);
        yield return null;
        inv.SendMessage("PutBack");
        yield return null;
        Assert.That(kept, Has.Count.EqualTo(0), "put back should leave the inventory");
        Assert.IsTrue(note.gameObject.activeSelf, "put back should return the note to the monitor");
        // PUT BACK straight after picking up
        inv.SendMessage("PickUp", note);
        yield return null;
        inv.SendMessage("PutBack");
        yield return null;
        Assert.IsTrue(note.gameObject.activeSelf && kept.Count == 0, "put back after pick-up: on the monitor, not kept");

        Assert.IsNotNull(Of("RainFX").SingleOrDefault(), "rain missing");
        Assert.IsNotNull(Of("SimHUD").SingleOrDefault(), "HUD missing");
        Assert.That(Of("RoomZones").Single().GetType().GetField("zones").GetValue(Of("RoomZones").Single()) as System.Collections.ICollection, Has.Count.EqualTo(12));
        // still on the ground after everything
        Assert.That(player.transform.position.y, Is.InRange(-0.3f, 0.6f));
    }

    /// The room keys start the chapter in that room, every stage before it done, in a freshly
    /// loaded house: Ren's room at his clues (power on, his door open), the hall at the fuse box
    /// (dark, torch on), a room off the walk as free roam with the power on.
    [UnityTest]
    public IEnumerator RoomKeysPlayTheChapterUpToTheRoom()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        System.Type tourType = Of("GuidedTour").Single().GetType();
        IEnumerator Jump(string room)
        {
            var zones = Of("RoomZones").Single();
            var list = (System.Collections.IList)zones.GetType().GetField("zones").GetValue(zones);
            var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == room);
            tourType.GetMethod("JumpTo").Invoke(null, new[] { zone });
            yield return new WaitForSeconds(0.3f);   // the house reloads
        }
        object Get(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);

        yield return Jump("Ren's room");
        var tour = Of("GuidedTour").Single();
        var lights = Of("HouseLights").Single();
        Assert.IsTrue((bool)Get(tour, "Running"), "the walk goes on from Ren's room");
        Assert.AreEqual("Ren's room", Get(tour, "BeatName"));
        Assert.IsTrue((bool)Get(lights, "lightsOn"), "the fuse box was fixed on the way");
        Assert.IsTrue((bool)Get(Of("FuseBox").Single(), "Solved"));
        Assert.That((float)Get(Of("Door").Single(d => d.name == "Ren's door"), "open"), Is.GreaterThan(0.9f), "Ren's door was opened");
        Assert.That((float)Get(Of("Door").Single(d => d.name == "Front door"), "open"), Is.LessThan(0.01f), "the front door shut behind her");
        Assert.That(Vector3.Distance(GameObject.Find("Player").transform.position, new Vector3(-2.665f, 3.23f, -0.649f)), Is.LessThan(0.1f), "by Ren's desk");
        var photo = Of("FramedPhoto").Single();
        Assert.IsTrue((bool)Get(photo, "answered"), "the family photo was looked at");
        yield return Until(() => (bool)Get(tour, "AwaitingTask"), 5f);
        Assert.AreEqual("Ren's note", Get(tour, "BeatName"), "his note is the first task");

        yield return Jump("Front hall");
        tour = Of("GuidedTour").Single(); lights = Of("HouseLights").Single();
        Assert.AreEqual("Fuse box", Get(tour, "BeatName"));
        Assert.IsFalse((bool)Get(lights, "lightsOn"), "the hall is still dark");
        Assert.IsTrue((bool)Get(lights, "torch"), "her torch is on");
        Assert.IsFalse((bool)Get(Of("Door").Single(d => d.name == "Front door"), "locked"));

        yield return Jump("Den");
        tour = Of("GuidedTour").Single(); lights = Of("HouseLights").Single();
        Assert.IsFalse((bool)Get(tour, "Running"), "a room off the walk is free roam");
        Assert.IsTrue((bool)Get(lights, "lightsOn"));
        Assert.That(GameObject.Find("Player").transform.position.x, Is.GreaterThan(1.5f), "in the den");
    }

    /// The opening (instructions P2a, P2b): she stands on the sidewalk by the cab's open door; it
    /// shuts with its sound; she walks away from the kerb to the front walk while the cab pulls
    /// out; the walk carries on to the cutting.
    [UnityTest]
    public IEnumerator TaxiDoorShutsAndSheWalksAway()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.2f);
        var tour = Of("GuidedTour").Single();
        var taxi = Of("TaxiCab").Single();
        object Prop(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
        var door = (Transform)Prop(taxi, "door");
        Assert.IsNotNull(door, "the cab's door is its own part");
        Assert.IsNotNull(Prop(taxi, "doorClose"), "the door has its sound");
        Assert.IsTrue((bool)Prop(taxi, "DoorOpen"), "it stands open as the chapter opens");
        var driver = taxi.transform.Find("Driver");
        Assert.IsNotNull(driver, "someone at the wheel");
        var driverAt = driver.GetComponent<Renderer>().bounds.center;
        var player = GameObject.Find("Player").transform;
        Assert.That(player.position.z, Is.GreaterThan(13.4f), "on the sidewalk");
        var open = door.rotation;
        var cabAt = taxi.transform.position;
        yield return Until(() => (string)Prop(tour, "BeatName") == "Step away", 6f);
        Assert.IsFalse((bool)Prop(taxi, "DoorOpen"), "it has shut");
        Assert.That(Quaternion.Angle(open, door.rotation), Is.GreaterThan(50f), "the door really swung");
        var stand = new Vector3(0f, 0f, 12.6f);
        yield return Until(() => { var p = player.position; p.y = 0f; return Vector3.Distance(p, stand) < 0.1f; }, 14f);
        var at = player.position; at.y = 0f;
        Assert.That(Vector3.Distance(at, stand), Is.LessThan(0.1f), "she has walked to the front walk");
        Assert.That(taxi.transform.position.x, Is.GreaterThan(cabAt.x + 2f), "the cab has pulled out");
        Assert.That(driver.GetComponent<Renderer>().bounds.center.x - driverAt.x, Is.EqualTo(taxi.transform.position.x - cabAt.x).Within(0.05f), "the driver goes with it");
        yield return Until(() => (string)Prop(tour, "BeatName") == "Cutting", 8f);
        Assert.AreEqual("Cutting", Prop(tour, "BeatName"), "and she looks at the cutting");
    }

    /// The cutting folds itself away (P3b): the fold's two pieces show, not the flat picture, and
    /// right after it the house -- no look at the swing or up at the sky (user), then the path.
    [UnityTest]
    public IEnumerator CuttingFoldsAwayThenTheHouse()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tour = Of("GuidedTour").Single();
        object Prop(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
        Time.timeScale = 4f;
        try
        {
            yield return Until(() => (string)Prop(tour, "BeatName") == "Fold", 30f);
            Assert.AreEqual("Fold", Prop(tour, "BeatName"));
            yield return null;
            var inv = Of("Inventory").Single();
            var picture = inv.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Single(r => r.name == "Held picture");
            var turning = inv.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Single(r => r.name == "Turns over");
            Assert.IsFalse(picture.gameObject.activeInHierarchy, "the flat cutting is gone");
            Assert.IsTrue(turning.gameObject.activeInHierarchy, "it is folding");
            // user: "dont look at swing and sky" -- the house comes straight after, then the path
            var seen = new System.Collections.Generic.List<string>();
            float end = Time.unscaledTime + 20f;
            while ((string)Prop(tour, "BeatName") != "Front path" && Time.unscaledTime < end)
            {
                var b = (string)Prop(tour, "BeatName");
                if (seen.Count == 0 || seen[seen.Count - 1] != b) seen.Add(b);
                yield return null;
            }
            Assert.AreEqual("Front path", Prop(tour, "BeatName"), "on to the front path");
            CollectionAssert.DoesNotContain(seen, "Swing", "no look at the swing");
            CollectionAssert.DoesNotContain(seen, "Sky", "no look up at the sky");
            CollectionAssert.Contains(seen, "The house", "the house right after the cutting");
            Assert.IsFalse(turning.gameObject.activeInHierarchy, "the paper has left the frame");
        }
        finally { Time.timeScale = 1f; }
    }

    /// The player's pause (P6c): the key freezes time and sound under a menu; resting the gaze on
    /// RESUME for its dwell brings it all back. No HUD (P6b): the tray isn't up until an item goes in.
    [UnityTest]
    public IEnumerator PauseMenuFreezesAndResumesWithTheGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var menu = Of("PauseMenu").Single();
        var t = menu.GetType();
        var pc = Of("PlayerController").Single();
        var gaze = pc.GetType().GetField("GazeOverride");
        bool IsOpen() => (bool)t.GetProperty("IsOpen").GetValue(null);
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height * 0.1f));
            t.GetMethod("Show").Invoke(menu, null);
            yield return null;
            Assert.IsTrue(IsOpen());
            Assert.AreEqual(0f, Time.timeScale, "time stops");
            Assert.IsTrue(AudioListener.pause, "sound stops");
            var tour = Of("GuidedTour").Single();
            yield return new WaitForSecondsRealtime(0.5f);
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetProperty("ResumeCentre").GetValue(menu));
            yield return new WaitForSecondsRealtime(0.3f);   // (the dwell is 2/3 s since 2026-11-11)
            Assert.IsTrue(IsOpen(), "not yet: a glance doesn't resume");
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(IsOpen(), "a rest on RESUME does");
            Assert.AreEqual(1f, Time.timeScale, "time runs");
            Assert.IsFalse(AudioListener.pause, "sound runs");
            var coords = Of("StageCoords").Single();
            Assert.IsFalse((bool)coords.GetType().GetField("show").GetValue(coords), "no coordinates panel: no HUD");
        }
        finally { gaze.SetValue(null, null); if (IsOpen()) t.GetMethod("Resume").Invoke(menu, null); }
    }

    /// Settings' volume by the gaze (user, 2026-11-15): QUIETER takes a tenth off, the listener follows
    /// at once, LOUDER puts it back; the level is remembered (GameVolume, PlayerPrefs).
    [UnityTest]
    public IEnumerator SettingsVolumeByGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var menu = Of("PauseMenu").Single();
        var t = menu.GetType();
        var gv = Runtime("GameVolume").GetProperty("Master");
        var pc = Of("PlayerController").Single();
        var gaze = pc.GetType().GetField("GazeOverride");
        float was = (float)gv.GetValue(null);
        try
        {
            gv.SetValue(null, 0.8f);
            Assert.That(AudioListener.volume, Is.EqualTo(0.8f).Within(0.001f), "the listener takes the volume");
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height * 0.1f));
            t.GetMethod("Show").Invoke(menu, null);
            yield return null;
            t.GetMethod("Fire", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(menu, new object[] { 1 });   // SETTINGS
            Assert.IsTrue((bool)t.GetProperty("OnSettings").GetValue(menu), "on the settings page");
            yield return new WaitForSecondsRealtime(0.3f);
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetMethod("VolumeButtonCentre").Invoke(menu, new object[] { false }));
            yield return new WaitForSecondsRealtime(0.9f);   // one dwell (2/3 s)
            Assert.That((float)gv.GetValue(null), Is.EqualTo(0.7f).Within(0.001f), "QUIETER: a tenth down");
            Assert.That(AudioListener.volume, Is.EqualTo(0.7f).Within(0.001f), "and the sound with it");
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height * 0.95f));
            yield return new WaitForSecondsRealtime(0.4f);
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetMethod("VolumeButtonCentre").Invoke(menu, new object[] { true }));
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That((float)gv.GetValue(null), Is.EqualTo(0.8f).Within(0.001f), "LOUDER: back up");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_settings_volume.png");
            yield return null;
        }
        finally { gaze.SetValue(null, null); if ((bool)t.GetProperty("IsOpen").GetValue(null)) t.GetMethod("Resume").Invoke(menu, null); gv.SetValue(null, was); }
    }

    /// SHORTCUTS (user, 2026-12-03): a gaze rest on it opens the page of keys. The developer's: the
    /// guest's keys, the chapters 1-7, Backspace, the developer's and the eye tracker's, and no key
    /// for two things ("one key leads to only one action"). A guest's: the four, nothing else. BACK
    /// returns to the menu, which stays open; the gaze still where SHORTCUTS is doesn't open it again
    /// until it has left (the re-arm), then it does.
    [UnityTest]
    public IEnumerator PauseMenuShowsTheShortcuts()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var menu = Of("PauseMenu").Single();
        var t = menu.GetType();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        bool OnShortcuts() => (bool)t.GetProperty("OnShortcuts").GetValue(menu);
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height * 0.95f));
            t.GetMethod("Show").Invoke(menu, null);
            yield return null;
            Assert.IsTrue((bool)t.GetProperty("ShortcutsShown").GetValue(menu), "the developer sees SHORTCUTS");
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetProperty("ShortcutsCentre").GetValue(menu));
            yield return new WaitForSecondsRealtime(0.9f);   // one dwell (2/3 s)
            Assert.IsTrue(OnShortcuts(), "SHORTCUTS by the gaze");
            var cols = (string[])t.GetMethod("ShortcutColumns").Invoke(null, new object[] { true, true });
            Assert.AreEqual(2, cols.Length, "the developer's page: two columns");
            foreach (var s in new[] { "Enter", "Esc", "Backspace", "Street", "The credits", "Ctrl+P" }) StringAssert.Contains(s, cols[0]);
            foreach (var s in new[] { "DEVELOPER", "Right arrow", "Tab", "F3", "F10", "F12" }) StringAssert.Contains(s, cols[1]);
            foreach (var gone in new[] { "Esc / P", "REN'S ROOM", "Shift+", "G</color>", "E</color>", "H / F1", "L</color>" })
                StringAssert.DoesNotContain(gone, cols[0] + cols[1], "dropped: " + gone);
            // one key, one action: no key named twice
            var keys = System.Text.RegularExpressions.Regex.Matches(cols[0] + cols[1], "<color=#E8B27A>(.*?)</color>")
                .Cast<System.Text.RegularExpressions.Match>().SelectMany(m => m.Groups[1].Value.Split(new[] { " / " }, System.StringSplitOptions.None)).ToList();
            var twice = keys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(twice, "a key for two things: " + string.Join(", ", twice));
            var guest = (string[])t.GetMethod("ShortcutColumns").Invoke(null, new object[] { false, false });
            Assert.AreEqual(1, guest.Length, "a guest's page: one column");
            foreach (var s in new[] { "Move the mouse", "F</color>", "Enter", "Esc" }) StringAssert.Contains(s, guest[0]);
            foreach (var s in new[] { "DEVELOPER", "EDITOR", "CHAPTERS", "Backspace" }) StringAssert.DoesNotContain(s, guest[0]);
            System.IO.Directory.CreateDirectory("Snapshots");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_pause_shortcuts.png");
            yield return null;
            t.GetMethod("Fire", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(menu, new object[] { 9 });   // BACK
            Assert.IsFalse(OnShortcuts(), "BACK leaves the page");
            Assert.IsTrue((bool)t.GetProperty("IsOpen").GetValue(null), "the menu stays open");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsFalse(OnShortcuts(), "the gaze left on SHORTCUTS as the menu came back: not pressed again");
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height * 0.95f));
            yield return new WaitForSecondsRealtime(0.4f);
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetProperty("ShortcutsCentre").GetValue(menu));
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.IsTrue(OnShortcuts(), "away and back: it counts again");
        }
        finally { gaze.SetValue(null, null); if ((bool)t.GetProperty("IsOpen").GetValue(null)) t.GetMethod("Resume").Invoke(menu, null); }
    }

    /// The pause menu's ABOUT (user, 2026-12-03): the project's page (the user's words), BACK to the
    /// menu; the menu's six buttons a step apart, RESTART's and EXIT's among them; a guest (Play as
    /// Guest, DevPause.Guest) with no eye tracker still sees SHORTCUTS, and only the guest's keys.
    [UnityTest]
    public IEnumerator PauseMenuAboutAndTheGuest()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var menu = Of("PauseMenu").Single();
        var t = menu.GetType();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        var guest = Runtime("DevPause").GetField("Guest");
        var priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Vector2 Centre(string field) { var b = t.GetField(field, priv).GetValue(menu); return (Vector2)b.GetType().GetProperty("Centre").GetValue(b); }
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height * 0.95f));
            t.GetMethod("Show").Invoke(menu, null);
            yield return null;
            System.IO.Directory.CreateDirectory("Snapshots");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_pause_menu.png");
            yield return null;
            var ys = new[] { "resume", "settings", "shortcuts", "aboutButton", "quit", "exit" }.Select(f => Centre(f).y).ToArray();
            for (int i = 1; i < ys.Length; i++)
                Assert.That(ys[i - 1] - ys[i], Is.GreaterThan(88f * Mathf.Sqrt(1.2f) * Screen.height / 1080f), "hit areas apart, top down: " + i);
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetProperty("AboutCentre").GetValue(menu));
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.IsTrue((bool)t.GetProperty("OnAbout").GetValue(menu), "ABOUT by the gaze");
            var body = Runtime("AboutPage").GetMethod("Body").Invoke(null, new object[] { true }) as string;
            foreach (var s in new[] { "In July 1992", "nothing but your eyes", "Aakash Singh", "Duwarakeswar D S", "Protyay Mukhopadhyay", "Maheedhar Sai K",
                                      "DES638 Human-Machine Interaction", "Dr. Gowdham Prabhakar", "HIVE Lab", "HMI Horizon '26", "14th November 2026", "mouse pointer" })
                StringAssert.Contains(s, body);
            System.IO.Directory.CreateDirectory("Snapshots");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_pause_about.png");
            yield return null;
            t.GetMethod("Fire", priv).Invoke(menu, new object[] { 11 });   // BACK
            Assert.IsTrue((bool)t.GetProperty("OnMain").GetValue(menu), "BACK: the menu");
            t.GetMethod("Resume").Invoke(menu, null);
            // a guest with the mouse
            guest.SetValue(null, true);
            Assert.IsFalse((bool)Runtime("DevPause").GetProperty("Allowed").GetValue(null), "a guest isn't the developer");
            t.GetMethod("Show").Invoke(menu, null);
            yield return null;
            Assert.IsTrue((bool)t.GetProperty("ShortcutsShown").GetValue(menu), "a mouse guest sees SHORTCUTS");
            t.GetMethod("Fire", priv).Invoke(menu, new object[] { 8 });
            var left = (UnityEngine.UI.Text)t.GetField("shortcutsLeft", priv).GetValue(menu);
            StringAssert.Contains("Move the mouse", left.text);
            StringAssert.DoesNotContain("DEVELOPER", left.text + ((UnityEngine.UI.Text)t.GetField("shortcutsRight", priv).GetValue(menu)).text);
            ScreenCapture.CaptureScreenshot("Snapshots/ui_pause_shortcuts_guest.png");
            yield return null;
        }
        finally
        {
            guest.SetValue(null, false);
            gaze.SetValue(null, null);
            if ((bool)t.GetProperty("IsOpen").GetValue(null)) t.GetMethod("Resume").Invoke(menu, null);
        }
    }

    /// The developer's Backspace (user, 2026-12-03; GuidedTour.Back): back to the start of the
    /// chapter she's in; again within 3 s, the chapter before -- Ren's door's is the hall on Route A,
    /// the basement on Route B.
    [UnityTest]
    public IEnumerator BackspaceGoesBackByChapter()
    {
        var tourType = Runtime("GuidedTour");
        var cp = tourType.GetNestedType("Checkpoint");
        object Cp(string n) => System.Enum.Parse(cp, n);
        var before = tourType.GetMethod("Before");
        Assert.AreEqual(Cp("Hall"), before.Invoke(null, new[] { Cp("Landing"), "A" }));
        Assert.AreEqual(Cp("Basement"), before.Invoke(null, new[] { Cp("Landing"), "B" }));
        Assert.AreEqual(Cp("Computer"), before.Invoke(null, new[] { Cp("Laptop"), null }));
        Assert.AreEqual(Cp("Street"), before.Invoke(null, new[] { Cp("Street"), null }));
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        tourType.GetMethod("JumpToScene").Invoke(null, new[] { Cp("Landing") });
        yield return null;
        yield return new WaitForSeconds(1f);
        object Chapter() => tourType.GetProperty("Chapter").GetValue(Of("GuidedTour").Single());
        Assert.AreEqual(Cp("Landing"), Chapter(), "the jump: Ren's door");
        tourType.GetMethod("Back").Invoke(Of("GuidedTour").Single(), null);
        yield return null;
        yield return new WaitForSecondsRealtime(0.8f);
        Assert.AreEqual(Cp("Landing"), Chapter(), "Backspace: the start of the chapter she's in");
        tourType.GetMethod("Back").Invoke(Of("GuidedTour").Single(), null);
        yield return null;
        yield return new WaitForSecondsRealtime(0.8f);
        Assert.AreEqual(Cp("Hall"), Chapter(), "again within 3 s: the chapter before (Route A: the hall)");
    }

    /// ABOUT on the title (user, 2026-12-03): under START; a rest on it opens the project's page over
    /// the title (the chapter still waiting), BACK closes it; START still begins the chapter.
    [UnityTest]
    public IEnumerator TitleAboutAndBack()
    {
        var t = Runtime("StartScreen");
        t.GetField("Skip").SetValue(null, false);
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(1f);
        bool Holding() => (bool)t.GetProperty("Holding").GetValue(null);
        var title = t.GetProperty("Instance").GetValue(null);
        bool About() => (bool)t.GetProperty("AboutShowing").GetValue(title);
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        try
        {
            Assert.IsTrue(Holding(), "the title is up");
            var start = (Vector2)t.GetProperty("StartCentre").GetValue(title);
            var aboutAt = (Vector2)t.GetProperty("AboutCentre").GetValue(title);
            Assert.That(start.y - aboutAt.y, Is.GreaterThan(0f), "ABOUT under START");
            System.IO.Directory.CreateDirectory("Snapshots");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_title_start_about.png");
            yield return null;
            gaze.SetValue(null, (Vector2?)aboutAt);
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.IsTrue(About(), "ABOUT by the gaze");
            Assert.IsTrue(Holding(), "the chapter still waits");
            System.IO.Directory.CreateDirectory("Snapshots");
            ScreenCapture.CaptureScreenshot("Snapshots/ui_title_about.png");
            yield return null;
            gaze.SetValue(null, (Vector2?)(Vector2)t.GetProperty("AboutBackCentre").GetValue(title));
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.IsFalse(About(), "BACK: the title");
            Assert.IsTrue(Holding(), "still the title");
            gaze.SetValue(null, (Vector2?)start);
            yield return new WaitForSecondsRealtime(1.2f);
            gaze.SetValue(null, null);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(Holding(), "START begins the chapter");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// RESTART (it was QUIT) by the gaze: the house reloads to the title, time running, no route.
    [UnityTest]
    public IEnumerator PauseMenuRestartsTheVisit()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var menu = Of("PauseMenu").Single();
        var t = menu.GetType();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        var oldTour = Of("GuidedTour").Single();
        try
        {
            t.GetMethod("Show").Invoke(menu, null);
            yield return null;
            var restart = menu.GetType().GetField("quit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(menu);
            var centre = (Vector2)restart.GetType().GetProperty("Centre").GetValue(restart);
            gaze.SetValue(null, (Vector2?)centre);
            yield return new WaitForSecondsRealtime(1.2f);
            gaze.SetValue(null, null);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(oldTour == null, "the house was reloaded");
            Assert.AreEqual(1f, Time.timeScale, "time runs");
            Assert.IsFalse((bool)t.GetProperty("IsOpen").GetValue(null), "the menu is gone");
            Assert.IsTrue((bool)Runtime("StartScreen").GetProperty("Holding").GetValue(null), "back on the title");
        }
        finally { gaze.SetValue(null, null); Runtime("StartScreen").GetField("Skip").SetValue(null, true); }
    }

    /// Chiro's answer about the laptop comes after Ren's long question (user, 2026-11-14: the first
    /// reply scrolled off the top, its SAY pad hanging off the screen; then "no option A and B --
    /// just an action button"): her one line is on the screen whole, with its one pad.
    /// -> Snapshots/ui_reply_pads_laptop.png
    [UnityTest]
    public IEnumerator BothRepliesShowAfterALongQuestion()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var term = Of("Terminal").Single(t => t.GetType().Name == "Terminal");
        var t = term.GetType();
        var talk = (System.Array)t.GetField("Talk").GetValue(null);
        string Text(int i) { var l = talk.GetValue(i); return (string)l.GetType().GetField("Item2").GetValue(l); }
        string Who(int i) { var l = talk.GetValue(i); return (bool)l.GetType().GetField("Item1").GetValue(l) ? "REN: " : "CHIRO: "; }
        // the talk up to Ren's question, typed quickly, as it stands on the screen
        for (int i = 0; i <= 12; i++)
            if (Text(i).Length > 0)   // (empty slots: lines merged into the one before)
                yield return term.StartCoroutine((IEnumerator)t.GetMethod("Type").Invoke(term, new object[] { Who(i), Text(i), 400f, false, 1f, 0f }));
        Assert.IsNull(t.GetMethod("Alternative").Invoke(null, new object[] { 13 }), "line 13 offers no choice");
        Assert.IsTrue((bool)t.GetMethod("OneButton").Invoke(null, new object[] { 13 }), "line 13 is one button");
        t.GetMethod("OfferReplies").Invoke(term, new object[] { new[] { Text(13) } });
        yield return null;
        string screen = (string)t.GetProperty("Text").GetValue(term);
        Debug.Log("[BothRepliesShowAfterALongQuestion]\n" + screen);
        StringAssert.Contains("Yeah, I know", screen, "her line is on the screen");
        var rows = (IList)t.GetField("replyRows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(term);
        Assert.AreEqual(1, rows.Count, "one pad");
        foreach (var r in rows) Assert.That((int)r.GetType().GetField("Item1").GetValue(r), Is.GreaterThanOrEqualTo(0), "each reply's first row is on the screen");
        var tex = t.GetField("tex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(term) as Texture2D;
        yield return null;
        if (tex) System.IO.File.WriteAllBytes("Snapshots/ui_reply_pads_laptop.png", tex.EncodeToPNG());
    }

    /// The sound (user, 2026-11-14: the original build's sound pack, cue for cue; Sfx, SfxScene,
    /// Resources/SfxPack): every cue has its clip, and the library clips still in use theirs; the
    /// rain is the pack's beds (RainFX plays none of its own) and the score runs; the way in plays
    /// the cab driving off, the cutting opening and folding, her steps outside (soft) and in the hall
    /// (wood), the front door, its creak and latch as she eases it shut, the torch's click -- in
    /// that order of the walk -- and no task chime before the first milestone (the power).
    [UnityTest]
    public IEnumerator SoundEffectsPlayOnTheirMoments()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var sfx = Runtime("Sfx");
        var level = (System.Collections.IDictionary)sfx.GetField("Level").GetValue(null);
        foreach (string id in level.Keys)
        {
            bool one = sfx.GetMethod("Clip").Invoke(null, new object[] { id }) as AudioClip;
            bool set = !one && ((AudioClip[])sfx.GetMethod("Set").Invoke(null, new object[] { id })).Length > 1;
            Assert.IsTrue(one || set, $"'{id}' has its clip (or a set of them)");
        }
        foreach (string id in (string[])sfx.GetField("Ids").GetValue(null))
            Assert.IsTrue((bool)sfx.GetMethod("Has").Invoke(null, new object[] { id }), $"the pack's '{id}' has its clip");
        Assert.AreEqual(4, ((AudioClip[])sfx.GetMethod("Cues").Invoke(null, new object[] { "crt_glitch" })).Length, "a cue's variants are one cue");
        Assert.IsNull(Of("RainFX").Single().GetComponent<AudioSource>(), "the rain is the pack's beds, not RainFX's loop");
        Assert.AreEqual(1, Of("SfxScene").Length, "the house's sound is running");
        yield return new WaitForSeconds(0.5f);
        string Loops() => (string)sfx.GetMethod("DescribeLoops").Invoke(null, null);
        StringAssert.Contains("amb_rain_out", Loops(), "the rain outside");

        var played = (System.Collections.Generic.List<string>)sfx.GetField("Played").GetValue(null);
        played.Clear();
        var tour = Of("GuidedTour").Single();
        var pc = Of("PlayerController").Single();
        object Prop(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
        Time.timeScale = 4f;
        try
        {
            float end = Time.unscaledTime + 60f;
            while (!((bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Fuse box") && Time.unscaledTime < end)
            {
                if ((bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Front door") yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("Fuse box", Prop(tour, "BeatName"));
            Debug.Log("[SoundEffectsPlayOnTheirMoments] " + string.Join(" ", played));
            Debug.Log("[SoundEffectsPlayOnTheirMoments] loops: " + Loops());
            int At(string id) { int i = played.IndexOf(id); Assert.That(i, Is.GreaterThanOrEqualTo(0), $"'{id}' played"); return i; }
            Assert.That(At("car_away"), Is.LessThan(At("paper_unfold")), "the cab drives off, then the cutting comes out");
            Assert.That(At("paper_unfold"), Is.LessThan(At("paper_fold")));
            Assert.That(At("step_soft"), Is.LessThan(At("door_front_open")), "steps up the front path, then the door");
            Assert.That(At("door_front_open"), Is.LessThan(At("torch_click")), "the torch clicks on in the hall");
            Assert.That(At("door_creak_close"), Is.LessThan(At("door_latch")), "she eases the front door shut: its hinges, then the latch");
            Assert.AreEqual(1, played.Count(id => id == "door_latch"), "it latches once, crossing shut (not as the easing creeps to 0)");
            Assert.That(played, Has.No.Member("chime_done"), "no chime before the first milestone");
            var steps = pc.GetComponent("Footsteps");
            string floor = (string)steps.GetType().GetProperty("LastFloor").GetValue(steps);
            Assert.That(played.LastIndexOf("step_wood"), Is.GreaterThan(At("door_front_open")), $"her steps on the hall's floor (last on '{floor}')");
            StringAssert.StartsWith("int_oak", floor, "the hall's floor is oak");
            Assert.That((int)steps.GetType().GetProperty("Steps").GetValue(steps), Is.GreaterThan(10), "a step a stride");
            StringAssert.Contains("amb_rain_in", Loops(), "inside: the rain through the walls");
            var scene = Of("SfxScene").Single();
            Assert.AreEqual("Uneasy", Prop(scene, "Current").ToString(), "the dark hall's music");
        }
        finally { Time.timeScale = 1f; }
    }

    /// The voice pipeline (P7a): a line with a clip plays and takes the clip's length, its subtitle
    /// up that long; one with none is silent, says so once, and still takes a sensible time.
    [UnityTest]
    public IEnumerator VoiceLinesPlayOrFallBackToSilence()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var voice = Of("Voice").Single();
        var t = voice.GetType();
        var say = t.GetMethods().Single(m => m.Name == "Say" && m.GetParameters().Length == 5);
        var args = new object[] { "talk_00", "CHIRO", "Ren?", true, false };
        float seconds = (float)say.Invoke(null, args);
        Assert.IsTrue((bool)args[4], "every dialogue line has its (placeholder) clip");
        var clip = (AudioClip)t.GetMethod("Clip").Invoke(null, new object[] { "talk_00" });
        Assert.AreEqual(clip.length, seconds, 0.01f);
        Assert.AreEqual("CHIRO: Ren?", t.GetProperty("Subtitle").GetValue(null));
        // every line has its clip but those rewritten on 2026-11-14 (their old clips said the old words: moved
        // to SourceArt/voice_outdated -- silent until recorded)
        var unrecorded = new[] { 1, 2, 4, 6, 8, 9, 12 };   // (2 and 9: empty slots, merged into the line before)
        for (int i = 0; i < 14; i++)
            if (System.Array.IndexOf(unrecorded, i) < 0) Assert.IsNotNull(t.GetMethod("Clip").Invoke(null, new object[] { $"talk_{i:00}" }), $"talk_{i:00} has a clip");

        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no clip for no_such_line"));
        args = new object[] { "no_such_line", "", "Silent.", false, true };
        seconds = (float)say.Invoke(null, args);
        Assert.IsFalse((bool)args[4], "missing: silent");
        Assert.That(seconds, Is.GreaterThan(0.5f));
        yield return null;
    }

    /// The framed photo (P9): it rises from the table on an eased tween; put back, it's carried
    /// down on screen, and only then is it on the table again.
    [UnityTest]
    public IEnumerator FramedPhotoIsCarriedBackOnScreen()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var photo = Of("Pickup").Single(p => p.name == "Clue_FamilyPhoto");
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        bool Open() => (bool)it.GetProperty("Open").GetValue(null);
        var pc = Of("PlayerController").Single();
        pc.GetType().GetMethod("Teleport").Invoke(pc, new object[] { new Vector3(0.45f, 0.645f, 2.6f), 139.6f, -17.8f });
        yield return new WaitForSeconds(0.3f);
        var at = Camera.main.WorldToScreenPoint(photo.GetComponent<Collider>().bounds.center);
        inv.SendMessage("PickUp", photo);
        var view = it.GetProperty("Photo").GetValue(inv);
        var root = inv.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Photo");
        var frame = inv.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Photo picture");
        Vector2 On() => RectTransformUtility.WorldToScreenPoint(null, frame.TransformPoint(frame.rect.center));
        yield return null;
        Assert.That(root.localScale.x, Is.LessThan(0.6f), "it starts small, where it lay");
        Assert.That(Vector2.Distance(On(), at), Is.LessThan(Screen.height * 0.2f), "at the table");
        yield return new WaitForSecondsRealtime(0.9f);
        Assert.AreEqual(1f, root.localScale.x, 0.01f, "up in her hands");
        view.GetType().GetMethod("SolveAll").Invoke(view, null);
        yield return Until(() => root.localScale.x < 0.9f, 4f);
        Assert.IsTrue(Open(), "still on screen as it goes back");
        Assert.IsFalse(photo.gameObject.activeSelf, "not on the table yet");
        float s0 = root.localScale.x;
        yield return Until(() => !Open(), 2f);
        Assert.IsTrue(photo.gameObject.activeSelf, "and it's there");
        Assert.That(s0, Is.LessThan(1f));
    }

    /// The one flicker (P11, P14): the fixtures of the named zone dip and come back to full; the
    /// others don't move. And at the top of the stairs she turns to Ren's door (P12a), its placard
    /// on it, the door's sheen hers to see (P12b, P13).
    [UnityTest]
    public IEnumerator FlickerStaysInItsZoneAndLandingFacesRensDoor()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var lights = Of("HouseLights").Single();
        lights.GetType().GetMethod("SetLights").Invoke(lights, new object[] { true });
        Light Named(string n) => GameObject.Find(n).GetComponentInChildren<Light>();
        var ren = Named("Ren's room light"); var den = Named("Den light");
        float renFull = ren.intensity, denFull = den.intensity, lowest = renFull, denLowest = denFull;
        lights.GetType().GetMethod("Flicker").Invoke(lights, new object[] { new[] { "Ren's room" }, 2f, 0.8f, 0.6f });
        for (float t = 0f; t < 1.9f; t += Time.deltaTime)
        {
            lowest = Mathf.Min(lowest, ren.intensity);
            denLowest = Mathf.Min(denLowest, den.intensity);
            yield return null;
        }
        Assert.That(lowest, Is.LessThan(renFull * 0.75f), "his room's light dips");
        Assert.AreEqual(denFull, denLowest, 0.001f, "the den's doesn't");
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(renFull, ren.intensity, 0.001f, "and it's back at full");

        var zones = Of("RoomZones").Single();
        var list = (System.Collections.IList)zones.GetType().GetField("zones").GetValue(zones);
        var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == "Landing");
        Of("GuidedTour").Single().GetType().GetMethod("JumpTo").Invoke(null, new[] { zone });
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        yield return Until(() => (bool)tour.GetType().GetProperty("AwaitingTask").GetValue(tour), 5f);
        var door = Of("Door").Single(d => d.name == "Ren's door");
        var cam = Camera.main.transform;
        var toDoor = door.GetComponentInChildren<Renderer>().bounds.center - cam.position;
        toDoor.y = 0f;
        var fwd = cam.forward; fwd.y = 0f;
        Assert.That(Vector3.Angle(fwd, toDoor), Is.LessThan(20f), "she faces his door");
        Assert.AreEqual(door, Of("Sheen").First().GetType().GetField("Only").GetValue(null), "and it's the thing that shines");
        Assert.IsNotNull(door.transform.Find("Ren's door placard"), "his name on it");
        Assert.IsNotNull(door.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Sheen"), "with a sheen to show");
    }

    /// Ren's door by its handle (user, 2026-11-14): a look at the handle -- even a little past the
    /// leaf's edge, on the frame, where the tracker's error puts it -- opens his door; a look at the
    /// wall well beside it doesn't.
    [UnityTest]
    public IEnumerator RensDoorOpensByItsHandle()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var zones = Of("RoomZones").Single();
        var list = (System.Collections.IList)zones.GetType().GetField("zones").GetValue(zones);
        var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == "Landing");
        Of("GuidedTour").Single().GetType().GetMethod("JumpTo").Invoke(null, new[] { zone });
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        yield return Until(() => (bool)tour.GetType().GetProperty("AwaitingTask").GetValue(tour), 5f);
        var door = Of("Door").Single(d => d.name == "Ren's door");
        var dt = door.GetType();
        Assert.That((float)dt.GetField("handleRadius").GetValue(door), Is.GreaterThan(0.1f), "his handle reaches past the leaf");
        var handle = (Vector3)dt.GetProperty("HandlePoint").GetValue(door);
        var pc = Of("PlayerController").Single();
        var gaze = pc.GetType().GetField("GazeOverride");
        var cam = Camera.main;
        var along = handle - door.transform.position; along.y = 0f; along.Normalize();   // hinge -> latch edge
        try
        {
            gaze.SetValue(null, (Vector2?)(Vector2)cam.WorldToScreenPoint(handle + along * 0.35f));
            yield return new WaitForSeconds(2.6f);
            Assert.That((float)dt.GetField("target").GetValue(door), Is.LessThan(0.5f), "a look at the wall beside it opens nothing");
            gaze.SetValue(null, (Vector2?)(Vector2)cam.WorldToScreenPoint(handle + along * 0.1f));   // past the leaf's edge, at the handle
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(door, pc.GetType().GetProperty("Hovered").GetValue(pc), "a look at the handle is a look at the door");
            yield return new WaitForSeconds(2.0f);
            Assert.That((float)dt.GetField("target").GetValue(door), Is.GreaterThan(0.5f), "and it opens his door");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The accents (P16, P18a) and the objective (P20): in Ren's room the note has its ring and lamp
    /// while it's the task, the book then takes over; the drawing's line says where to look.
    [UnityTest]
    public IEnumerator AccentFollowsTheTaskAndTheDrawingLineReads()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var zones = Of("RoomZones").Single();
        var list = (System.Collections.IList)zones.GetType().GetField("zones").GetValue(zones);
        var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == "Ren's room");
        Of("GuidedTour").Single().GetType().GetMethod("JumpTo").Invoke(null, new[] { zone });
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        object Prop(string n) => tour.GetType().GetProperty(n).GetValue(tour);
        MonoBehaviour AccentOf(string item) => Of("Pickup").Single(p => p.name == item).GetComponentsInChildren<MonoBehaviour>(true).Single(m => m.GetType().Name == "Accent");
        float Level(MonoBehaviour a) => (float)a.GetType().GetProperty("Level").GetValue(a);
        var note = AccentOf("Hint_StickyNote");
        var book = AccentOf("Item_CreamBook");
        yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Ren's note", 6f);
        yield return new WaitForSeconds(0.8f);
        Assert.That(Level(note), Is.GreaterThan(0.9f), "the note's ring is up");
        Assert.AreEqual(0f, Level(book), 0.001f, "the book's isn't");
        yield return DoTask(tour);
        yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "The book", 6f);
        yield return new WaitForSeconds(0.8f);
        Assert.That(Level(book), Is.GreaterThan(0.9f), "now the book's");
        yield return DoTask(tour);
        yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Headset", 6f);
        yield return DoTask(tour);
        yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Drawing", 8f);
        var line = (string)tour.GetType().GetField("prompt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(tour);
        Assert.AreEqual("Find the drawing on the notice board", line);
    }

    /// The bag (P25) and the sit-down (P21; user 2026-11-12/14): she has it from the first shot and the
    /// cutting comes out of it; in Ren's room, the bag in her left hand, she sets it down on the floor
    /// at her left first, looking at it as she does (user, 2026-11-14: kept aside before she sits), then
    /// draws the chair back and round, turns from the desk, comes down to the seated height and swivels
    /// in -- the look locked meanwhile.
    [UnityTest]
    public IEnumerator BagFromTheStreetAndSittingDown()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return null;
        var bag = Of("ChiroBag").Single();
        var tour = Of("GuidedTour").Single();
        object Prop(string n) => tour.GetType().GetProperty(n).GetValue(tour);
        var player = GameObject.Find("Player").transform;
        Assert.IsTrue(bag.gameObject.activeInHierarchy, "she has her bag from the first shot");
        Assert.That(Vector3.Distance(bag.transform.position, player.position), Is.LessThan(1f), "on her");
        Assert.IsFalse(bag.GetComponent<Collider>().enabled, "with no box to walk into");
        Time.timeScale = 4f;
        try
        {
            yield return Until(() => (string)Prop("BeatName") == "Bag on the street", 30f);
            var cam0 = Camera.main;
            yield return Until(() => (string)Prop("BeatName") == "Cutting", 8f);
            var vp = cam0.WorldToViewportPoint(bag.GetComponent<Renderer>().bounds.center);
            Assert.That(vp.z, Is.GreaterThan(0f), "the bag's in front of her as the cutting comes out");
            Assert.That(vp.x, Is.InRange(0f, 1f), "in view");
            Assert.That(vp.y, Is.LessThan(0.6f), "low in the frame");
        }
        finally { Time.timeScale = 1f; }

        var zones = Of("RoomZones").Single();
        var list = (System.Collections.IList)zones.GetType().GetField("zones").GetValue(zones);
        var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == "Ren's room");
        tour.GetType().GetMethod("JumpTo").Invoke(null, new[] { zone });
        yield return new WaitForSeconds(0.3f);
        tour = Of("GuidedTour").Single();
        bag = Of("ChiroBag").Single();
        player = GameObject.Find("Player").transform;
        Assert.IsTrue(bag.gameObject.activeInHierarchy, "still with her, jumped to his room");
        Time.timeScale = 3f;
        try
        {
            float end = Time.unscaledTime + 60f;
            while (!(bool)Prop("Seating"))
            {
                Assert.That(Time.unscaledTime, Is.LessThan(end), $"stuck at {Prop("BeatName")}");
                if ((bool)Prop("AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Time.timeScale = 1f;
            var chair = GameObject.Find("Ren's desk chair").transform;
            var pc = Of("PlayerController").Single();
            float chairX = chair.position.x, eye0 = Camera.main.transform.position.y;
            var lowest = eye0; float maxAway = 0f;
            var limit = tour.GetType().GetField("yawLimit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var toDesk = new Vector3(-1f, 0f, 0f);
            float back = chairX, seatedWhenDown = -1f, glance = 180f;
            var bagBox = bag.GetComponent<Collider>();
            // (user, 2026-11-12) the bag in her left hand: on her left as she reaches for the chair
            var right0 = Camera.main.transform.right;
            Assert.That(Vector3.Dot(bag.transform.position - player.position, right0), Is.LessThan(0f), "the bag's in her left hand");
            // (user, 2026-11-13) from the chair's left as she faces the desk (-z), the chair swung ~75 deg
            Assert.That(player.position.z, Is.LessThan(chair.position.z - 0.25f), "she comes to the chair from its left");
            float swung = 0f;
            while ((bool)Prop("Seating"))
            {
                back = Mathf.Max(back, chair.position.x);
                swung = Mathf.Max(swung, Mathf.Abs(Mathf.DeltaAngle(chair.eulerAngles.y, -90f)));
                lowest = Mathf.Min(lowest, Camera.main.transform.position.y);
                var f = Camera.main.transform.forward; f.y = 0f;
                maxAway = Mathf.Max(maxAway, Vector3.Angle(f, toDesk));
                Assert.AreEqual(0f, (float)limit.GetValue(tour), 0.001f, "her look is locked while she sits");
                float seated = (float)pc.GetType().GetField("seated").GetValue(pc);
                if (bagBox.enabled && seatedWhenDown < 0f) seatedWhenDown = seated;
                if (bagBox.enabled) glance = Mathf.Min(glance, Vector3.Angle(Camera.main.transform.forward, bag.transform.position - Camera.main.transform.position));
                yield return null;
            }
            Assert.That(back, Is.GreaterThan(chairX + 0.15f), "the chair is drawn back");
            Assert.That(maxAway, Is.GreaterThan(60f), "she turns from the desk");
            Assert.That(swung, Is.InRange(65f, 85f), "the chair swings round about 75 deg to her");
            Assert.That(lowest, Is.LessThan(eye0 - 0.15f), "the eye comes down");
            Assert.IsTrue(bagBox.enabled, "the bag's set down");
            Assert.That(seatedWhenDown, Is.LessThan(0.05f), "set down before she sits");
            Assert.That(glance, Is.LessThan(15f), "she looks at it as she sets it down");
            var aside = (Vector2)tour.GetType().GetField("BagAside").GetValue(null);
            Assert.That(Vector3.Distance(bag.transform.position, new Vector3(aside.x, bag.transform.position.y, aside.y)), Is.LessThan(0.01f), "at her left, in front of the desk's end");
            Assert.That(Vector3.Dot(bag.transform.position - player.position, Camera.main.transform.right), Is.LessThan(0f), "on her left as she sits at the desk");
        }
        finally { Time.timeScale = 1f; }
    }

    /// The way in is short (user: no swing, no sky) and, once in, she closes the front door behind
    /// her by herself (user: "close the door automatically"), before the fuse box; it stays shut.
    [UnityTest]
    public IEnumerator FrontDoorClosesBehindHer()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tour = Of("GuidedTour").Single();
        var door = Of("Door").Single(d => d.name == "Front door");
        var closer = door.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "DoorCloser");
        object Prop(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
        float t0 = Time.time, atDoor = -1f;
        var beats = new System.Collections.Generic.List<string>();
        Time.timeScale = 6f;
        try
        {
            float end = Time.unscaledTime + 60f;
            while (!((bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Fuse box") && Time.unscaledTime < end)
            {
                var b = (string)Prop(tour, "BeatName");
                if (beats.Count == 0 || beats[beats.Count - 1] != b) beats.Add(b);
                if ((bool)Prop(tour, "AwaitingTask") && b == "Front door") { if (atDoor < 0f) atDoor = Time.time - t0; yield return DoTask(tour); }
                yield return null;
            }
            { var b = (string)Prop(tour, "BeatName"); if (beats[beats.Count - 1] != b) beats.Add(b); }
            Debug.Log($"[FrontDoorClosesBehindHer] the front door task at {atDoor:0.0} s of the chapter; beats: {string.Join(" > ", beats)}");
            Assert.That(atDoor, Is.InRange(0f, 40f), "the way in is short (user: shorter; it was about a minute with the swing and the sky)");
            Assert.AreEqual("Fuse box", Prop(tour, "BeatName"));
            CollectionAssert.Contains(beats, "Close the door", "she closes the door as soon as she's in");
            Assert.That(beats.IndexOf("Close the door"), Is.LessThan(beats.IndexOf("Fuse box")), "before the fuse box");
            Assert.That((float)Prop(door, "open"), Is.LessThan(0.01f), "the front door is shut");
            Assert.IsFalse((bool)Prop(closer, "CanUse"), "nothing left for the player to slam");
            // and it stays shut through the hall (she doesn't ease it ajar later)
            end = Time.unscaledTime + 60f;
            while (!((bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Family photo") && Time.unscaledTime < end)
            {
                Assert.AreNotEqual("Door ajar", Prop(tour, "BeatName"));
                Assert.That((float)Prop(door, "open"), Is.LessThan(0.01f), "the door stays shut");
                if ((bool)Prop(tour, "AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("Family photo", Prop(tour, "BeatName"));
        }
        finally { Time.timeScale = 1f; }
    }

    /// The fuse box shuts itself once the levers are up (user: "closed automatically"): no task
    /// for it -- after the puzzle the walk goes on to the photo with its little door shut.
    [UnityTest]
    public IEnumerator FuseBoxClosesItselfAfterTheLevers()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        object Prop(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
        var boxDoor = Of("Door").Single(d => d.name == "Fuse box door");
        Time.timeScale = 4f;
        try
        {
            yield return Until(() => (bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Fuse box", 10f);
            yield return DoTask(tour);   // open, the fuse, every lever
            float end = Time.unscaledTime + 30f;
            bool tasked = false;
            while (!((bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Family photo") && Time.unscaledTime < end)
            {
                if ((bool)Prop(tour, "AwaitingTask") && (string)Prop(tour, "BeatName") == "Close fuse box") tasked = true;
                yield return null;
            }
            Assert.IsFalse(tasked, "closing it is no longer the player's task");
            Assert.AreEqual("Family photo", Prop(tour, "BeatName"), "the walk goes on");
            Assert.That((float)Prop(boxDoor, "open"), Is.LessThan(0.05f), "the fuse box shut itself");
            Assert.IsTrue((bool)Prop(Of("FuseBox").Single(), "Closed"));
        }
        finally { Time.timeScale = 1f; }
    }

    /// The chairs are solid (user: "the chair should be fully solid"): Ren's desk chair, which she
    /// sits in, gets its box back once she has stood up and stepped away (it stayed off and she
    /// walked through it), and Chiro's own chair in her room; walking into either stops at it.
    [UnityTest]
    public IEnumerator ChairsAreSolid()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        Of("GuidedTour").Single().GetType().GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(0.3f);   // the house reloads: she's in his chair
        var pc = Of("PlayerController").Single();
        var player = pc.transform;
        var cc = player.GetComponent<CharacterController>();
        var ren = GameObject.Find("Ren's desk chair");
        Assert.IsFalse(ren.GetComponent<Collider>().enabled, "off while she sits in it");
        // she stands up and steps away, as the player's first moves do
        pc.GetType().GetField("seated").SetValue(pc, 0f);
        var away = new Vector3(-2.3f, ren.transform.position.y + 0.03f, 0.03f);
        pc.GetType().GetMethod("Teleport").Invoke(pc, new object[] { away, 270f, 0f });
        yield return null; yield return null;
        Assert.IsTrue(ren.GetComponent<Collider>().enabled, "Ren's chair is solid again once she's clear of it");
        foreach (var (chair, from) in new[] { (ren, away), (GameObject.Find("Chiro's chair"), new Vector3(2.85f, 3.23f, 1.05f)) })
        {
            Assert.IsNotNull(chair);
            var box = chair.GetComponent<Collider>();
            Assert.IsTrue(box && box.enabled, $"{chair.name} has a solid box");
            pc.GetType().GetMethod("Teleport").Invoke(pc, new object[] { from, 0f, 0f });
            yield return null;
            var c = box.bounds.center;
            for (int i = 0; i < 60; i++)
            {
                var to = new Vector3(c.x - player.position.x, 0f, c.z - player.position.z);
                cc.Move(to.normalized * 0.05f + Vector3.down * 0.02f);
                yield return null;
            }
            var flat = new Vector2(player.position.x - c.x, player.position.z - c.z).magnitude;
            Assert.That(flat, Is.GreaterThan(0.2f), $"walking into {chair.name} stops at it (got within {flat:0.00} m of its middle)");
        }
    }

    /// The developer's L: straight to the chapter's end in a fresh house -- the power failed, his
    /// PC on with the talk over on its screen, she in his chair -- and the walk waits at her bag.
    [UnityTest]
    public IEnumerator LaptopKeySkipsToTheBag()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tourType = Of("GuidedTour").Single().GetType();
        tourType.GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(0.3f);   // the house reloads
        var tour = Of("GuidedTour").Single();
        var lights = Of("HouseLights").Single();
        object Get(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
        Assert.IsTrue((bool)Get(tour, "Running"), "the walk goes on from his desk");
        Assert.IsFalse((bool)Get(lights, "lightsOn"), "the power has failed");
        Assert.IsTrue((bool)Get(lights, "blackout"));
        Assert.IsTrue((bool)Get(Of("Computer").Single(), "On"), "his PC is on");
        StringAssert.Contains("what to do.", System.Text.RegularExpressions.Regex.Replace((string)Get(Of("Terminal").Single(), "Text"), @"\s+", " "), "the talk over on his screen");   // (read across its wrapped rows)
        var pc = Of("PlayerController").Single();
        Assert.That((float)Get(pc, "seated"), Is.GreaterThan(0.95f), "she's in his chair");
        yield return Until(() => (bool)Get(tour, "AwaitingTask"), 8f);
        Assert.AreEqual("Bag", Get(tour, "BeatName"), "her bag is the task");
    }

    /// The failing machine's smoke (TerminalFailing / Computer.Smoke), from the developer's L (the
    /// talk over, the machine sick): where its puffs are, and a picture of it from her chair.
    /// Explicit: a look for the art, run by name.
    [UnityTest, Explicit]
    public IEnumerator FailingMachineSmokeSurvey()
    {
        var colourField = Runtime("Computer").GetField("SmokeColour");
        var colourWas = colourField.GetValue(null);
        if (System.Environment.GetCommandLineArgs().Contains("-redSmoke")) colourField.SetValue(null, new Color(1f, 0f, 0f, 1f));   // (is it drawn at all?)
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        Of("GuidedTour").Single().GetType().GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(7f);
        var smokeGo = GameObject.Find("Smoke");
        Assert.IsNotNull(smokeGo, "smoke");
        var ps = smokeGo.GetComponent<ParticleSystem>();
        var parts = new ParticleSystem.Particle[ps.particleCount];
        int n = ps.GetParticles(parts);
        var term = Of("Terminal").Single();
        var mon = term.transform;
        var cam = Camera.main;
        Vector3 lo = Vector3.one * 1e9f, hi = -lo;
        for (int i = 0; i < n; i++) { lo = Vector3.Min(lo, parts[i].position); hi = Vector3.Max(hi, parts[i].position); }
        var r = smokeGo.GetComponent<ParticleSystemRenderer>();
        Debug.Log($"[FailingMachineSmokeSurvey] {n} puffs, {lo} .. {hi}; emitter {smokeGo.transform.position}; monitor {mon.position} up {mon.up} fwd {mon.forward} scale {mon.lossyScale}; " +
                  $"material {(r.sharedMaterial ? r.sharedMaterial.name + " " + r.sharedMaterial.shader.name + " " + r.sharedMaterial.GetColor("_BaseColor") : "none")}; renderer bounds {r.bounds}; layer {smokeGo.layer}; cam {cam.transform.position} culls {cam.cullingMask}");
        // from her eye, looking at the top of the monitor
        var look = new GameObject("Survey camera").AddComponent<Camera>();
        look.CopyFrom(cam);
        look.depth = cam.depth + 10;
        look.transform.position = cam.transform.position;
        look.transform.LookAt(mon.TransformPoint(new Vector3(0f, 0.42f, -0.1f)));
        System.IO.Directory.CreateDirectory("Snapshots");
        yield return null;
        ScreenCapture.CaptureScreenshot("Snapshots/x_failing_smoke_survey.png");
        yield return null; yield return null;
        // and from the side
        look.transform.position = mon.TransformPoint(new Vector3(0.9f, 0.45f, 0.35f));
        look.transform.LookAt(mon.TransformPoint(new Vector3(0f, 0.4f, -0.1f)));
        yield return null;
        ScreenCapture.CaptureScreenshot("Snapshots/x_failing_smoke_side.png");
        yield return null; yield return null;
        Object.Destroy(look.gameObject);
        colourField.SetValue(null, colourWas);
    }

    /// After the fuse box her eyes go to the family photo round past the staircase (user,
    /// 2026-11-12: fuse box - staircase - photo), never past the front door: the turn is nearly half
    /// a circle, and the shorter way flipped with a few centimetres.
    [UnityTest]
    public IEnumerator FamilyPhotoTurnPassesTheStairs()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        object Prop(string n) => tour.GetType().GetProperty(n).GetValue(tour);
        Time.timeScale = 3f;
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));   // no panning
            float end = Time.unscaledTime + 60f;
            while ((string)Prop("BeatName") != "Family photo" && Time.unscaledTime < end)
            {
                if ((bool)Prop("AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("Family photo", Prop("BeatName"));
            bool pastStairs = false, pastDoor = false;
            while ((string)Prop("BeatName") == "Family photo" && !(bool)Prop("AwaitingTask") && Time.unscaledTime < end)
            {
                var f = Camera.main.transform.forward;
                float h = Mathf.Repeat(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 360f);
                if (h > 195f && h < 245f) pastStairs = true;
                if (h > 340f || h < 20f) pastDoor = true;
                yield return null;
            }
            Assert.IsTrue(pastStairs, "the turn goes round past the staircase");
            Assert.IsFalse(pastDoor, "not past the front door");
        }
        finally { Time.timeScale = 1f; gaze.SetValue(null, null); }
    }

    /// Route B's ending (user, 2026-11-12): with Dad's cable in her bag (it's KEEP only), connecting
    /// her laptop uses it -- it leaves the tray and she thinks "Dad's cable. He kept it for this."
    /// Without it (Route A) the walk goes straight on to his screen. From the developer's L.
    [UnityTest]
    public IEnumerator DadsCableConnectsTheLaptopOnRouteB()
    {
        foreach (bool hasCable in new[] { true, false })
        {
            SceneManager.LoadScene("SatoHouse");
            yield return null;
            Of("GuidedTour").Single().GetType().GetMethod("JumpToLaptop").Invoke(null, null);
            yield return new WaitForSeconds(0.3f);
            var tour = Of("GuidedTour").Single();
            var inv = Of("Inventory").Single();
            var items = (System.Collections.IList)inv.GetType().GetField("items").GetValue(inv);
            var cable = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(m => m.GetType().Name == "Pickup" && m.name == "Workshop_NullModemCable");
            Assert.IsFalse((bool)cable.GetType().GetField("canPutBack").GetValue(cable), "Dad's cable is KEEP only");
            if (hasCable) { inv.SendMessage("Add", cable); cable.gameObject.SetActive(false); }
            object Prop(string n) => tour.GetType().GetProperty(n).GetValue(tour);
            bool sawDadsCable = false;
            Time.timeScale = 4f;
            try
            {
                float end = Time.unscaledTime + 60f;
                while ((string)Prop("BeatName") != "Transfer" || !(bool)Prop("AwaitingTask"))
                {
                    Assert.That(Time.unscaledTime, Is.LessThan(end), $"stuck at {Prop("BeatName")}");
                    if ((string)Prop("BeatName") == "Dad's cable") sawDadsCable = true;
                    if ((bool)Prop("AwaitingTask")) yield return DoTask(tour);
                    yield return null;
                }
                Assert.AreEqual(hasCable, sawDadsCable, hasCable ? "Dad's cable has its beat" : "no cable beat without Dad's cable");
                Assert.IsFalse(items.Contains(cable), hasCable ? "Dad's cable has left her tray" : "never in it");
            }
            finally { Time.timeScale = 1f; }
        }
    }

    /// Delete is gone for now (user, 2026-11-11): the window offers Copy alone. From the developer's
    /// L, bag and laptop done.
    [UnityTest]
    public IEnumerator OnlyCopyIsOffered()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        Of("GuidedTour").Single().GetType().GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        var term = Of("Terminal").Single();
        object Prop(MonoBehaviour m, string n) => m.GetType().GetProperty(n).GetValue(m);
        Time.timeScale = 4f;
        try
        {
            float end = Time.unscaledTime + 60f;
            while ((string)Prop(tour, "BeatName") != "Transfer" || !(bool)Prop(tour, "AwaitingTask"))
            {
                Assert.That(Time.unscaledTime, Is.LessThan(end), $"stuck at {Prop(tour, "BeatName")}");
                if ((bool)Prop(tour, "AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("Copy them to the laptop?", (string)Prop(term, "Status"));
            Assert.IsNull(Prop(term, "DeleteButton") as Component, "no Delete button");
            Assert.IsNotNull(Prop(term, "CopyButton") as Component, "a Copy button");
        }
        finally { Time.timeScale = 1f; }
    }

    /// The end, by gaze, with Delete switched back on (Terminal.OfferDelete): at the choice on his
    /// screen, resting on Delete switches the tube off -- it collapses and goes black, its glow
    /// out (from the developer's L: bag and laptop done).
    [UnityTest]
    public IEnumerator DeleteBlacksOutHisScreen()
    {
        var offer = Runtime("Terminal").GetField("OfferDelete");
        offer.SetValue(null, true);
        try { yield return DeleteRun(); }
        finally { offer.SetValue(null, false); }
    }

    IEnumerator DeleteRun()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        Of("GuidedTour").Single().GetType().GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        var term = Of("Terminal").Single();
        var pc = Of("PlayerController").Single();
        object Prop(MonoBehaviour m, string n) => m.GetType().GetProperty(n).GetValue(m);
        Time.timeScale = 4f;
        var gaze = pc.GetType().GetField("GazeOverride");
        try
        {
            float end = Time.unscaledTime + 60f;
            while ((string)Prop(tour, "BeatName") != "Transfer" || !(bool)Prop(tour, "AwaitingTask"))
            {
                Assert.That(Time.unscaledTime, Is.LessThan(end), $"stuck at {Prop(tour, "BeatName")}");
                if ((bool)Prop(tour, "AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("Copy or delete them?", (string)Prop(term, "Status"));
            var del = (Component)Prop(term, "DeleteButton");
            var at = del.GetComponent<Collider>().bounds.center;
            for (float t = 0; t < 4f && (bool)Prop(tour, "AwaitingTask"); t += Time.unscaledDeltaTime)
            {
                gaze.SetValue(null, (Vector2?)(Vector2)Camera.main.WorldToScreenPoint(at));
                yield return null;
            }
            gaze.SetValue(null, null);
            Assert.AreEqual("Delete", Prop(term, "Chosen").ToString(), "resting on Delete chooses it");
            var slot = Of("CutsceneSlot").Single();
            Assert.AreEqual(0, (int)slot.GetType().GetProperty("Plays").GetValue(slot), "no copy, no cutscene");
            yield return Until(() => (bool)Prop(term, "Dark"), 4f);
            Assert.IsTrue((bool)Prop(term, "Dark"), "the screen blacks out");
            var glowLight = (Light)term.GetType().GetField("glow").GetValue(term);
            Assert.IsFalse(glowLight && glowLight.enabled, "its glow is out");
        }
        finally { Time.timeScale = 1f; gaze.SetValue(null, null); }
    }

    /// Her laptop's cable with the eyes alone: a glance too short at the plug doesn't take it; a
    /// rest does, and it follows the gaze; the printer port refuses it ("It doesn't fit."); the
    /// serial port takes it; the panel closes, the laptop is connected and the cable shows.
    [UnityTest]
    public IEnumerator CableWithTheGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return new WaitForSeconds(0.5f);
        var pc = Of("PlayerController").Single();
        pc.GetType().GetMethod("Teleport").Invoke(pc, new object[] { new Vector3(-3.0f, 3.23f, 0.03f), 270f, -10f });   // ends the walk
        var lap = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(m => m.GetType().Name == "ChiroLaptop");
        lap.gameObject.SetActive(true);
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        bool Open() => (bool)it.GetProperty("Open").GetValue(null);
        var gaze = pc.GetType().GetField("GazeOverride");
        try
        {
            lap.SendMessage("Use");
            yield return Until(Open, 2f);
            Assert.IsTrue(Open(), "the laptop's back panel comes up");
            yield return null;
            var cable = it.GetProperty("Cable").GetValue(inv);
            var ct = cable.GetType();
            Vector2 PlugAt() => (Vector2)ct.GetProperty("PlugScreen").GetValue(cable);
            Vector2 PortAt(int i) => (Vector2)ct.GetMethod("PortScreen").Invoke(cable, new object[] { i });
            bool Held() => (bool)ct.GetProperty("Holding").GetValue(cable);
            bool In() => (bool)ct.GetProperty("Connected").GetValue(cable);
            IEnumerator Rest(System.Func<Vector2> at, float seconds)
            {
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { gaze.SetValue(null, (Vector2?)at()); yield return null; }
            }
            yield return Rest(PlugAt, 0.4f);
            Assert.IsFalse(Held(), "a glance doesn't take the plug");
            yield return Rest(PlugAt, 0.8f);
            Assert.IsTrue(Held(), "resting on it takes it");
            yield return Rest(() => PortAt(6), 1.6f);
            Assert.IsFalse(In(), "the printer port doesn't take it");
            Assert.AreEqual("It doesn't fit.", (string)ct.GetProperty("Line").GetValue(cable));
            yield return Rest(() => PortAt(5), 1.6f);
            Assert.IsTrue(In(), "the serial port does");
            yield return Until(() => !Open(), 6f);
            Assert.IsFalse(Open(), "plugged in, the panel closes");
            Assert.IsTrue((bool)lap.GetType().GetProperty("Connected").GetValue(lap));
            Assert.IsTrue(((GameObject)lap.GetType().GetField("cable").GetValue(lap)).activeInHierarchy, "the cable runs to his PC");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// Her laptop out of her bag (GuidedTour.TakeOutLaptop) and the cable panel (CablePuzzle.Fit), both
    /// at the booth CRT's 4:3 (the CRT size display profile): frames through the take-out ->
    /// Snapshots/x_laptop_out_NN.png, how close it comes to the desk top and to her eye, and the panel
    /// -> x_cable_panel_crt(_held).png, every port on screen. Explicit: a look for the art, run by name.
    [UnityTest, Explicit]
    public IEnumerator LaptopOutAndCablePanelShots()
    {
        var display = Runtime("DisplayProfile");
        var choice = display.GetNestedType("Choice");
        void Choose(string c) => display.GetMethod("Choose").Invoke(null, new[] { System.Enum.Parse(choice, c) });
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        Of("GuidedTour").Single().GetType().GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(0.3f);
        Choose("CrtSize");
        var pc = Of("PlayerController").Single();
        var gaze = pc.GetType().GetField("GazeOverride");
        System.IO.Directory.CreateDirectory("Snapshots");
        try
        {
            var tour = Of("GuidedTour").Single();
            object Get(MonoBehaviour m, string n) => (object)m.GetType().GetProperty(n)?.GetValue(m) ?? m.GetType().GetField(n).GetValue(m);
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));   // no panning
            yield return Until(() => (bool)Get(tour, "AwaitingTask") && (string)Get(tour, "BeatName") == "Bag", 10f);
            Debug.Log($"[LaptopOutAndCablePanelShots] picture {Screen.width}x{Screen.height}");
            var bag = Of("ChiroBag").Single();
            bag.SendMessage("Use");
            yield return Until(() => (string)Get(tour, "BeatName") == "Laptop out", 5f);
            Assert.AreEqual("Laptop out", Get(tour, "BeatName"));
            var lap = Of("ChiroLaptop").Single().transform;
            var desk = GameObject.Find("Ren's desk").transform;
            var cam = Camera.main;
            float[] at = { 0.3f, 0.9f, 1.4f, 1.9f, 2.4f, 2.9f, 3.4f, 3.85f, 4.3f, 4.9f, 5.4f, 6.0f, 6.6f };
            int next = 0;
            float t0 = Time.time, nearest = 99f, lowest = 99f, lowestAt = 0f, nearAt = 0f;
            var log = new System.Text.StringBuilder();
            while ((string)Get(tour, "BeatName") == "Laptop out" && Time.time - t0 < 10f)
            {
                float t = Time.time - t0;
                // its box's corners: the lowest over the desk's top (before it lands), the nearest to her eye
                for (int i = 0; i < 8; i++)
                {
                    var c = lap.TransformPoint(new Vector3((i & 1) == 0 ? -0.15f : 0.15f, (i & 2) == 0 ? 0f : 0.06f, (i & 4) == 0 ? -0.12f : 0.12f));
                    var d = desk.InverseTransformPoint(c);
                    if (t < 3.8f && Mathf.Abs(d.x) < 0.7f && Mathf.Abs(d.z) < 0.35f && d.y - 0.74f < lowest) { lowest = d.y - 0.74f; lowestAt = t; }
                    float e = Vector3.Distance(c, cam.transform.position);
                    if (e < nearest) { nearest = e; nearAt = t; }
                }
                if (next < at.Length && t >= at[next])
                {
                    log.AppendLine($"  {t:0.00} s: laptop {lap.position} up {lap.up} view yaw {cam.transform.eulerAngles.y:0.0} pitch {-cam.transform.eulerAngles.x:0.0} eye {cam.transform.position}");
                    ScreenCapture.CaptureScreenshot($"Snapshots/x_laptop_out_{next:00}.png");
                    next++;
                }
                yield return null;
            }
            Debug.Log($"[LaptopOutAndCablePanelShots] took {Time.time - t0:0.00} s; over the desk its lowest corner was {lowest * 100f:0.0} cm above the top (at {lowestAt:0.00} s); nearest her eye {nearest * 100f:0} cm (at {nearAt:0.00} s)\n{log}");
            Assert.That(lowest, Is.GreaterThan(-0.002f), "never through the desk");

            // the cable panel at 4:3
            yield return Until(() => (bool)Get(tour, "AwaitingTask") && (string)Get(tour, "BeatName") == "Laptop", 5f);
            var laptop = Of("ChiroLaptop").Single();
            var inv = Of("Inventory").Single();
            var it = inv.GetType();
            bool Open() => (bool)it.GetProperty("Open").GetValue(null);
            laptop.SendMessage("Use");
            yield return Until(Open, 2f);
            yield return new WaitForSeconds(0.6f);
            var cable = it.GetProperty("Cable").GetValue(inv);
            var ct = cable.GetType();
            Vector2 PortAt(int i) => (Vector2)ct.GetMethod("PortScreen").Invoke(cable, new object[] { i });
            Vector2 PlugAt() => (Vector2)ct.GetProperty("PlugScreen").GetValue(cable);
            var ports = new System.Text.StringBuilder();
            for (int i = 0; i < 11; i++) ports.Append($" {PortAt(i)}");
            Debug.Log($"[LaptopOutAndCablePanelShots] cable panel on {Screen.width}x{Screen.height}: plug {PlugAt()}, ports{ports}");
            for (int i = 0; i < 11; i++)
            {
                var p = PortAt(i);
                Assert.That(p.x > 0f && p.x < Screen.width && p.y > 0f && p.y < Screen.height, $"port {i} on screen ({p})");
            }
            ScreenCapture.CaptureScreenshot("Snapshots/x_cable_panel_crt.png");
            yield return null; yield return null;
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime) { gaze.SetValue(null, (Vector2?)PlugAt()); yield return null; }
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { gaze.SetValue(null, (Vector2?)(PortAt(5) + new Vector2(0f, 90f))); yield return null; }
            ScreenCapture.CaptureScreenshot("Snapshots/x_cable_panel_crt_held.png");
            yield return null; yield return null;
            // and on the 16:9 the panel is 1:1 as before
            Choose("Standard");
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width * 0.5f, 40f));
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[LaptopOutAndCablePanelShots] standard {Screen.width}x{Screen.height}: port 0 {PortAt(0)}, port 10 {PortAt(10)}");
            ScreenCapture.CaptureScreenshot("Snapshots/x_cable_panel_wide.png");
            yield return null; yield return null;
        }
        finally { gaze.SetValue(null, null); Choose("Auto"); }
    }

    /// The developer's pause (P): time stops -- the walk holds still -- and comes back as it was.
    [UnityTest]
    public IEnumerator DevPauseFreezesTheWalk()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return new WaitForSeconds(1f);
        var pause = Of("GuidedTour").Single().GetType().Assembly.GetType("LastLogin.DevPause");
        bool Paused() => (bool)pause.GetProperty("Paused").GetValue(null);
        Assert.IsTrue((bool)pause.GetProperty("Allowed").GetValue(null), "the editor may pause");
        var cam = Camera.main.transform;
        pause.GetMethod("Toggle").Invoke(null, null);
        try
        {
            Assert.IsTrue(Paused());
            Assert.AreEqual(0f, Time.timeScale);
            yield return null;
            var rot = cam.rotation;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(Quaternion.Angle(rot, cam.rotation), Is.LessThan(0.01f), "the view holds still while paused");
        }
        finally { pause.GetMethod("Resume").Invoke(null, null); }
        Assert.IsFalse(Paused());
        Assert.AreEqual(1f, Time.timeScale, "time runs again");
    }

    /// Resting the crosshair on Ren's note picks it up after 1 s (the dwell; 2 s before
    /// 2026-11-14), not before; with no buttons it goes back by itself (Inventory.AutoPutBack).
    [UnityTest]
    public IEnumerator NoteIsPickedUpByLookingAtIt()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);

        var note = Of("Pickup").Single(p => p.name == "Hint_StickyNote");
        var target = note.GetComponent<BoxCollider>().bounds.center;
        var pc = Of("PlayerController").Single();
        // mouse look: aim with the screen centre (in gaze mode the aim follows the pointer)
        pc.GetType().GetField("gazeMode").SetValue(pc, false);
        // stand where the bug report was taken (Ren's room, by the bookshelf) and look at the note
        var feet = new Vector3(-3.143f, 3.23f, -0.627f);
        var eye = feet + Vector3.up * (float)pc.GetType().GetField("eyeHeight").GetValue(pc);
        var d = target - eye;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitchUp = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        pc.GetType().GetMethod("Teleport").Invoke(pc, new object[] { feet, yaw, pitchUp });

        yield return new WaitForSeconds(0.5f);
        var args = new object[] { null, 3f };
        bool any = (bool)pc.GetType().GetMethod("Aim").Invoke(pc, args);
        var aimHit = (RaycastHit)args[0];
        var cam = Camera.main.transform;
        Assert.AreEqual(note, pc.GetType().GetProperty("Hovered").GetValue(pc),
            $"the crosshair should rest on the note; aim hits {(any ? aimHit.collider.name + " at " + aimHit.distance.ToString("0.00") + " m" : "nothing")}; " +
            $"cam {cam.position} fwd {cam.forward}; note box {note.GetComponent<BoxCollider>().bounds}; player feet {pc.transform.position}");
        Assert.IsTrue(note.gameObject.activeSelf, "0.5 s is too early to pick it up");

        yield return new WaitForSeconds(1.0f);
        Assert.IsFalse(note.gameObject.activeSelf, "after 1 s of looking, the note should be picked up");
        var inv = Of("Inventory").Single();
        Assert.IsTrue((bool)inv.GetType().GetProperty("Open").GetValue(null), "the viewer should be open");
        Assert.IsFalse((bool)inv.GetType().GetProperty("PrimaryShown").GetValue(inv), "no KEEP / PUT BACK buttons");
        yield return new WaitForSeconds(Inventory_ViewSeconds(note) + 0.8f);
        Assert.IsFalse((bool)inv.GetType().GetProperty("Open").GetValue(null), "the viewer closes by itself");
        Assert.IsTrue(note.gameObject.activeSelf, "the note goes back on the monitor by itself");
        Assert.That(inv.GetType().GetField("items").GetValue(inv) as System.Collections.ICollection, Has.Count.EqualTo(0), "nothing kept");
    }

    /// Chapter 1's guided walk, sped up, from the street to Ren's room. Every task waits for the
    /// player (here done the way the dwell does: DoTask): the house key from the tray (the front
    /// door is locked, the power off), the front door, the fuse box (by torchlight)
    /// and its puzzle (the power comes back), the family photo on the hall table, Ren's door;
    /// then control is handed back on his floor.
    [UnityTest]
    public IEnumerator GuidedWalkReachesRensRoom()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tour = Of("GuidedTour").Single();
        var player = GameObject.Find("Player");
        var pc = Of("PlayerController").Single();
        var lights = Of("HouseLights").Single();
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        bool Lit() => (bool)lights.GetType().GetField("lightsOn").GetValue(lights);
        bool TorchOn() => (bool)lights.GetType().GetField("torch").GetValue(lights);
        var front = Of("Door").Single(d => d.name == "Front door");
        var tasks = new System.Collections.Generic.List<string>();
        // the eye's distance to Ren's screen as Ren types, and the closest it comes, relative, in the talk
        var termMb = Of("Terminal").Single();
        Vector3 ScreenAt() => (Vector3)termMb.GetType().GetProperty("ScreenCentre").GetValue(termMb);
        float seatedDist = 0f, leanedTo = 1f;
        // the machine failing after "the computer pulled me in" (TerminalFailing): hung, the house
        // left dark (no surge), smoke, the error before Ren's "dying"; pictures of each moment
        bool failing = false, hung = false, smoked = false, lightsSurged = false;
        var failShots = new System.Collections.Generic.HashSet<string>();
        float faultedAt = -1f, failStart = -1f;
        bool sawError = false;
        System.IO.Directory.CreateDirectory("Snapshots");
        var monitorHome = termMb.transform.position;
        float movedBy = 0f;   // how far the monitor moved in the surge: it mustn't
        bool thought = false;  // Chiro's inner voice came up in the talk
        Time.timeScale = 6f;
        try
        {
            yield return null;
            Assert.IsFalse(Lit(), "the power is off when the chapter starts");
            float end = Time.unscaledTime + 240f;
            while ((bool)Prop("Running") && Time.unscaledTime < end)
            {
                string now = (string)Prop("BeatName");
                float dist = Vector3.Distance(Camera.main.transform.position, ScreenAt());
                if (now == "Ren") seatedDist = dist;
                else if (now == "Conversation" && seatedDist > 0f) leanedTo = Mathf.Min(leanedTo, dist / seatedDist);
                if (now == "Conversation" && (string)Of("Voice").Single().GetType().GetProperty("Thought").GetValue(null) != "") thought = true;
                lightsSurged |= (bool)lights.GetType().GetProperty("Surging").GetValue(lights);
                if (now == "Failing")
                {
                    // at real speed while it fails (6x left the brownout between frames): the pictures as seen
                    if (!failing) { failing = true; failStart = Time.unscaledTime; Time.timeScale = 1f; }
                    movedBy = Mathf.Max(movedBy, Vector3.Distance(termMb.transform.position, monitorHome));
                    string txt = (string)termMb.GetType().GetProperty("Text").GetValue(termMb);
                    StringAssert.Contains("pulled me in.", System.Text.RegularExpressions.Regex.Replace(txt, @"\s+", " "), "it fails after Ren's line");   // (read across its wrapped rows)
                    StringAssert.DoesNotContain("dying", txt, "and before the next");
                    Assert.IsFalse(Lit(), "the house stays dark: no surge of the lights");
                    bool frozen = (bool)termMb.GetType().GetProperty("Frozen").GetValue(termMb);
                    hung |= frozen;
                    float bright = (float)termMb.GetType().GetProperty("Brightness").GetValue(termMb);
                    sawError |= txt.Contains("READ FAULT ON DRIVE C");
                    float into = Time.unscaledTime - failStart;
                    // (the fault's own times: hung 0-1.6 s, the brownout's depth ~3.0-3.3, the arc ~3.1-3.5, the error from ~4.1)
                    string shot = into > 1.0f && failShots.Count == 0 ? "a_hung"
                                : into > 3.12f && !failShots.Contains("b_brownout") ? "b_brownout"
                                : into > 6.6f && !failShots.Contains("c_error") ? "c_error" : null;
                    if (shot != null && failShots.Add(shot)) ScreenCapture.CaptureScreenshot($"Snapshots/x_failing_{shot}.png");
                }
                else if (failing && Time.timeScale < 2f && faultedAt < 0f) { faultedAt = Time.unscaledTime; }
                if (faultedAt > 0f && Time.timeScale < 2f && Time.unscaledTime - faultedAt > 6f)
                {
                    if (failShots.Add("d_after")) ScreenCapture.CaptureScreenshot("Snapshots/x_failing_d_after.png");
                    Time.timeScale = 6f;   // on at speed
                }
                smoked |= GameObject.Find("Smoke") != null && (bool)Of("Computer").Single().GetType().GetProperty("Smoking").GetValue(Of("Computer").Single());
                if ((bool)Prop("AwaitingTask"))
                {
                    string beat = (string)Prop("BeatName");
                    if (!tasks.Contains(beat))
                    {
                        tasks.Add(beat);
                        switch (beat)
                        {
                            case "Front door":
                                Assert.That(Vector3.Distance(player.transform.position, new Vector3(0.052f, 0.281f, 4.673f)), Is.LessThan(0.3f), "on the porch, facing the door");
                                Assert.IsFalse((bool)front.GetType().GetField("locked").GetValue(front), "no key: the door just opens");
                                break;
                            case "Fuse box":
                                Assert.IsFalse(Lit(), "still no power in the hall");
                                Assert.IsTrue(TorchOn(), "she switched her torch on at the doorway");
                                break;
                            case "Close fuse box (old task)":
                            {
                                var torchLight = (Light)lights.GetType().GetField("flashlight").GetValue(lights);
                                Assert.IsTrue(torchLight && torchLight.enabled, "her torch is still on");
                                Assert.That(torchLight.intensity, Is.LessThan(1.5f), "but sunk low now the power's back");
                                var boxDoor = Of("Door").Single(d => d.name == "Fuse box door");
                                Assert.That((float)boxDoor.GetType().GetField("target").GetValue(boxDoor), Is.GreaterThan(0.5f), "it still hangs open: the walk waits for her to shut it");
                                break;
                            }
                            case "Family photo":
                            {
                                var boxDoor = Of("Door").Single(d => d.name == "Fuse box door");
                                Assert.That((float)boxDoor.GetType().GetField("target").GetValue(boxDoor), Is.LessThan(0.5f), "the fuse box is shut before she goes on");
                                Assert.IsTrue(Lit(), "the photo catches her eye once the lights are back");
                                Assert.That((float)front.GetType().GetField("open").GetValue(front), Is.LessThan(0.01f), "she closed the front door behind her as she came in");
                                Assert.IsFalse(TorchOn(), "she clicked the torch off in the light");
                                Assert.That(Vector3.Distance(player.transform.position, new Vector3(0.45f, 0.645f, 2.6f)), Is.LessThan(0.3f), $"by the hall table, is at {player.transform.position}");
                                break;
                            }
                            case "Ren's note": case "The book": case "Headset": case "Drawing":
                            {
                                // one clue at a time: the task's item is the only thing that shines
                                var target = tour.GetType().GetProperty("TaskTarget").GetValue(tour);
                                var sheenType = Of("Sheen").First().GetType();
                                Assert.IsTrue((bool)sheenType.GetField("Spotlit").GetValue(null), "during the walk only the task's item shines");
                                Assert.AreEqual(target, sheenType.GetField("Only").GetValue(null), $"{beat}: its clue is the one that shines");
                                if (beat == "Ren's note")
                                    Assert.That(Vector3.Distance(player.transform.position, new Vector3(-2.665f, 3.23f, -0.649f)), Is.LessThan(0.3f), $"at the user's spot in Ren's room, is at {player.transform.position}");
                                break;
                            }
                            case "Computer":
                                Assert.IsTrue(Lit(), "the lights are still on when she sits down");
                                Assert.That((float)pc.GetType().GetField("seated").GetValue(pc), Is.GreaterThan(0.95f), "she sat in Ren's chair");
                                Assert.That(Vector3.Distance(player.transform.position, new Vector3(-3.24f, 3.23f, 0.03f)), Is.LessThan(0.3f), $"pulled in to the desk, is at {player.transform.position}");
                                break;
                            case "Landing":
                                Assert.IsTrue(Lit(), "the fuse box brought the power back");
                                Assert.That(player.transform.position.y, Is.InRange(3.1f, 3.35f), $"on the landing, is at {player.transform.position}");
                                break;
                        }
                        // the task is the player's: the tour must wait for it (the gaze parked off
                        // the screen: in a windowed run the real mouse is the gaze, and a cursor
                        // left over the front door opened it by dwell)
                        var parked = pc.GetType().GetField("GazeOverride");
                        parked.SetValue(null, (Vector2?)new Vector2(-5000f, -5000f));
                        float t0 = Time.time;
                        while (Time.time - t0 < 3f) yield return null;
                        parked.SetValue(null, null);
                        Assert.IsTrue((bool)Prop("AwaitingTask") && (string)Prop("BeatName") == beat, $"the tour must wait at {beat}");
                    }
                    yield return DoTask(tour);
                }
                // the front door's leaf never comes near her, inside: not as it stands wide open,
                // not as she eases it to (she steps out of its swing first)
                var hinge = front.transform.position; var at = player.transform.position;
                if (at.z < hinge.z - 0.1f)
                {
                    var leafBox = front.GetComponentInChildren<BoxCollider>();
                    var latch = front.transform.TransformPoint(new Vector3(leafBox.center.x * 2f, 0f, 0f));
                    Vector2 h2 = new Vector2(hinge.x, hinge.z), l2 = new Vector2(latch.x, latch.z), a2 = new Vector2(at.x, at.z);
                    float k = Mathf.Clamp01(Vector2.Dot(a2 - h2, l2 - h2) / (l2 - h2).sqrMagnitude);
                    float gap = (a2 - (h2 + (l2 - h2) * k)).magnitude;
                    Assert.That(gap, Is.GreaterThan(0.2f), $"the front door's leaf is in her face ({gap:0.00} m), at {at}, door open {front.GetType().GetField("open").GetValue(front)}");
                }
                yield return null;
            }
            // "Reply": Chiro's reply choices in the talk (Terminal.ReplyChoices, V2; recorded once)
            var expected = new System.Collections.Generic.List<string> { "Front door", "Fuse box", "Family photo", "Landing", "Ren's note", "The book", "Headset", "Drawing", "Computer", "Bag", "Laptop", "Transfer" };
            if ((bool)Runtime("Terminal").GetField("ReplyChoices").GetValue(null)) expected.Insert(expected.IndexOf("Bag"), "Reply");
            CollectionAssert.AreEqual(expected, tasks, "the chapter's tasks, in order");
            // the end: his computer on, the power gone, Ren's question on the CRT, she in his chair
            Assert.IsFalse(Lit(), "the lights failed when his computer booted");
            Assert.IsTrue((bool)lights.GetType().GetField("blackout").GetValue(lights), "almost pitch dark, not just unpowered");
            var term = Of("Terminal").Single();
            string screenText = (string)term.GetType().GetProperty("Text").GetValue(term);
            StringAssert.Contains("CHIRO: Yeah, I know what to do.", System.Text.RegularExpressions.Regex.Replace(screenText, @"\s+", " "), "the conversation runs to its last line on the CRT");
            Assert.IsTrue(smoked, "a thread of smoke rises from his monitor once it has failed");
            Assert.IsNull(GameObject.Find("Sparks"), "no sparks");
            Assert.IsTrue(sawError, "the machine's error on the screen (READ FAULT ON DRIVE C) before Ren says it's dying");
            var pcMb = Of("Computer").Single();
            Assert.That((int)pcMb.GetType().GetProperty("Clicks").GetValue(pcMb), Is.GreaterThan(6), "the drive seeking and failing");
            Assert.That((float)pcMb.GetType().GetProperty("Arcs").GetValue(pcMb), Is.GreaterThan(0.2f), "an arc flickered inside the monitor");
            var playedSfx = (System.Collections.Generic.List<string>)Runtime("Sfx").GetField("Played").GetValue(null);
            CollectionAssert.Contains(playedSfx, "disk_click"); CollectionAssert.Contains(playedSfx, "disk_clunk"); CollectionAssert.Contains(playedSfx, "arc");
            Debug.Log($"[GuidedWalkReachesRensRoom] failing: pictures {string.Join(", ", failShots)}; darkest {(float)termMb.GetType().GetProperty("LowestGain").GetValue(termMb):0.00}, smallest {(float)termMb.GetType().GetProperty("SmallestRaster").GetValue(termMb):0.000}, {(int)pcMb.GetType().GetProperty("Clicks").GetValue(pcMb)} clicks");
            // the end: her laptop out of her bag onto his desk, its cable into his PC
            var lap = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(m => m.GetType().Name == "ChiroLaptop");
            Assert.IsTrue(lap.gameObject.activeInHierarchy, "her laptop is on the desk");
            Assert.IsTrue((bool)lap.GetType().GetProperty("Connected").GetValue(lap), "and plugged into his PC");
            Assert.IsTrue(((GameObject)lap.GetType().GetField("cable").GetValue(lap)).activeInHierarchy, "the cable runs to his PC");
            Assert.IsTrue((bool)termMb.GetType().GetProperty("Copied").GetValue(termMb), "Ren's files copied to her laptop");
            Assert.AreEqual("Copy successful.", (string)termMb.GetType().GetProperty("Status").GetValue(termMb));
            var display = (MonoBehaviour)lap.GetType().GetField("display").GetValue(lap);
            StringAssert.Contains("always with you", (string)display.GetType().GetProperty("Text").GetValue(display), "Ren types to her on her laptop");
            var slot = Of("CutsceneSlot").Single();
            Assert.AreEqual(0, (int)slot.GetType().GetProperty("Plays").GetValue(slot), "no slot card after the copy (user, 2026-11-15: the closing cutscene is the outro)");
            Assert.IsFalse((bool)slot.GetType().GetProperty("Playing").GetValue(slot), "and it ended");
            Assert.That(movedBy, Is.LessThan(0.0001f), "the malfunction is on the screen: the computer doesn't shake");
            float darkest = (float)termMb.GetType().GetProperty("LowestGain").GetValue(termMb);
            Assert.That(darkest, Is.InRange(0.3f, 0.7f), "the picture sank in the brownout -- but never cut out");
            Assert.That((float)termMb.GetType().GetProperty("SmallestRaster").GetValue(termMb), Is.LessThan(0.95f), "and shrank inward on the tube");
            Assert.IsTrue(hung, "it hung: the cursor stopped");
            Assert.IsFalse(lightsSurged, "the house's lights never surged");
            Assert.IsTrue(thought, "Chiro's inner voice over the chat");
            Assert.IsTrue(failing, "the machine fails after \"I think the computer pulled me in.\"");
            Assert.That(leanedTo, Is.InRange(0.45f, 0.55f), "she leans in to the screen: half the distance, twice the size");
            Assert.That(Vector3.Distance(Camera.main.transform.position, player.transform.position + Vector3.up * (float)pc.GetType().GetProperty("StandingEye").GetValue(pc)), Is.LessThan(0.03f), "she sat back before the end");
            Assert.That((float)pc.GetType().GetField("seated").GetValue(pc), Is.GreaterThan(0.95f), "she is still in his chair");
            var photoBack = Of("Pickup").SingleOrDefault(q => q.name == "Clue_FamilyPhoto");
            Assert.IsNotNull(photoBack, "the family photo is back on the hall table");
            Assert.That((float)front.GetType().GetField("open").GetValue(front), Is.LessThan(0.01f), "the front door stays shut");
            Assert.IsFalse((bool)Prop("Running"), $"the tour should end in Ren's room (beat: {Prop("BeatName")})");
            var p = player.transform.position;
            Assert.That(p.x, Is.LessThan(-1.35f), $"in Ren's room, is at {p}");
            Assert.That(p.y, Is.InRange(3.1f, 3.35f), $"on Ren's floor, is at {p}");
            Assert.IsTrue(player.GetComponent<CharacterController>().enabled, "walking should be handed back");
            Assert.IsFalse((bool)pc.GetType().GetField("driven").GetValue(pc), "the player should no longer be driven");
        }
        finally { Time.timeScale = 1f; }
    }

    /// Does the tour's current task the way the player's dwell (or E) would: the house key ->
    /// selected in the tray; a door -> opened; an item -> picked up and kept; the fuse box ->
    /// opened, and its task done (FusePuzzle.SolveAll).
    static IEnumerator DoTask(MonoBehaviour tour)
    {
        var target = tour.GetType().GetProperty("TaskTarget").GetValue(tour) as Component;
        if (target == null) yield break;
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        bool Open() => (bool)it.GetProperty("Open").GetValue(null);
        switch (target.GetType().Name)
        {
            case "Door":
                if ((float)target.GetType().GetField("target").GetValue(target) < 0.5f) target.SendMessage("Toggle");
                break;
            case "Pickup":
                if (target.GetComponent("FramedPhoto") != null)
                {
                    // the family photo: picked up, its glass wiped, Ren pointed out, put back
                    // (its own test: FamilyPhotoWithTheGaze)
                    if (!Open()) inv.SendMessage("PickUp", target);
                    yield return null;
                    var view = it.GetProperty("Photo").GetValue(inv);
                    view.GetType().GetMethod("SolveAll").Invoke(view, null);
                    yield return Until(() => !Open(), 6f);
                }
                else if ((it.GetField("items").GetValue(inv) as IList).Contains(target)) it.GetMethod("Select").Invoke(inv, new object[] { target });
                else
                {
                    if (!Open()) inv.SendMessage("PickUp", target);
                    yield return null;
                    inv.SendMessage("Primary");   // KEEP
                }
                break;
            case "Computer":
                target.SendMessage("Use");   // switched on
                break;
            case "ScreenButton":
                target.SendMessage("Use");   // Copy (the walk's task points at it; Delete: DeleteBlacksOutHisScreen)
                break;
            case "ChiroBag":
                target.SendMessage("Use");   // opened: the laptop comes out
                break;
            case "ChiroLaptop":
                if (!Open()) target.SendMessage("Use");
                yield return Until(Open, 3f);
                yield return null;
                var cable = it.GetProperty("Cable").GetValue(inv);
                cable.GetType().GetMethod("SolveAll").Invoke(cable, null);   // its own test: CableWithTheGaze
                yield return Until(() => !Open(), 6f);
                break;
            case "FuseBox":
                if ((bool)target.GetType().GetProperty("Solved").GetValue(target))
                {
                    target.SendMessage("Use");   // the job done: shutting it
                    yield return null;
                    break;
                }
                if (!Open()) target.SendMessage("Use");
                yield return Until(Open, 5f);
                yield return null;
                var box = it.GetProperty("Fuses").GetValue(inv);
                box.GetType().GetMethod("SolveAll").Invoke(box, null);   // the fuse, every room's lever (its own test: FuseBoxWithTheGaze)
                yield return Until(() => !Open(), 6f);
                break;
        }
        yield return null;
    }

    // ------------------------------------------------------------------ the two routes

    /// Route B picked on the title (PresetRoute, as StartScreen sets it), from the hall (room key):
    /// the fuse box, the front door eased to, the photo -- then, after her breath, the walk goes down
    /// the hall: the basement door, Ren's note, Dad's statement, his log and the cable (each by a
    /// resting gaze, then KEEP; Chiro's thought follows), back up through the back hall -- and the
    /// chapter goes on from the stairs as Route A does: Ren's door, then his room's first clue, with
    /// Dad's four finds kept.
    [UnityTest]
    public IEnumerator RouteBGoesThroughTheBasementAndRejoins()
    {
        Runtime("GuidedTour").GetField("PresetRoute").SetValue(null, "B");
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        var player = GameObject.Find("Player");
        var pc = Of("PlayerController").Single();
        var inv = Of("Inventory").Single();
        var gaze = pc.GetType().GetField("GazeOverride");
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        System.Func<bool> Open = () => (bool)inv.GetType().GetProperty("Open").GetValue(null);
        var kept = inv.GetType().GetField("items").GetValue(inv) as IList;
        var basement = Of("Door").Single(d => d.name == "Basement door");
        var finds = new[] { ("The note", "Secret_RensNote"), ("The statement", "Secret_DadStatement"), ("The repair log", "Secret_RepairLog"), ("The cable", "Workshop_NullModemCable") };
        var dads = finds.Select(f => Of("Pickup").Single(q => q.name == f.Item2)).ToArray();   // (kept, they leave the world)
        Time.timeScale = 6f;
        try
        {
            // the hall's tasks as the player would do them, up to the basement door
            float end = Time.unscaledTime + 120f;
            while (Time.unscaledTime < end && !((bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Basement door"))
            {
                if ((bool)Prop("AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("B", Prop("Route"), "the walk takes the route picked on the title");
            yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Basement door", 60f);
            Assert.AreEqual("Basement door", Prop("BeatName"));
            var doorBox = basement.GetComponentInChildren<Renderer>().bounds.center;
            yield return GazeToward(gaze, () => doorBox, () => (float)basement.GetType().GetField("target").GetValue(basement) >= 0.5f, 30f);
            gaze.SetValue(null, null);
            Assert.That((float)basement.GetType().GetField("target").GetValue(basement), Is.GreaterThanOrEqualTo(0.5f), "a gaze resting on the basement door opens it");

            foreach (var (beat, name) in finds)
            {
                yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == beat, 120f);
                Assert.AreEqual(beat, Prop("BeatName"), $"the walk should wait for {name}");
                Assert.That(player.transform.position.y, Is.InRange(-1.9f, -1.7f), $"in the basement, is at {player.transform.position}");
                var item = dads[System.Array.FindIndex(finds, f => f.Item2 == name)];
                var c = item.GetComponent<Collider>().bounds.center;
                yield return GazeToward(gaze, () => c, Open, 30f);
                gaze.SetValue(null, null);
                Assert.IsTrue(Open(), $"a gaze resting on {name} should take it (hovered: {pc.GetType().GetProperty("Hovered").GetValue(pc)})");
                inv.SendMessage("Primary");
                yield return null;
                Assert.IsTrue(kept.Contains(item), $"KEEP should put {name} in the inventory");
                yield return Until(() => (string)Of("Voice").Single().GetType().GetProperty("Thought").GetValue(null) != "", 5f);
                Assert.That((string)Of("Voice").Single().GetType().GetProperty("Thought").GetValue(null), Is.Not.Empty, $"Chiro thinks something after {name}");
            }

            // back up, and on as Route A goes: Ren's door, then his room
            yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Landing", 180f);
            Assert.AreEqual("Landing", Prop("BeatName"), "Route B rejoins at Ren's door");
            Assert.That(player.transform.position.y, Is.InRange(3.1f, 3.35f), $"on the landing, is at {player.transform.position}");
            yield return DoTask(tour);
            yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Ren's note", 60f);
            Assert.AreEqual("Ren's note", Prop("BeatName"), "in Ren's room, his clues as on Route A");
            Assert.That(player.transform.position.x, Is.LessThan(-1.35f), "in Ren's room");
            for (int i = 0; i < dads.Length; i++) Assert.IsTrue(kept.Contains(dads[i]), $"{finds[i].Item2} came up with her");
        }
        finally { Time.timeScale = 1f; gaze.SetValue(null, null); }
    }

    /// The route is chosen in the hall (user, 2026-11-11, 2026-11-12): no route preset, at the family
    /// photo a gaze resting on Dad's note beside it takes it up; read (kept), the two ways come up at
    /// once (the photo left as it is); a gaze resting on BASEMENT takes the walk down to the
    /// basement door -- Route B.
    [UnityTest]
    public IEnumerator DadsNoteLeadsToTheBasement()
    {
        string beat = null;
        yield return ReadDadsNoteAndChoose(1, b => beat = b);
        Assert.AreEqual("Basement door", beat, "BASEMENT takes the walk to the basement door");
    }

    /// ... and a gaze resting on REN'S ROOM takes her straight up: no breath in the hall, the stairs,
    /// the climb, Ren's door -- Route A.
    [UnityTest]
    public IEnumerator DadsNoteCanLeadUpToRensRoom()
    {
        string beat = null;
        yield return ReadDadsNoteAndChoose(0, b => beat = b);
        Assert.AreEqual("Landing", beat, "REN'S ROOM takes the walk up the stairs to his door");
    }

    /// From the hall key to the family photo; Dad's note read by gaze and kept; the choice by gaze
    /// (`way` 0 Ren's room, 1 the basement); `reached` gets the next task's beat.
    static IEnumerator ReadDadsNoteAndChoose(int way, System.Action<string> reached)
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        var pc = Of("PlayerController").Single();
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        var gaze = pc.GetType().GetField("GazeOverride");
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        System.Func<bool> Open = () => (bool)it.GetProperty("Open").GetValue(null);
        System.Func<bool> Choosing = () => (bool)it.GetProperty("ChoiceOpen").GetValue(inv);
        var note = Of("Pickup").Single(q => q.name == "Secret_DadNote");
        Time.timeScale = 4f;
        try
        {
            float end = Time.unscaledTime + 90f;
            while (Time.unscaledTime < end && !((bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Family photo"))
            {
                if ((bool)Prop("AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            Assert.AreEqual("Family photo", Prop("BeatName"), "at the hall table");
            var c = note.GetComponent<Collider>().bounds.center;
            yield return GazeToward(gaze, () => c, Open, 20f);
            gaze.SetValue(null, null);
            Assert.IsTrue(Open(), $"a gaze resting on Dad's note takes it up (hovered: {pc.GetType().GetProperty("Hovered").GetValue(pc)})");
            inv.SendMessage("Primary");   // KEEP
            yield return null;
            Assert.IsTrue((bool)Prop("NoteRead"), "the note counts as read");
            yield return Until(Choosing, 5f);
            Assert.IsTrue(Choosing(), "reading Dad's note brings up the two ways at once");
            Assert.AreEqual("Which way", Prop("BeatName"));
            var at = (Vector2)it.GetMethod("TargetCentre").Invoke(inv, new object[] { way });
            gaze.SetValue(null, (Vector2?)at);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.IsTrue(Choosing(), "a quarter of a second isn't a choice");
            yield return Until(() => !Choosing(), 3f);
            Assert.IsFalse(Choosing(), "resting the gaze on a way chooses it");
            gaze.SetValue(null, null);
            Assert.AreEqual(way == 1 ? "B" : "A", Prop("Route"));
            if (way == 0)
            {
                yield return Until(() => (string)Prop("BeatName") != "Which way", 2f);
                Assert.AreEqual("Stairs", Prop("BeatName"), "straight to the stairs (no breath in the hall)");
            }
            yield return Until(() => (bool)Prop("AwaitingTask"), 90f);
            reached((string)Prop("BeatName"));
        }
        finally { Time.timeScale = 1f; gaze.SetValue(null, null); }
    }

    /// Nobody is stuck: a task the visitor doesn't do is done for them after autoSolveAfter (60 s;
    /// 3 s here) -- the fuse box, puzzle and all, from the hall with the gaze parked off it.
    [UnityTest]
    public IEnumerator AutoSolveFinishesAStuckTask()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        tour.GetType().GetField("autoSolveAfter").SetValue(tour, 3f);
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(-5000f, -5000f));   // looking at nothing
            yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Fuse box", 20f);
            Assert.AreEqual("Fuse box", Prop("BeatName"));
            yield return Until(() => (string)Prop("BeatName") != "Fuse box", 25f);
            Assert.AreNotEqual("Fuse box", Prop("BeatName"), "the fuse box was done for the visitor");
            Assert.That((int)Prop("AutoSolved"), Is.GreaterThanOrEqualTo(1));
            Assert.IsTrue((bool)Of("HouseLights").Single().GetType().GetField("lightsOn").GetValue(Of("HouseLights").Single()), "the power is back");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The developer's 1-7 (user, 2026-11-15; GuidedTour.SceneKeys): each jump picks the chapter up
    /// at its scene in a fresh house -- the street by the cab, the fuse box, the basement (Route B),
    /// Ren's door, his computer (seated, off), her bag, the credits (off in tests: the end screen).
    [UnityTest]
    public IEnumerator SceneKeysJumpToEachScene()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tourType = Runtime("GuidedTour");
        var cp = tourType.GetNestedType("Checkpoint");
        var keys = (System.Array)tourType.GetField("SceneKeys").GetValue(null);
        Assert.AreEqual(7, keys.Length, "seven scenes on 1-7");
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        gaze.SetValue(null, (Vector2?)new Vector2(-5000f, -5000f));   // looking at nothing
        try
        {
            (string name, string beat, bool task)[] expect =
            {
                ("Street", "Arrival", false), ("Hall", "Fuse box", true), ("Basement", "Back hall", false),
                ("Landing", "Landing", true), ("Computer", "Computer", true), ("Laptop", "Bag", true), ("Credits", null, false),
            };
            for (int i = 0; i < expect.Length; i++)
            {
                Assert.AreEqual(expect[i].name, keys.GetValue(i).ToString(), $"key {i + 1}");
                tourType.GetMethod("JumpToScene").Invoke(null, new[] { System.Enum.Parse(cp, expect[i].name) });
                yield return new WaitForSeconds(0.3f);   // the house reloads
                var tour = Of("GuidedTour").Single();
                System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
                if (expect[i].name == "Credits")
                {
                    var pm = Runtime("PauseMenu");
                    yield return Until(() => (bool)pm.GetProperty("EndOpen").GetValue(null), 5f);
                    Assert.IsTrue((bool)pm.GetProperty("EndOpen").GetValue(null), "7: the end screen (the credits are off in tests)");
                    continue;
                }
                if (expect[i].task) yield return Until(() => (bool)Prop("AwaitingTask"), 12f);
                else yield return Until(() => (string)Prop("BeatName") == expect[i].beat, 5f);
                Debug.Log($"[Test] {i + 1} {expect[i].name}: beat '{Prop("BeatName")}', task {Prop("AwaitingTask")}");
                Assert.AreEqual(expect[i].beat, Prop("BeatName"), $"{i + 1} {expect[i].name}");
                if (expect[i].task) Assert.IsTrue((bool)Prop("AwaitingTask"));
                Assert.IsFalse((bool)Runtime("StartScreen").GetProperty("Holding").GetValue(null), "no title");
                if (expect[i].name == "Basement") Assert.AreEqual("B", Prop("Route"));
                if (expect[i].name == "Computer")
                {
                    var pc = Of("Computer").Single();
                    Assert.IsFalse((bool)pc.GetType().GetProperty("On").GetValue(pc), "his PC still off");
                    var pl = Of("PlayerController").Single();
                    Assert.AreEqual(1f, (float)pl.GetType().GetField("seated").GetValue(pl), 0.01f, "in his chair");
                }
            }
        }
        finally { gaze.SetValue(null, null); }
    }

    /// Enter and the developer's → (user, 2026-12-03; they were → and Shift+→): Enter does the fuse box task at once (not
    /// counted as the visitor's auto-solve); → isn't taken with a task up, and between tasks
    /// runs the game at 8x until the next one (the photo), then back to 1x.
    [UnityTest]
    public IEnumerator DevKeysSkipTheTaskAndFastForward()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        System.Func<string, bool> Call = n => (bool)tour.GetType().GetMethod(n).Invoke(tour, null);
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(-5000f, -5000f));   // looking at nothing
            yield return Until(() => (bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Fuse box", 20f);
            Assert.IsFalse(Call("FastForward"), "no fast forward with a task up");
            Assert.IsTrue(Call("SkipTask"));
            yield return Until(() => !(bool)Prop("AwaitingTask"), 8f);
            Assert.IsFalse((bool)Prop("AwaitingTask"), "the fuse box was done by the key");
            Assert.AreEqual(0, (int)Prop("AutoSolved"), "a skip isn't the visitor's auto-solve");
            Assert.IsTrue((bool)Of("HouseLights").Single().GetType().GetField("lightsOn").GetValue(Of("HouseLights").Single()), "the power is back");
            Assert.IsTrue(Call("FastForward"));
            Assert.AreEqual(8f, Time.timeScale, 0.01f);
            float t0 = Time.realtimeSinceStartup, g0 = Time.time;
            yield return Until(() => (bool)Prop("AwaitingTask"), 15f);
            float real = Time.realtimeSinceStartup - t0, game = Time.time - g0;
            Debug.Log($"[Test] fast forward to '{Prop("BeatName")}': {game:0.0} s of the walk in {real:0.0} s");
            Assert.IsTrue((bool)Prop("AwaitingTask"), "stopped at the next task");
            Assert.IsFalse((bool)Prop("FastForwarding"));
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "back to normal speed");
            Assert.Greater(game, real * 3f, "it ran fast");
            Assert.IsTrue(Call("SkipTask"));
            yield return Until(() => !(bool)Prop("AwaitingTask"), 12f);
            Assert.IsFalse((bool)Prop("AwaitingTask"), "the next task skipped too");
        }
        finally { gaze.SetValue(null, null); Time.timeScale = 1f; }
    }

    /// The end of the visit (user, 2026-11-14): after Ren's last message on her laptop the picture
    /// and the sound fade to black, no reticle, and about 30 s after the message the house goes back
    /// to the title for the next visitor, its sound up again. From the developer's L, every task done
    /// for the visitor (auto-solve), at 6x; the times are the game's own, shortened here.
    [UnityTest]
    public IEnumerator TheVisitEndsInBlackAndReturnsToTheTitle()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tourType = Of("GuidedTour").Single().GetType();
        var fadeF = tourType.GetField("EndFadeSeconds"); var toTitleF = tourType.GetField("EndToTitleSeconds");
        float fadeWas = (float)fadeF.GetValue(null), toTitleWas = (float)toTitleF.GetValue(null);
        Assert.AreEqual(30f, toTitleWas, "back to the title 30 s after the last message");
        tourType.GetMethod("JumpToLaptop").Invoke(null, null);
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        tour.GetType().GetField("autoSolveAfter").SetValue(tour, 1f);
        fadeF.SetValue(null, 3f); toTitleF.SetValue(null, 14f);
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        Time.timeScale = 6f;
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(-5000f, -5000f));
            yield return Until(() => (string)Prop("BeatName") == "The end", 120f);
            Assert.AreEqual("The end", Prop("BeatName"), "the visit reached its end");
            Assert.IsTrue((bool)tourType.GetProperty("Ending").GetValue(null), "the end is under way");
            StringAssert.Contains("always with you", (string)Of("LaptopScreen").Single().GetType().GetProperty("Text").GetValue(Of("LaptopScreen").Single()), "after Ren's last message");
            yield return new WaitForSeconds(3.5f);
            Assert.That(AudioListener.volume, Is.LessThan(0.01f), "the sound faded out with the picture");
            Assert.That((float)tour.GetType().GetField("fade", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(tour), Is.GreaterThan(0.99f), "black");
            Assert.IsTrue(tour != null, "still black, not yet the title");
            // (user, 2026-11-15) not back to the title by itself: the end screen, RESTART or EXIT
            var pm = Runtime("PauseMenu");
            bool EndUp() => (bool)pm.GetProperty("EndOpen").GetValue(null);
            yield return Until(EndUp, 20f);
            Assert.IsTrue(EndUp(), "the end screen");
            yield return new WaitForSecondsRealtime(3f);
            Assert.IsTrue(tour != null && EndUp(), "it waits: no return to the title by itself");
            var menu = pm.GetProperty("Instance").GetValue(null);
            gaze.SetValue(null, (Vector2?)(Vector2)pm.GetMethod("EndButtonCentre").Invoke(menu, new object[] { false }));   // RESTART
            yield return Until(() => tour == null, 5f);
            Assert.IsTrue(tour == null, "RESTART by gaze reloaded the house");
            yield return null;
            Assert.IsTrue((bool)Runtime("StartScreen").GetProperty("Holding").GetValue(null), "back on the title");
            Assert.IsFalse((bool)tourType.GetProperty("Ending").GetValue(null));
            Assert.IsFalse(EndUp());
            Assert.That(AudioListener.volume, Is.EqualTo((float)Runtime("GameVolume").GetProperty("Master").GetValue(null)).Within(0.001f), "the sound is back");
        }
        finally
        {
            Time.timeScale = 1f; gaze.SetValue(null, null);
            fadeF.SetValue(null, fadeWas); toTitleF.SetValue(null, toTitleWas);
            Runtime("StartScreen").GetField("Skip").SetValue(null, true);
            AudioListener.volume = 1f;
        }
    }

    /// The two cutscenes (user, 2026-11-14; Cutscene): START by gaze fades the title and the opening
    /// plays over black -- its picture moving, its sound heard, the house's sound down under it, the
    /// chapter waiting; skipped (the operator's Enter), the street comes up and the house's sound
    /// with it. At the end of the visit (from L), after the fade to black, the closing plays; skipped,
    /// the house reloads to the title, the sound back. Pictures: Snapshots/ui_cutscene_opening|closing.png.
    [UnityTest]
    public IEnumerator CutscenesOpenAndCloseTheVisit()
    {
        var cs = Runtime("Cutscene");
        var t = Runtime("StartScreen");
        cs.GetField("Skip").SetValue(null, false);
        t.GetField("Skip").SetValue(null, false);
        System.IO.Directory.CreateDirectory("Snapshots");
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(1f);
        bool Holding() => (bool)t.GetProperty("Holding").GetValue(null);
        bool Playing() => (bool)cs.GetProperty("Playing").GetValue(null);
        object Current() => cs.GetProperty("Current").GetValue(null);
        object P(object o, string n) => o.GetType().GetProperty(n).GetValue(o);
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        var tourType = Of("GuidedTour").Single().GetType();
        var fadeF = tourType.GetField("EndFadeSeconds");
        float fadeWas = (float)fadeF.GetValue(null);
        try
        {
            // the opening, after START
            Assert.IsTrue(Holding(), "the title is up");
            var start = (Vector2)t.GetProperty("StartCentre").GetValue(t.GetProperty("Instance").GetValue(null));
            gaze.SetValue(null, (Vector2?)start);
            yield return Until(Playing, 6f);
            gaze.SetValue(null, null);
            Assert.IsTrue(Playing(), "START began the opening cutscene");
            Assert.AreEqual("Start_Cutscene_Subtitles", P(Current(), "Id"));
            yield return Until(() => Current() != null && (string)P(Current(), "Stage") == "playing", 6f);
            Assert.AreEqual("playing", P(Current(), "Stage"), "it plays");
            yield return new WaitForSecondsRealtime(3.5f);
            ScreenCapture.CaptureScreenshot("Snapshots/ui_cutscene_opening.png");
            var op = Current();
            Assert.That((long)P(op, "FrameShown"), Is.GreaterThan(60), "its picture moves");
            Assert.That((float)P(op, "Heard"), Is.GreaterThan(0.05f), "its sound is heard");
            Assert.That(AudioListener.volume, Is.LessThan(0.05f), "the house's sound is down under it");
            Assert.IsTrue(Holding(), "the chapter waits under it");
            Assert.AreNotEqual("Arrival", Of("GuidedTour").Single().GetType().GetProperty("BeatName").GetValue(Of("GuidedTour").Single()));
            op.GetType().GetMethod("Next").Invoke(op, null);   // the operator's Enter
            yield return Until(() => !Holding(), 4f);
            Assert.IsFalse(Holding(), "skipped: the chapter begins");
            Assert.IsTrue((bool)P(op, "WasSkipped"));
            yield return new WaitForSecondsRealtime(2.6f);
            Assert.That(AudioListener.volume, Is.GreaterThan(0.99f), "the house's sound came back with the street");

            // the closing, at the end of the visit
            tourType.GetMethod("JumpToLaptop").Invoke(null, null);
            yield return new WaitForSeconds(0.3f);
            var tour = Of("GuidedTour").Single();
            tour.GetType().GetField("autoSolveAfter").SetValue(tour, 1f);
            fadeF.SetValue(null, 3f);
            gaze.SetValue(null, (Vector2?)new Vector2(-5000f, -5000f));
            Time.timeScale = 6f;
            yield return Until(() => Playing() && (string)P(Current(), "Id") == "Closing_Cutscene_Subtitles", 150f);
            Time.timeScale = 1f;
            Assert.IsTrue(Playing(), "the closing cutscene plays at the end");
            Assert.IsTrue((bool)tourType.GetProperty("Ending").GetValue(null), "after the visit's end");
            yield return new WaitForSecondsRealtime(4f);
            ScreenCapture.CaptureScreenshot("Snapshots/ui_cutscene_closing.png");
            var cl = Current();
            Assert.That((long)P(cl, "FrameShown"), Is.GreaterThan(60), "its picture moves");
            Assert.That((float)P(cl, "Heard"), Is.GreaterThan(0.02f), "its sound is heard");
            Assert.That(AudioListener.volume, Is.LessThan(0.01f), "the house is silent");
            Assert.IsTrue(tour != null, "not the title yet");
            cl.GetType().GetMethod("Next").Invoke(cl, null);
            // then the credits (user, 2026-11-15), over the black
            var cr = Runtime("Credits");
            bool Rolling() => (bool)cr.GetProperty("Playing").GetValue(null);
            yield return Until(Rolling, 6f);
            Assert.IsTrue(Rolling(), "the credits roll after the closing cutscene");
            yield return new WaitForSecondsRealtime(4f);
            ScreenCapture.CaptureScreenshot("Snapshots/ui_credits.png");
            yield return null;
            Assert.IsTrue(tour != null, "not the title during the credits");
            var roll = Object.FindAnyObjectByType(cr) as MonoBehaviour;
            roll.GetType().GetMethod("Next").Invoke(roll, null);   // the operator's Enter
            // the end screen (user, 2026-11-15): RESTART or EXIT
            var pm = Runtime("PauseMenu");
            bool EndUp() => (bool)pm.GetProperty("EndOpen").GetValue(null);
            yield return Until(EndUp, 10f);
            Assert.IsTrue(EndUp(), "RESTART / EXIT after the credits");
            Assert.IsTrue(tour != null, "not back to the title by itself");
            var menu = pm.GetProperty("Instance").GetValue(null);
            var restartAt = (Vector2)pm.GetMethod("EndButtonCentre").Invoke(menu, new object[] { false });
            gaze.SetValue(null, (Vector2?)(restartAt + new Vector2(0f, 400f)));   // on neither, for the picture
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot("Snapshots/ui_end_screen.png");
            yield return null;
            gaze.SetValue(null, (Vector2?)restartAt);
            yield return Until(() => tour == null, 5f);
            Assert.IsTrue(tour == null, "RESTART reloaded the house");
            yield return null;
            Assert.IsTrue(Holding(), "back on the title");
            Assert.That(AudioListener.volume, Is.EqualTo((float)Runtime("GameVolume").GetProperty("Master").GetValue(null)).Within(0.001f), "the sound is back, at the visitor's volume");
        }
        finally
        {
            Time.timeScale = 1f; gaze.SetValue(null, null);
            fadeF.SetValue(null, fadeWas);
            t.GetField("Skip").SetValue(null, true);
            cs.GetField("Skip").SetValue(null, true);
            AudioListener.volume = 1f;
        }
    }

    /// The talk's reply choices (V2, Terminal.ReplyChoices): at Chiro's line 5 two replies come up on
    /// his screen; a gaze resting on the second picks it, and it is typed as her line.
    [UnityTest]
    public IEnumerator RepliesAreChosenByGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var zones = Of("RoomZones").Single();
        var list = (IList)zones.GetType().GetField("zones").GetValue(zones);
        var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == "Ren's room");
        Of("GuidedTour").Single().GetType().GetMethod("JumpTo").Invoke(null, new[] { zone });
        yield return new WaitForSeconds(0.3f);
        var tour = Of("GuidedTour").Single();
        var term = Of("Terminal").Single();
        var pc = Of("PlayerController").Single();
        var gaze = pc.GetType().GetField("GazeOverride");
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        Time.timeScale = 4f;
        try
        {
            float end = Time.unscaledTime + 150f;
            var keys = (IList)term.GetType().GetProperty("ReplyButtons").GetValue(term);
            System.Func<bool> live = () => (bool)term.GetType().GetProperty("RepliesLive").GetValue(term);
            System.Func<int> replied = () => (int)term.GetType().GetProperty("Replied").GetValue(term);
            while (Time.unscaledTime < end && !((string)Prop("BeatName") == "Reply" && keys.Count > 0))
            {
                if ((bool)Prop("AwaitingTask")) yield return DoTask(tour);
                yield return null;
            }
            // (user, 2026-11-13) reading picks nothing: the replies are text, their SAY pads stay off
            // for the reading time -- eyes resting on the first pad all that time don't pick it
            Assert.AreEqual(2, keys.Count, "two replies on the screen");
            Assert.IsFalse(live(), "the pads are off while the visitor reads");
            float offered = Time.time;
            var firstPad = ((Component)keys[0]).transform.position;
            // the CRT's picture while reading, and with the pads on (Snapshots/ui_reply_pads_*.png)
            void SaveScreen(string name)
            {
                var tex = term.GetType().GetField("tex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(term) as Texture2D;
                if (tex) System.IO.File.WriteAllBytes($"Snapshots/ui_reply_pads_{name}.png", tex.EncodeToPNG());
                ScreenCapture.CaptureScreenshot($"Snapshots/x_reply_pads_{name}.png");
            }
            yield return null;
            SaveScreen("reading");
            while (!live() && Time.unscaledTime < end)
            {
                gaze.SetValue(null, (Vector2?)(Vector2)Camera.main.WorldToScreenPoint(firstPad));
                yield return null;
            }
            float read = Time.time - offered;
            Assert.AreEqual(-1, replied(), "nothing is picked in the reading time");
            Assert.That(read, Is.GreaterThan(2.4f), $"the pads came on after {read:0.0} s");
            gaze.SetValue(null, null);
            yield return Until(() => (bool)Prop("AwaitingTask"), 5f);
            Assert.AreEqual("Reply", Prop("BeatName"), "the talk offers Chiro's replies");
            // the two pads' boxes don't overlap
            // (in the monitor's own axes: the glass is turned and tilted)
            var k0 = ((Component)keys[0]).GetComponent<BoxCollider>(); var k1 = ((Component)keys[1]).GetComponent<BoxCollider>();
            float bottom0 = k0.transform.localPosition.y - k0.size.y / 2f, top1 = k1.transform.localPosition.y + k1.size.y / 2f;
            Assert.That(bottom0 - top1, Is.GreaterThan(0.002f), $"the SAY pads' boxes overlap (gap {bottom0 - top1:0.000} m)");
            SaveScreen("live");
            yield return null;
            Assert.AreEqual(2, keys.Count, "two replies on the screen");
            var second = ((Component)keys[1]).GetComponent<Collider>().bounds.center;
            for (float t = 0; t < 4f && (int)term.GetType().GetProperty("Replied").GetValue(term) < 0; t += Time.unscaledDeltaTime)
            {
                gaze.SetValue(null, (Vector2?)(Vector2)Camera.main.WorldToScreenPoint(second));
                yield return null;
            }
            gaze.SetValue(null, null);
            Assert.AreEqual(1, (int)term.GetType().GetProperty("Replied").GetValue(term), "resting on the second reply picks it");
            string other = (string)term.GetType().GetMethod("Alternative").Invoke(null, new object[] { 5 });
            yield return Until(() => ((string)term.GetType().GetProperty("Text").GetValue(term)).Replace("\n", " ").Contains("nineteen"), 20f);
            StringAssert.Contains("nineteen", ((string)term.GetType().GetProperty("Text").GetValue(term)).Replace("\n", " "), $"her line is the reply picked ({other})");
        }
        finally { Time.timeScale = 1f; gaze.SetValue(null, null); }
    }

    /// Route B's camera, from the hall to Ren's door at a steady 60 fps: no turn-rate or eye jumps
    /// between frames, and on its own beats no surface within 20 cm of the eye (the basement stair
    /// wall's end once swept through the view).
    [UnityTest]
    public IEnumerator RouteBViewIsSmooth()
    {
        Runtime("GuidedTour").GetField("PresetRoute").SetValue(null, "B");
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return JumpToHall();
        var tour = Of("GuidedTour").Single();
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        float Yaw() => (float)t.GetProperty("Yaw").GetValue(pc);
        float Pitch() => (float)t.GetProperty("Pitch").GetValue(pc);
        var gaze = t.GetField("GazeOverride");
        var routeB = new[] { "Back hall", "Basement door", "Top of the stairs", "Down the stairs", "Dad's workshop", "To the workbench", "The note",
            "To Dad's desk", "The statement", "The repair log", "To the JUNK box", "The cable", "What Dad knew", "Back upstairs", "Stairs" };
        Time.captureDeltaTime = 1f / 60f;
        var worst = new System.Collections.Generic.Dictionary<string, (float turn, float eye)>();
        string tooClose = null;
        var cam = Camera.main.transform;
        // the way up from the basement to Ren's door is one walk (user, 2026-11-13): no standing still
        float still = 0f, longestStill = 0f; string stillAt = "";
        var landing = new Vector3(-0.597f, 0f, -0.368f);
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));
            float lastYaw = Yaw(), lastPitch = Pitch(), yawRate = 0f, pitchRate = 0f;
            Vector3 lastEye = cam.position, eyeVel = Vector3.zero;
            int frame = 0;
            float start = Time.time;
            while (Time.time - start < 600f && !((bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Landing"))
            {
                yield return null;
                if ((bool)Prop("AwaitingTask") && (string)Prop("BeatName") == "Landing") break;   // back at Ren's door: Route B is done
                if ((bool)Prop("AwaitingTask"))
                {
                    yield return DoTask(tour);
                    lastYaw = Yaw(); lastPitch = Pitch(); lastEye = cam.position; frame = 0;
                    continue;
                }
                float dt = Time.deltaTime;
                float yr = Mathf.DeltaAngle(lastYaw, Yaw()) / dt, pr = (Pitch() - lastPitch) / dt;
                lastYaw = Yaw(); lastPitch = Pitch();
                var ev = (cam.position - lastEye) / dt; lastEye = cam.position;
                string beat = (string)Prop("BeatName");
                if (++frame > 3 && System.Array.IndexOf(routeB, beat) >= 0)
                {
                    worst.TryGetValue(beat, out var w);
                    worst[beat] = (Mathf.Max(w.turn, Mathf.Max(Mathf.Abs(yr - yawRate), Mathf.Abs(pr - pitchRate))), Mathf.Max(w.eye, (ev - eyeVel).magnitude));
                    if (tooClose == null)
                        foreach (var c in Physics.OverlapSphere(cam.position, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                            if (c.gameObject != pc.gameObject) { tooClose = $"{c.name} within 20 cm of the eye at {cam.position} (beat {beat})"; break; }
                }
                yawRate = yr; pitchRate = pr; eyeVel = ev;
                var feet = pc.transform.position;
                if ((beat == "Back upstairs" || beat == "Stairs") && frame > 3 && new Vector2(feet.x - landing.x, feet.z - landing.z).magnitude > 0.35f)
                {
                    still = new Vector2(ev.x, ev.z).magnitude < 0.06f ? still + dt : 0f;
                    if (still > longestStill) { longestStill = still; stillAt = $"{feet} (beat {beat})"; }
                }
            }
            Debug.Log($"[RouteBViewIsSmooth] longest stop on the way up: {longestStill:0.00} s at {stillAt}");
            Assert.That(longestStill, Is.LessThan(0.25f), $"the walk up to Ren's door stops at {stillAt}");
            Assert.AreEqual("Landing", Prop("BeatName"), "Route B should come back up to Ren's door");
            Assert.AreEqual("B", Prop("Route"));
        }
        finally { Time.captureDeltaTime = 0f; gaze.SetValue(null, null); }
        var report = string.Join("\n", worst.Select(kv => $"  {kv.Key,-18} turn {kv.Value.turn,6:0.0} deg/s per frame   eye {kv.Value.eye,5:0.000} m/s per frame"));
        Debug.Log("[RouteBViewIsSmooth]\n" + report);
        Assert.That(worst.Count, Is.GreaterThan(10), "Route B's beats were measured:\n" + report);
        Assert.IsNull(tooClose, "the view clips into the house");
        foreach (var kv in worst)
        {
            Assert.That(kv.Value.turn, Is.LessThan(8f), "turn rate jumps between frames:\n" + report);
            Assert.That(kv.Value.eye, Is.LessThan(0.25f), "the eye jolts:\n" + report);
        }
    }

    static IEnumerator JumpToHall()
    {
        var zones = Of("RoomZones").Single();
        var list = (System.Collections.IList)zones.GetType().GetField("zones").GetValue(zones);
        var zone = list.Cast<object>().Single(z => (string)z.GetType().GetField("name").GetValue(z) == "Front hall");
        Of("GuidedTour").Single().GetType().GetMethod("JumpTo").Invoke(null, new[] { zone });
        yield return new WaitForSeconds(0.3f);   // the house reloads
    }

    /// Rests the scripted gaze on a world point, following it on screen; while it's off screen the
    /// gaze rests on the screen edge toward it (the view turns that way), until `done`.
    static IEnumerator GazeToward(System.Reflection.FieldInfo gaze, System.Func<Vector3> world, System.Func<bool> done, float unscaledSeconds)
    {
        float end = Time.unscaledTime + unscaledSeconds;
        while (!done() && Time.unscaledTime < end)
        {
            var cam = Camera.main;
            var v = cam.WorldToViewportPoint(world());
            bool on = v.z > 0 && v.x > 0.15f && v.x < 0.85f && v.y > 0.12f && v.y < 0.88f;
            if (on) { var sp = cam.WorldToScreenPoint(world()); gaze.SetValue(null, (Vector2?)new Vector2(sp.x, sp.y)); }
            else
            {
                var local = cam.transform.InverseTransformPoint(world());
                gaze.SetValue(null, (Vector2?)new Vector2(local.x > 0 ? Screen.width * 0.98f : Screen.width * 0.02f, Screen.height * 0.5f));
            }
            yield return null;
        }
    }

    /// Gaze assist round Ren's note: near it the eye pointer leans toward the note by at most
    /// assistPull of the way; it slows down there (leaving the note, or on it) but is never held
    /// back on its way in; away from it the pointer is the gaze.
    [UnityTest]
    public IEnumerator EyePointerSlowsAndLeansNearTheNote() => GazeAssist("Hint_StickyNote", new Vector3(-3.143f, 3.23f, -0.627f));

    /// The same gaze assist round the cream book on Ren's shelf, from the user's pose there.
    [UnityTest]
    public IEnumerator EyePointerSlowsAndLeansNearTheBook() => GazeAssist("Item_CreamBook", new Vector3(-2.791f, 3.23f, -0.857f));

    /// The gaze assist checks for one item, seen from `feet`.
    static IEnumerator GazeAssist(string item, Vector3 feet)
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var note = Of("Pickup").Single(p => p.name == item);
        Assert.IsTrue((bool)note.GetType().GetField("gazeAssist").GetValue(note), $"{item} should have the gaze assist on");
        var box = note.GetComponent<BoxCollider>().bounds;
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        var gaze = t.GetField("GazeOverride");
        System.Func<Vector2> Aim = () => (Vector2)t.GetProperty("AimScreenPoint").GetValue(pc);
        // stand in Ren's room, looking at the item
        var d = box.center - (feet + Vector3.up * (float)t.GetField("eyeHeight").GetValue(pc));
        t.GetMethod("Teleport").Invoke(pc, new object[] { feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg });
        var cam = Camera.main;
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            // let the player settle onto the floor (the note shifts on screen) with a resting gaze
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));
            yield return Frames(30);
            Vector2 c = cam.WorldToScreenPoint(box.center);
            float itemR = Vector2.Distance(c, cam.WorldToScreenPoint(box.center + cam.transform.up * box.extents.magnitude * 0.7f));
            float pull = (float)t.GetField("assistPull").GetValue(pc);

            // 1. resting beside the note, far enough off that the lean leaves the pointer beside
            //    it: the pointer leans toward the note, within assistPull
            float off = itemR + 0.06f * Screen.height;   // a fixed way past the item's edge: deep in the region for any item size
            var raw = c + Vector2.right * off;
            gaze.SetValue(null, (Vector2?)raw);
            yield return Frames(90);
            c = cam.WorldToScreenPoint(box.center);
            var lean = Aim() - raw;
            Assert.That(Vector2.Dot(lean.normalized, (c - raw).normalized), Is.GreaterThan(0.95f), $"the pointer should lean toward the note (lean {lean})");
            Assert.That(lean.magnitude, Is.InRange(1f, pull * off + 1f), $"the lean should stay within assistPull ({lean.magnitude:0.0} px of {off:0.0})");
            Assert.That((float)t.GetProperty("AssistWeight").GetValue(pc), Is.GreaterThan(0.5f), "the gaze is deep in the low-speed region");
            Assert.IsNull(t.GetProperty("Hovered").GetValue(pc), "a gaze this far off: the lean leaves the pointer beside the note");

            // 2. a quick glance at the note from outside the region (0.2 s): the pointer lands on
            //    it with the gaze (slowing it on the way in held it back at the region's edge, as
            //    if the note pushed it away)
            var start = c + Vector2.up * 0.25f * Screen.height;   // inside the calm zone: no turning
            gaze.SetValue(null, (Vector2?)start);
            yield return Frames(20);
            for (int i = 1; i <= 12; i++) { gaze.SetValue(null, (Vector2?)Vector2.Lerp(start, c, i / 12f)); yield return null; }
            yield return Frames(6);
            float landed = Vector2.Distance(Aim(), (Vector2)cam.WorldToScreenPoint(box.center));
            Assert.That(landed, Is.LessThan(itemR), $"the pointer should land on the note with the gaze ({landed:0} px off, note radius {itemR:0} px)");

            // 3. looking off it, within the region: the pointer leaves slowly, then arrives (leaning)
            var from = Aim(); raw = c + Vector2.right * (itemR + 0.03f * Screen.height);
            gaze.SetValue(null, (Vector2?)raw);
            yield return Frames(6);
            float covered = Vector2.Distance(from, Aim()) / Vector2.Distance(from, raw);
            Assert.That(covered, Is.LessThan(0.6f), $"leaving the note the pointer should move slowly (covered {covered:P0} in 0.1 s)");
            yield return Frames(90);
            Assert.That(Vector2.Distance(Aim(), raw), Is.LessThan(pull * Vector2.Distance(raw, c) + 1f), "it should still arrive (leaning)");

            // 4. away from the note: the pointer is the gaze
            raw = c + Vector2.up * 0.25f * Screen.height;
            gaze.SetValue(null, (Vector2?)raw);
            yield return Frames(15);
            Assert.That(Vector2.Distance(Aim(), raw), Is.LessThan(0.5f), "outside the region the pointer is the gaze");
            Assert.That((float)t.GetProperty("AssistWeight").GetValue(pc), Is.EqualTo(0f));
        }
        finally { Time.captureDeltaTime = 0f; gaze.SetValue(null, null); }
    }

    /// The item viewer runs on the same gaze as the world (GazeOverride: the Tobii bridge, the
    /// scripted gaze): resting it on KEEP keeps the note, on PUT BACK (from the tray) puts it
    /// back, and the reticle's dwell follows the button's. (The viewer read the mouse only.)
    [UnityTest]
    public IEnumerator KeepAndPutBackWorkWithTheGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var note = Of("Pickup").Single(p => p.name == "Hint_StickyNote");
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        bool Open() => (bool)it.GetProperty("Open").GetValue(null);
        int Kept() => (it.GetField("items").GetValue(inv) as System.Collections.ICollection).Count;
        float Dwell() => (float)it.GetProperty("Dwell01").GetValue(inv);
        Vector2 Button(int i) => (Vector2)it.GetMethod("TargetCentre").Invoke(inv, new object[] { i });
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));
            inv.SendMessage("PickUp", note);
            yield return null;
            Assert.IsTrue(Open(), "picking up opens the viewer");

            gaze.SetValue(null, (Vector2?)Button(0));   // KEEP (2/3 s, like the menus)
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Open(), "0.3 s is too early");
            Assert.That(Dwell(), Is.InRange(0.25f, 0.75f), "the reticle's dwell should follow KEEP's");
            Assert.That((Vector2)it.GetProperty("PointerPosition").GetValue(inv), Is.EqualTo(Button(0)), "the reticle should be at the gaze");
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(Open(), "resting the gaze on KEEP for 2/3 s should keep the note");
            Assert.That(Kept(), Is.EqualTo(1));

            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));
            yield return null;
            inv.SendMessage("Review", note);
            yield return null;
            gaze.SetValue(null, (Vector2?)Button(1));   // PUT BACK
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(Open(), "resting the gaze on PUT BACK for 2/3 s should close the viewer");
            Assert.That(Kept(), Is.EqualTo(0), "PUT BACK takes it out of the inventory");
            Assert.IsTrue(note.gameObject.activeSelf, "PUT BACK returns the note to the monitor");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The fuse box's task with the gaze alone (GazeOverride, no clicks): the room levers are
    /// dead while the fuse is out; a glance at the loose fuse (shorter than its dwell) leaves it
    /// lying; resting on its empty holder pushes it home; then each lever rested on throws up
    /// and its room comes on; the last one restores the power and closes the panel.
    [UnityTest]
    public IEnumerator FuseBoxWithTheGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        var gaze = Of("PlayerController").Single().GetType().GetField("GazeOverride");
        var centre = new Vector2(Screen.width / 2f, Screen.height / 2f);
        bool solved = false;
        try
        {
            gaze.SetValue(null, (Vector2?)centre);
            it.GetMethod("ShowPuzzle").Invoke(inv, new object[] { "Fuse Box", new System.Action(() => solved = true) });
            yield return null; yield return null;
            var box = it.GetProperty("Fuses").GetValue(inv);
            var bt = box.GetType();
            Vector2 Lever(int i) => (Vector2)bt.GetMethod("LeverScreen").Invoke(box, new object[] { i });
            bool RoomOn(int i) => (bool)bt.GetMethod("RoomOn").Invoke(box, new object[] { i });
            bool FuseIn() => (bool)bt.GetProperty("FuseIn").GetValue(box);
            Assert.That(Button0Active(inv), Is.False, "no buttons over the puzzle");

            // a lever while the fuse is out: nothing
            gaze.SetValue(null, (Vector2?)Lever(0));
            yield return new WaitForSeconds(1.0f);
            Assert.IsFalse(RoomOn(0), "the levers are dead while the fuse is out");
            // a glance at the loose fuse, then away (to a lever, dead while the fuse is out): it stays where it lies
            gaze.SetValue(null, (Vector2?)(Vector2)bt.GetProperty("FuseScreen").GetValue(box));
            yield return new WaitForSeconds(0.4f);
            gaze.SetValue(null, (Vector2?)Lever(0));
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(FuseIn(), "a glance at the fuse doesn't plug it in");
            // resting on its empty holder pushes it home
            gaze.SetValue(null, (Vector2?)(Vector2)bt.GetProperty("HolderScreen").GetValue(box));
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(FuseIn(), "resting on the fuse's holder plugs it back in");

            for (int i = 0; i < 4; i++)
            {
                gaze.SetValue(null, (Vector2?)Lever(i));
                yield return new WaitForSeconds(1.0f);
                Assert.IsTrue(RoomOn(i), $"room {i}'s lever should be up");
                if (i < 3) Assert.IsFalse(solved, "the power waits for every room");
            }
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(solved, "every room switched on restores the power");
            Assert.IsFalse((bool)it.GetProperty("Open").GetValue(null), "and closes the panel");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The family photo with the gaze alone (GazeOverride, no clicks), from the user's pose by
    /// the hall table: resting on the frame for 2 s picks it up; the dust only comes off where
    /// the eyes go -- a look across the glass clears enough of it, and the question comes up;
    /// resting on Chiro gets her line and not the answer; resting on Ren answers it, and she
    /// puts the photo back face down on the table.
    [UnityTest]
    public IEnumerator FamilyPhotoWithTheGaze()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var photo = Of("Pickup").Single(p => p.name == "Clue_FamilyPhoto");
        var fp = photo.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "FramedPhoto");
        Assert.IsNotNull(fp.GetType().GetField("picture").GetValue(fp), "the framed photo has its picture");
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        var gaze = t.GetField("GazeOverride");
        var inv = Of("Inventory").Single();
        var it = inv.GetType();
        bool Open() => (bool)it.GetProperty("Open").GetValue(null);
        t.GetMethod("Teleport").Invoke(pc, new object[] { new Vector3(0.45f, 0.645f, 2.6f), 139.6f, -17.8f });
        try
        {
            yield return new WaitForSeconds(0.3f);
            gaze.SetValue(null, (Vector2?)(Vector2)Camera.main.WorldToScreenPoint(photo.GetComponent<Collider>().bounds.center));
            yield return new WaitForSeconds(1.0f);
            Assert.AreEqual(photo, t.GetProperty("Hovered").GetValue(pc), "the gaze should rest on the photo");
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(Open() && !photo.gameObject.activeSelf, "after 2 s of looking, she picks the photo up");
            var view = it.GetProperty("Photo").GetValue(inv);
            var vt = view.GetType();
            System.Func<string, bool> State = n => (bool)vt.GetProperty(n).GetValue(view);
            float Cleared() => (float)vt.GetProperty("Cleared").GetValue(view);
            Vector2 At(float u, float v) => (Vector2)vt.GetMethod("PictureScreen").Invoke(view, new object[] { u, v });
            Vector2 Person(int i) => (Vector2)vt.GetMethod("PersonScreen").Invoke(view, new object[] { i });
            int ren = (int)vt.GetProperty("AnswerIndex").GetValue(view), chiro = 1 - ren;
            Assert.IsTrue(State("Wiping"), "first the dust on the glass");

            // resting on one spot clears that spot, not enough of the glass
            gaze.SetValue(null, (Vector2?)At(0.7f, 0.3f));
            yield return new WaitForSeconds(1.2f);
            Assert.That(Cleared(), Is.GreaterThan(0.005f).And.LessThan(0.2f), "one spot of the glass wiped");
            Assert.IsTrue(State("Wiping"), "one spot is not enough");
            // a look back and forth across the print clears a little of it
            for (int row = 0; row < 8 && State("Wiping"); row++)
                for (int k = 0; k <= 10 && State("Wiping"); k++)
                {
                    float u = Mathf.Lerp(0.2f, 0.8f, (row % 2 == 0 ? k : 10 - k) / 10f);
                    gaze.SetValue(null, (Vector2?)At(u, Mathf.Lerp(0.82f, 0.18f, row / 7f)));
                    yield return new WaitForSeconds(0.1f);
                }
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(State("Asking"), $"once a little of the dust is off, the question (cleared {Cleared():0.00})");
            Assert.That(Cleared(), Is.LessThan(0.9f), "a little of the dust, not all of it");
            Assert.AreEqual("Point out your brother", (string)vt.GetProperty("Line").GetValue(view));

            // Chiro: her line, not the answer
            gaze.SetValue(null, (Vector2?)Person(chiro));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual("That's me.", (string)vt.GetProperty("Line").GetValue(view), "resting on Chiro herself");
            Assert.IsFalse(State("Answered"), "Chiro isn't the brother");
            // Ren: answered, and she puts it back
            gaze.SetValue(null, (Vector2?)Person(ren));
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(State("Answered"), "resting on Ren points him out");
            Assert.AreEqual("Ren.", (string)vt.GetProperty("Line").GetValue(view));
            Assert.IsTrue((bool)fp.GetType().GetField("answered").GetValue(fp));
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(Open(), "she puts the photo back");
            Assert.IsTrue(photo.gameObject.activeSelf, "back on the hall table");
            Assert.That(inv.GetType().GetField("items").GetValue(inv) as System.Collections.ICollection, Has.Count.EqualTo(0), "not kept");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// The cream book on Ren's shelf can be picked up by looking at it (from the user's pose by
    /// the shelf, gaze on its spine for 2 s).
    [UnityTest]
    public IEnumerator CreamBookIsPickedUpByLookingAtIt()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var book = Of("Pickup").Single(p => p.name == "Item_CreamBook");
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        var gaze = t.GetField("GazeOverride");
        t.GetMethod("Teleport").Invoke(pc, new object[] { new Vector3(-2.791f, 3.23f, -0.857f), 281.4f, -3.5f });
        try
        {
            yield return new WaitForSeconds(0.3f);
            gaze.SetValue(null, (Vector2?)(Vector2)Camera.main.WorldToScreenPoint(book.GetComponent<Collider>().bounds.center));
            yield return new WaitForSeconds(1.0f);
            Assert.AreEqual(book, t.GetProperty("Hovered").GetValue(pc), "the gaze should rest on the cream book");
            yield return new WaitForSeconds(1.6f);
            Assert.IsFalse(book.gameObject.activeSelf, "after 2 s of looking, the book should be picked up");
            var inv = Of("Inventory").Single();
            Assert.IsTrue((bool)inv.GetType().GetProperty("Open").GetValue(null), "the viewer should be open");
        }
        finally { gaze.SetValue(null, null); }
    }

    /// Ren's headset and his drawing of it over his desk are taken like the other items (from
    /// the user's pose of the request, gaze on each for 2 s, KEEP between), and every takeable
    /// thing in the world carries its sheen, whose streak passes across it every few seconds.
    [UnityTest]
    public IEnumerator HeadsetAndDrawingArePickedUpByLookingAtThem()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var picks = Of("Pickup");
        foreach (var p in picks.Where(p => p.GetComponent<MeshFilter>() != null))
        {
            var sheen = p.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(m => m.GetType().Name == "Sheen");
            Assert.IsNotNull(sheen, $"{p.name} should have its sheen");
            Assert.AreEqual(p.GetComponent<MeshFilter>().sharedMesh, sheen.GetComponent<MeshFilter>().sharedMesh, $"{p.name}'s sheen should copy its mesh");
        }
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        var gaze = t.GetField("GazeOverride");
        var inv = Of("Inventory").Single();
        t.GetMethod("Teleport").Invoke(pc, new object[] { new Vector3(-2.518f, 3.23f, -0.998f), 278.3f, -9.3f });
        try
        {
            foreach (var name in new[] { "Clue_Headset", "Clue_HeadsetDrawing" })
            {
                var item = picks.Single(p => p.name == name);
                yield return new WaitForSeconds(0.3f);
                gaze.SetValue(null, (Vector2?)(Vector2)Camera.main.WorldToScreenPoint(item.GetComponent<Collider>().bounds.center));
                yield return new WaitForSeconds(1.0f);
                Assert.AreEqual(item, t.GetProperty("Hovered").GetValue(pc), $"the gaze should rest on {name}");
                yield return new WaitForSeconds(1.6f);
                Assert.IsFalse(item.gameObject.activeSelf, $"after 2 s of looking, {name} should be picked up");
                Assert.IsTrue((bool)inv.GetType().GetProperty("Open").GetValue(null), "the viewer should be open");
                gaze.SetValue(null, (Vector2?)new Vector2(Screen.width * 0.5f, Screen.height * 0.9f));   // off the buttons
                inv.GetType().GetMethod("Primary").Invoke(inv, null);   // KEEP
                yield return null;
            }
        }
        finally { gaze.SetValue(null, null); }
    }

    static bool Button0Active(MonoBehaviour inv) => (bool)inv.GetType().GetProperty("PrimaryShown").GetValue(inv);

    static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    /// The guided walk's camera moves smoothly: at a steady 60 fps neither the turn rate nor the
    /// eye's velocity jumps between frames. (Following the path's 5 cm segments at a capped rate
    /// turned the view in stop-go jerks walking into Ren's room, the desk guide started and
    /// stopped dead, and every step up jolted the eye.)
    [UnityTest]
    public IEnumerator GuidedWalkViewIsSmooth()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        var tour = Of("GuidedTour").Single();
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
        float Yaw() => (float)t.GetProperty("Yaw").GetValue(pc);
        float Pitch() => (float)t.GetProperty("Pitch").GetValue(pc);
        var gaze = t.GetField("GazeOverride");
        Time.captureDeltaTime = 1f / 60f;
        // worst turn-rate change between frames (deg/s), per beat
        var worst = new System.Collections.Generic.Dictionary<string, (float yaw, float pitch, float at)>();
        var moved = new System.Collections.Generic.Dictionary<string, float>();   // worst change of the eye's velocity (m/s per frame)
        var movedAt = new System.Collections.Generic.Dictionary<string, string>();
        var cam = Camera.main.transform;
        try
        {
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));   // a resting gaze: no panning
            float lastYaw = Yaw(), lastPitch = Pitch(), yawRate = 0f, pitchRate = 0f, end = -1f;
            Vector3 lastEye = cam.position, eyeVel = Vector3.zero;
            int frame = 0;
            float start = Time.time;   // Time.time runs on from the tests before this one
            while (Time.time - start < 600f)
            {
                yield return null;
                if ((bool)Prop("AwaitingTask"))
                {
                    // done between measurements: frames inside it would read as jumps
                    yield return DoTask(tour);
                    lastYaw = Yaw(); lastPitch = Pitch(); lastEye = cam.position; frame = 0;
                    continue;
                }
                float dt = Time.deltaTime;
                float yr = Mathf.DeltaAngle(lastYaw, Yaw()) / dt, pr = (Pitch() - lastPitch) / dt;
                lastYaw = Yaw(); lastPitch = Pitch();
                var ev = (cam.position - lastEye) / dt; lastEye = cam.position;
                string beat = (bool)Prop("Running") ? (string)Prop("BeatName") : "handed back";
                if (++frame > 3)   // the first frames place the view (fade from black)
                {
                    worst.TryGetValue(beat, out var w);
                    float dy = Mathf.Abs(yr - yawRate), dp = Mathf.Abs(pr - pitchRate);
                    worst[beat] = (Mathf.Max(w.yaw, dy), Mathf.Max(w.pitch, dp), Mathf.Max(dy, dp) > Mathf.Max(w.yaw, w.pitch) ? Time.time : w.at);
                    moved.TryGetValue(beat, out var m);
                    if ((ev - eyeVel).magnitude > m) movedAt[beat] = $"t {Time.time:0.00} at {cam.position} dv {ev - eyeVel}";
                    moved[beat] = Mathf.Max(m, (ev - eyeVel).magnitude);
                }
                yawRate = yr; pitchRate = pr; eyeVel = ev;
                if (!(bool)Prop("Running") && end < 0f) end = Time.time + 2f;
                if (end > 0f && Time.time > end) break;
            }
            Assert.That(end, Is.GreaterThan(0f), $"the tour should finish (stuck at {Prop("BeatName")})");
        }
        finally { Time.captureDeltaTime = 0f; gaze.SetValue(null, null); }
        var report = string.Join("\n", worst.Select(kv => $"  {kv.Key,-18} yaw {kv.Value.yaw,6:0.0}  pitch {kv.Value.pitch,6:0.0}  deg/s per frame (t {kv.Value.at:0.0})   eye {moved[kv.Key],5:0.000} m/s per frame"));
        report += "\n worst eye jolts:\n" + string.Join("\n", movedAt.Select(kv => $"  {kv.Key}: {kv.Value}"));
        Debug.Log("[GuidedWalkViewIsSmooth]\n" + report);
        foreach (var kv in worst)
        {
            Assert.That(Mathf.Max(kv.Value.yaw, kv.Value.pitch), Is.LessThan(8f), "turn rate jumps between frames:\n" + report);
            Assert.That(moved[kv.Key], Is.LessThan(0.25f), "the eye jolts (steps, floor height):\n" + report);
        }
    }

    /// Gaze panning: a gaze resting in a screen corner turns the view sideways and tilts it only
    /// a little, never past the gaze tilt limit (it used to tilt to the 85° clamp, where the turn
    /// spun the picture round the pole); the side edge turns no faster than panSpeed.
    [UnityTest]
    public IEnumerator GazeInACornerDoesNotSpiral()
    {
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(0.5f);
        var pc = Of("PlayerController").Single();
        var t = pc.GetType();
        var gaze = t.GetField("GazeOverride");
        var limit = (Vector2)t.GetField("gazeTilt").GetValue(pc);
        float maxYaw = ((Vector2)t.GetField("panSpeed").GetValue(pc)).x;
        float Yaw() => (float)t.GetProperty("Yaw").GetValue(pc);
        float PitchUp() => -(float)t.GetProperty("Pitch").GetValue(pc);
        var feet = new Vector3(-3.143f, 3.23f, -0.627f);   // Ren's room
        try
        {
            foreach (var (corner, up) in new[] { (new Vector2(Screen.width - 1, Screen.height - 1), true), (new Vector2(Screen.width - 1, 1), false) })
            {
                t.GetMethod("Teleport").Invoke(pc, new object[] { feet, 0f, 0f });   // also ends the guided walk
                gaze.SetValue(null, (Vector2?)corner);
                float turned = 0f, last = Yaw(), peak = 0f;
                for (float s = 0; s < 8f; s += Time.deltaTime)
                {
                    yield return null;
                    turned += Mathf.DeltaAngle(last, Yaw()); last = Yaw();
                    peak = Mathf.Max(peak, up ? PitchUp() : -PitchUp());
                }
                Assert.That(peak, Is.LessThanOrEqualTo((up ? limit.x : limit.y) + 0.5f), $"the gaze tilted the view {peak:0.0}° {(up ? "up" : "down")} from a corner");
                Assert.That(peak, Is.LessThan(20f), $"a corner should mostly turn, not tilt ({peak:0.0}° in 8 s)");
                Assert.That(turned, Is.InRange(150f, maxYaw * 8f + 2f), $"a corner should turn the view sideways ({turned:0}° in 8 s)");
            }
            // the side edge: steady turn at about panSpeed, level
            gaze.SetValue(null, (Vector2?)new Vector2(Screen.width - 1, Screen.height / 2f));
            yield return new WaitForSeconds(2f);
            float y0 = Yaw(), t0 = Time.time;
            yield return new WaitForSeconds(2f);
            float rate = Mathf.DeltaAngle(y0, Yaw()) / (Time.time - t0);
            Assert.That(rate, Is.InRange(maxYaw * 0.8f, maxYaw + 1f), $"side edge turn rate {rate:0.0}°/s");
        }
        finally { gaze.SetValue(null, null); }
    }

    static IEnumerator Until(System.Func<bool> done, float unscaledSeconds)
    {
        float end = Time.unscaledTime + unscaledSeconds;
        while (!done() && Time.unscaledTime < end) yield return null;
    }

    /// A survey, not a check (Explicit): every gaze target of the walk, both routes, measured the
    /// moment its task comes up -- the bounding size of its hit box(es) as drawn on a 27-inch 16:9
    /// monitor in the Standard profile (vertical field of view 68 deg, 59.8 x 33.6 cm), its visual
    /// angle from 60 cm, its distance from the eye. -> Snapshots/hitboxes.txt
    [UnityTest, Explicit]
    public IEnumerator HitBoxSurvey()
    {
        var lines = new System.Collections.Generic.List<string> { "route	beat	target	kind	box (m)	w x h (cm on 27in)	w x h (deg at 60 cm)	eye distance (m)	centre on screen" };
        foreach (var route in new[] { "A", "B" })
        {
            Runtime("GuidedTour").GetField("PresetRoute").SetValue(null, route == "B" ? "B" : null);
            SceneManager.LoadScene("SatoHouse");
            yield return null;
            yield return null;
            var tour = Of("GuidedTour").Single();
            System.Func<string, object> Prop = n => tour.GetType().GetProperty(n).GetValue(tour);
            var seen = new System.Collections.Generic.HashSet<string>();
            Time.timeScale = 6f;
            try
            {
                float end = Time.unscaledTime + 420f;
                while ((bool)Prop("Running") && Time.unscaledTime < end)
                {
                    if ((bool)Prop("AwaitingTask"))
                    {
                        string beat = (string)Prop("BeatName");
                        var target = tour.GetType().GetProperty("TaskTarget").GetValue(tour) as Component;
                        if (target && seen.Add(beat + "|" + target.name))
                        {
                            if (target.GetType().Name == "ScreenButton")
                                foreach (var b in Of("ScreenButton").Where(sb => sb.GetComponent<Collider>() && sb.GetComponent<Collider>().enabled)) lines.Add(SurveyRow(route, beat, b));
                            else lines.Add(SurveyRow(route, beat, target));
                            if (beat == "Family photo")
                            {
                                var note = Of("Pickup").FirstOrDefault(q => q.name == "Secret_DadNote");
                                if (note) lines.Add(SurveyRow(route, beat + " (optional)", note));
                            }
                        }
                        if (route == "B" && beat == "Landing") break;
                        yield return DoTask(tour);
                    }
                    yield return null;
                }
            }
            finally { Time.timeScale = 1f; }
        }
        Runtime("GuidedTour").GetField("PresetRoute").SetValue(null, null);
        System.IO.Directory.CreateDirectory("Snapshots");
        System.IO.File.WriteAllLines("Snapshots/hitboxes.txt", lines);
        Debug.Log("[HitBoxSurvey]\n" + string.Join("\n", lines));
    }

    static string SurveyRow(string route, string beat, Component target)
    {
        var cam = Camera.main;
        var view = cam.worldToCameraMatrix;
        var proj = Matrix4x4.Perspective(68f, 16f / 9f, 0.02f, 300f);
        float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
        var box = new Bounds(); bool any = false; string sizes = "";
        foreach (var col in target.GetComponentsInChildren<Collider>())
        {
            if (!col.enabled || col.isTrigger) continue;
            var corners = new System.Collections.Generic.List<Vector3>();
            if (col is BoxCollider bc)
            {
                for (int i = 0; i < 8; i++)
                    corners.Add(bc.transform.TransformPoint(bc.center + Vector3.Scale(bc.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
                var s = Vector3.Scale(bc.size, bc.transform.lossyScale);
                sizes += (sizes == "" ? "" : " + ") + $"{Mathf.Abs(s.x):0.00}x{Mathf.Abs(s.y):0.00}x{Mathf.Abs(s.z):0.00}";
            }
            else
            {
                var b = col.bounds;
                for (int i = 0; i < 8; i++) corners.Add(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                sizes += (sizes == "" ? "" : " + ") + $"{b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00} (bounds)";
            }
            foreach (var c in corners)
            {
                var v = view.MultiplyPoint(c);
                if (v.z > -0.02f) v.z = -0.02f;   // behind the eye: clamp onto the near plane
                var n = proj.MultiplyPoint(v);
                x0 = Mathf.Min(x0, n.x); x1 = Mathf.Max(x1, n.x); y0 = Mathf.Min(y0, n.y); y1 = Mathf.Max(y1, n.y);
                if (!any) { box = new Bounds(c, Vector3.zero); any = true; } else box.Encapsulate(c);
            }
        }
        if (!any) return $"{route}	{beat}	{target.name}	{target.GetType().Name}	(no collider)";
        float wCm = (x1 - x0) / 2f * 59.77f, hCm = (y1 - y0) / 2f * 33.62f;
        float Deg(float cm) => 2f * Mathf.Atan(cm / 120f) * Mathf.Rad2Deg;
        var cn = proj.MultiplyPoint(view.MultiplyPoint(box.center));
        bool on = Mathf.Abs(cn.x) <= 1f && Mathf.Abs(cn.y) <= 1f && view.MultiplyPoint(box.center).z < 0f;
        return $"{route}	{beat}	{target.name}	{target.GetType().Name}	{sizes}	{wCm:0.0} x {hCm:0.0}	{Deg(wCm):0.0} x {Deg(hCm):0.0}	{Vector3.Distance(cam.transform.position, box.center):0.00}	{(on ? "yes" : "NO")}";
    }
}
