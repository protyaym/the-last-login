# The Last Login: critique and task list

Written 2026-11-11 against the project at `D:\Illuminati\Last Login` (Unity 6000.6.8f1, Windows).
For the team, and as a brief for the model that will make the changes.

**How this was judged.** From the code, the test suite, the route snapshots and the three design
documents (below). Nobody played it with their eyes for this review, so anything about *feel*
(comfort, whether a dwell is too long, whether the edge-turning annoys) is a prediction to confirm
in a playtest, and is marked as such. Timings marked "estimate" are added up from the holds in the
code, not measured.

---

## 0. Update, 11 Nov 2026: the team's decisions, and what is done

**Read this first; it overrides sections 4 to 6 where they differ.** Exhibition: **14 Nov 2026,
5 PM**, one booth (CRT on a 4070 PC, Tobii ET5, tested together). An intro motion comic (30 s to
1 min, outside the booth) tells the backstory; an outro comic is planned.

**The concept as background, not a rule (the team's position).** Judged as a guided, eye-driven
story rather than as a test of "grabbed vs given", the game holds up: the house and its
atmosphere, the photo and the fuse box, and a controller that works by the eyes alone. Every step
forward still needs a deliberate, held look, which is the concept in its simplest form. Prepare one
sentence for faculty: "Nothing happens until the visitor chooses where to look and holds it; the
story waits for them." With that framing, the weak points of section 4.2 become pacing, not
concept. The passive talk with Ren is now interactive (reply choices). The guided walk stays,
because it keeps the visit short. "Don't look" mechanics are not wanted.

**Decisions and status**

| Item | Decision | Status |
| --- | --- | --- |
| Auto-solve (T05) | 60 s per task, to tune after playtests | Done: `GuidedTour.autoSolveAfter`, test `AutoSolveFinishesAStuckTask` |
| Delete (T11) | Remove for now | Done: `Terminal.OfferDelete = false`; Copy alone |
| Reply choices (T12c) | Do it, keep V1 to switch back | Done: `Terminal.ReplyChoices`, lines 5, 7, 13; script V1 and V2 in [the dialogue doc](https://claude.ai/artifact/QrmvcYXHF9jwBenEYZasMC) |
| Attended typing, surge as distractor (T12a, b) | Not wanted | Dropped |
| Route choice (T17a) | In the hall, by Dad's note beside the photo | Done: START alone; `Secret_DadNote`; test `DadsNoteLeadsToTheBasement` |
| Route B length (T17b) | Fine; B is the longer version | Dropped |
| Backstory, ending (T14, T15) | Told by the intro and outro motion comics | Dropped from the game; T15's reset still needed |
| Sound (T16) | The team is on it | Team |
| Edge-turning (T18) | No restriction | Dropped |
| Display | Standard (1920 x 1080) stays primary; a CRT profile, 1024 x 768 with less saturation | Done: `Scripts/DisplayProfile.cs`, F8 or `-crt` |
| The two failing tests (T08) | | Fixed; 36 of 36 pass windowed (the explicit Tobii diagnostic skipped) |

**Auto-solve, our suggestion.** Keep 60 s as the ceiling, but watch the first playtests for where
people actually stall. Expect most tasks to be done in under 15 s. If anyone waits more than 30 s
at a world task (door, clue), that task needs a clearer cue, not a shorter timer. Inside the
puzzles (fuse box, cable) 60 s is right, because the visitor is already working. Lower the
ceiling only if the queue backs up.

**What is left for 14 Nov, in order**
1. Play the whole visit on the CRT in the booth, by eye, twice, both routes. Check the 4:3
   framings (F8 cycles the profile), the saturation (`DisplayProfile.crtSaturation`), and that
   small text (the CRT talk, the documents) reads from the chair.
2. Redo Tobii's display setup and calibration on the CRT; then press V (gaze check) once.
3. T04: a session that resets to the title after the visit, and when the visitor walks away.
4. T03: the gaze check for every visitor, without a keyboard (or decide that the operator presses
   V for each visitor).
5. T07: the surge's flashes (four in the first second) and a content note at the queue.
6. ~~T06: no key names on screen ("hold your look, or E").~~ Done 12 Nov: key names only in the
   developer's help box (H).
7. T02: decide editor or Windows build for the day. If a build: make it, play it through once,
   measure the gaze mapping in it (only the editor's is measured).

---

## 1. Brief for the implementing model

Read this section first, then `CLAUDE.md` (the project's rules and history), then the tasks.

**Source documents** (the design intent; keep them open while working):
- `C:\Users\Student\Downloads\Chosen Attention Research Foundation for Our Eye-Tracking Experience.md` (7 Oct): the concept and its research.
- `C:\Users\Student\Downloads\The Last Login — Planned Experience Flow.md` (9 Oct): the timed visit, the booth, the failure table.
- `C:\Users\Student\Downloads\The Last Login Story Map.md` (the page text only; the step data is summarised in section 2).

**Rules of the project that still hold** (all in `CLAUDE.md`):
- The scene `Assets/LastLogin/Scenes/SatoHouse.unity` is generated. Never hand-edit it. Change the
  builders in `Assets/LastLogin/Editor/` and rebuild (`Builder.BuildAll`). Runtime scripts in
  `Assets/LastLogin/Scripts/` need no rebuild.
- `CLAUDE.md` lists "decisions from failures, don't undo". Respect them.
- Run the play-mode tests **windowed, without `-batchmode`** (headless Unity on this PC has no mouse
  or keyboard device and nine dwell tests fail for that reason alone):
  `"C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe" -projectPath . -runTests -testPlatform PlayMode -testResults <file> -logFile <file>`
  Close the editor first; a batch run refuses while it is open. Afterwards reset
  `Library/LastSceneManagerSetup.txt` to the SatoHouse scene.
- Every mechanic has a play-mode test driven by a scripted gaze (`PlayerController.GazeOverride`).
  Add one for each new mechanic, in the same style, in `Assets/LastLogin/Tests/PlayMode/SmokeTests.cs`.
- Parts of `CLAUDE.md` were written on a Mac and are stale here (the 7.3 GB memory limit, the
  Python venv notes, `open -g ... .app`). This PC has 32 GB. Task T27 cleans that up.

**How to work through the list.**
1. Work in priority order (P0, then P1, ...). Inside a priority, in the order given.
2. A task marked **DECISION** changes something the team chose on purpose, or needs writing or
   assets from the team. Do not implement it on your own reading: ask, with the options stated in
   the task. Section 6 collects them; settle those first if the user is there.
3. One task, one change: implement, add or update its test, run the suite windowed, look at the
   result on screen, update `CLAUDE.md` in its own style (what, why, what failed).
4. Story text you write is a DRAFT for the team's approval. Mark it so, as the existing drafts are.
5. Do not refactor for its own sake before the exhibition (see T28).

---

## 2. What the game is meant to be

From the three documents, in short.

- **Concept:** grabbed attention versus given attention. "Screens grab your attention. Our game only
  works when you choose to give it." Nothing moves unless the visitor chooses where to look and
  holds it; sometimes the game tries to grab the eye, and the challenge is not to follow.
- **Format:** an exhibition booth, one visitor, eye tracker as the only input, 8 minutes of play,
  about 10 visitors an hour, strangers using it unassisted for hours.
- **The arc of the holds:** short 1 s holds on arrival; searching among distractions in the middle;
  memory in the dark; the longest, calmest hold (5 to 8 s) at the end, staying with Ren.
- **Mechanics mapped from the research:** reveal by holding (look away and it fades); search the
  clutter; "don't look at the light" (looking at the distractor costs progress); the memory scene;
  continuous feedback (light warms, sound swells); difficulty that eases so everyone finishes.
- **Rules that keep visitors moving:** gaze triggers pause while narration plays; hints after
  30 to 45 s; every puzzle solves itself after 60 s; no puzzle needs eye contact with a face.
- **Story:** Chiro returns after seven years, finds Ren inside the machine he built, still thinking
  hours have passed. Bringing him home costs him every memory but her: the copy stalls, he deletes
  his own folders until only CHI remains. "i dont remember much... but i remember you."
  What survives is what he paid attention to.
- **Story map, step by step** (main route): 1 arrival and disguised calibration, 2 the key,
  3 the dark hall lit only where you look, 4 the fuse box (and the route choice, made by where you
  look once the lights come on), 5 up to Ren's room, 6 Ren's room (headset, MISSING flyer, star
  hairclip, journal), 7 connecting the dots, 8 a message from inside (text appears on its own),
  9 talking to Ren (choose replies by looking, while flicker and static try to pull the eye),
  10 taking him home (looking away pauses the copy). Routes B and C branch at step 4 and rejoin at
  step 7 with their own items, and stay "close to the same length".
- **Around the game:** sound on headphones with spoken narration and little on-screen text; a booth
  that reacts (lamp, LED strips, prop laptop) through an ESP32; a reset when the visitor leaves.

---

## 3. Where the build stands

- **Built:** the whole Sato house and street in a strong painterly style; a guided walk for
  Chapter 1 (`Scripts/GuidedTour.cs`); title with START and a route pick; fuse box puzzle; family
  photo (wipe the dust, point out Ren); four clues in Ren's room; sitting at his PC; a typed
  conversation; bag, laptop, cable puzzle; Copy or Delete; Route B through Dad's basement workshop.
- **Eye tracking:** real Tobii ET5 input since 2026-11-11 (`Scripts/TobiiGaze.cs`), with smoothing,
  lost-gaze handling, a measured screen mapping in the editor, and a five-dot gaze check on V
  (`Scripts/GazeCheck.cs`).
- **Tests:** 32 play-mode tests; 29 pass windowed, 2 fail, 1 is explicit.
- **Not there:** a Windows build (the build method exists, `Builder.BuildWindowsPlayer`; no build
  has been made); any sound beyond placeholder voices and two effects; an ending screen; a reset
  between visitors; the booth outputs; chapters 2 to 8 of the first script.
- **Length (estimate):** Route A about 6 minutes for a fluent player, 7 to 9 for a first-timer.
  Route B adds the basement on top of everything in Route A, about 1.5 to 2 minutes more.

---

## 4. Critique

### 4.1 What is good, and should be kept

- **The look.** The gouache treatment, the warm house in cold rain, the dusk street, Ren's room.
  It reads as one authored world and is the project's strongest asset.
- **The family photo.** Dust clears where the eyes rest, then the visitor points out Ren and the
  rest of the picture goes soft around him. This is the one place where the concept is in the
  hands (the eyes) of the player. It is the model for what the other interactions should feel like.
- **The fuse box.** A readable, tactile gaze puzzle with good signifiers and feedback.
- **The gaze plumbing.** Dwell with a grace period for jitter, gaze assist on small items, the
  reticle that shrinks with the dwell, the sheen and accent that mark the current task, the
  cue-then-drift help, lost-gaze handling. This is careful work and it is tested.
- **The craft in the props.** The cutting, the headset, the statement with the struck-out line
  ("I believe he ran away." / "He never left the house."). Route B's documents tell story well.

### 4.2 The main problem: the concept is in the documents, not in the play

The promise is "nothing moves unless you choose where to look, and where not to". In the build
almost everything moves by itself, and nothing ever asks the visitor *not* to look.

- **It plays as a film with buttons.** The walk drives the camera from the cab to Ren's chair.
  The visitor's part is about 26 dwells (Route A), and each is the same act: look at the one thing
  that shines until the ring closes. Of roughly 6 minutes, well under a minute is the visitor
  doing something. Evidence: `GuidedTour.Run`; `Task()` sets `Sheen.Only = target` and
  `player.canInteract` to that one target.
- **Nothing can be done wrong, so nothing is chosen.** Only the task's target is interactive.
  There is no search (the answer is the only lit thing), no distractor, no cost for looking away.
  Selective attention and inhibition, the two skills the research section builds the game on, are
  not exercised anywhere.
- **The climax asks for nothing.** The conversation with Ren is 14 typed lines plus six thought
  lines and the surge, about 80 to 90 seconds in which the visitor only reads
  (`Terminal.Talk`, `GuidedTour.cs` lines 618 to 664). The story map made this the richest stretch:
  text that appears only while you attend (step 8), replies chosen by looking while flicker tries
  to pull the eye away (step 9).
- **The surge is a show, not a test.** Sparks, static and failing lights are exactly the
  "grab" the concept is about, and the build has them, but looking at them or not changes nothing.
- **The ending is a file dialog.** The visitor rests on Copy, a bar fills by itself in about 7 s,
  a pop-up says "Copy successful." and Ren types one line. The planned ending was the longest,
  calmest hold of the visit, with the copy pausing when the eyes leave. `Terminal.Copied` is
  time-driven; the gaze plays no part after the button.
- **One dwell for everything.** `PlayerController.dwellSeconds = 2`, the same on the title, doors,
  items, viewer buttons and the pause menu. The plan's arc (1 s, 1.5 s, then 5 to 8 s) is not there,
  so the last hold cannot feel different from the first. Two seconds is also long for a deliberate
  hold: the research section cites 0.5 to 0.6 s as best for selection and chooses 1 to 1.5 s.

### 4.3 The story has lost its "why" and its cost

- **Why Ren was taken is never told.** In the documents, twelve-year-old Chiro tried the headset
  and Ren was pulled in saving her; the star hairclip under his desk is the clue. The build has
  `Clue_Hairclip` and `Clue_ScorchMark` in the room, but they are not part of the walk, and the
  talk says only "I think the computer pulled me in." Chiro has no stake beyond being his sister.
- **The copy costs nothing.** No stall at 71 %, no folders deleted, no "only CHI remains", no
  "i dont remember much... but i remember you". Without the cost, the line the whole project hangs
  on ("what survives is what we attend to") has no scene.
- **Delete is a trap door.** One of two equal buttons ends the story with a black screen and no
  consequence or comment. In a one-visit exhibit a curious or mistaken glance gives that visitor
  the worst version, and the test `DeleteBlacksOutHisScreen` confirms it skips the ending.
- **The cutscene slot is empty** (`CutsceneSlot`, TODO P26b). In the editor and dev builds it shows
  a labelled placeholder card for 2.5 s; in a player build, nothing.
- **Thought lines and Route B lines are drafts** with text-to-speech placeholders (macOS voices).
- **Route B's best prop is not paid off.** Dad's cable is tagged "For Chi." The laptop is then
  connected with a cable from her own bag, the same on both routes. The story map asked for the
  conversation to mention what was found; it never does.

### 4.4 It is not ready to run in a booth

Measured against the plan's own "when things go wrong" table.

| The plan says | The build |
| --- | --- |
| Every puzzle solves itself after 60 s; hints at 30 to 45 s | `Task()` waits forever (`while (!done())`). Help is a chalk arrow after 7 s and a slow drift after 12 s, for world targets only. Inside the fuse, cable and photo overlays there is no hint and no way out but Esc. One stuck visitor stops the booth. |
| Calibration in the fiction, per visitor, with a retry and a fallback | Calibration is Tobii Experience's, done once by the developer. The gaze check exists but only on the V key, and it saves its correction to PlayerPrefs, so the next visitor would inherit the last visitor's correction. No keyboard is planned in the booth. |
| Reset to the start 20 s after the visitor leaves | No idle or absence handling. An abandoned session stays where it was left. |
| The game ends and resets | After the last beat `Finish(null)` drops into free roam with WASD. No ending card, no return to the title. |
| Game launches into the start screen and survives hours | No Windows build has been made or run. The gaze mapping in a built player takes a different code path (Win32) that has not been measured; only the editor path was. Frame time was measured on the Mac only. The editor log warns that 133 shadow maps are being squeezed into one atlas. |
| Eye tracker is the only input | Prompts still say "(hold your look, or E)" and "E close" (`SimHUD.OnGUI`). Pause, gaze check, the tracker/mouse switch and the trackball fallback all need a keyboard. |
| Visitor is told when the tracker loses them | Only on the title. During play a lost gaze silently freezes interaction. |
| Content note for dark spaces and sudden light | None in the game. The surge flashes the room lights and the CRT about four times in the first second (`HouseLights.Flash` keys at 0.35, 0.6, 0.75 and 1.25 s), full field, in a dark booth. That is above the common three-flashes-a-second guideline for photosensitivity. |
| The booth reacts (lamp, LEDs, prop laptop) | No output channel of any kind in the code. |

Also: two tests fail on every windowed run (`GazeInACornerDoesNotSpiral`, 360.05 against a bound of
exactly 360; `GuidedWalkReachesRensRoom`, "the tour must wait at Front door"), so the suite cannot
act as a safety net until they are fixed.

### 4.5 Eye-tracking interaction

- **Free look by edge-turning is the "camera trap" the research ruled out.** The research document
  chose fixed viewpoints because a camera that follows the gaze moves the scene under the eye.
  The build turns the view whenever the gaze rests in the outer half of the screen
  (`PlayerController.PanInput`, calm zone 0.5 x 0.55), up to 45 degrees a second, with a 125 degree
  range during tasks. Likely effects with a real tracker (to confirm): targets near an edge slide
  away as you look at them; reading a wide document or glancing at the tray turns the room; some
  visitors feel queasy. The walk already frames each target, so the turning adds little.
- **A different visitor every eight minutes.** The tracker is calibrated to one person. For
  someone else it can be off by more than the size of the note on the monitor or a port in the
  cable puzzle (to confirm with a few people). The gaze check plus generous hit areas is the realistic answer; today it is manual.
- **KEEP / PUT BACK is a decision with no meaning.** Either button completes the clue. It costs a
  second 2 s dwell per item (eight or more per visit) and teaches the visitor that their choices do
  not matter.
- **Nothing teaches the two verbs.** "Rest your eyes to act" appears once as small italic text on
  the route screen. "Look toward an edge to turn" is never told. The first half-minute (cab, bag,
  cutting) is passive, where the plan had the first 1 s holds.
- **The opening is a reading test.** The cutting is a full newspaper column held for 6.5 s while it
  sways in the rain. The research section argues for spoken narration and little on-screen text.
- **A small conflict with the plan's rule:** "point out your brother" asks for a 1.2 s rest on a
  person in a photograph. It is a photo of two children on a bike, not eye contact with a
  character, so probably fine, but the team should decide knowingly.

### 4.6 Structure and length

- **The route is chosen before the visitor knows anything.** "ROUTE A / ROUTE B" on a black title
  screen is a developer's menu. The story map put the choice in the world, after the lights come
  on, made by where the visitor looks. (The in-hall version existed and was removed on request;
  see the decision list.)
- **Route B is Route A plus a basement.** It rejoins at the stairs and then plays all of Ren's room
  as well, so it runs clearly longer than A and past the 8 minute target, against the map's rule
  that routes stay the same length and rejoin at step 7 ("connecting the dots").
- **Throughput.** At 8 to 10 minutes for Route B, plus a per-visitor gaze check, the plan's ten
  visitors an hour across two booths is at risk.

### 4.7 Sound

For an experience delivered on closed headphones, the game is nearly silent. The whole audio set is
24 placeholder voice clips, a taxi door and a disk grind (`Assets/LastLogin/Audio`,
`Resources/Voice`). No rain, no footsteps, no doors, no fuse levers, no power coming back, no room
tone, no music. Sound is also the plan's main feedback channel ("sound swells as your gaze holds")
and the cheapest way to make dark scenes legible. This is the largest gap in finish.

### 4.8 Look and interface

- **Three typefaces in the item viewer.** Titles for newer items fall back to a bold system font
  ("Dad's Statement", "Dad's Cable") while older ones use the lettered Hoefler art; the buttons are
  pixel art; the documents are typewritten. See `Snapshots/routeb_viewer_Secret_DadStatement.png`.
- **The workshop is dark and bare** next to Ren's room (`Snapshots/routeb_b_6_dads_desk.png`):
  one box, one monitor, one sheet, deep vignette. Ren's room got a brightness lift and dressing;
  the workshop needs the same.
- **The title is plain** and carries no premise, no content note and no "how to play".
- **Small text at booth distance** (the CRT's 5 x 7 font, the documents) should be checked on the
  real screen from the fixed chair.

### 4.9 Code health (only what affects the work above)

- `GuidedTour.cs` is 1,342 lines of one long coroutine. Changing the order or timing of beats is
  slow and risky, and there is no per-beat timing log to tune the visit against.
- Static state survives between play sessions (the editor enters play mode without a domain
  reload). It has already caused one bug class; each new static needs a reset.
- `CLAUDE.md` is long, partly stale (Mac), and mixes current rules with history that later
  sections override. A new reader, human or model, can follow an outdated note.

---

## 5. Tasks, in priority order

Format: **ID. Title** / what to do / where / done when. "DECISION" marks tasks that need the team.

### P0. The booth must run, unattended, with strangers

**T01. Log a session's timing.**
Record the time each beat starts, how long each task waits for the visitor, and the total, to the
console and a file under `Snapshots/` (no gaze data, only beat names and seconds).
Where: `GuidedTour` (set where `BeatName` changes), a small `SessionLog` class.
Done when: one played session prints a table of beats and seconds, and the totals for Route A and B
are known. Every later timing decision uses this.

**T02. Make and verify the Windows build.**
Build with `Builder.BuildWindowsPlayer`, run it fullscreen at the monitor's own resolution.
(a) Measure the gaze mapping in the player the way `TobiiDiagnostics` does in the editor (draw a
marker at known pixels, find it on the captured screen); fix `TobiiGaze.Frames` (the `#else` Win32
branch) if it is off. (b) Measure frame time through a full session on the exhibition PC; target a
steady 60 fps; if short, reduce shadow-casting lights first (the log reports 133 shadow maps).
Done when: the build plays start to finish by gaze, the mapping error is under 4 px, and the
frame-time numbers are written into `CLAUDE.md`.

**T03. A gaze check for every visitor, in the fiction, with no keyboard.**
Run the five-dot check automatically after START (the plan's version: four pins on the case file
"CASE #0714: SATO, REN. STATUS: UNSOLVED."). Keep the correction in memory for that visitor only:
remove the PlayerPrefs persistence and clear it when a session starts. If fewer than three dots
measure, retry once with larger dots, then carry on uncorrected and switch to the pointer fallback
(T30). Keep V and Shift+V for the operator.
Where: `GazeCheck.cs`, `TobiiGaze.SetCorrection/LoadCorrection`, `StartScreen.cs`.
Done when: two people in a row get their own correction with no key pressed, and a test covers
"the correction does not survive into the next session".

**T04. A session that ends and resets.**
(a) After the last beat show an ending card (see T15) and return to the title after about 20 s.
(b) If the gaze is lost for 3 s during play, show a quiet "look at the screen" line (T09); after
20 to 30 s with no eyes, reset to the title. Try Stream Engine's user-presence stream to tell
"looking at the desk" from "left the booth"; if it is not available on the ET5, use the lost-gaze
timer alone with the longer limit.
Where: `GuidedTour.Finish`, `TobiiGaze`, a new `Session` component; reuse `GuidedTour.JumpTo`'s
scene reload for the reset.
Done when: walking away mid-game returns the booth to the title by itself, and finishing does too.

**T05. No dead ends. DECISION.**
The project's rule so far is "tasks are the player's own actions, never automated". For a booth
the plan says otherwise. Recommended ladder for every task: the task's sheen at once (as now); the
chalk arrow at 8 s; the drift at 15 s; a spoken or written hint at 40 s; the game does it itself at
75 s and moves on. Inside the overlays use the existing `FusePuzzle.SolveAll`,
`CablePuzzle.SolveAll` and `PhotoView.SolveAll`, played as a visible action, not a jump.
Where: `GuidedTour.Task` (add the timers), `Inventory` (the overlays), the three puzzles.
Done when: a session with the gaze parked in a corner still reaches the ending, in under 12
minutes, and a test proves it.

**T06. Take the keyboard out of the visitor's experience.**
Remove "(hold your look, or E)", "E close" and any other key hint from what a visitor sees
(`SimHUD.OnGUI`). Make sure nothing a visitor needs is behind a key. List the operator's keys in
one place (Esc pause, V gaze check, Shift+G pointer, a new R to restart the session) and show them
only in the developer help box.
Done when: a full session needs no key, and no key name appears on screen outside the help box.

**T07. Make the surge safe.**
Reshape `HouseLights.Flash` and `Terminal.Surge` so that no more than three bright flashes fall in
any one second and the full-screen jump in brightness is smaller (let the lights dip rather than
strobe; keep the picture tearing, which is not a flash). Add a content note to the title: dark
rooms, sudden light and sound, eye tracking.
Done when: the keyframes meet the three-a-second limit and the note is on the title.

**T08. Get the test suite green.**
`GazeInACornerDoesNotSpiral`: the upper bound equals top speed times the duration exactly; allow
for frame timing. `GuidedWalkReachesRensRoom`: find why the front door opens while the test
expects the walk to wait (first suspect: with no scripted gaze set, the real mouse cursor is the
gaze in a windowed run; the test should park a scripted gaze off the target while it waits).
Done when: 31 of 31 pass windowed, twice in a row.

**T09. Tell the visitor when the tracker has lost them.**
During play, after 3 s of lost gaze, fade in one line ("Look at the screen") and fade it out when
the eyes return. Reuse `SimHUD.TrackerNote`'s style.
Done when: covering the tracker mid-game shows the line and uncovering clears it.

### P1. Put the concept into the play

**T10. Give the holds their arc.**
Make the dwell a property of the target, not one global number: about 1.0 s for the title, doors
and the first interactions; 1.5 s for clues; the long hold reserved for the end (T11). Keep the
0.25 s grace. Then run the dwell test the research document planned (0.8, 1.2, 1.5 s; count
accidental triggers; ask which felt natural) with three or four people and set the numbers.
Where: `PlayerController.dwellSeconds` (becomes the default), `Usable`, `Pickup`, `Door`,
`Inventory.PixelButton`, `StartScreen`, `PauseMenu`; the tests that assume 2 s.
Done when: dwell is per target, the tests pass with the new values, and the chosen numbers and the
playtest result are in `CLAUDE.md`.

**T11. The final hold: the copy runs on attention. DECISION (the story text and the Delete button).**
Replace the automatic copy with the planned ending:
- The bar advances only while the gaze is on Ren's screen. Look away and it waits, visibly and
  audibly (the disk idles), then resumes. No penalty, no failure.
- It stalls at 71 %: not enough room. Ren deletes his own folders, one at a time, each while the
  visitor keeps looking, until only CHI remains. The copy completes.
- On the laptop: "i dont remember much... but i remember you". Then the longest, calmest hold of
  the visit, 5 to 8 s on that line, with the light warming as it is held.
- Delete: recommended to remove it, or to make it Ren's suggestion that Chiro refuses. If the team
  keeps a real choice, it needs a consequence and an ending of its own.
Where: `TerminalGui.cs` (the transfer window), `Terminal.Copied`, `GuidedTour.LaptopEnd`,
`LaptopScreen`. Text is DRAFT until approved.
Done when: looking away pauses the copy; the folder sequence plays; a test drives it with a
scripted gaze that leaves and returns.

**T12. Make the talk with Ren the game's centre, not its intermission. DECISION (reply choices).**
In order of value:
(a) Ren's lines type only while the visitor's eyes are on his screen; look away and the typing
waits (story map step 8, "steady attention").
(b) The surge becomes the "don't look at the light" beat: the sparks and the failing lamp pull at
the edge of view; while the eyes are on them the picture breaks up further and Ren's line stalls;
back on the screen it steadies. Looking away is never punished beyond the wait.
(c) Two or three of Chiro's lines become a choice between two replies, picked by a 1 s hold; both
move the story on, they change her tone. (An Enter-by-gaze before each line was removed earlier at
the user's request; this is a different thing, a choice of words, but it is the same screen, so
ask.)
Cut two or three of the current 14 lines to pay for the time.
Where: `Terminal.Say/Type` (a "while attended" gate), `Terminal.Surge`, `Computer.Sparks`,
`GuidedTour` conversation loop, `ScreenButton` for the replies.
Done when: a scripted gaze that wanders makes the talk wait and a steady one lets it flow; test.

**T13. Let Ren's room be searched, and reveal by holding.**
Today the next clue is the only thing that shines, immediately. Change the order of help so the
visitor looks first: the room as it is for about 8 s, then the sheen, then the arrow and the drift
(the T05 ladder). And for at least two clues replace "pick up, viewer, KEEP" with the photo's
mechanic: the thing clears, warms or comes into focus while it is looked at and falls back when
the eyes leave, until it is read. Good candidates: the page in the book, the note in red on the
drawing. Keep the 3D headset viewer; it earns its time.
Where: `GuidedTour.Clue`, `Sheen`, `Accent`, `PhotoView` as the model.
Done when: a first-time player can find the first clue without the sheen, and at least two clues
use hold-to-reveal; tests updated.

**T14. Tell the "why". DECISION (writing).**
Bring the hairclip into the walk (it is already under Ren's desk as `Clue_Hairclip`): one more
clue, with one thought line from Chiro, and two lines in the talk so that the visitor learns she
tried the machine at twelve and he was pulled in getting her out. Optionally the scorch mark as a
glance, not a task. Keep it to about 20 s in total.
Done when: a player can say in one sentence why Ren is in the machine. Text marked DRAFT.

**T15. A real ending.**
After the final hold: the old CRT dies, only the laptop glows, a card "CASE #0714: FOUND", then the
exhibit's question, "What will you choose to give your attention to?", held for a few seconds
before the reset (T04). Fill or remove the `CutsceneSlot` placeholder so no build shows a labelled
dummy card.
Done when: the last thing a visitor sees is the question, not a desktop.

**T16. Sound.**
The minimum set, all loops and one-shots, mixed for headphones:
rain (outside, and muffled indoors), room tone for the house, footsteps on path, boards, stairs
and carpet, the front door and Ren's door, the fuse and each lever, the power coming back, the PC
fan and drive, CRT switch-on, key clicks under the typed lines, the surge, the cable seating, a
low held tone that warms while a hold is kept (the plan's "sound swells as your gaze holds").
Then replace the text-to-speech with recordings (the file names in `Resources/Voice` stay).
Where: `Tools/sfx_placeholder.py` makes placeholders; `Voice.cs`; a new small `Ambience` component
driven by `RoomZones` and `HouseLights`.
The team must choose the source (own recordings, or a CC0 library with the credits recorded as the
car's are in `Models/Peugeot504/CREDITS.txt`). Until then, generate placeholders so the mix and the
triggers exist.
Done when: no stretch of the visit longer than a few seconds is silent, and holds are audible.

**T17. The route choice and Route B's length. DECISION.**
(a) Where the choice is made. Recommended: back in the world, after the power returns, by where
the visitor looks (lit stairs or the basement door's light), with a default to Route A after a
time limit. The title then has only START. (The in-hall choice was removed earlier in favour of
the title; ask.) If it stays on the title, at least replace "ROUTE A / ROUTE B" with words from
the story and one line of premise.
(b) Length. Make Route B rejoin at "connecting the dots": after the basement, Ren's room plays
short (the headset and the PC only), because Dad's four finds already carry the trail.
(c) Pay off the cable: on Route B the cable puzzle uses Dad's "For Chi." cable, and one line of
the talk mentions Dad.
Done when: the two routes' logged times (T01) are within about 45 s of each other and both are
under 8.5 minutes.

### P2. Interaction quality and finish

**T18. Decide the free look with a real tracker.**
Playtest the edge-turning with three or four people on the ET5. Expected change: during tasks,
limit the turn to a small lean (about 20 degrees) or switch it off whenever the task's target is
on screen; keep it off while a document or the tray is being read. Measure, then set
`PlayerController.calmZone`, `panSpeed` and `GuidedTour`'s `yawLimit` accordingly.

**T19. Simplify the item viewer.**
One action instead of two: the item is kept, and the viewer closes on a single 1 s hold on
"CONTINUE", or by itself after a reading time. Draw the missing title art for Route B's items
(`Tools/ui_labels.py`, `Resources/UiLabels`) so every title uses the same lettering.

**T20. Teach the two verbs in the first half-minute.**
Make the opening the tutorial without saying so: the cab door shuts when the visitor looks at it
(a first 1 s hold); the cutting comes out of the bag when they look at the bag; one line of
Chiro's voice covers "rest your eyes on something to use it".

**T21. Lighten the reading at the start.**
The cutting: the headline, the photo and one pulled line must be readable at a glance; let Chiro's
voice carry the one fact that matters (her brother, missing seven years). Check all small text on
the exhibition screen from the chair.

**T22. Dress and light the workshop** to the standard of Ren's room: the pegboard and tools in
view, a room lift (`PainterlyMood.roomLifts`), the work lamp doing visible work
(`Editor/FurnishRouteB.cs`).

**T23. A title that sets up the visit:** one line of premise, the content note (T07), a slow sign
of life behind it for the attract state, and nothing that looks like a developer's menu.

**T24. Booth outputs, only if the physical booth is still planned. DECISION.**
A `BoothCues` component that sends short named cues over a serial port (power on, blackout, surge,
copy complete, reset) and does nothing if no port is configured. The ESP32 side is the team's.

**T25. Operator controls:** restart the session, end it quietly, a count of sessions played
(a number only, no gaze data), all on keys, none visible to the visitor.

**T26. The gaze report on the takeaway card. DECISION, probably drop.**
The plan itself notes that the Tobii 5 licence covers interaction, not stored or analysed gaze
data. Unless the team has confirmed the licence, do not build it.

### P3. Health

**T27. Clean `CLAUDE.md`:** move the Mac-only notes and superseded history to an appendix, fix the
Unity version (6000.6.8f1), put the Windows commands and the current rules at the top.

**T28. `GuidedTour.cs`: do not refactor before the exhibition.** Only extract what the tasks above
touch (the task timers from T05, the session log from T01). A full data-driven beat list is a
post-exhibition job.

**T29. Headless tests:** add virtual mouse and keyboard devices in the tests' set-up
(`InputSystem.AddDevice`) so the suite can also run in batch mode.

**T30. Pointer fallback without a keyboard:** when the gaze check fails twice (T03), switch to the
mouse or trackball by itself and say so in one line; the same `GazePoint` path already supports it.

### If time is very short

The smallest set that changes the most, in this order:
T02 (a build that runs), T03 (a gaze check for each visitor), T04 and T15 (it ends and resets),
T05 (nobody gets stuck), T07 (safe surge), T10 (shorter holds), T11 (the copy runs on attention),
T16 (sound). With only these, the booth works and the ending means what the project says it means.

---

## 6. Decisions the team has to make

1. **The exhibition date and what "done" must include.** The research document gave 1 Nov 2026 as
   the final build date; this review is ten days after it. The priorities above assume little time.
2. **Is the physical booth still planned** (CRT casing, ESP32 lamp and LEDs, props, two booths)?
   It decides T24 and how much the title and reset must do alone.
3. **Auto-solve (T05):** accept that the game finishes a task for a stuck visitor, against the
   earlier rule that tasks are never automated?
4. **Delete (T11):** remove it, reframe it, or keep it as a real choice with its own ending?
5. **Reply choices in the talk (T12c):** wanted, given that the Enter-by-gaze was removed?
6. **Where the route is chosen (T17a):** in the hall by looking, or on the title?
7. **Route B's shape (T17b):** may it skip part of Ren's room so the routes match in length?
8. **The backstory (T14) and the ending lines (T11, T15):** who writes and approves the text?
9. **Sound and voices (T16):** who records, or which library, and by when?
10. **Free look (T18):** is the team willing to restrict the edge-turning if the playtest says so?

## 7. Do not change

- The art direction and the "decisions from failures" in `CLAUDE.md`.
- The family photo and fuse box mechanics, except to add the hint and auto-solve ladder.
- The gaze plumbing: `PlayerController.GazePoint` as the single source, the scripted
  `GazeOverride` for tests and capture, the lost-gaze rules, the measured editor mapping in
  `TobiiGaze.Frames` (re-run `TobiiDiagnostics` after any Unity upgrade).
- "No HUD" for the visitor, the user's reticle design, the pixel buttons (the user's own reference).
- The claim the project makes: an experience, not a treatment. No wording in the game or on the
  card should suggest it improves attention.
