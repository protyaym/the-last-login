using UnityEngine;

namespace LastLogin
{
    /// The sound of the house as it is, frame by frame (Sfx makes one for every scene; ported from
    /// the sound pack's SfxScene, 2026-11-14): the beds under everything, the score, the doors, the
    /// wiring, Ren's machine. Everything here follows what the picture is doing in the same frame
    /// -- a door's swing, the lights' level, the PC switched on -- so sound and image can't drift
    /// apart, and nothing in the scene had to change for it. (Her footsteps: Footsteps.)
    ///
    /// Beds: the rain outside (full on the street and the title) / the same rain through the walls
    /// inside (less in the basement), the street leaking in at the open front door; the house's
    /// room tone only while it has power (the dark house is silent; the power cut takes it away);
    /// the furnace in the basement once the power's on. Held back with the rain's picture while the
    /// logos play (RainFX.Duck).
    public class SfxScene : MonoBehaviour
    {
        PlayerController player;
        GuidedTour tour;
        HouseLights lights;
        Terminal crt;
        Computer pc;
        Door frontDoor;
        Transform furnace, fuseBox;
        Door[] doors = new Door[0];
        float[] doorLast, doorStill; int[] doorDir; bool[] doorMoving;
        float age, findAgain;

        Sfx.Loop rainOut, rainIn, house, boiler, buzz, bulb, crtHum, fan, access;

        // the wiring
        float lastLevel = -1f, lightRef = -1f, crackleCool; bool wasPoweringOff;
        // Ren's machine
        bool pcOn, tubeOff; Terminal.Choice lastChoice;

        void Start()
        {
            Find();
            rainOut = Sfx.StartLoop("amb_rain_out", 0f, 0.1f, ambience: true);
            rainIn = Sfx.StartLoop("amb_rain_in", 0f, 0.1f, ambience: true);
            house = Sfx.StartLoop("amb_house", 0f, 0.1f, ambience: true);
        }

        void Find()
        {
            player = FindAnyObjectByType<PlayerController>();
            tour = FindAnyObjectByType<GuidedTour>();
            lights = FindAnyObjectByType<HouseLights>();
            pc = FindAnyObjectByType<Computer>();
            crt = pc && pc.terminal ? pc.terminal : null;
            frontDoor = GameObject.Find("Front door")?.GetComponent<Door>();
            furnace = GameObject.Find("Furnace")?.transform;
            fuseBox = FindAnyObjectByType<FuseBox>()?.transform;
            doors = FindObjectsByType<Door>(FindObjectsSortMode.None);
            doorLast = new float[doors.Length]; doorStill = new float[doors.Length];
            doorDir = new int[doors.Length]; doorMoving = new bool[doors.Length];
            for (int i = 0; i < doors.Length; i++) doorLast[i] = doors[i].open;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // paused
            age += dt;
            if (!player && (findAgain -= dt) < 0f) { findAgain = 1f; Find(); }
            Beds(dt);
            Focus();
            Score();
            Doors(dt);
            Wiring(dt);
            Machine(dt);
        }

        // ------------------------------------------------------------------ beds

        Vector3 Ear => player && player.cam ? player.cam.position : (Camera.main ? Camera.main.transform.position : Vector3.zero);

        /// Inside the house's walls (the front door's plane is z 3.27).
        public static bool Inside(Vector3 p) => Mathf.Abs(p.x) < 4.45f && p.z < 3.27f && p.z > -3.6f && p.y > -2.4f;

        void Beds(float dt)
        {
            var ear = Ear;
            bool title = StartScreen.Holding;
            bool inside = !title && Inside(ear);
            float below = Mathf.InverseLerp(0.6f, -0.5f, ear.y);   // down the basement stairs 0..1
            bool power = lights && lights.lightsOn && !lights.blackout;
            float held = Mathf.Clamp01(RainFX.Duck);                // the logos: the rain held back
            // the street through the open front door, louder the nearer she stands to it
            float leak = 0f;
            if (inside && frontDoor)
                leak = 0.55f * Mathf.Clamp01(frontDoor.open * 1.6f) * Mathf.Clamp01(1f - Vector3.Distance(ear, frontDoor.transform.position) / 5f);
            Set(rainOut, (inside ? leak : 1f) * held, held < 1f ? 0.3f : 1.1f);
            Set(rainIn, inside ? Mathf.Lerp(1f, 0.45f, below) : 0f, 1.1f);
            Set(house, inside && (power || (lights && lights.Unsteady && lights.lightsOn)) ? 1f : 0f, power ? 2.5f : 0.6f);
            // the furnace runs with the power, heard down there only
            if (furnace)
            {
                float want = power && inside ? below : 0f;
                if (want > 0f && boiler == null)
                    boiler = Sfx.StartLoop("amb_boiler", 0f, 1f, furnace.position + Vector3.up * 0.7f, ambience: true, near: 2f, far: 14f, blend: 0.8f);
                if (boiler != null) Set(boiler, want, 1.5f);
            }
        }

        /// Toward `want`, a whole swing (0..1) taking `seconds` (a part of one, its share).
        static void Set(Sfx.Loop l, float want, float seconds)
        {
            if (l == null || Mathf.Approximately(l.target, want)) return;
            l.Fade(want, seconds * Mathf.Max(0.05f, Mathf.Abs(l.Level - want)));
        }

        // ------------------------------------------------------------------ focus

        /// A gaze dwell running on something usable -- an item, a door, a button, a puzzle part:
        /// the beds and the score step back (Sfx.Focus) while it runs, softly, and return after.
        void Focus()
        {
            bool on = (player && player.Dwell01 > 0.02f)
                   || (Inventory.Instance && Inventory.Open && Inventory.Instance.Dwell01 > 0.02f)
                   || (StartScreen.Holding && StartScreen.Instance && StartScreen.Instance.Dwell01 > 0.02f);
            float want = on ? 1f : 0f;
            Sfx.Focus = Mathf.MoveTowards(Sfx.Focus, want, Time.unscaledDeltaTime / (want > Sfx.Focus ? 0.6f : 1.4f));
        }

        // ------------------------------------------------------------------ the score

        /// The adaptive score (user: low, "felt more than heard", following the story): five moods
        /// as quiet loops, cross-faded slowly as the chapter's beats change (~14 dB under the
        /// dialogue, as mastered).
        public enum Mood { None, Calm, Uneasy, Dark, Tension, Resolve }
        public Mood Current { get; private set; }
        readonly System.Collections.Generic.Dictionary<Mood, Sfx.Loop> score = new System.Collections.Generic.Dictionary<Mood, Sfx.Loop>();
        const float Crossfade = 5f;

        /// The mood of a beat of the walk (GuidedTour.BeatName; Route B's in GuidedTourRouteB).
        public static Mood MoodOf(string beat, bool running)
        {
            switch (beat)
            {
                case "Arrival": case "Taxi door": case "Step away": case "Bag on the street": case "Cutting": case "Fold":
                case "The house": case "Front path":
                case "Power": case "Close fuse box": case "Door ajar": case "Family photo": case "Catching breath": case "Which way":
                    return Mood.Calm;
                case "Front door": case "Hesitation": case "Torch": case "Threshold": case "Close the door": case "Fuse box":
                case "Ren's chair": case "Computer": case "Boot":
                case "Sitting back": case "Bag": case "Laptop out": case "Laptop": case "Dad's cable": case "Transfer": case "Copying":
                    return Mood.Uneasy;
                case "Stairs": case "Landing": case "Doorway": case "Into Ren's room": case "Ren's room":
                case "Ren's note": case "The book": case "Headset": case "Drawing": case "Deleted":
                case "Back hall": case "Basement door": case "Top of the stairs": case "Down the stairs": case "Dad's workshop":
                case "To the workbench": case "The note": case "To Dad's desk": case "The statement": case "The repair log":
                case "To the JUNK box": case "The cable": case "What Dad knew": case "Back upstairs":
                    return Mood.Dark;
                case "Blackout": case "Ren": case "Conversation": case "Reply": case "Failing":
                    return Mood.Tension;
                case "Ren on the laptop": case "Cutscene":
                    return Mood.Resolve;
            }
            return running ? Mood.None : Mood.Calm;   // an unknown beat ("The end") keeps what's playing; free roam is calm
        }

        static string IdOf(Mood m) => m switch
        {
            Mood.Calm => "music_calm", Mood.Uneasy => "music_uneasy", Mood.Dark => "music_dark",
            Mood.Tension => "music_tension", Mood.Resolve => "music_resolve", _ => null,
        };

        void Score()
        {
            Mood want;
            if (StartScreen.Holding) want = LogoIntro.Playing || GazeCalibration.Busy ? Mood.None : Mood.Calm;   // the title, once the logos are done (the eye calibration's street before them: the rain only)
            else
            {
                want = tour ? MoodOf(tour.BeatName, tour.Running) : Mood.Calm;
                if (want == Mood.None) want = Current == Mood.None ? Mood.Calm : Current;
            }
            // the machine failing belongs to the machine: the score sinks under it
            float level = tour && tour.BeatName == "Failing" ? 0.4f : 1f;
            if (want != Current)
            {
                Current = want;
                if (want != Mood.None && !score.ContainsKey(want) && Sfx.Has(IdOf(want)))
                    score[want] = Sfx.StartLoop(IdOf(want), 0f, 0.1f, music: true);
            }
            foreach (var kv in score)
            {
                var l = kv.Value;
                float target = kv.Key == Current ? level : 0f;
                if (!Mathf.Approximately(l.target, target)) l.Fade(target, kv.Key == Current && l.Level < 0.05f ? Crossfade : Crossfade * 0.8f);
            }
        }

        // ------------------------------------------------------------------ doors

        void Doors(float dt)
        {
            for (int i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                if (!door) continue;
                float o = door.open, was = doorLast[i], dv = o - was;
                doorLast[i] = o;
                if (o <= 0.0005f && was <= 0.0005f) { doorMoving[i] = false; continue; }   // resting shut (an easing's last hair)
                if (Mathf.Abs(dv) < 1e-5f)
                {
                    if (doorMoving[i] && (doorStill[i] += dt) > 0.15f) doorMoving[i] = false;
                    continue;
                }
                doorStill[i] = 0f;
                if (Mathf.Abs(dv) > 0.2f || age < 1f || door.slideDistance > 0f) { doorMoving[i] = false; continue; }   // set up, not swung (and the pocket door slides quietly)
                int dir = dv > 0f ? 1 : -1;
                float speed = Mathf.Abs(dv) / dt;
                if (!doorMoving[i] || dir != doorDir[i])
                {
                    doorMoving[i] = true; doorDir[i] = dir;
                    DoorStarts(door, dir > 0, speed, o, was);
                }
                if (dir < 0 && o <= 0.0005f && was > 0.0005f) { doorMoving[i] = false; DoorShut(door, speed); }
            }
        }

        static Vector3 DoorPoint(Door d) => d.transform.position + Vector3.up * 1.0f;

        static void DoorStarts(Door d, bool opening, float speed, float open, float was)
        {
            bool fuse = d.name.StartsWith("Fuse box");
            if (opening)
            {
                // set swinging open (its target past half way) -- from shut or from ajar, as Ren's
                // and the basement door stand; a bounce off the frame after a slam (target near 0)
                // or anything already well open isn't an opening
                if (d.target < 0.5f || was > 0.5f) return;
                if (fuse) Sfx.CueAt("fusebox_open", d.transform.position, 0.9f, 1f, 0.03f);
                else if (d.name == "Front door") Sfx.CueAt("door_front_open", DoorPoint(d), 0.95f, 1f, 0f, 2f);
                else Sfx.CueAt("door_creak_open", DoorPoint(d), 0.85f, d.name.StartsWith("Basement") ? 0.9f : 1f, 0.03f, 2f);
            }
            else if (!fuse && open > 0.25f && speed < 1.2f)
                Sfx.CueAt("door_creak_close", DoorPoint(d), 0.5f, 0.97f, 0.03f, 2f);   // eased to: its hinges, softly
        }

        static void DoorShut(Door d, float speed)
        {
            if (d.name.StartsWith("Fuse box")) { Sfx.CueAt("fusebox_close", d.transform.position, 0.9f, 1f, 0.03f); return; }
            // eased shut: the latch, quietly; flung (the player's slam): harder, and its bounces softer
            float vol = Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.4f, 2.5f, speed));
            Sfx.CueAt("door_latch", DoorPoint(d), vol, speed > 2f ? 0.94f : 1f, 0.03f, 2f);
        }

        // ------------------------------------------------------------------ the wiring

        void Wiring(float dt)
        {
            if (!lights) return;
            float lv = lights.Level;
            if (lastLevel < 0f) { lastLevel = lv; lightRef = lv; }
            lastLevel = lv;
            bool unsteady = lights.Unsteady && age > 1f;
            bool flickerOnly = lights.Flickers > 0 && !lights.PoweringOn && !lights.PoweringOff && !lights.Surging;
            // a snap in the wiring whenever the light jumps against where it just was (each fixture
            // switches a few ms apart, so the house's mean moves over a frame or three: measured
            // against a reference that trails it, not frame to frame -- that missed the power cut)
            crackleCool -= dt;
            float jump = lv - lightRef;
            lightRef = Mathf.Lerp(lightRef, lv, 1f - Mathf.Exp(-dt * 6f));
            if (unsteady && Mathf.Abs(jump) > 0.25f && crackleCool <= 0f)
            {
                float v = Mathf.Clamp(0.3f + Mathf.Abs(jump) * 0.55f, 0.3f, 0.85f) * (flickerOnly ? 0.35f : 1f);
                Sfx.Cue("elec_crackle", v, 1f, 0.06f);
                crackleCool = flickerOnly ? 0.4f : 0.08f;   // the uneasy flicker: now and then, not on every dip
                lightRef = lv;
            }
            if (!unsteady) lightRef = lv;
            // the mains buzz while the lights are being taken over, and the filaments' hum as they catch
            float buzzWant = unsteady ? Mathf.Clamp01(0.3f + 0.7f * lv) * (flickerOnly ? 0.3f : lights.Surging ? 0.8f : 0.65f) : 0f;
            if (buzzWant > 0f && buzz == null) buzz = Sfx.StartLoop("elec_buzz", 0f, 0.1f);
            if (buzz != null) { buzz.target = buzzWant; buzz.speed = buzzWant > buzz.Level ? 8f : 1.5f; }
            float bulbWant = unsteady && !flickerOnly ? lv * 0.8f : 0f;
            if (bulbWant > 0f && bulb == null) bulb = Sfx.StartLoop("bulb_hum", 0f, 0.1f);
            if (bulb != null) { bulb.target = bulbWant; bulb.speed = bulbWant > bulb.Level ? 10f : 1.2f; }
            // the power gone for good (Ren's PC took it): the breaker in the hall trips
            if (wasPoweringOff && !lights.PoweringOff && lights.blackout && fuseBox)
                Sfx.CueAt("breaker_on", fuseBox.position, 0.7f, 0.85f, 0f, 1.5f, 30f);
            wasPoweringOff = lights.PoweringOff;
        }

        // ------------------------------------------------------------------ Ren's machine

        void Machine(float dt)
        {
            if (!pc) return;
            var mon = crt ? crt.transform.position : pc.transform.position;
            if (pc.On && !pcOn)
            {
                pcOn = true;
                // switched on by her (not set up by a room key): the switch, the drives spinning up,
                // the tube's thunk as it warms; then the fan and the tube's hum stay
                if (age > 1f)
                {
                    Sfx.CueAt("pc_power_on", pc.transform.position, 1f, 1f, 0f, 1.2f, 12f);
                    Sfx.CueAt("hdd_boot", pc.transform.position, 0.9f, 1f, 0f, 1.2f, 12f);
                    Sfx.CueLater("crt_on", 0.55f, 0.9f, mon);
                }
                fan = Sfx.StartLoop("pc_fan", 1f, age > 1f ? 4f : 0.2f, pc.transform.position, near: 1.2f, far: 10f);
                crtHum = Sfx.StartLoop("crt_hum", 1f, age > 1f ? 2f : 0.2f, mon, near: 0.8f, far: 6f);
            }
            // the fan labours as the machine fails (Computer.Fan: its speed, wavering while it's sick)
            if (fan != null && fan.src) fan.src.pitch = pc.FanPitch;
            if (!crt) return;
            // his tube switched off (Delete): it goes out with a thunk, the machine winds down
            if (crt.Dark && !tubeOff)
            {
                tubeOff = true;
                crtHum?.Stop(0.25f);
                fan?.Stop(1.5f);
                access?.Stop(0.4f); access = null;
            }
            // Copy: his disk works while the files go over; Delete: the tube's switch-off
            if (crt.Chosen != lastChoice)
            {
                lastChoice = crt.Chosen;
                if (crt.Chosen == Terminal.Choice.Copy) access = Sfx.StartLoop("hdd_access", 0.9f, 0.4f, pc.transform.position, near: 1.2f, far: 10f);
                if (crt.Chosen == Terminal.Choice.Delete) Sfx.CueAt("crt_off", mon, 1f, 1f, 0f, 1f, 10f);
            }
            if (access != null && crt.Copied) { access.Stop(0.6f); access = null; }
        }
    }
}
