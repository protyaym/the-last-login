# The Last Login — with 2 routes (Unity)

**This project is the main game (`Documents/261009_Last Login`, copied 2026-11-06) with Route B
("What Dad knew", developed in `Documents/Last Login - Route B`) built in as a second path.** The
originals are untouched: never edit `261009_Last Login`, `Last Login copy 2` or the other Last
Login projects from here. `_previous_copy2_base/` holds this project's first version (built on
`Last Login copy 2`, without the fuse box, the talk and the laptop) -- Unity ignores it.

## The two routes (`Scripts/GuidedTour.cs` + `Scripts/GuidedTourRouteB.cs`, partial)

**The route is picked on the title** (user: "after start option give 2 further options - A and B
and then the game follows the chosen path"; `Scripts/StartScreen.cs`): START (rest the gaze 2 s,
click or Enter) gives way to **ROUTE A** "Ren's trail / up to his room" and **ROUTE B** "What Dad
knew / down to the basement", either side of where START was (a gaze still resting there picks
neither), chosen the same way (2 s rest, click, or A / B / 1 / 2) -> `GuidedTour.PresetRoute`.
Chapter 1 then runs as in the main game up to **catching her breath in the hall** (after the fuse
box, the front door eased to and the family photo), where `Choose()` takes the preset route
(`GuidedTour.Route`; null preset -- title skipped by tests or room keys -- is Route A). An earlier
version asked in the hall with invisible gaze way-boxes; they're gone. Previews:
`Snapshots/ui_title_start.png`, `ui_title_routes.png` (`StartScreen.Preview`).
- **Route A**: the chapter exactly as in the main game.
- **Route B** (`RouteB()`): back hall -> **open the basement door** -> down (facing ahead) -> a step
  out, her eyes go round the workshop -> **Ren's note** on the pegboard -> **Dad's statement** ->
  **his log** -> **the serial cable** on the JUNK box (each a `Clue` -- it shines alone; done when
  its viewer closes -- then Chiro's thought, `Voice.Think`, ids `routeb_*`, no recordings yet) ->
  **one walk, no stop, up to Ren's door** (user, 2026-11-13; it stopped at the top of the basement
  stairs and at the foot of the main stairs): up the basement stairs, round into the back hall,
  along the hall, round the stair's foot in one curve and up (`BasementToBackHall` +
  `BackHallToRensDoor`, 0.45 m/s; her eyes up each flight, level in the hall -- `Walk`'s
  `travelPitchAt` -- and over the last 1.3 m onto his door, so the landing's look at the door is
  skipped, `upFromBasement`); the climb's beat "Stairs" and its flicker start on the first riser
  (`ClimbStarts`). `RouteBViewIsSmooth` also fails any stop over 0.25 s on the way.
- **Ren's note to Dad** (user, 2026-11-13): blue-black ballpoint, its doodle sketched by hand --
  `Editor/RenNoteArt.cs` (run by `Furnish.RouteB`, menu The Last Login > Make Ren's Note) turns the
  print's red ink blue (`SourceArt/ren_note_red.png` is prints_routeb.py's original; the result
  is written over `Textures/print_ren_note.png`), lifts the old ruler-straight doodle off and draws
  the helmet, wires, arrow and computer again with a wobbling, tapering pen, lines gone over twice.
- **Both go on the same from "Stairs"**: the climb, Ren's door, his room and clues, his computer,
  the talk, the laptop, Copy or Delete. Route B arrives with Dad's four finds in the inventory.
- Room keys (dev): skip the title; the walk takes `PresetRoute` as it stands (set by an earlier
  title pick in the session; else Route A).
- Route B's world (`Editor/FurnishRouteB.cs`, after `Basement()`; prints `Tools/prints_routeb.py`,
  references `SourceArt/serial_cable_ref_coil|plugs.webp`, `tools_ref.png`): the re-stocked
  pegboard, Dad's chair pushed aside, the JUNK box on his desk with **Dad's cable** (user,
  2026-11-12): a **grey 9-pin serial cable, female at both ends** (a null-modem cable: laptop and PC
  both have male ports) in two loose loops with a tie, moulded hoods with a grip, steel plates and
  thumbscrews round the faces, **no tag** (its "For Chi." came off, user 2026-11-13; taken, Chiro
  thinks "Maybe this will come in useful. Ren's room next.", `routeb_cable`, DRAFT)
  (`FurnishRouteB.SerialCable / Db9Female`). Its
  grey is the `cable_grey` material of the cable from her laptop to Ren's PC (`Chapter1`'s "Laptop
  cable") and the puzzle's plug (`LaptopArt.Plug`): one cable on both routes, nothing swaps. (For
  a day it was a black VGA-HDMI cable after another reference -- dropped: it can't copy files, and
  HDMI is 2003.) Like Ren's headset it's itself in 3D in the viewer (`inspect3D`; `InspectStage`
  looks down from 50 deg at anything flat, 16 deg otherwise) and its tray icon is drawn in C#
  (`Chapter1.DadCableArt` -> `Generated/ui_item_dad_cable.png`). **KEEP only** (`canPutBack`
  false). **Route B's ending** (`GuidedTour.UseDadsCable`, after "Connect the laptop to Ren's PC"):
  with it in her tray, it shrinks out of the tray (`Inventory.Remove` now brings the tray up to
  show it) and Chiro thinks "Dad's cable. He kept it for this." (`routeb_dadcable`, DRAFT). Route
  A: nothing about the cable. Test `DadsCableConnectsTheLaptopOnRouteB`. Snapshots
  `routeb_close_Workshop_NullModemCable`, `routeb_viewer_Workshop_NullModemCable(_turned)`. Dad's work lamp, warm
  light from the basement behind the ajar basement door (`Furnish.RouteBLights`, after Lighting).
- Build: `-executeMethod LastLogin.Build.Builder.BuildRoutes` (scene + `routeb_*` /
  `route_choice_*` shots; menu The Last Login > Two Routes); `BuildAll` as in the main game.
- Tests added: `StartButtonStartsTheChapterByGaze` now goes START -> the routes -> ROUTE B by gaze;
  `RouteBGoesThroughTheBasementAndRejoins` (PresetRoute B, from the hall key, all of Route B by
  scripted gaze, up to Ren's first clue), `RouteBViewIsSmooth` (hall to Ren's door at
  60 fps; on Route B's beats no surface within 20 cm of the eye). The main walk test takes Route A (no
  preset). [SetUp] clears PresetRoute. The review capture picks ROUTE A on the title.
- Thought lines are DRAFTS.
- **The cab's tail glow lights only the road** (user, 2026-11-12: "the backlight ... comes all
  over"): `Chapter1.AddCabLights`' "Cab tail glow" is a spot just behind the bumper aimed back and
  down (52 deg, cone 95), not a point light -- 0.8 m behind the car it washed the bumper, plate and
  panel red between the lamps. Views `x_cab_rear(_close)`.
- **The newspaper's column under Ren's photo is set again** (user approved the preview,
  2026-11-12): `Editor/NewspaperEdit.cs`, run by `Chapter1.NewspaperCutting` on the painted cutting
  before its back is made -- "Ren Sato, 16" / "missing since the night of July 13", a bold
  pull-quote between double rules "His family has left a light on in his room every night since.",
  one short paragraph (his father repairs computers; the Sheriff's number) -- in Times New Roman
  (no Hoefler Text, no Python here); the old words are lifted off the paper first (a max filter).
  The headline, masthead, deck, photo and left column are cutting.py's. Words DRAFT
  (`NewspaperEdit.Caption / CaptionSub / Quote / Body`). Menu The Last Login > Preview Newspaper
  Edit -> `Snapshots/newspaper_edit_preview(_crt).png` (the _crt one at its size on the CRT).
  On screen: 2 s up, **8 s open** (user, 2026-11-12; was 6.5), 2.1 s folding.
- **Sitting down at Ren's desk, as a person sits** (user, 2026-11-12/13; `GuidedTour.SitAtDesk`, told
  by her eyes, her own movement and the chair, no hands): her bag is carried in her **left** hand
  (`CarriedPose`, was the right). She comes to the chair's **left** as she faces the desk (feet
  -2.84, -0.44; it was its right). The chair comes back off the desk a little and swings **75 deg to
  the left**, its seat toward her (1.3 s) -- her eyes stay on the desk, no look at the chair (user)
  -- she steps in front of it turning her back to it (1.5 s), lowers into it (1.6 s, the chair giving
  4 deg), swivels back to the desk (2.0 s) while the bag goes over from her left to her right and down
  onto the floor at the chair's right, where it always went (`HandBagOver`, an arc over her lap),
  glances down at it (1.0 s + 0.5), looks back to the screen and pulls herself in; then "Turn on
  Ren's computer". Every move eased minimum-jerk (`Mj`). Test `BagFromTheStreetAndSittingDown`
  (bag on her left, she comes from the chair's left, it swings 65-85 deg, set down only once
  seated, the glance).
- **Ren's door**: the pause once it's open is 0.8x (user, 2026-11-13): the swing 0.72 s (0.9,
  `DoorTask`'s `swing`), the held look from the doorway 1.92 s (2.4).
- **Hit boxes on screen**: `SmokeTests.HitBoxSurvey` (Explicit, run by name) plays both routes and
  writes every task target's size on a 27-inch 16:9 monitor (Standard profile) at the moment its
  task comes up -> `Snapshots/hitboxes.txt`.
- **The main stair's rail ends in a post under the upper floor's edge** (user, 2026-11-13: it ran
  on up to the top newel straight through the floor's fascia and the upper balusters, which stand
  on the same line, x -0.06): `Stairs.Main` stops it at z 0.86 in a square post from the stringer
  up to the fascia's underside (GC); from there to where the stringer passes GC the open side is a
  papered knee wall (x -0.075..-0.05) under the fascia; the upper balustrade guards the top of the
  flight as before. Views `x_stair_rail_end_hall|climb` (`Builder.RouteSnapshots`).
- **Pacing, 2026-11-12 (user)**: after the fuse box her eyes go to the family photo **round past the
  staircase** (`LookAt(..., via)`: the turn is nearly half a circle and the shorter way flipped to
  the front door with a few cm or a little panning; test `FamilyPhotoTurnPassesTheStairs`).
  Route B's basement walks are **1.1x** (`GuidedTourRouteB.BasementPace`: the step to the top of
  the stairs, the way down, to Dad's desk, to the JUNK box; the way back up is one walk at 0.45) -- not the walk to the
  workbench (0.45). The look down from the top is 1.8 s (2.2). **No stop facing the wall at the
  foot of the stairs**: one walk down and on, curving left past the stair wall's end with the view
  turning onto the workshop (heading 258) over the last 0.55 m, then a 1.2 s stop, her thought
  ("Nobody came down here but Dad and Ren.") running on as she walks to the workbench.

## The opening and closing cutscenes (user, 2026-11-14: "the opening cutscene is right after start game. The closing cutscene at the very end")

`Scripts/Cutscene.cs` (+ `CutsceneGain.cs`) plays `Resources/Cutscenes/Start_Cutscene_Subtitles.mp4` (1:48)
and `Closing_Cutscene_Subtitles.mp4` (0:28) -- the user's motion comics, copied from Downloads: 1440 x 1080
(4:3), 30 fps, H.264 + AAC 44.1 kHz stereo, subtitles burned in; each fades up out of black (~1 s) and ends
in black on its own, so the game adds no fades round them.
- **Opening**: once START is up the clip is prepared behind it (not during the logos: their score is kept
  in step with their picture); START fades the title (0.6 s) and it plays over the title's black.
  `StartScreen.Holding` stays true till it's done, so the tour waits; then the street fades in from black
  as before. `StartScreen.InOpening`.
- **Closing**: `GuidedTour.EndOfVisit` prepares it as the end's fade starts; after the 5 s fade to black
  (picture and the house's sound), `ClosingAfterBlack` 1.2 s, the cutscene, `BlackAfterClosing` 2.5 s,
  then the title (`ToTitle`). `EndToTitleSeconds` (30) only applies when there's no cutscene. About 37 s
  from Ren's last message to the title.
- Drawn by IMGUI at `GUI.depth` -1000 over a black screen (over every canvas and HUD), ScaleToFit: black
  sides on 16:9, as the logos. SimHUD draws nothing and the pause menu won't open while one plays
  (`Cutscene.Playing`).
- **Sound**: its own AudioSource (`ignoreListenerVolume`, `ignoreListenerPause`); the house's sound goes
  down under it through `AudioListener.volume` (`WorldDown` 1 s) and, after the opening, back up as the
  street comes in (`WorldUp` 2.2 s). The mixes measured ~-28 dBFS RMS with rare peaks at -6..-8 (the
  game's voices -15): lifted `Cutscene.GainDb` **+8 dB** through a peak limiter at -1 dBFS
  (`CutsceneGain`, OnAudioFilterRead). Tune by ear at the booth.
- Skip (operator, as the logos): Enter / Esc / click -> picture and sound down to black over 0.6 s, then
  on. Space (dev pause) holds it. A visitor just watches.
- Off: `Cutscene.Skip` (tests' [SetUp], the audio audit), `-tourCapture`, `-noCutscenes`; a clip that
  won't prepare in 6 s is skipped with a warning.
- Test `CutscenesOpenAndCloseTheVisit` (START by gaze -> the opening playing, heard, the house down, the
  chapter waiting; skipped -> the street, sound back; L -> the end -> the closing; skipped -> the title)
  -> `Snapshots/ui_cutscene_opening|closing.png`.

## Three players, one key per action (user, 2026-12-03) -- override the key notes below

After the exhibition the game is shown to a recruiter or faculty member on a laptop, with the
mouse (no tracker). The game stays eye-first: "I dont want ease in mouse playing. I want to show how
we have considered primary eye tracker to be the game mode." No gameplay change beyond the keys.
- **Who is playing** (`DevPause`): the **developer** = `DevPause.Allowed` (editor, Development Build,
  `-dev`) unless `DevPause.Guest`; a **mouse guest** = not the developer, no tracker running
  (`DevPause.MouseGuest`); a **tracker guest** = not the developer, `TobiiGaze.Active`. `SeesKeys`
  (developer or no tracker) shows SHORTCUTS and the skip hint. Guest mode: editor menu **The Last
  Login > Play as Guest** (`Editor/PlayAsGuest.cs`, EditorPrefs `DevPause.GuestPref`, read in
  `DevPause.Init`, applied at once when ticked in play), `-guest` in a build. Tests' [SetUp] sets
  `Guest` false. `GazeCalibration.Dev()` is `DevPause.Allowed`.
- **Guest keys** (everyone): move the mouse = look (the pointer is the eyes; G and mouse-look are
  gone, `gazeMode` stays true); **F** torch; **Enter** skips; **Esc** pause (also over the item
  viewer now). A click still uses what she looks at (E is gone). WASD / Shift / C are the developer's
  (`PlayerController`, `GuidedTour.Leash`): a guest only looks.
- **Enter** (`SkipKey.Take()` in DevPause.cs; one consumer per press, none while `PauseMenu.Showing`):
  logos, title START, a cutscene, a task (`GuidedTour.SkipTask` -> AutoSolve, its viewer or puzzle
  with it; the viewer leaves Enter to the tour while `GuidedTour.TaskUp`), an item in the viewer
  (Primary: put away), the credits. Nothing at "Where now?" (gaze or click only; 1 / 2 are gone),
  in the pause menu, on the end screen. Esc and clicks no longer skip logos, cutscenes or credits;
  Esc / Backspace no longer put an item back. `DevPause.NextKey` is gone.
- **"Press Enter to skip"**: bottom right on cutscenes only (`Cutscene.OnGUI`, `Cutscene.SkipHint`),
  for `SeesKeys`; gone once skipping.
- **Developer keys**: 1-7 chapters (SimHUD; `SimHUD.SceneNames`); **Backspace** back to the start of
  the chapter she's in (`GuidedTour.Back`, `Chapter` set as the walk reaches each), again within 3 s
  the chapter before (`Before`: Ren's door's is the basement on Route B, else the hall; the route
  kept in `backRoute`); **→** fast forward on / off (was Shift+→; → no longer skips a task); Space
  freeze; WASD / Shift run / C crouch (Ctrl gone); Tab free roam; K lights; N day; O coords; Y / T
  pose; **F1** help (H gone); F12 shot; **F3** gaze check, again cancels (was V, Esc); **F4** clear
  the correction (was Shift+V); F5 / F6 calibration; F7 overlay; F8 display (now developer only);
  F9 check; **F10** tracker / mouse (was Shift+G). Editor: F11, Ctrl+P. L (= 6), P and H are gone.
  `Editor/DevKeysCheck.cs` now presses Enter, and → on a walk between tasks.
- **Pause menu**: RESUME, SETTINGS, SHORTCUTS (`SeesKeys` only; the rest close up), ABOUT, RESTART,
  EXIT (at once, `ExitGame`), 108 apart from y 170, "Paused" at 330. **Re-arm**: a page change
  (and the end screen) disarms the button under the pointer until it leaves it -- a rest on
  Settings' BACK used to run on into RESTART. Show() puts the pointer at 0.06 of the height. Esc on
  a page: back to the menu. Fire numbers: 0 resume, 1 settings, 2 restart, 3 settings' back,
  4 / 5 volume, 6 / 7 end, 8 shortcuts, 9 its back, 10 about, 11 its back, 12 exit.
- **SHORTCUTS page** (`PauseMenu.ShortcutColumns(dev, editor)`): a guest -- one column, the four keys;
  the developer -- [0] playing, chapters, Backspace, editor; [1] developer, eye tracker & display.
  Keep it, SimHUD's F1 box and the scripts' Keyboard reads in step.
- **ABOUT** (`AboutPage.cs`, shared): the lettering, the story, DESIGNED BY, the course, the
  supervisor, the exhibition -- the user's words -- plus, with no tracker running, "No eye tracker
  here: the mouse pointer stands in for your eyes." On the title: ABOUT under START (108 below; the
  hint "rest your eyes on one" under both), its page on black over the logo, BACK or Esc to the
  title. In the pause menu: ABOUT, BACK. BACK at y -470 on both.
- Tests: `PauseMenuShowsTheShortcuts` (pages, one key per action, the re-arm), `PauseMenuAboutAndTheGuest`,
  `BackspaceGoesBackByChapter`, `TitleAboutAndBack`.

## Exhibition-day fixes, evening (user, 2026-11-14) -- override the notes below

- **Undone 2026-12-03: the basement and Dad's note are back** (user: "after Chiro enters the house and
  sees the photo of her and Ren, then picks up Dad's note, then she will have the 2 options"):
  `GuidedTour.BasementChoice` true -- the note lies on the hall table again and reading it asks
  "Where now?" (REN'S ROOM / BASEMENT), as in "The route is chosen in the hall" below. The title
  stays START alone (`StartScreen.RouteOnTitle` false). The note below is how it was.
- **No basement, no Dad's note**: `GuidedTour.BasementChoice` false -- the note (`Secret_DadNote`) is
  switched off at runtime (`FindTwoRoutes`; the scene still builds it), nothing asks "Where now?", the
  walk always goes up to Ren's room (`Choose` -> Route A, "no basement choice"). Route B's code stays,
  reached only by a preset route (tests, developer). Tests `DadsNoteLeadsToTheBasement`,
  `DadsNoteCanLeadUpToRensRoom` fail by design now.
- **Ren is never heard**: `Voice.Say` plays nothing for `who == "REN"` (his lines only typed, timed by
  `Voice.Estimate`); his clips (`ren_who`, `ren_always`, `talk_02/09/10`) moved to
  `SourceArt/voice_outdated/ren/`. His keys (`key_far`) still sound. Chiro's voice is unchanged.
- **Ren's sticky note's hit box 2x** (13.5 -> 27 cm) while its clue is the task (`GuidedTour.Clue`,
  `NoteHitScale`), back to 13.5 after so it doesn't stand over the CRT's reply pads and Copy.
- **No KEEP / PUT BACK / CLOSE** (`Inventory.AutoPutBack`): a picked-up item shows in the viewer with no
  buttons for `Inventory.ViewSeconds` (note 4.5 s, book and drawing 6, others 5; counted only while the
  viewer runs, not paused) and goes back where it was found (`ItemPutBack`: the clues are done). The
  photo picked up again after its question: no PUT BACK, back after 5 s. A `canPutBack` false item
  (Dad's cable) is kept; from the tray: closed. Enter / Esc (operator) end it early; `Primary` on a
  world item puts it back (auto-solve too). Tests `KeepAndPutBackWorkWithTheGaze` and the KEEP asserts in
  Route B's tests fail by design.
- **Shorter gaze dwells**: world targets (items, doors, PC, bag, laptop, reply pads, Copy)
  `PlayerController.WorldDwell` 1 s (was 2; set over the scene's saved 2 in Awake), the tray's icons
  1 s (2), a person in the photo 0.8 s (1.2). Menus (2/3 s) and the puzzles (0.7-0.9 s) unchanged.
  `NoteIsPickedUpByLookingAtIt` updated (taken at 1 s, no buttons, back by itself) and passing;
  `GuidedWalkReachesRensRoom`, `CreamBookIsPickedUpByLookingAtIt` pass. The rest of the suite not re-run.

## After the exhibition (user, 2026-11-15) -- override the notes below

- **The family photo is silent**: "That's me." / "Ren." show as text only (`PhotoView.Choose`); the TTS
  clips `chiro_ren`, `chiro_thats_me` moved to `SourceArt/voice_outdated/placeholders/`.
- **No tracker: straight to the logos.** `TobiiGaze.NoDevice` (the runtime looked and found no tracker, or
  no runtime): `GazeCalibration` stops waiting at once (was up to `ConnectWait` 4 s of black) and
  `StartScreen` sets `LogoIntro.Direct` -- no black lead, no tube coming on, the Illuminati Games logo
  starts as soon as its video is ready. With a tracker, or `-noTobii` / tests: as before.
- **Volume in Settings** (`Scripts/GameVolume.cs`, `PauseMenu`): QUIETER / LOUDER pixel buttons and a
  ten-step amber bar with "Volume: N %", tenths, remembered (PlayerPrefs `LastLogin.Volume`). The
  listener's level is `GameVolume.Master` (every former `AudioListener.volume = 1f` is `GameVolume.Apply()`);
  the cutscenes' own sources (they ignore the listener) take it too (`Cutscene.Rescale`). Test
  `SettingsVolumeByGaze` -> `Snapshots/ui_settings_volume.png`.
- **The empty cutscene slot after the copy is gone** (its card "CUTSCENE SLOT after_copy ... (P26b)"):
  the beat is removed from the walk; the closing cutscene is the outro. `CutsceneSlot` stays, unused.
- **Credits after the outro** (`Scripts/Credits.cs`, `GuidedTour.RollCredits`): on black, a slow roll
  up (58 px/s at 1080p) -- the title, Illuminati Games, Designed by (Aakash Singh, Duwarakeswar D S,
  Protyay Mukhopadhyay, Maheedhar Sai K), For (DES638 Human-Machine Interaction; First Semester, Masters
  in Design; Department of Design, IIT Kanpur), Supervised by (Dr. Gowdham Prabhakar, In-Charge of HIVE Lab
  (Harmony, Interaction, and Versatile Exploration Lab); the website links it to home.iitk.ac.in/~gowdhampg/), As part of the
  (HMI Horizon '26 Exhibition), Voice credit (Oorja Joshi), and the Peugeot model's CC BY line; the
  last block stops mid-screen, holds 4 s, fades. Then 2.5 s of black and the title. Georgia / Courier
  New from the OS (IMGUI, depth -1001). Enter / Esc / click skip it. Off where cutscenes are off.
  `CutscenesOpenAndCloseTheVisit` checks it -> `Snapshots/ui_credits.png`.

## The end screen, and the editor opening fullscreen (user, 2026-11-15) -- override the notes below

- **After the credits: RESTART or EXIT** ("when the end credit finishes, dont restart again"): no return
  to the title by itself. `GuidedTour.EndMenu` (beat "End menu", `EndMenuAfter` 1.2 s of black after the
  credits) -> `PauseMenu.ShowEnd`: on black, the title's lettering, RESTART (-> `GuidedTour.ToTitle`, as
  before) and EXIT (`PauseMenu.ExitGame`: stops play in the editor, `Application.Quit` in a build), the
  menu's buttons (gaze 2/3 s or click; Esc / P don't close it). `PauseMenu.EndOpen` / `Showing` (SimHUD's
  reticle). The pixel font gained X. With no cutscene / credits (tests, -noCutscenes) it comes
  `EndToTitleSeconds` after Ren's last message. `BlackAfterClosing` is gone. Tests
  `TheVisitEndsInBlackAndReturnsToTheTitle`, `CutscenesOpenAndCloseTheVisit` (RESTART by gaze) ->
  `Snapshots/ui_end_screen.png`.
- **The editor came up fullscreen, no menus, the first time after the Hub** (closed and opened again:
  normal). Cause, reproduced: the editor was quit while the game played fullscreen -- the layout saved on
  quitting kept PlayFullscreen's borderless popup (and the docked Game view on Display 8), and the next
  start put it back over the whole monitor as a plain "Game" window (its title and toolbar reset, so the
  old title check missed it). Fixed in `Editor/PlayFullscreen.cs`: out of fullscreen on
  `EditorApplication.wantsToQuit` / `quitting` (before the layout is saved), and for 20 s after a start
  any Game view in a popup container is closed and a Game view left on Display 8 goes back to Display 1.
  Check: `Editor/FullscreenQuitCheck.cs` (`-executeMethod LastLogin.Build.FullscreenQuitCheck.Repro` quits
  mid-play; `.Inspect` lists the windows after a start) -> `Snapshots/fullscreen_quit_check.txt`. Back up
  `UserSettings/Layouts/default-6000.dwlt` before running Repro (it saves the layout).

## Developer skip keys (user, 2026-11-15)

Editor, dev builds and `-dev` only (`DevPause.Allowed`, like L); not on the title, the pause menu or while frozen.
- **→ (right arrow)**: the task that's up now is done at once, exactly as the 60 s auto-solve does it
  (`GuidedTour.SkipTask` -> `AutoSolve(target, byKey: true)`; not counted in `AutoSolved`; console
  `[Tour] '<beat>' skipped (→)`). An open viewer or puzzle is finished. **With no task up it
  fast-forwards to the next one**, and on the logos, START, the cutscenes and the credits it's the
  operator's Enter (`DevPause.NextKey`) -- user, 2026-11-15: pressed on the street it did nothing.
  Check `Editor/DevKeysCheck.cs` (`-executeMethod LastLogin.Build.DevKeysCheck.Run [-fromLaptop]`: Play,
  then only a real → every 1.5 s, logging where the game is, to the end screen) ->
  `Snapshots/dev_keys_check.txt`; first run: logos to the end screen in 118 presses. It sends keys to
  the window in front: hands off, and kill its Unity if its command is stopped.
- **1-7 jump to a scene** (replacing the room keys 1-0 and Shift+digit teleports; 8, 9, 0 do nothing):
  `GuidedTour.SceneKeys` -> `JumpToScene(Checkpoint)`, a fresh house with every stage before done, no
  title: 1 Street (out of the cab), 2 Hall (into the house, the fuse box task), 3 Basement (Route B from
  the hall table, no note or choice; new checkpoint), 4 Landing (Ren's door), 5 Computer (his clues
  skipped, seated, "Turn on Ren's computer"; new), 6 Laptop (as L: her bag, then the laptop), 7 Credits
  (on black, then the end screen; new). Checkpoint order: Street, Hall, Basement, Landing, RensRoom,
  Computer, Laptop, Credits (`Reach` uses >=). `JumpTo(zone)` stays for the tests. Help box (H) lists
  them. Test `SceneKeysJumpToEachScene`.
- **Shift+→**: fast forward -- the game at `GuidedTour.FastForwardScale` (8x) until the next task comes up,
  the visit ends or a cutscene / the credits start; Shift+→ again stops it. Not taken while a task is up
  (→ first). The listener at 30 % of `GameVolume.Master` meanwhile. `DevPause.SetScale` keeps the speed
  across a Space freeze; `DevPause.Init` and `GuidedTour.OnDestroy` put timeScale back to 1.
- SimHUD shows "TASK SKIPPED" (1.5 s) / "FAST FORWARD 8x" top right; the H box lists both.
- Test `DevKeysSkipTheTaskAndFastForward` (fuse box skipped, fast forward to the photo, the photo skipped).

## Play fills the screen (user, 2026-11-14 evening: "Whenever I hit play the game needs to go full screen on windows")

`Editor/PlayFullscreen.cs`: Unity 6.6's editor has no fullscreen Game view, so on Play (at `ExitingEditMode`,
so the game starts at the monitor's size) a second Game view opens as a borderless popup (`ShowPopup`, no
toolbar, the docked view's vsync) over the whole monitor the docked Game view is on -- Win32 `SetWindowPos`
to the monitor's rect, as Unity keeps popups off the taskbar -- and takes focus, so it is
`PlayModeView.GetMainPlayModeView`: the game renders to it, sizes `Screen` by it, takes keys from it, and
TobiiGaze maps the gaze onto it (its host is a plain HostView, no border). The docked Game view is put on
Display 8 meanwhile (else the house renders twice), back on leaving; `EditorPrefs`
`LastLogin.PlayFullscreen.DockedDisplay` puts it back after a crash. Leaving Play closes it.
- **F11** in play: out of fullscreen and back (Win32 `GetAsyncKeyState`, only with the editor in front --
  the Input System missed a quick tap). **Ctrl+P** stops play. Esc stays the game's.
- Menu **The Last Login > Play Fullscreen** on / off (this machine's EditorPrefs, on by default).
- Off for tests (`InitTestScene*`, `-runTests`), batch mode, `-noFullscreen`.
- Check: `Editor/PlayFullscreenCheck.cs` (menu The Last Login > Check Play Fullscreen, or
  `-executeMethod LastLogin.Build.PlayFullscreenCheck.Run -noLogos -noTobii` with no editor open; it sends
  F11 / Esc / Ctrl+P while the editor is in front: hands off) -> `Snapshots/play_fullscreen_check.txt`.
  First run (the display was 800 x 600 then): the window exactly on the monitor and in front, the picture
  800 x 600, one render a frame, the gaze mapping 0.0 px off at five magenta squares, Esc kept it, Ctrl+P
  closed it and put the docked view back. F11 failed (Input System); fixed with GetAsyncKeyState, not
  re-run yet.

## The hidden eye calibration (user, 2026-11-14 afternoon; from the prototype's `LastLogin_Tobii_Pack`)

Before the logos, with a tracker connected: the street from the front gate (GuidedTour places the camera
there while the title holds) comes out of the black as the eyes settle, then **nine warm lights come on one
by one** (street lamp copies, porch lights, glints in the wet road; each with `elec_crackle` from the pack)
-- each a calibration point. **First a line** (user, 2026-11-14): "Look at each light until it dims"
(`GazeCalibration.LookLine`, DRAFT, the title's whisper line) for 2.5 s before the first light, gone once
the first light has dimmed; **a light the eye has rested on dims to 22 %** (`DimTo`, over `DimSeconds` 0.6 s;
was 45 % over 0.4 s -- user: halve it so it's clear the look dims it). The street is at 85 % black and its own lights are off meanwhile; each light
has a bright UI bulb on a canvas at 60 (the title's is Inventory's at 50). A fit (`GazeFit`, 2nd-order per
axis) maps Tobii's gaze to the picture; **good** = leave-one-out median <= 3.5 %, p90 <= 7 % of the screen
height. Poor: "let your eyes adjust to the dark", **Tobii's guest calibration** (`Tobii.Configuration.exe
-G`, never the owner's profile), the street back first (the prototype's blank-screen bug), one more round,
the better fit kept. Then the street goes back under the black and the logos and START come as before.
No tracker connected within 4 s (`GazeCalibration.ConnectWait`), Shift+G mouse chosen, `-noTobii`,
`-tourCapture`, tests: no calibration, the title as it was.
- Files: `Scripts/Tobii/GazeCalibration.cs` (the sequence, the lights, `GazeOverlay`), `GazeFit.cs`,
  `TobiiConfig.cs` (the pack's), `TrackerFeed.cs` (adapter: the pack's TobiiGaze API over **this game's
  TobiiGaze** -- the pack's own TobiiGaze.cs was NOT added: two Stream Engine connections, one name);
  `Editor/CalibrationPreview.cs`, `Editor/TobiiProbe.cs` (play mode, menu).
- **The fit is applied by TobiiGaze** (`Point = Fit.Map(filtered gaze)` in place of the window mapping and
  the V correction), not through `PlayerController.GazeOverride` as in the prototype (here that is the
  scripted gaze: it beats the tracker and switches off lost-gaze handling, the edge reach and Shift+G).
  The project's own 1-euro filter stays; the fit is made from Tobii's unfiltered samples
  (`TobiiGaze.TryGetRaw / RawSamples`). `TobiiGaze.Hidden` (lost, V check, or the lights running): the
  pointer is off screen.
- **V** (user's choice): a completed gaze check drops the visitor's calibration fit (its correction and
  the window mapping stand); Shift+V clears both.
- Keys (editor, dev builds, `-dev`): **F7** overlay (raw red, the game's pointer green, the lights'
  targets), **F9** accuracy check (the pack's F8: F8 is DisplayProfile's), F6 recalibrate / F5 Tobii first
  (on the title).
- StartScreen: holds the logos while `GazeCalibration.Busy`, its black = `GazeCalibration.Veil`, a
  `Whisper` line; START comes up after. SfxScene: no title music during it (the rain only).
- Logs (`Result` JSON) **in the editor only** -> `Snapshots/calibration/` (user: none kept from the
  public). Console: `[GazeCalibration] attempt N: 9/9 lights, accuracy median X% p90 Y% -> good`.
- Player settings (Run In Background, Fullscreen Window, native resolution, Alt+Enter) were already set;
  `Builder.BuildPlayer` sets them too.
- Tests `CalibrationTests.EyeCalibrationFindsTheCorrection`, `EyeCalibrationComesBackAfterTobii`
  (`TobiiGaze.Simulated`, `GazeCalibration.TobiiStandIn`; windowed play mode).

## Exhibition-day fixes (user, 2026-11-14 morning)

- **Title**: no eye-tracker status line under START any more (`SimHUD.TrackerNote` removed; the
  operator reads the tracker's state in the H box).
- **Fuse box task: two lines** -- "Find the fuse box" / under it, smaller, "Turn on the electricity in
  the house" (`GuidedTour.OnGUI`: a task line's text after a `\n` is drawn as a second line).
- **Fuse box door label** (`Editor/FuseSignArt.cs`, run by `Chapter1.FuseBox`; menu Make Fuse Box Sign):
  the electrical-hazard sign (yellow triangle, black border, black bolt), CAUTION in yellow on a black
  band, FUSE BOX, on a riveted cream plate 16 x 18.7 cm, written over `Textures/print_fuse_plate.png`
  (was prints.py's "FUSES"); five vent slots under it. The puzzle's own instructions card is unchanged.
- **Photo**: the wipe brush is 140 px of the picture (was 80). The warm vignette round the person in
  focus is the viewer's child now, not the carried photo's: put back, it stays put and fades with
  the carry (it rode down to the table with the photo, squashed and tilted).
- **Ren's door handle opens his door**: `Door.handle` (between the knobs, set by `Doors.Make`) and
  `handleRadius` (Ren's: `GuidedTour.RenHandleRadius` 0.16 m, set by Interior, or at runtime on an
  older scene); `PlayerController.DoorByHandle` -- the aim ray passing within it, the handle in sight
  -- counts as on the door. A sphere test, no collider (a box would stand in the doorway and under the
  floor-following rays).
- **Ren's sticky note says it's a book's page and is bigger** (`Editor/StickyArt.cs`, run by FurnishUpper;
  menu Make Ren's Sticky Note): "Page 47 / of the book / Theory of / Digitization" (the title underlined,
  DRAFT words `StickyArt.Lines`), Ink Free in blue ballpoint, over `Textures/print_sticky.png`
  (prints.py's original kept at `SourceArt/sticky_python.png`); 10 cm square (7.6), its middle at
  (-0.130, 0.104) on the bezel so it takes about as much of the glass as before; hit box 13.5 cm.
- **Page 47's sketch drawn again** (`Editor/BookPageArt.cs`, run by FurnishUpper; menu Make Page 47):
  prints.py's page (`SourceArt/book_p47_python.png`) with his old doodle lifted off by its blue, the
  helmet sketched with `RenNoteArt.Pen` in three-quarter view (dome gone over twice, rubber rim, hatched
  visor, 14 electrodes on the 10-20 places with leads to a tied bundle, a box "ADC", shading, "Cz",
  "like this" + arrow, "14 ch?") -> `Textures/print_book_p47.png`. Shared text drawing: `Editor/TextStamp.cs`.
- **Newspaper highlighter** (`NewspaperEdit.Highlight`, after the column's edit): yellow marker multiplied
  under "Ren Sato, the 16-year-old / missing since the / night of July 13," -- "no sign of / forced entry
  and nothing was / taken." -- "light on in his room" (`NewspaperEdit.Marks`, measured off the cutting).
  Menu Make Newspaper Cutting (`Chapter1.MakeNewspaperCutting`) remakes the cutting alone.
- **Sitting down is one motion** (`GuidedTour.SitAtDesk`): the same beats (chair out and round 75 deg,
  her back to it, down, the swivel and the bag over, the glance, pulled in) as overlapping
  minimum-jerk strokes added up on one timeline (each used to start from rest and stop dead -- seven
  stops; the eye's drop was eased twice, `InverseSmoothStep` undoes StandingEye's); the eyes lead each
  turn, her feet bob on the step, the seat gives 1.5 cm (`sitSink`) as it takes her. ~8.8 s (was ~10.8).

## Exhibition-day fixes, second round (user, 2026-11-14 midday)

- **The white square in the fuse puzzle** was the photo's vignette (first round's fix made it the viewer's
  child): created active, a default 100 px white RawImage with its soft clear middle over every viewer
  until a photo was shown. Now created off and transparent (`PhotoView` constructor).
- **The route choice is two cards** (`Inventory.ShowChoice` overload with pictures and times; `BuildCards`,
  `CardAt`, `ShowCards`): a dark panel each with a painted view (`Resources/RouteChoice/ren|basement.png`,
  16:9 crops of `Snapshots/polaroid/raw_2_rens_door` / `raw_5_workshop`), the button, its line and a time
  (`GuidedTour.ChoiceRenTime` "About 6 minutes" / `ChoiceBasementTime` "About 8 minutes", DRAFT -- A
  measured, B summed from its script, see the comment). A look anywhere on a card counts as on its button;
  the card under the eyes gets an amber border. Fits 4:3 (1140 of 1440 wide). View `x_fix_route_choice(_hover)`.
- **The scorch mark is gone** (`Clue_ScorchMark`, the script's Clue 2 on the carpet beside Ren's chair;
  never a task): soft, it read as a shadow; redrawn as a burn, still as a stain -- user, 2026-11-14:
  "remove the stain on the carpet". Don't re-add it. (`Textures/print_scorch.png` is unused now.)
  View `x_fix_rens_room_doorway`.
- **The book in the viewer is a book** (`Editor/BookFoldArt.cs` -> `Generated/ui_book_p47_open.png`,
  transparent ground): page 47 bent back on its spine -- squeezed and shaded into the gutter, the
  folded-under pages as a block of edges right and bottom, the cream cover and its rolled spine, a drop
  shadow. `Pickup.viewSize` (1.3 for it) and `Pickup.ownShadow` (no blob shadow). View `x_fix_book_viewer`.
- **The headset's 3D view fades round, no square** (`Resources/UiRadialFade.shader` on `Inventory.model`,
  RectMask2D only as the fallback), and the light pool behind it is broad and rimless (`InspectStage.Pool`).
- **The headset drawing has its wiring** (`Editor/HeadsetDrawingArt.cs`, over `print_headset_drawing`
  from `SourceArt/headset_drawing_python.png`): the front harness to the amp board with ties and solder
  dots, dashed LED leads, a ground, E8-E12 on the side view with leads over the crown to the DB-25, a REF
  ear clip, and the signal chain across the top (E1-E14 -14-> AMP x3 -> ADC 12 bit -256/s-> UART 9600 ->
  DB-25 -> PC). View `x_fix_headset_drawing`.
- **Her bag is set aside before she sits** (`GuidedTour.SitAtDesk`, the first 2.3 s of its timeline):
  her eyes to the floor ahead of her left foot, she bends (eye 0.42 m down, 0.2 m forward: `sitSink`,
  `lean`), the bag comes down with her hand in an arc swinging a little from its handle, touches down
  (`bag_set_down`), rocks and settles; she straightens as the chair comes out. It stands at
  `GuidedTour.BagAside` (-3.28, -0.6), front to the chair -- Chapter1 builds it there, so `bagHome` -- on her
  left at the desk; the laptop's flight to the right of his keyboard arcs over the desk's edge, away from
  her (`TakeOutLaptop`). `HandBagOver` (the bag over her lap to the chair's right) is gone. Test
  `BagFromTheStreetAndSittingDown` updated (set down before she sits, on her left).
- **Her laptop is taken out by hand, not flown** (user, 2026-11-14 afternoon; `GuidedTour.TakeOutLaptop`, one
  6.3 s timeline of overlapping minimum-jerk strokes): she leans to the bag at her left (`lean`, `sitSink`), it's
  drawn up out of it on its hinge edge (a catch on the leather, `bag_stow`), she straightens and brings it round in
  front of her turning it flat, across over the desk, lowered -- far edge first, the near edge coming down
  (`laptop_set_down` at 3.85 s) -- a 1.5 cm slide into place; then the lid: cracked open, pushed a little past
  open, settling (`ChiroLaptop.SetLidAngle`). Her eyes follow it and reach the desk first. `DeskClearance`
  lifts it over the desk top if a pose would cut into it.
- **The cable puzzle fits the screen** (user: on the 4:3 CRT it was zoomed in and ran off the sides):
  `CablePuzzle.Fit` scales its layout to the canvas width less 80 units a side, never up (0.85 on 4:3, 1:1 on
  16:9); the line keeps its type size. Both checked by `SmokeTests.LaptopOutAndCablePanelShots` (Explicit, at the
  CRT size profile) -> `Snapshots/x_laptop_out_NN.png`, `x_cable_panel_crt(_held)|wide.png`; first run: 6.3 s, its
  lowest corner 0.8 cm over the desk top, every port on the 1027 x 771 picture.
- `Mathf.SmoothStep(a, b, t)` interpolates a..b -- it is not GLSL's smoothstep; use `PaintKit.Smooth(a, b, v)`.

## The talk's script (user, 2026-11-14)

`Ren's Computer Dialogue.md` (project root) lists every line on Ren's computer and the laptop, in
order; the user edits it and the changes are copied into the code (`Terminal.Talk`, `Terminal.Replies`,
`Voice.Thoughts`, `TerminalFailing.FaultLines`, `TerminalGui`, `LaptopScreen`, `GuidedTour`'s last line).
First edit applied: lines 1, 4, 6, 12 rewritten; line 13 ("There's a laptop in my bag. Hold on, Ren.")
is **one button, no choice** (`Terminal.OneButtonAt` / `OneButton`: `OfferReplies` with one option, task
"Answer Ren"); choices stay at lines 5 and 7. Their old voice placeholders (`talk_01/04/06/12/13`) were
moved to `SourceArt/voice_outdated/` (they said the old words; the typing follows a clip's length) --
those lines are silent until recorded. Test `BothRepliesShowAfterALongQuestion` now checks the one button.
**Shortened** (user, 2026-11-14, `Ren's Computer Dialogue - Shorter.md`; Chiro's lines are recorded, so
only Ren's changed): Ren 8 messages -> 6 (1+2 and 8+9 merged). **Line numbers are kept** -- the merged-away
slots 2 and 9 are empty and skipped (`Terminal.Skip`, in the tour's loop, `Say`'s reading pause and
`FillTalk`), because the recordings are named by number (`talk_NN`, `thought_NN`, replies at 5/7, one
button at 13). `SurgeAfter` finds "computer pulled me in" (line 8), so the machine fails at slot 9 as
before. `talk_08`'s placeholder moved to `SourceArt/voice_outdated/` too. The pacing options in that file
are not applied.
**Chiro's voice-over is in** (user, 2026-11-14): the recordings (`Assets/Audio/*.aac`, several takes per
file) were cut into takes and cleaned by `Tools/vo_clean.py` (Blender's Python: mono, 80 Hz high-pass,
de-esser, light noise reduction, 2.5:1 compression, -15 dBFS active RMS / -2 dB peak like the other voice
clips, trimmed tight, breaths out); the user circled one take per line on the "Chiro VO Takes" page
(https://claude.ai/artifact/42i3tr49Tugwka2jue8RWw, picks in its db `picks/current`) -> `Resources/Voice/`
`talk_00/03/05/07/11/13`, `thought_0/3/5/7/11` (48 kHz mono; the TTS placeholders are in
`SourceArt/voice_outdated/placeholders/`). Line 13's recording says "Yeah, I know what to do.", so the
screen line is that now (was "There's a laptop in my bag. Hold on, Ren."). Not recorded: Ren's lines,
Chiro's B choices (`talk_05b`, `talk_07b`). `Thought_13 alt.aac` (an unused thought) was left out.

## The logos before the title (user, 2026-11-13: "tastefully ... a CRT, hence the retro style")

`Scripts/LogoIntro.cs`, started by `StartScreen` under its buttons: black 0.6 s (the rain held
back, `RainFX.Duck`), the tube comes on (the picture squeezed to a bright line that opens up; Sfx
switch + a faint glitch), **IlluminatiGames_Logo_4x3_1080p60** (8.6 s), which **eases down to black**
(1.1 s, then 0.3 s of black -- user, 2026-11-13: a channel change of rolling static was "too
strong"), then **TheLastLogin_MotionLogo_4x3_clean_1440x1080p60** (the revised, clean cut, 2026-11-13; the first,
`..._4x3_1440x1080p60`, is still in the folder, unused: same timing, but static baked in), which **stops on its settled frame
(`LogoIntro.HoldAt` 7.0 s; it is still from 6.25 to 8.25 s, then fades out) and stays as the title**
(user: "integrate 4 and 5 ... put the start button there"); START and its line fade up under it (0.9 s, `StartScreen.RevealSeconds`;
`StartScreen.UnderLogo` 165 lower than under the lettering), usable only once up (`Ready`); the
rain comes back. START fades the logo out with the title. The title's own lettering ("The Last
Login", Gazette) shows only when there are no logos (tests, `-noLogos`, a video that won't play).
**The first cut's baked-in static was calmed** (not needed for the clean cut: `Calm` skips it) (user: "dial down on the static ... more consistent"):
`Resources/LogoDenoise.shader` (UI, 7x7 bilateral, step 2 texels, edge 0.15, black point 0.0015
linear; `LogoIntro.Denoise` 0..1) on The Last Login's video only, playing and held alike -- its
background measured 2.3/255, grain sd 1.5 in both (it was 6.9 playing, 16.1 on the title). No
grain added over the held frame (`LogoIntro.Grain` 0: any lifted its black). The videos (`Assets/Logos`, silent H.264, 4:3) fill the CRT; on 16:9 they stand centred with black
sides. No scanlines added (the real tube has its own). The reticle and tracker note wait for the
title. Enter / Esc / click skip ahead (operator; skipping the game's logo jumps to its settled
frame). Plays again after RESTART. Off for tests (`LogoIntro.Skip`, SetUp), `-tourCapture`,
`-noLogos`. `Resources/LogoReel.asset` points at the videos in order (`LogoReel.Names`), made on
editor load by `Editor/LogoReelAsset.cs` (menu The Last Login > Make Logo Reel). Test
`LogoIntroPlaysBeforeTheTitle` -> `Snapshots/ui_logo_on|logo1|change|logo2|title.png`.

**The studio logo's sound** (user, 2026-11-13: "use this audio to compose the sound for the
Illuminati games logo ... act like an audio producer"): `Tools/logo_audio.py` (Blender's Python)
cuts the 38 s cue `SFX_Last Login/Illuminati logo.mp3` (one Eb drone throughout, so splices stay
in key) to the logo's picture -> `Resources/Sfx/logo_illuminati.wav` (9.8 s: the logo, its fade to
black and the black after) and `Snapshots/logo_illuminati_preview.mp4` (picture + sound, to
review). The cue's opening pad under the wireframe; its low entry (cue 2.50) on the eye's snap
(1.35); the low cluster under the iris and rings (5 dB back; its second low section bridges
4.3-5.6); a reverse swell of the bright hit into the white flash (5.70: hit cue 7.67 + the low entry
for weight); dropped away on the cut to dark (6.10); the closing double accent (cue 30.60) with the
other low entry (28.55) as a boom on ILLUMINATI GAMES (6.20) -- the loudest moment -- ringing out
over the plain Eb drone, out with the picture. Re-run the script after changing it. `LogoIntro.Score`
starts it on the video's first frame, measures the start offset from 0.25 s and takes it out once
at 0.75 s (under the pad, before the snap), aiming at the output latency less a frame
(`ScoreTarget`); measured: no drift, the start varies -50..-3 ms; after, within ~1 ms. Skipped: it
fades with the picture. Sfx level `logo_illuminati` 0.9; imported as Vorbis 0.9 (SfxImport: no
ADPCM on `logo_*`). The test logs the offset and asserts the median under 25 ms.

**The game logo's sound** (user, 2026-11-13: "use these two ... compose the SFX for The Last Login
logo"): `Tools/logo_audio_lastlogin.py` from `SFX_Last Login/Techno Buzzing.mp3` (a steady
electrical buzz, nearly all hiss ~8 kHz over a 60 Hz hum: its low-passed layers are level-matched
up) and `Keyboard typing - Logo.mp3` (sliced at its transients into 37 light and 29 heavy
keystrokes) -> `Resources/Sfx/logo_lastlogin.wav` (12.5 s) and `Snapshots/logo_lastlogin_preview.mp4`
(held from 7.0 s as in the game). On the picture's beats (read off its frames): a soft key tick
and the hum waking muffled on the cursor (0.50); the buzz opening up as it stretches to a line
and the box opens (0.6-0.95); eight light keys on THE LAST (1.00-1.43); five heavy ones on L O G I
N (1.67-2.33, a 1/6 s apart); ENTER, the heaviest, with weight under it (2.50); the buzz steady
through the hold; a stuttered, pitched-up buzz burst on each one-frame glitch (3.43-5.17, the bed
blinking under it); the big glitch (5.55-5.81) chopped at 30 Hz, pitch jumping and rising, a hard
cut; the settle (5.84) the buzz pitched far down, an impact ringing out -- the loudest moment; a
quiet hum under the title, fading by ~12 s as the rain comes back. `LogoIntro.Score` plays it on
past the held frame (`vp.isPaused`), aligned at 0.45 s (before the cursor's tick); skipping jumps
it to the settled part; START fades it with the title (`Fade`). Measured: median -1 ms.

## Sound (user, 2026-11-14: the original build's sound pack, "the same sound design, cue for cue")

**The pack** (`Downloads/LastLogin_SFX_Pack`: mastered, loudness-levelled cues + music from the
first build on another laptop; its README / manifest / HOOKS.md / journey audits are the spec) is in
`Resources/SfxPack/<id>.wav` (names kept: `<id>_1`, `<id>_2` ... are variants of one cue, a random
one, never twice running). Its own folder because 13 of its names clashed with different sounds in
`Resources/Sfx`. `Editor/SfxImport.cs`: decompress on load, Vorbis 0.85 (loops stay seamless),
the beds and hums at 24 kHz, `music_*` compressed in memory at 0.7. **Already levelled: never
normalise or boost them**; the volumes in the code are the mix. `Audio/taxi_door_close.wav` is the
pack's recording now (the placeholder's copy is gone). Voices: the pack's 24 placeholders were
byte-identical to `Resources/Voice`.
- `Scripts/Sfx.cs`: one player for both libraries. The pack: `Cue` / `CueAt` / `CueLater` /
  `CueFollowing` / `Burst` / `StartLoop` (`Sfx.Loop`: faded layers), `Item(pickup, move)` (take /
  keep / put back / into the bag, by what it is), `Confirm` (the dwell tick), `Heard` / `Report` /
  `DescribeLoops` (the audit). Beds and score dip x0.7 under a voice or thought (`Voice.Speaking`),
  x0.5 / x0.55 while a gaze dwell runs (`Sfx.Focus`, eased 0.6 s in, 1.4 s out). The 2026-11-13
  library (`Play` / `PlayOneOf` / `PlayOn`, levels in `Sfx.Level`) is still used only for the logos'
  scores and tube, and Ren's failing machine (`disk_click_N`, `disk_clunk`, `arc`); its other clips
  (rain_wind, door_open, switch, typing, task_done, paper, pickup, bag, lights_on, power_fail,
  computer_boot / hum, cab_away, step_*) are no longer played -- kept on disk, not deleted.
- **No scene reload on Play** (Enter Play Mode Options 3): `Sfx` makes `SfxScene` and the player's
  `Footsteps` from `AfterSceneLoad` too (sceneLoaded never fires for the open scene), and resets the
  listener's pause and volume on boot.
- `Scripts/SfxScene.cs` (ported): **beds** -- `amb_rain_out` on the title and outside, indoors only
  the street leaking in at the open front door; `amb_rain_in` inside (0.45 down the basement);
  `amb_house` only with power; `amb_boiler` at the Furnace (Route B); all held back while the logos
  play (`RainFX.Duck`; RainFX plays no rain of its own now unless the pack is missing).
  **Score** -- `MoodOf(BeatName)`: calm (title once the logos are done, the street, the power back,
  the photo, "Which way"), uneasy (the dark hall, sitting at his PC, the laptop, "Dad's cable"),
  dark (the stairs, his room and clues, all of Route B, Deleted), tension (Blackout, Ren,
  Conversation, Reply, **Failing** at 0.4), resolve (Ren on the laptop, Cutscene); 5 s cross-fades;
  "The end" keeps what's playing under `EndOfVisit`'s listener fade. **Doors** by watching each
  `Door.open` (an opening = its target past half from under half, so ajar doors creak; the latch
  once, crossing shut; the pocket door silent; `door_front_open`, `door_creak_open|close`,
  `door_latch`, `fusebox_open|close`). **Wiring** by `HouseLights.Level` (the flickering fixtures'
  mean, or the house's while the power comes and goes) and `Unsteady`: crackles on jumps against a
  trailing reference, the mains buzz, the bulbs' hum, the breaker tripping in the hall at the
  blackout. **Ren's machine**: `pc_power_on` + `hdd_boot`, `crt_on`, then `pc_fan` (its pitch is
  `Computer.FanPitch`: it labours in the brownout) and `crt_hum`; `hdd_access` while copying;
  `crt_off` on Delete.
- Hooked directly: `Footsteps` (on the walk's stride -- a foot at each low point of its bob,
  `GuidedTour.StepPhase / StepAmount` -- else every 0.62 m; `step_stairs` on a rise > 0.15 m,
  `step_soft` on carpet / runner / rug / outside and the basement (pitch 0.9), else `step_wood`);
  the items (`Inventory` -> `Sfx.Item`); the fuse, levers and meter (`FusePuzzle`); the cable
  puzzle; the photo's `glass_wipe` (`PhotoView.Rub`, louder the quicker the gaze sweeps); the keys
  (`Terminal.KeySound`: Chiro's `key` / `key_space`, Ren's `key_far` from the screen, the boot's
  typing silent); the bag (`bag_flap` on the street, `bag_zip` + flap at the desk, `bag_set_down`,
  `bag_stow`); the chair; the laptop (`laptop_set_down`, `laptop_lid`, `hdd_access` burst on wake);
  the cab (`car_away` following it); the cutting (`paper_unfold`, `paper_fold`); the torch's clicks;
  Dad's cable leaving the tray (`cable_handle`). **`ui_confirm` only when a gaze dwell completes**
  (`PlayerController`, `Inventory`, `StartScreen`, `PauseMenu`; not clicks, not the puzzles or the
  photo). **`chime_done` only at the four milestones** (power back, PC on, laptop connected, copy
  successful); no chime at the end of other tasks.
- Not used here (the surge they were made for became "Failing", 2026-11-13): `crt_glitch`,
  `crt_static`, `disk_fail`, the surge's `spark` (the puzzle's sparks are used).
- **Audit as played**: `Scripts/AudioAudit.cs` (`-audioAudit <dir> [-tourRoute B]`; its
  `AuditPlayer` plays the chapter by scripted gaze) records `journey.wav` + `events.tsv` +
  `layers.tsv`. GUI editor, not batch: `Unity.exe -projectPath . -executeMethod
  LastLogin.Build.AudioAuditRun.Run -audioAudit <dir> [-tourRoute B]`; then
  `"C:/Program Files/Blender Foundation/Blender 5.0/5.0/python/bin/python.exe" -I Tools/audio_audit.py <dir>`
  (numpy only) -> `report.md`. Don't click into the editor while it runs.
Test `SoundEffectsPlayOnTheirMoments`.

## Exhibition changes (user's decisions, 2026-11-11; exhibition 14 Nov 2026, 5 PM, one booth)

The critique and task list: `CRITIQUE_AND_TASKS.md`. The decisions below override it and the notes
further down. The booth: one CRT (Samsung, 1024 x 768) on a 4070 PC, Tobii ET5, tested together.
An intro motion comic (30 s - 1 min, on a screen outside the booth) tells the backstory; an outro
comic is planned. So the game itself needn't tell why Ren was taken. (Since 2026-11-14 both comics
play inside the game, after START and at the very end: see "The opening and closing cutscenes".)
- **The route is chosen in the hall** (user: "the route decision should be taken in the hall"):
  START alone begins the chapter (`StartScreen.RouteOnTitle` false; true brings ROUTE A / B back).
  **Dad's note** (`Secret_DadNote`, `FurnishRouteB.HallNote`, text `DadNoteLines`, DRAFT; its picture
  drawn in C# from the Ink Free font by `Editor/NoteArt.cs`, no Python on this PC) lies on the hall
  table under the key dish beside the family photo. It can be read (`GuidedTour.OfferNote`, an
  optional target like the door closer, never the task's sheen) during the photo's task and the
  breath after it, which is 6.5 s instead of 4.5 while it's unread, with one sheen on the note.
  Read (viewer closed, kept or put back) -> `NoteRead` -> **the visitor chooses at once** (user,
  2026-11-12: "give the player 2 options"; the photo's task and the breath end there, the photo may
  stay face down): `GuidedTour.AskRoute` -> `Inventory.ShowChoice` (a viewer mode: dimmed room,
  "Where now?", the viewer's two pixel buttons relabelled, the menus' 2/3 s dwell and 1.2x hit
  area, an italic line under each; Enter / Esc do nothing, 1 / 2 for the developer):
  **REN'S ROOM** "Up to the light he left on" -> Route A, straight to the stairs; **BASEMENT**
  "Down to what Dad kept" -> Chiro thinks "The basement. What did you keep, Dad?"
  (`routeb_dadnote`, DRAFT) -> Route B. Words in `GuidedTour.ChoiceHeading / ChoiceRen /
  ChoiceBasement` (DRAFT). No choice in `autoSolveAfter` -> Ren's room (`RouteReason` says how).
  Only the photo -> Route A, no question. A preset route (tests, developer) wins. Route B stays
  the longer version. The pixel font gained ' F H V Y. Snapshots
  `route_dad_note_table|close|viewer|choice|choice_hover` (`Builder.RouteSnapshots`). Tests
  `DadsNoteLeadsToTheBasement`, `DadsNoteCanLeadUpToRensRoom`.
- **Delete is gone** (`Terminal.OfferDelete` false): the window asks "Copy them to the laptop?"
  with Copy alone, centred. Tests `OnlyCopyIsOffered`, `DeleteBlacksOutHisScreen` (switch on).
- **The laptop comes from Chiro, not Ren** (user, 2026-11-14: Ren can't know she has one -- seven
  years on, she was a little girl, laptops weren't common in 1992): line 12 REN "Not out. But I
  could move. Do you have anything to transfer me to?" (was "No. Do you have your laptop with
  you?"), line 13 CHIRO "My laptop. I know what to do." / reply B "There's a laptop in my bag. Hold
  on, Ren."; her thought before it ("Why did I bring it? I think I knew.") removed, nothing in its
  place. Still three lines: indices unchanged. TODO(MANUAL): the voice placeholders `talk_12`,
  `talk_13` still say the old lines; `talk_13b` none yet.
- **The basement stair's top is finished** (user, 2026-11-14: a glitch at its top riser):
  `Stairs.Basement` -- a pine riser board on the first tread under an oak threshold across the
  doorway (top 3 mm over the floor, the door's leaf clears it by 2 mm; it covers the 1 cm slit
  under the floor's edge and the doorway's floorless strip, z -0.5..-0.45), the stringers' tops
  4 cm under the floor at the doorway (they stood 2 cm above it). Views `x_basement_stair_top_*`
  (`Editor/StairShots.cs`, menu The Last Login > Basement Stair Top Views).
- **Reply choices in the talk, V2** (`Terminal.ReplyChoices` true; false = V1): at Chiro's lines 5,
  7 and 13 two replies come up on the CRT (`Terminal.OfferReplies`), task "Choose what to say";
  **reading never picks** (user, 2026-11-13: reply A was picked while being read, B unread): the
  replies are plain text in the left 17 columns, a blank row between them, and each has a **SAY
  pad** on its right (`ScreenButton` over the pad only, 3 rows tall, ~4.2 deg on a 27-inch screen
  leaned in, 7 mm box margin so the two never touch), dim and off until there has been time to read
  both (`Terminal.ReadSeconds`: 0.8 s + 0.26 s a word, at least 2.5 s; `RepliesLive`); **both
  replies always go up whole** (user, 2026-11-14: after Ren's four-row "transfer me" question the
  first one scrolled off and its pad hung off the top -- the talk scrolls whole messages, and the
  replies' indented rows were taken for a message's tail): `OfferReplies` scrolls the talk off a
  whole message at a time until both fit, and `keepRows` exempts their rows; there, Ren's question
  itself goes off the screen (it doesn't fit beside 8 reply rows). Test
  `BothRepliesShowAfterALongQuestion` -> `Snapshots/ui_reply_pads_laptop.png`; the tour's
  task and prompt start only then; the lit pad under the eyes fills with the dwell. Pictures
  `Snapshots/ui_reply_pads_reading|live.png`, `x_reply_pads_*` (from the test); reply A is the V1 line,
  B from `Terminal.Replies` (DRAFT, voice `talk_NNb`, silent until recorded). Both lead to Ren's same
  next line. `GuidedTour.Replies` records the picks. The full script, V1 and V2:
  https://claude.ai/artifact/QrmvcYXHF9jwBenEYZasMC. Test `RepliesAreChosenByGaze`.
- **Auto-solve** (`GuidedTour.autoSolveAfter` 60 s, user; to be tuned in playtests): a task not
  done in time is done for the visitor (`AutoSolve`: the door opens, the item is taken and kept,
  the fuse / cable / photo puzzle solves, the first reply / Copy is pressed). Time inside a viewer
  or puzzle counts, but opening one leaves at least 20 s. `AutoSolved` counts them; the console
  says `[Tour] '<beat>' done for the visitor`. Test `AutoSolveFinishesAStuckTask`.
- **Display profiles** (`Scripts/DisplayProfile.cs`, starts itself): **Standard** (the working
  1920 x 1080 setup, the default, as built) and **CRT** (1024 x 768, saturation -30 on top of the
  grade's +18 through a priority-100 volume, vertical field of view widened from 68 by `crtWiden`
  0.3 toward the 16:9 view's width so the walk's framings keep their sides). `-crt` / `-standard`
  on the command line win; else F8 cycles Auto / CRT / Standard (remembered, shown for 3 s); Auto =
  CRT when the picture is 4:3 or narrower. A forced CRT in a player build sets 1024 x 768
  (full-screen window); in the editor set the Game view to 1024 x 768. Redo Tobii's display setup
  and calibration on the CRT.
  **CRT size** (user, 2026-11-13: "I want to see the problem myself first"): a fourth F8 setting
  (Auto -> CRT -> CRT size -> Standard; `-crtsize`; PlayerPrefs index 3) that previews the booth on
  a bigger monitor: the CRT profile, and the picture shrunk to the booth CRT's measured visible size
  (`DisplayProfile.crtSizeCm`, 32 x 24 cm, a 15-inch tube) -- the monitor's mm a pixel from Windows
  (HORZSIZE / DESKTOPHORZRES; the HP V27i G5 here reports 598 mm across 1920 px -> 1027 x 771 px),
  or `monitorWidthCm` if set. Editor: the Game view gets a fixed "Booth CRT (WxH)" size and is
  zoomed until the picture is that many device pixels wide (reflection on GameView /
  GameViewSizes, names checked in 6000.6), put back on leaving or on exiting play; player: a
  centred window of that size. The eye tracker needs nothing (TobiiGaze follows the picture;
  `TobiiGaze.PictureOnDesktop`). A 6 s banner says a ruler across the picture should read 32 cm.
  Sit as far from the monitor as the booth's visitor (55-60 cm). Test
  `CrtSizePreviewShrinksThePicture`.
- **Not wanted** (user): no "don't look" distractor mechanics, no restriction on edge-turning, the
  guided walking stays (it keeps the visit short).
- **Edge-turning as it was** (user: "should be same as before"): the turning code is unchanged;
  its input is the tracker now, and eyes on the screen's very edge read a little past it, which
  counted as a lost gaze and stopped the turn exactly at the edge. Now a tracker gaze up to 15 %
  past an edge counts as that edge (`PlayerController.PanInput`), as the mouse did. Auto picks the
  CRT profile only at 4:3 or narrower (`autoAspect` 1.34; 1.45 could catch a docked Game view and
  widen its view).
- **Denser lawn** (`Neighborhood.SatoYard`): 1000 tufts (420) plus 900 short ones under them; the
  strips by the fence and the walk at 0.28 / 0.32 m (0.42 / 0.5). View `x_lawn`.
- **Doctor Who poster** in place of the July 1992 calendar in Ren's room (`Hint_CalendarJuly1992`
  then gone; since 2026-11-14 it's back under the poster, see below): the user's reference `SourceArt/poster_doctorwho.png`,
  `PaintedPrint` like his band posters, 36 x 54 cm, Legible. View `x_poster_doctorwho`.
- **Ren's calendar is July 1992, frozen on the 13th** (user, 2026-11-14; the March 1991 page under
  the poster had no story): `Hint_CalendarJuly1992` in its place. `Editor/CalendarArt.cs` (run by
  `FurnishUpper` before it's hung; menu The Last Login > Make Ren's Calendar) takes prints.py's page
  (`SourceArt/cal_jul92_plain.png`), lifts off its red circle on the 14th, crosses off the 1st-12th
  in Ren's blue-black ballpoint (`RenNoteArt.Pen`), rings the 13th twice with "run it" underlined
  (his note's words) -> `Textures/print_cal_jul92.png`. Nothing after the 13th. The kitchen's
  calendar (July 1992, MOVERS on the 21st) is unchanged. Views `x_calendar_ren(_desk)`.
  `print_cal_mar91` is unused. The polaroids were not re-rendered (user).
- **The visit ends and the booth resets** (user, 2026-11-14: "after the last message, a slow fade to
  black, then back to the title after about 30 s"): after Ren's "I am here Chiro, always with you"
  (or the tube going dark on Delete) the walk finishes as before, then `GuidedTour.EndOfVisit`
  (beat "The end", `GuidedTour.Ending`): nothing interactive, no reticle (SimHUD), the picture and
  the sound (`AudioListener.volume`) fade together over `EndFadeSeconds` (5), black, and
  `EndToTitleSeconds` (30) after the last message `GuidedTour.ToTitle()` (shared with the pause
  menu's RESTART: no route, title and logos again, sound back) reloads the house. Both routes and
  the developer's L end this way. The outro comic tells the rest. Test
  `TheVisitEndsInBlackAndReturnsToTheTitle`. (A walk-away reset is not built yet.)
- **Pause menu: RESTART** in place of QUIT (`PauseMenu.Restart` -> `GuidedTour.Restart`: a fresh
  house and the title, no route, time running). Test `PauseMenuRestartsTheVisit`.
- **Pause menu: SHORTCUTS, ABOUT, EXIT** (2026-12-03): see "Three players, one key per action" near
  the top. The Shortcuts page's title is plain text (no `UiLabels/shortcuts.png` yet:
  `Tools/ui_labels.py` needs the Mac's Hoefler Text).
- **No key names on screen for the visitor** (T06, 2026-11-12): the target's line under the reticle
  is its name only (was "... (hold your look, or E)"); the open door's "E close" shows only with
  the help box (H); "PAUSED" (was "PAUSED (Space)"); the title's tracker note and the gaze check's
  texts name no keys (no "Esc: cancel", "press V again", "Shift+V removes ..."). The operator's
  keys are all in the H box: Esc / P menu, V gaze check (Esc cancels), Shift+V undo it, Shift+G
  tracker / mouse, F8 display, Space freeze (dev). A visit needs no key.
- **Menu buttons answer in a third of the time**: START, the route buttons, RESUME, SETTINGS,
  RESTART, BACK dwell 2/3 s (`PauseMenu.DwellSeconds`, shared by `StartScreen`), and their hit area
  is 1.2x the drawn button's (`PixelButton.HitArea`, each side x sqrt 1.2, same centre). The item
  viewer's KEEP / CLOSE / PUT BACK too (user: "in the same way as Start, resume"; `Inventory.Need`);
  the tray's icons keep `Inventory.dwellSeconds` (2 s). World targets (items, doors, usables, the
  CRT's reply rows and Copy) keep `PlayerController.dwellSeconds` 2 s; the puzzles keep their own
  (fuse 0.8, lever 0.7, plug 0.8, port 0.9, a person in the photo 1.2 s).

## The Tobii eye tracker (`Scripts/TobiiGaze.cs`, 2026-11-11; user: "integrate the Tobii Eye tracker")

The game now plays on the player's eyes. `TobiiGaze` starts itself (`RuntimeInitializeOnLoadMethod`,
a DontDestroyOnLoad "Tobii gaze" object -- no scene rebuild) and loads **Tobii's own installed
`tobii_stream_engine.dll`** (Tobii Experience, `C:\Program Files\Tobii\Tobii EyeX`, Stream Engine
4.25 here; a copy next to the exe or in Plugins wins) by `LoadLibrary`/`GetProcAddress` -- nothing of
Tobii's is in the project. A worker thread enumerates, connects (field of use: interactive),
subscribes to the gaze point stream (~33 Hz on this ET5, device `tobii-prp://IS5FF-...`), polls
`process_callbacks` every 2 ms, reconnects on unplug / service restart, re-scans every 2 s if none.
Samples go through a **1-euro filter** in display heights (`minCutoff` 1.2 Hz, `beta` 4: steady on a
fixation, quick in a saccade; tune live on the object's inspector).
- **Source order** (`PlayerController.GazePoint`): `GazeOverride` (TourCapture, tests) > the tracker
  (`TobiiGaze.Active`: connected, not `Disabled`, `UseTracker`) > the mouse. No tracker / no Tobii
  software: the mouse stands in, as before. **Shift+G** switches tracker / mouse (G is still gaze /
  mouse look).
- **Mapping**: Tobii's point is a fraction of the display the tracker is set up on; it's placed on
  the monitor holding the game window and through the window's client rect (player: Win32, the
  process's UnityWndClass window; picture scaled-to-fit and centred, so a fullscreen window at another
  resolution works) or the Game view's picture (editor: `TobiiGaze.Frames`, by reflection the
  numbers Unity renders it with -- host view `m_Parent.screenPosition` + `GameView.targetInParent`
  - the host's bottom border, `gameMouseScale` game px per point). Play on the screen the tracker
  sits on. **Failure, don't undo** (user: "we have to look a little up to point"):
  `GUIUtility.GUIToScreenPoint` from the game's OnGUI returns the Game view's own coordinates, so
  the picture was put at the monitor's top left -- 132 px too high on the maximized Game view (title
  bar, menu, toolbar, tab, view toolbar) and every gaze landed that far below the eyes;
  `EditorWindow.position - gameMouseOffset` was 24 px high, host + targetInParent 4 px low.
  **`TobiiDiagnostics.GazeMappingFindsThePicture`** (Explicit: needs a windowed editor, it brings
  the editor to the front, draws a magenta square at known game pixels and finds it in a GDI
  capture of the real screen) -- now 0.0-0.2 px. Run after any editor upgrade:
  `Unity.exe -projectPath . -runTests -testPlatform PlayMode -testFilter TobiiDiagnostics`. The
  player's Win32 path is not measured yet (no Windows build).
- **Gaze check** (`Scripts/GazeCheck.cs`, on the "Tobii gaze" object; **V**, Shift+V removes its
  correction): the game freezes (`DevPause.Menu`) and gets no gaze (`TobiiGaze.Checking`), five dots
  (centre, corners at 12/88 %, 15/85 %), a ring closing on each (0.8 s settle, then 0.8 s measured,
  the dot red while the eyes are lost); the median of the uncorrected gaze per dot; a per-axis fit on
  Tobii's display fractions (scale 0.85-1.18 only if the dots spread > 0.3, offset within 0.25),
  kept only if it beats the old one; `TobiiGaze.Correction` (PlayerPrefs
  `LastLogin.TobiiCorrection`) applied before the mapping. It reports the mean error in px before /
  after (also `[Tobii] gaze check:` in the console). Esc cancels. Tobii Experience's calibration
  stays the real one; this removes what's left (mount, display setup, a person's bias).
- **Lost** (no valid sample for `lostAfter` 0.4 s -- a blink is shorter and holds the point):
  `GazeLost`, GazePoint goes off screen (no turning, the UIs' dwell resets), the world pointer and
  torch stay put, `LookedAtTarget` is null, the reticle hides, the cable puzzle pauses (the held
  plug would have run to a corner).
- **Feedback**: the title shows one italic line under its buttons only when something is off (no
  tracker / looking for it / it can't see your eyes / mouse chosen) -- nothing while tracking (no
  HUD). The developer's H box shows `TobiiGaze.Describe()` (state, Hz). Console: `[Tobii] ...`.
- **Off**: `-noTobii` or `-tourCapture` on the command line, non-Windows, and the tests
  (SmokeTests' `[SetUp]` sets `TobiiGaze.Disabled`: a real tracker must not steer scripted gazes).
  This project enters play mode **without a domain reload**: `Boot` resets `Disabled`, `UseTracker`,
  `Checking` and `PlayerController.GazeOverride` (a stale scripted gaze would hide the tracker).
- **Batch-mode tests**: headless Unity on this PC has no mouse or keyboard device, so
  `PlayerController.Update` returns at once and every dwell test fails there (9 of 31) -- run the
  play-mode suite windowed (no `-batchmode`). `GazePoint` no longer throws without a mouse.
- Calibration is Tobii Experience's own (its tray app > calibrate); not in the game.

## Changes on top of the main game (user, 2026-11-06) -- they override the notes further down

1. **The way in is shorter**: no look at the swing, no look up at the sky (beats "Swing", "Sky"
   gone; their poses unused); shorter holds (start 1.0, taxi 0.4, cab gaze 1.6, cutting 6.5,
   hesitation 2.4 s), the front path at 1.0 m/s (0.8). The front door task comes ~30 s in (it was
   about a minute). Test `CuttingFoldsAwayThenTheHouse`, `FrontDoorClosesBehindHer` (logs the time).
2. **She closes the front door behind her** (beat "Close the door"), right after the threshold
   walk, before the fuse box: turns to it, steps out of its swing (pose "tour_4_door_ajar"),
   eases it shut (`CloseDoorAjar(door, 0f, ...)`), back to the fuse box spot. It stays shut (the
   later "Door ajar" beat never runs; the player's DoorCloser slam has nothing to do). Room keys
   set it shut. Test `FrontDoorClosesBehindHer`.
3. **The fuse box shuts itself** once the levers are up: "Close fuse box" is a beat, not the
   player's task (she looks at it and `FuseBox.Use()` closes it). Test
   `FuseBoxClosesItselfAfterTheLevers`; the walk's task list no longer has it.
4. **Ren's desk chair is solid again** after she has sat in it: `GuidedTour.ResolidChair` turns its
   box back on once the walk is over, she has stood up and her capsule is clear of the chair (it
   stayed off: she walked through it). Chiro's chair in her room keeps its box. Test
   `ChairsAreSolid` walks into both.

---

# The Last Login — Sato house (Unity)

3D walkable house for the eye-tracking narrative game *The Last Login* (script: `Downloads/Script.pdf`,
8 chapters, Chiro searching her brother Ren's room in 1999). The player will only have a Tobii ET5;
the current build is a keyboard/mouse **house simulator** for reviewing the space before the
gaze gameplay is added. Sibling project to `Documents/GazeMouse` (gaze bridge, calibration).

Unity 6000.6.2f1, URP (Forward+), new Input System only.

## Everything is generated — never hand-edit the scene

`Assets/LastLogin/Scenes/SatoHouse.unity` is rebuilt from code. Edit the builders, then rebuild:

- Menu **The Last Login > Build House Scene** (also takes snapshots), or batch:
  `Unity.exe -batchmode -projectPath . -executeMethod LastLogin.Build.Builder.BuildAll -quit`
- Walkability check: `-executeMethod LastLogin.Build.WalkTest.Run` -> `Snapshots/walktest.txt`
  (16 routes through every room and both stairs; must say ALL ROUTES WALKABLE).
- Runtime smoke test: `-runTests -testPlatform PlayMode` (loads the scene, toggles lights and doors).
  It leaves `Library/LastSceneManagerSetup.txt` pointing at the runner's empty temp scene, so the
  editor next opens an empty Untitled scene ("the house disappeared"). Afterwards, reset that
  file's path to `Assets/LastLogin/Scenes/SatoHouse.unity`, or open with `Builder.OpenScene`.
- Screenshots land in `Snapshots/`. Look at them after every change — checking numbers is not
  checking the picture.

Textures are procedural PNGs from Python (`Tools/surfaces.py`, `Tools/prints.py`, numpy + PIL),
written to `Assets/LastLogin/Textures` with `manifest.json` (physical tile size, metal, normal).
On this Mac there are no Windows fonts and no system PIL: run the prints from a venv with
pillow/numpy/scipy (`python prints.py sticky_note book_page47` makes only those; the manifest
merges); `prints.font()` falls back to macOS faces (Inkfree -> Bradley Hand, Georgia, Arial).
Meshes carry UVs in metres; `MatLib` sets tiling from the manifest.

## The model

`SourceModels/AmericanHouse.obj` (Rhino, mm, no .mtl, **exterior only** — no floors, rooms or
stairs inside). `HouseImport.cs` parses it: Unity pos = (-x, y, z)/1000 (keeps handedness, garage
on the left from the street). "Main" is split by geometry: siding = large coplanar vertical
planes (area per plane, not object size — walls are split into many pieces), shingles by slope,
brick in the chimney box, foundation below 0.62 m, rest trim. Door leaves inside `DoorLeaves`
bounds are removed (replaced by working doors), and so are the flag on the porch post and the
solid panels behind the front sidelights (`HouseImport.Removed`); the model's rear main roof continues under the rear
dormer (through the bathroom, Ren's and the parents' rooms) — rear-slope triangles are clipped
out of `HouseImport.UnderDormer` (they shadowed the bathroom light from above); triangles strictly inside the rooms are culled
(roof vent stacks poked through the ceilings).

## Layout (Unity metres; +z street, +x garage side)

Floors: basement -1.85, ground 0.625 (ceiling 2.95), upper 3.20 (flat 5.40, roof slope
`y = 6.5 - |z|`, knee walls at |z| = 2.1). Interior faces sit 0.15 inside the siding planes.
Ground: front hall + stair (`Interior.HALLX0/HALLX1` = -1.25 / 1.45: stair x -1.25..-0.05 = 1.2 m
wide, hall beside it 1.5 m, front strip 2.7 m; 13 x 0.198 risers on 0.225 treads, bottom at z 2.2
so there is 0.95 m before the front door, top z -0.5; the basement stair stays x -0.95..-0.05 with
0.25 treads to z 2.5; Ren's partition and door upstairs sit on the same line as the stair wall),
den (garage side front), living/dining + fireplace (chimney side), kitchen + breakfast nook
(rear, round window), back hall. Upper: Ren's room (whole chimney side, desk on the gable),
parents (rear garage side), Chiro (front garage side), bath (rear centre), landing.
Basement: Dad's workshop (chimney side), laundry/furnace/storage; stair under the main stair.

Staging overlay (`StageCoords`, on the Simulator object): eye/feet xyz, heading (0 = street +z,
90 = garage +x), pitch (+ up), crosshair hit point + object. O toggle (was P), Y copy pose (includes a
ready-to-paste `Builder.Extra` snapshot line), T teleport to a copied pose, F12 screenshot +
pose to `Snapshots/stage/` (`poses.txt`).

The hall coat rack (with `Clue_DenimJacket`) and Ren's sneakers were removed for good — don't
re-add them.
Script objects are named for later gaze hooks: `Clue_FamilyPhoto`,
`Clue_Headset`, `Clue_ScorchMark`, `Clue_HeadsetDrawing`, `Clue_Hairclip`, `Hint_StickyNote`,
`Hint_CalendarJuly1992`, `Hint_CalendarMarch1991`, `Workshop_Laptop` (top shelf),
`Workshop_NullModemCable` (JUNK box), `Workshop_BatteryPack` (under the bench).
Takeable now (Pickup): `Hint_StickyNote`, `Item_CreamBook`, `Clue_Headset`, `Clue_HeadsetDrawing`,
`Clue_FamilyPhoto` (its own viewer: wipe the glass, point out Ren, put back — see Chapter 1).

## Decisions from failures — don't undo

- **Ceiling pocket over the lower flight (3.35 m, z 2.1 -> front wall).** A CharacterController
  lifts by its step offset every move; a 2.95 header at the stair foot blocked walking down.
- **Stair ramps sit 2.5 cm above the nosing line**; tread meshes don't collide.
- **Door swings chosen so no open door blocks a route**: bath is a pocket door (bath too small
  for any swing; it starts **ajar**, 18 % — user: wide open it filled the landing view; its leaf
  off-white, `int_trim` x (0.94, 0.9, 0.8), so it reads against its white frame), basement door swings into its stairwell (max 86°), back door swings out onto
  the porch, den-kitchen door into the den.
- **Front door fills the model's frame**: leaf x +-0.408, sill 0.651 to head 2.747, plane z 3.27;
  hall opening top 2.76 so the leaf clears the soffit when it swings in. The leaf removal box is
  narrow in x so the mullions stay.
- **Window frames are trim, double-sided; the boards behind the panes are gone**
  (`HouseImport.FindWindows/WindowPart`, from the glass: within 7 cm of a window's panes, 2.5 cm
  in front to 6.5 cm behind). The sash frames and muntins sit almost in the siding's plane, so
  they were sorted as siding and the siding cut behind every room window erased them: from the
  street a frameless hole, from inside the bars showed only their thin side faces. Each window
  also had a solid board 2-5 cm behind its panes (only the cut hid it) — now dropped.
- **The model has no inward faces.** `HouseImport` adds flipped copies for all glass (exterior
  glass material is single-sided) and for the front entry assembly (`HouseImport.Entry`); an oak
  threshold fills the slot between the hall floor (z 3.15) and the model's sill.
- A model surface inside a room is invisible from below (faces out) but still casts shadows for
  a light above it. Debug odd shadows by toggling one renderer's casting at a time.
- Pocket doors (slide > 0) get flush pulls — a knob pokes through the wall when the leaf is in
  its pocket. The bathroom light sits over the open floor, not over the shower rod.
- `Walls.Build` leaves wall ends open: where two walls meet, run each one into the other's
  thickness (a 5 cm offset at the widened hall's step-back corner showed the kitchen through a slot).
- Nothing coplanar with a floor: the basement stair enclosure walls stop 1 cm under GF (their
  top caps z-fought with the hall floor). Hall table items are laid out not to touch (see
  `FurnishGround.Hall`).
- Landing carpet is one mitred L (`Furnish.RunnerEdge/RunnerW`); the stair runner stops at its
  edge. Separate overlapping runners z-fought. `print_runner` is the one print imported with
  Repeat wrap (prints clamp) — it tiles every 2.1 m on the stair and landing.
- Rug prints sit 1.5 mm above their edge slab (`FloorPrint`) — coplanar, they z-fought (flicker).
- `FitQuad` faces +z (it was backwards once: prints and screens were invisible).
- Dust sheets use planar UVs on top — polar UVs collapsed tangents and rendered black.
- Fixture meshes cast no shadows (their shadows painted blobs on ceilings).
- **Ren's desk things cast no shadow from his monitor's glow** (`Scripts/DeskLayer.cs`,
  `Style.UnshadowDesk` after Player.Build): the glow is a point light half a metre in front of the
  screen at head height (12 cm in the blackout), so the monitor and the desk lamp threw a hard,
  magnified black silhouette over the corkboard and the wall (user). The monitor, case, lamp, pen
  mug, note, headset, keyboard, mouse, soldering iron and her laptop sit on rendering layer bit 6
  *instead of* the default bit (shadow casters are culled by any-bit overlap); every light that
  lights the default layer gets bit 6 too (so they're lit and shadowed by everything else as
  before), and the glow's custom shadow layers leave bit 6 out. Lights made later (snapshot
  torches, the arc's flicker) call `DeskLayer.Lights`. Tried and rejected: a forward spot at the glass —
  no silhouette, but the room lost its teal and the bezel went black in the blackout.
- Chrome/mirrors need the per-room baked reflection probes (`Builder.BakeProbes`). They are
  Custom-mode probes pointing at the saved `Generated/Probe_*.exr` cubemaps: a plain Baked probe
  only kept its cubemap for the build session (reopened scene = every mirror showed the night
  sky). Probes capture from the room's spawn point (a box centre landed inside the shower curtain).
- URP per-light shadow tier can't be set via the property outside play mode — use
  `Lighting.SetTier` (serialized field).

## Pickups and the inventory

`Scripts/Pickup.cs` marks a takeable object (id, displayName, transcript, foundAt, opaque `image` from
`Style.UiImage(print)` — prints keep smoothness in alpha and looked washed out on screen).
`Scripts/Inventory.cs` (on Simulator, uGUI overlay built at runtime): E / click / 2 s look on a Pickup
-> it leaves the world, the viewer opens: dimmed room (0.86 — UI blends in linear space, lower read
weak), title, the picture tilted 6°, and two pixel-art buttons after the user's reference (stepped
corners, white outline on black, pale offset under-line, 5x7 capitals, point filtered, 280 x 88 px):
**KEEP / PUT BACK** (after picking up) or **CLOSE / PUT BACK** (from the tray). **No HUD** (P6a, P6b):
no room names, help box or coordinates for the player (H and O: developers only, off to start), and
the tray isn't always up: a strip of the leather of her bag (`Editor/InventoryArt.cs`, a stitched
patch per item, user: no white card) at the bottom left, up for 4 s when something goes in and
by the gaze only after the walk (`Inventory.TickTray`; user, 2026-11-14: looking left to turn kept bringing it up -- its trigger grew with the stack over the edge that turns the view): during the walk only something going in shows it; after it a one-slot corner at the very bottom left opens it and it stays while the gaze is on it; gone over the viewer; names and viewer
titles are lettered in the Gazette's Hoefler Text (`Tools/ui_labels.py` -> `Resources/UiLabels`, an
8:1 picture per name; a name with no art falls back to text); the viewer lays a picture in a pool
of warm light (`poolArt`, alpha 0.16 -- at 0.34 it read as brown smoke), and it rises from where the
thing lay. The pixel buttons stay: the user's own reference. KEEP adds an
icon + name to the tray; PUT BACK returns the item to its place (and out of the tray) and
the dwell won't re-take it until the look has left it (`Pickup.needsLookAway`). No card box, no
transcript/location lines (user's call). **All UI targets read the pointer directly** (hover, click,
2 s dwell filling the button / an amber bar under an icon; 0.25 s slips pause) — not uGUI events: the
code-built EventSystem had no input actions and Keep never received the click. **The viewer's
pointer is the gaze** (`PlayerController.GazePoint`: GazeOverride — Tobii bridge, scripted gaze —
else the mouse; in the world in gaze mode the tray uses the eye pointer): the OS cursor is hidden
and SimHUD draws the reticle over the viewer, shrinking with the button's dwell (the button
fills too). It read the mouse only: a gaze could never press KEEP. Test:
`SmokeTests.KeepAndPutBackWorkWithTheGaze`. Keys: Enter/E (not Space: the developer's pause) =
KEEP/CLOSE, Esc/Backspace = PUT BACK. While open the player is frozen and IMGUI HUDs hide; the
coordinates panel steps right of the tray (`Inventory.LeftInset`). Previews:
`Snapshots/ui_note_on_monitor|ui_note_viewer|ui_note_viewer_hover|ui_inventory.png` (Builder.UiShots;
URP clears an overlay camera, so `Snap.Overlay` puts the frame behind the UI as a backdrop).
**Dwell pickup**: resting the aim on an item (or a closed door: it opens) for 2 s picks it up (`PlayerController.dwellSeconds`;
slips off it under 0.25 s pause the count — eye-tracker jitter — longer ones reset it). The HUD
shows "Pick Up" and the reticle shrinking inside its ghost; E / click stay instant. Pickup aim
accepts an item up to 15 cm behind the first surface hit: auto-fitted host boxes hid small items
(Ren's monitor box reached 12 cm in front of the screen — now fitted to the CRT). Test:
`SmokeTests.NoteIsPickedUpByLookingAtIt` (mouse mode; not picked at 1 s, picked by 2.5 s).
**The pointer is `Scripts/Reticle.cs`** (user's design): a plain white circle (radius 20 px, line 3 px
at 1080p) with a thin dark halo (60 %) so it reads on pale and dark surfaces; drawn at the eye pointer
in gaze mode, the screen centre in mouse mode, and over the item viewer. Over anything interactive
(an item, a closed door, a button or tray icon) a ghost of it stays at full radius (40 % of the circle)
while the circle shrinks with the dwell to 4 px — then the object is taken. Rendered from a
distance field at the drawn size, one texture per half-pixel radius step (same size, shared
centre). It replaced a red/white ring with cross tabs and a cyan band fill, and before that a
faint dot and a ring of 40 dwell dots. **Whole reticle at 40 % opacity** (`Reticle.Opacity`; user:
60 % transparent — at full strength it distracted).
**The cream book** (`Item_CreamBook`, user: "make this book selectable"): the first book (the
right end, seen from the room) on the second shelf from the top of Ren's bookshelf.
`Props.Bookshelf(liftShelf, liftBook, lifted)` leaves it out of the shelf mesh — the random
sequence is unchanged, so every other book stays put — and `FurnishUpper` builds it as its own
pickup (not static, a hit box standing 2.5 cm proud, `gazeAssist` on). It is **"Theory of
Digitization"** (the note's book): its picture is page 47 (`print_book_p47`, square: "3.4 Sampling
the Continuous Signal", a line underlined, Ren's rough ballpoint sketch of the headset over the
page — "like this", "14 ch?"). Its gaze assist is the note's exactly (one shared set of settings on
`PlayerController`). Tests: `SmokeTests.CreamBookIsPickedUpByLookingAtIt`,
`EyePointerSlowsAndLeansNearTheBook` (the note's assist test, shared: `GazeAssist(item, feet)`;
its "resting beside" gaze sits 0.06 screen heights past the item's edge — the old 2.2 x item
radius was tuned to the tiny note and fell near the edge of the book's region).
Ren's note (`Hint_StickyNote`, `print_sticky`: "Page number 47, Theory of Digitization" — the first
clue) is the first pickup: it sits on the monitor's bezel, bottom right
(it used to float 21 cm in front of the monitor) with a 11 x 11 cm hit box standing proud of it.
**Gaze assist** (`Pickup.gazeAssist`, on for the note only — user's request): round a selectable
assisted item the eye pointer (reticle, aim, dwell) leans toward the item's centre and is slow to
leave it — a low-speed region `PlayerController.assistRadius` 0.16 screen heights (was 0.08) past
the item's size; lean `assistPull` 0.4 (0.15, then 0.25; user asked for more each time), follow
`assistFollow` 4/s on and leaving the item — both fading to the region's edge. **The slowdown goes
by where the pointer is, and never brakes it on its way in** (it only eases over the last item
radius onto it): slowed by the gaze's place, a quick glance stalled the pointer at the region's
edge — the user saw it "repel" off the note. Selectable = allowed by `canInteract`, not
`needsLookAway`, within the 2.4 m reach, in sight. Edge panning keeps the raw gaze. At 0.4 the
lean pulls a gaze resting within about two thirds of the item's size past its edge onto it, so the
dwell takes it (tracker-error tolerance). Test: `SmokeTests.EyePointerSlowsAndLeansNearTheNote`
(and `...NearTheBook`). Items with it: the note, the cream book.
**Ren's headset and his drawing of it** (`Clue_Headset`, `Clue_HeadsetDrawing`; user: selectable as
clues, the usual mechanics) are pickups too: "Ren's Headset" (its fitted box is the hit box; picture
`Chapter1.HeadsetArt`, distance fields). **The headset follows the user's reference photo** (a
helmet hacked into a brain-computer rig): `PropsTech.Headset` -- a glossy black near-ball shell
(smoothness 0.7: 0.88 painted big peach glint blotches, 0.65 read matte), on its upper back (the
player looks down at the desk) a green computer board (chips, pin header, silver ports; `ComputerBoard`, two more high on the left and right flanks -- user: "2 more such green chips") and a blue
modem board (three capacitors, a metal module with a red label, SIM holder, 9-pin plug, antenna
hanging down), 14 wires over the crown to a small blue sensor board (his 14 channels), a white
ribbon to a little camera board, a white swoosh low down (no maker's name, no Pi logo), the
smoked visor still on the front (his drawing labels it); turned `yawDesk - 186` so its back faces
the user's desk spot with both boards in view. The viewer picture draws the same, from behind and
to the side like the photo. **Picked up, it's itself in 3D** (user: "make it 3d like the shared picture"; `Pickup.inspect3D`,
`Scripts/InspectStage.cs`): a copy of its meshes on a stage 200 m under the house, on Unity layer
30 (the stage camera sees only it) and rendering layer bit 5, turning 16 deg/s from its back
(boards first), its camera with the house's renderer (brush filter, grade) into a 1024 RT shown
in the viewer (`Inventory.model`, an 840 px slot under the title and buttons, `RectMask2D`
softness 230 -- a vignette, not a square; tinted 0.76/0.74/0.68: the grade lifts the render's
black above the dimmed room). The flat picture stays the tray icon. Failures, don't undo:
**Painterly/Lit took no light from the stage's point lamps** (URP/Lit did) -- the key is a
directional light that becomes `RenderSettings.sun` only while the stage camera renders
(`beginCameraRendering`/`endCameraRendering`), masked to the stage's layer; **edit-mode renders
need two `Render()` calls** (`RenderNow`, as `Snap`: the first one came out unlit -- play mode
renders every frame); `HideFlags.DontSave` copies weren't drawn properly -- plain objects (the
stage is destroyed on close); a near-black material (the shell) gets an inspect copy with base
0.11 and `_Sheen` 0.65, else black on black read as a flat disc; behind it a pool of warm grey
light (a quad, the object's Painterly material made black + a radial emission map, so the
player build needs no extra shader). Snapshots `ui_headset_3d(_turned).png` (`InspectStage.RenderNow(yaw)`) and "Headset Drawing" — **it replaced the missing poster on
the corkboard** (user): `print_headset_drawing`, a square 25 cm sheet of graph paper, front and side
views in ink, every part labelled, title block "DOORWAY - headset, rev C, R. Sato 6/92", two pins
(the corkboard has no collider: a 28 x 28 cm hit box 1.2 cm proud). No gaze assist (big enough).
Its "to run it:" note (1 - switch the PC on, 2 - headset on, snug; "type DOORWAY" removed -- user) is big, bold,
in Ren's red ballpoint, step 1 underlined (user: larger and clearer; it was small, in the blue ink).
**The corkboard's two polaroids** (were blank grey) are family snapshots after the user's
references — Ren hugging little Chiro, Chiro as a toddler in a hat by a window
(`SourceArt/photo_hug|hat.jpg`, square crops). **Ren's band posters** on the same board (user):
Guns N' Roses *Use Your Illusion I* (the cover, square, 33 cm, on the right as seen from the
room) and Nirvana *Smells Like Teen Spirit* (24.5 x 35 cm, in the middle; the user's photo of the
poster squared up by its corners) -- both autumn 1991, before Ren went missing; they took Ren's
schematic's place (it is still on his desk). `Furnish.PaintedPrint` grades all four like the
hall's print and paints them (`FamilyPhotoArt.Snapshot`, any size) -> `Generated/print_photo_*.png`,
`print_poster_gnr|nirvana.png`, all in `Style.Legible`. Decoration only, not pickups.
Test: `SmokeTests.HeadsetAndDrawingArePickedUpByLookingAtThem`
(from the user's pose by the desk: feet -2.518, 3.23, -0.998, heading 278.3, pitch -9.3).
**The sheen** (user: a takeable thing must look takeable -- "a white streak of light passing across
the surface"): `Editor/Sheens.cs` (after Style) gives every Pickup with a mesh a child "Sheen": the
same mesh, every submesh in `Painterly/Sheen` (`Generated/sheen.mat`, saved for player builds),
premultiplied blend, drawn after the brush filter, `Offset -1,-1`. `Scripts/Sheen.cs` sweeps it every
5.5 s (2.0 s pass, items 1.7 s apart; the renderer is off between passes and starts off, so no probe
bakes it). The streak is a steep "/" in view space measured in item radii (`_Item`: bounds centre,
0.8 x half-diagonal), so a note and a helmet get the same stroke, left to right as the player sees
it. **A soft streak (gaussian, half width 0.13 radii) with a gentle shade either side** (`_Shade`
0.42, the premultiplied alpha) — user: the crisp one (and a trailing line, 1.1 s) was too sharp and
too quick, and white on the yellow note had no contrast; the shade beside it gives it an edge on
pale things. (Earlier failures: a plain white add vanished on pale paper under the Neutral
tonemap; a wide gaussian alone bloomed into a vague glow.) **One at a time in the walk**:
`Sheen.Spotlit` (the tour sets it; reset each play) -> only `Sheen.Only`, the current task's
item, streaks (every 3.6 s); free roam: all of them. New pickups get it
automatically. Preview: `Snapshots/ui_sheen_desk(_b).png` (`Sheen.PreviewAll(s)`).

## The street (instructions P1, P2c; blockout for art review)

`Editor/Neighborhood.cs`, under Environment (lit as exterior): 17 procedural houses -- across the
street (fronts to -z), the Satos' side, and the next street behind -- siding, roof, door, shutters,
porch, garage per `Spec`, a share of their windows lit (warm: the Satos' is the one dark house),
walks, drives, picket fences or hedges, shrubs with flower heads, bins; street trees; a far belt of
trees; utility poles and wires, two more street lamps (no shadows), a hydrant, mailboxes. The
Satos' yard has gone to seed: a weathered picket fence (z 12.85) with its gate left open, long
grass (`Tuft`: thin double-sided blades), shrubs run together (`Bush`). Failures, don't undo:
**no shadows from any of it** (the low key light would throw them across the Satos' house);
**nothing tall on the sun's sector** (it sets at heading ~213 from the walk, its disc on the
horizon: rear houses skip x -28..-8, the far tree belt skips the chimney side) -- one far clump
hid the sunset; grass as blobs read as boulders; one big blob for a shrub too; far trees are many
small crowns (big ones read as hills). `Env.Blob(nu, nv)`: fewer triangles for the distant ones.
Parked cars (`Chapter1.ParkedCars`, `peugeot_504_parked.fbx`, a tenth of the triangles, family
paint `cab_*_green|blue|maroon` from `Tools/car_taxi.py`): none ahead of the cab on its side.
Cost measured 7-8 ms a frame at 1600 x 900 with it on or off (the difference is under the noise;
batch mode doesn't render by itself -- force `Camera.Render` + `AsyncGPUReadback` to measure).
Views: `x_street_across|left|right|along`, `x_yard_back`.

## Art style: "The Default" at dusk, in moderate rain

The look is "The Default" (warm gouache) from `Documents/Human Machine Interaction/260927_Art Style`
(PainterlySample), translated to the house at dusk in rain. Concept: *a warm house in a cold rain*.
The Default's shading and palette are kept for interiors (red-brown never-black shadows, banded lamp
pools, brush filter, warm grade); its cool "outside" accents (lavender, blue) become the exterior key.

- `Assets/LastLogin/Painterly/Shaders`: `Painterly/Lit` (The Default's shader + texture flattening,
  interior/exterior ambient, basement tint, rain wetness/puddles, painted glints, probe reflections
  for mirrors/chrome, tinted SSAO, per-zone fog, window cut), `Painterly/PaintFilter` (The Default's
  Kuwahara brush filter), `Painterly/Sky`, `Painterly/RainGlass`, shared `PainterlyGlobals.hlsl`.
- `Editor/Style.cs` runs after `Lighting.Build`: converts every URP/Lit material in use (rules by
  texture name: detail, wetness, crisp, reflect), tags the exterior with rendering layer bit 2,
  builds the dusk key light, one cool spill light + one siding cut box per room window, the mood
  and the grade. `Style.ConfigurePipeline` installs the filter as a renderer feature.
- `Scripts/PainterlyMood.cs` holds the Dusk and Day presets (all mood colours in one place) and
  sets the shader globals; `HouseLights` (N = dusk/day, K = lights -- L is the developer's jump) drives it.
- Audit after every build: `python3 Tools/style_audit.py` (needs numpy + Pillow) writes
  `Snapshots/style_audit.md` and before/after sheets `Snapshots/_audit_*.png` against
  `Snapshots_before_style/`. Saturation warnings on dusk views (~0.41-0.48 vs a bar set from the
  sunlit Default) are accepted: pushing dusk chroma further cheapened the rain-grey mood.

Style decisions from failures — don't undo:
- **Prints and clues stay legible**: opaque Painterly pixels write alpha = 1 - `_Crisp`; the filter
  paints crisp pixels only 25 %. Needs the 64-bit HDR colour buffer (alpha). New readable props:
  add their texture name to `Style.Legible`.
- **Filter runs before transparents**: thin rain streaks were erased by Kuwahara. Rain, glass and
  alpha decals draw on top of the painted image. MSAA is off for this (SMAA stays).
- **The model's siding runs behind every window**: from the street the "windows" were glass over a
  wall. Siding discards inside `PainterlyMood.windowCuts` (boxes from the glass clusters — built
  from triangle *vertices*; centroid boxes were narrow strips). Room windows get a warm painted
  wash from outside (`roomGlow`), off when the house lights are off.
- **Lamp banding uses attenuated brightness** (`lum * att`, 2x headroom), not attenuation alone:
  The Default's version capped every light at ~3 m (the street lamp painted nothing). Lamp jitter
  is 0.3 (The Default 0.5) — dim rooms dappled like camouflage.
- **Dusk key light lights only the exterior layer** (no leak through walls); rooms get dusk light
  from the window spill spots, aimed down (aimed at the recess, windows read cool from outside).
- **Bloom 0.5, exposure 0.1, lift 0.015** (The Default 0.9 / 0.15 / 0.04): the Default's veil
  lifted every dark dusk view to p5 ~0.23. **No depth of field**: eye-tracking — the player's gaze
  chooses the focus.
- **Ren's room is brighter than the rest** (the clue-search room; view `x_ren_search`): ceiling light
  1.65, a room-scoped shadow-fill lift x1.9 (`PainterlyMood.roomLifts`, `Style.RoomLifts`, fades out
  12 cm past the zone so the landing is unchanged), shadowless fills in the front dormer and a floor
  bounce (#E88E4A, The Default's), and his navy carpet lightened (`int_carpet_blue` x1.55/1.45/1.25:
  navy went near-black under warm light). Very dark pixels in that view 23 % -> 9 % (the rest: the
  black space poster, the CRT, gaps between books). Other rooms can get a lift the same way.
- Snapshots preview rain only for outdoor views (`Snap.Shot(rain:)`): edit-mode particle Simulate
  ignores the roof, so rain fell indoors. In play mode the roof stops it.

## Machine limits

7.3 GB RAM, often under 1 GB free (Discord, Chrome, Claude). **Two Unity editors at once crash**
with `d3d11: failed to create 2D texture ... [D3D error was 8007000e]` (out of memory) — close
`My project` (DON'T LOOK AWAY) before opening this one. Open from the command line with
`Unity.exe -projectPath . -executeMethod LastLogin.Build.Builder.OpenScene`. Batch builds
refuse to run while the editor has the project open.

## Chapter 1: the guided walk (`Scripts/GuidedTour.cs`, on Simulator)

"The light at the top of the stairs": the walk is simulated, the player only looks around; the
**tasks are the player's own actions** (user's rule), never automated — the tour waits for them.
**The title** (user: a start button selectable with the eye tracker; `Scripts/StartScreen.cs`): black, "The Last
Login" lettered (`Tools/ui_labels.py`), START (the viewer's pixel button: gaze dwell 2 s filling it, click,
Enter); the rain already falling behind it; the tour waits (`StartScreen.Holding`), then fades in on the
street. Room keys and L skip it (`GuidedTour.Pending`), tests set `StartScreen.Skip` (SmokeTests'
`[SetUp]`), `TourCapture` presses it by gaze (`00_title`). Test `StartButtonStartsTheChapterByGaze`.
Beats (poses = the user's checkpoints, `GuidedTour.Shots`, snapshots `Snapshots/tour_*.png`;
tasks in **bold** wait for the player — gaze dwell 2 s or E, pan freely, WASD within the leash):
1 arrival on the street (fade from black, rain, **the sun about to set**, every window dark):
**she has just got out of a cab** -- on the sidewalk clear of its open rear door (`Shots`
"tour_0_taxi"), which swings shut with a thunk (`Scripts/TaxiCab.cs`, beat "Taxi door":
`Door_rear_right`, the model's kerb-side door on its hinge, sped up to the frame, off it a hair,
the car rocking on its springs; `Audio/taxi_door_close.wav` is a PLACEHOLDER from
`Tools/sfx_placeholder.py` -- overwrite the wav with a recording), she walks away from the kerb in
at the gate to the front walk (beat "Step away"; test `TaxiDoorShutsAndSheWalksAway`) and looks
back at it going, the cab
(`Chapter1.BuildCab`, under Environment so it's lit as exterior: the user's Peugeot 504 model --
"Peugeot 504" by 3d_engineer, Sketchfab, CC-BY-4.0, credit in `Models/Peugeot504/CREDITS.txt`;
`Tools/car_convert.py` (Blender: FBX, 4.49 m, windows -> `glass_window_cab` rain glass, lamp lenses
lit, `Wheels_front|rear` turn as it drives) and `Tools/car_taxi.py` (its red/white Egyptian livery
repainted taxi yellow, a US "T 4127" plate, the TAXI sign face) -- the box cab only if the model is
missing; a driver (`Chapter1.Driver`, user: a still, matte dark figure at the wheel (not pure black, behind glass at alpha 0.68: user, it stood out as a hard cut-out), the car's left, no detail; fitted to the model's seat, wheel and headlining as measured in a section through the car -- `Snap.Near` pushes the snapshot camera's near plane through the door; the first guess sat on top of the seat, head in the roof, arms out straight); lit TAXI sign, headlight spots, a red tail glow, at the house-side curb x -1.3, z 16.35,
nose +x -- traffic keeps right) pulls away (`GuidedTour.CabPullsAway`: eases off, drifts 0.45 m
out from the kerb, 12 m/s, gone after 75 m), her eyes going with it a little -> **her bag** (P25: she
has it from the first shot, `GuidedTour.CarriedPose`, at her side till she swings it round in front
of her, beat "Bag on the street", `tour_0a_bag`; its flap lifts) -> **the newspaper cutting comes out
of it** (beat "Cutting", `Inventory.HoldFold` run backwards then `Inventory.Hold`: no hand, no viewer, nothing
freezes, the gaze free; it comes up folded and opens, sways a little, the street dimmed 45 %, raindrops
soak into it; held 8.5 s) -- the Alder County Gazette, Thursday, January 14, 1993: **"Search
Called Off After 6 Months"**, with Ren's photo (the user's reference picture, a boy of 16 in a
"14" shirt: `SourceArt/ren_photo.jpg`) restyled like the family photo (user: in its style):
`Tools/cutting.py` sets the type (instructions P3a: a masthead "The Alder County Gazette" in Hoefler
Text Black over thick-and-thin rules and a dateline, the headline in the same face, an italic deck,
a hairline between the columns; quarter-folded and worn: panels of different tone, foxing, a tide
mark, ink rubbed off along the folds, splits where the folds meet the edge, a lost corner. The
edges were first too burnt: a pirate map. Times columns, our own words,
the facts of the house's newspaper and flyer: missing since the night of July 13, the Sheriff's
Office (555) 0142; "a light left on in the boy's room") and the scissor cut, the fold, yellowing,
show-through -> `SourceArt/newspaper_cutting.png/.json` (photo slot); `Editor/NewspaperArt.cs`
prints his photo into the slot (grey, painted with the house's brush, a 45 deg halftone mixed
58 %, one warm black ink) and paints the whole lightly (type kept crisp) ->
`Generated/ui_newspaper_cutting.png` (`GuidedTour.cutting`). The other reference (a real 1970s
cutting) gave only the layout. Re-run the type: `python Tools/cutting.py` in a venv with pillow,
numpy, scipy -> **it folds away** (beat "Fold", `Inventory.HoldFold`, instructions P3b, no hand: top
half over along the crease -- `Generated/ui_newspaper_back.png` is its other side -- in half again,
the packet drops out of the frame) -> straight to **the swing** on the yard's tree (beat "Swing",
P4: `Neighborhood.Swing`, `Scripts/SwingSway.cs`, a limb running across the view -- toward the walk
it hid against the trunk -- ropes, a pale plank, a patch worn bare; she takes a few steps toward
it, `tour_0c_swing`) -> she turns to the house (beat "The house", 2.6 s) -> the
view lifts slowly to the sky (`tour_1b_sky`, 6.4 s, lingers) and settles back -> walk up the path;
her **Torch** comes into the tray 2.6 s in (she brought it, knowing the house is dark — user: never
on the floor); 2 **open the door** (P5: no key, no lock; the house key and its tray call are gone);
3 hesitation (a held breath, eyes up the dark
stair) -> she clicks her torch on, its beam on the hall floor; 4 into the hall, past the door's
swing, to the user's T5 spot (the door stays wide open behind her) -> **find the fuse box** (on the
stair-side wall, behind the right shoulder) -> its door swings open on the **fuse box puzzle** (below: plug the fuse in, a lever per room)
-> the power comes back with a flicker (~2.8 s); as it does her eyes go straight to the hall's
two lights (`GuidedTour.LookAt`: the dome overhead, then the back-hall pendant; minimum-jerk
turns of 1.15 / 0.9 s with short holds; 5 deg/s per frame, inside the smoothness test's 8); then
**she closes the fuse box** (P10, task "Close fuse box", `FuseBox.Closed`: its open door stood in the
stair's view; `Reach` leaves it shut); she turns to the front door, **steps back out of its swing** (feet 0.12, 2.15, `Shots`
"tour_4_door_ajar"; user: her view was right in the open leaf at the table) and **slowly eases it
to ajar** (35 %, 2.8 s, eased both ends, her eyes on it — `CloseDoorAjar`; user, earlier: it
shut in the camera's face; a person steps out of the swing and leaves it ajar, a slice of dusk in the gap; it used to ease shut
by itself once she was clear of the hinge, which the table spot never was), the torch clicks off,
her eye **catches the family photo** face down on the hall table (a 1.4 s look), she steps to the table (the user's pose: feet 0.45, 0.645, 2.6, heading 139.6, pitch
-17.8; `Shots` "tour_4_family_photo") -> **pick up the photo** (below), a breath; 5 turn to the
stairs, view lifts to the light, slow climb, the lights uneasy round her (P11: `HouseLights.Flicker`, below); 6 at
the top she **turns to Ren's door** (P12a, `tour_5_landing`: the climb used to leave her facing down
the landing the other way) with his name on it (P13, `print_ren_placard`, `Ren's door placard`, a
child of the door) and its sheen and spill (P12b: `Sheen` takes a Door, as the walk's task only;
the spill x1.4) -> **landing: open Ren's door** (leash 0.4 m); 7 step
back to frame the doorway, hold, walk in to **the user's spot by the desk** (feet -2.665, 3.23,
-0.649, heading 282, pitch -6.9; `Shots` "tour_7_rens_room"); 8 **the clues, one at a time**, each
the only thing that shines (`GuidedTour.Clue`: done once its viewer closes, kept or put back):
**Ren's note** ("Page number 47, Theory of Digitization") -> **the book** on his shelf (page 47,
the headset sketched over it; TODO(MANUAL: P18b): `SourceArt/manual/book_page47.png` replaces the page if it's
there) -> **the headset** on the desk (the usual escalating help: cue, then
drift) -> she puts it together: her eyes go up to the corkboard (a 1.6 s look) -> **the drawing**
of the headset, whose note in Ren's hand ("to run it: 1 - switch the PC on, 2 -
headset on, snug") is the next clue -> 9 she looks down at his PC, walks beside his chair (its
box off first: the floor-following ray landed on its seat and lifted her to chair height), **sits
down like a person** (P21, `SitAtDesk`, the look locked: `yawLimit` 0, `Seating`): sets her bag down by the desk
(P25b: it was never sudden, she's had it all along; `Shoulder strap` shows only then), draws the chair
back (1.2 s), turns from the desk (1.5 s), lowers into it (1.6 s, `PlayerController.seated`
lowers the eye to `seatedEye` 1.08 — level with the screen, over the PC case), swivels to the desk
(1.8 s) and **pulls herself in** (feet -3.24, 0.03) -> **turn on Ren's computer** (`Computer : Usable` on the case; its LEDs
light) -> 10 the CRT **boots** (`Terminal.Boot`: BIOS, memory count, `C:\>DOORWAY`, loading
dots -- 10 x 0.47 s; the tour holds 6.2 s on it before the lights fail, user: 2 s longer) -> the lights **stutter and fail** (`HouseLights.PowerFail`, ~2.4 s, out of step; she turns
to the ceiling light) -> **almost pitch dark** (`blackout`: the rooms' fill x0.08 of unpowered;
only dusk at the windows and the CRT, `Terminal.OnlyLight` moves its glow 12 cm in front of the
glass so the monitor's shadow leaves a halo on the wall) -> her eyes back to the screen ->
DOORWAY's prompt, and **Ren types "REN: Who is this?"** (a person's uneven rhythm) -> 11 **she
answers: she leans in to the screen** (`GuidedTour.Lean`, 2.4 s, the eye half way along its line
to `ScreenCentre`: the screen twice as big in view — user: "2x" when the conversation begins)
and **the conversation** plays on the CRT (`Terminal.Talk`, a line at a time: `Terminal.Say`;
"CHIRO: Ren? It's Chiro. Where are you?" ... "CHIRO: Yeah. I know what to do."; both typed with
the human rhythm, Ren pace 0.7, Chiro 0.55; Ren's after a reading pause, 0.9 s when he goes on,
the script's 2 s of silence before "I think the computer pulled me in."; `Type` word-wraps under
the speaker's name, a half-row gap (14 px) between messages, whole messages scroll off the top,
the talk keeps to the top 11 rows -- Ren's note put back on the bezel covers the bottom right).
Chiro's lines type on their own after a reading pause (an Enter the player gave by gaze before
each -- `ReplyKey`, a boxed [ENTER] on the glass -- was removed, user: no need to press it).
**Her inner voice** lies over the chat (P22a, `Voice.Think`, its own audio track, its own subtitle: italic,
no name, above speech), five short thoughts before her lines (the one before her last line, "Why did I bring it?", removed -- user, 2026-11-14) (`Voice.Thoughts`: P22b, a DRAFT, needs
approval; `thought_*` placeholders by text-to-speech; TODO(MANUAL: P22c)).
**The machine failing** (user, 2026-11-13, art direction: the surge -- picture cut out and slammed
back, rows torn far sideways, static bands, the house's lights strobing for 3 s, sparks from
behind the monitor, a digital glitch sound -- was "very exaggerated"; now "realistic and
concerning". `Scripts/TerminalFailing.cs` + `Computer.cs`'s failing part; don't bring the sparks,
the light strobe or the tearing back). A dying 1990s PC: small wrong things, the picture always
readable. As Ren types "I think the computer pulled me in." (`Terminal.Unwell`): a dark hum bar
starts rolling slowly up the tube (~12 s a pass; the rows in it waver 1-2 px), the picture
breathes, the drive seeks and fails now and then (`Computer.Ail`: the PC recording's own head
clicks, sometimes a burst -- retrying), the fan's pitch wavers. Then (beat **"Failing"**,
`Terminal.Fault`, ~7.5 s, where the surge was): **it hangs** -- the cursor stops (`Frozen`), the drive
goes quiet: only the rain and the fan, 1.6 s; the drive tries -- click, click-click, the heads
**clunk** back, the picture dipping with each (`Blip`); **a brownout** (`Brownout`): the picture
sinks to half and shrinks inward on the tube (raster 0.93), the room -- lit by it alone -- darkens
with it (an exposure override over the scene's, `RoomExposure` x log2 `Brightness`, ~-0.95 EV at the
depth; measured: dimming the glow light alone moved the wall only 124 -> 118 of 255), the fan slows
(pitch 0.84); **an arc** inside the monitor
(`Computer.Arc`: the crackle, and a cold blue-white flicker through its back vents on the wall, in
step with it -- no sparks); the picture comes back a touch too bright, then settles **worse**: dimmer
(0.86), smaller (0.975), the bar deeper; **a thread of smoke** starts rising from its vents
(`Computer.Smoke`, alpha-blended `RainFX.Haze` puffs from the hood's top -- the monitor stands
~5 cm off the corkboard, from its back edge the smoke rose behind the board -- pale, catching the
tube's light (a dark grey read as a smudge), dimming with the picture, drifting into the room);
the machine prints **READ FAULT ON DRIVE C**, then **RETRYING** a dot a seek (`Terminal.FaultLines`;
in `FillTalk` too, for the developer's L) -- and Ren: "Chiro, the machine's dying." For the rest
of the talk it stays sick (Ail 0.55), quieter after it (0.35), easing off once his files are on
her laptop (0.15, the smoke thinner); off at the end. The house stays dark (no `PowerSurge`;
`HouseLights.PowerSurge/FlashAt` are unused now). The screen redraws its text only when it
changes (`Raster`) and composes the failing picture at 30 Hz (`Compose`, bilinear: nearest
sampling broke the pixel font's strokes when the picture shrank). The walk test plays the beat at
real speed (6x left the brownout between frames) -> `Snapshots/x_failing_a_hung|b_brownout|c_error|d_after.png`;
`FailingMachineSmokeSurvey` (Explicit) -> `x_failing_smoke_survey|side.png`. **No head movement** (user: the view stays where the player has it) -> "Chiro, the machine's dying." ... -> she sits back (2.2 s) -> 13 **her laptop** (user): her eyes
go to **her bag** on the floor by the desk's end at her right (`Chapter1.BuildLaptopEnd`:
`Chiro's bag`, a brown leather laptop briefcase after the user's reference -- pocket and flap,
brass zip, two handles, the strap on the floor; set down, i.e. shown, when she sits), and in the
dark **she clicks her torch on** (it follows the gaze: a dark bag in the blackout was invisible)
-> **open your bag** (`ChiroBag : Usable`, gaze dwell) -> her laptop (`ChiroLaptop`, a chunky
grey late-90s machine, base + a lid on its hinge) arcs out of the bag onto the desk to the right
of his keyboard (the PC's left -- the user's circle), on the papers, turned to her, and its lid
opens (`GuidedTour.TakeOutLaptop`) -> **connect it** (gaze dwell on it -> `Inventory.ShowCable`,
`Scripts/CablePuzzle.cs`): its back panel close up after the user's port reference
(`Editor/LaptopArt.cs` -> `Generated/ui_laptop_ports.png`: phone, USB, 3 audio jacks, serial
DB-9 male "IOIOI", printer DB-25, the dock under its cover, PS/2, VGA DB-15, power, each where
`CablePuzzle.Ports` says) and the cable's plug under it (`ui_laptop_plug.png`, a DB-9 female --
its shell and nine holes match only the serial port): rest 0.8 s on the plug to take it (it
follows the gaze), 0.9 s on a port to push it in -- anywhere but serial "It doesn't fit." (not
again until the eye leaves that port) -> plugged in, "Connected.", the panel closes and the grey
cable runs from the laptop's back along the desk to the back of his PC -> 14 **Ren's files**
(user, after a 90s "Transfer Files..." picture; `Scripts/TerminalGui.cs`, a partial of Terminal):
her eyes go back to his screen, she leans in (2x), and the CRT turns from the green text to a
window in colour (teal desktop, grey window, navy title bar; the screen material's tint is set
white for it -- the text is tinted green) -- "DOORWAY: Laptop found on COM1. Ren's files:
C:\DOORWAY. Copy or delete them?" -> **Copy or Delete** (task "Transfer": two `ScreenButton :
Usable` hit boxes on the glass over the drawn buttons, the glass mapping as before -- centre y
0.225, 0.2736 x 0.2312 m, u toward -x; `GuidedTour.Task(..., allow)` takes either; the hovered
button fills with the dwell) -> Copy: "Transfer Files...", Destination LAPTOP:\REN, the navy
blocks filling unevenly over ~7 s ("NN% Copying..."), pages flying in a low arc from the "Ren"
folder (the user's red circle) to "Laptop" (green), then **"Copy successful."** in a pop-up
(info mark, OK) -> 15 her eyes go to **her laptop** and she leans in to it (half the way, from
the CRT's lean over to it), its screen wakes on his folder (`LaptopScreen : Terminal` on the
lid: `C:\>DIR REN`, its LCD unlit, crisp and unglossed -- the torch washed it tan, the brush
smeared it -- tinted a cool white, a little light off it; she clicks the torch off) and **Ren
types "I am here Chiro, always with you"** on it (`x_ren_laptop_message`) -> 16 **the cutscene's slot**
(P26a, beat "Cutscene", `Scripts/CutsceneSlot.cs` "after_copy" on Simulator, copy only: the tour waits for it;
TODO(MANUAL: P26b): its content -- give `director` a Timeline, or use `onStart` / `onEnd` / the static
`Started` / `Ended`; empty, a player build plays nothing, the editor and dev builds show a labelled card
2.5 s; the walk test asserts it plays once, `DeleteBlacksOutHisScreen` that Delete skips it); Delete: the tube
switches off like an old CRT -- squashed to a bright line, a dot, black, its emission and glow out
(`Terminal.Dark`) -> she sits back -> the chapter ends
with her still in his chair (the first move stands her up; the chair stays passable). Previews
`x_ren_talk(_end)`, `x_ren_bag`, `x_ren_laptop` (lit by a snapshot torch), `ui_cable_panel`,
`x_ren_choice|copying|copied` (`Terminal.PreviewGui`, through the property block). Test
`DeleteBlacksOutHisScreen` (from L, Delete by gaze); the walk test copies.
Tests: `SmokeTests.CableWithTheGaze` (a short glance, the plug taken, the printer port refusing
it, the serial port, the panel closing, the cable shown); the walk test does Bag and Laptop
(`CablePuzzle.SolveAll`).
Tab skips (free roam with the power on, the door unlocked); any teleport (Shift + room key, T,
tests) ends it (`PlayerController.Teleport`). **Room keys 1-0 jump into the chapter** (dev
shortcut, `GuidedTour.JumpTo`): the scene reloads (nothing half-played to undo) and
`GuidedTour.Reach` does every stage before the room at once, no flicker or walk — Front hall:
at the fuse box task (dark, torch on, door open); Landing: at Ren's door (power on, front door
ajar, photo answered); Ren's room: at his clues by the desk (his door open); any other room:
free roam there, the chapter as at the stairs. Shift + key = plain teleport. Test:
`SmokeTests.RoomKeysPlayTheChapterUpToTheRoom`. **Space pauses** (was P; `DevPause`, toggled in SimHUD): timeScale 0,
audio paused, and PlayerController / GuidedTour / Inventory skip their updates (the viewer runs on
unscaled time); "PAUSED (Space)" top right. **L skips to the laptop** (`GuidedTour.JumpToLaptop`, checkpoint `Laptop`: a fresh house, every stage before done -- his PC on, `Terminal.ShowTalkEnd`, the power failed, she in his chair, her bag set down -- the walk at "Open your bag"; test `LaptopKeySkipsToTheBag`). Both: editor, development builds or `-dev` on the command line
only — never the player. A reload (room key) resumes. Test: `SmokeTests.GuidedWalkReachesRensRoom` does every
task in order (`DoTask`) and checks the tour waits at each.
- **The chapter's state** (`GuidedTour.SetUpChapter`): power off (`HouseLights.SetLights(false)` —
  every fixture, the porch bulb too, now a fixture), front door shut, fuse
  box shut, tray icons not selectable during the walk (`Inventory.trayEnabled`). Story objects in `Editor/Chapter1.cs`, built before Lighting/Style:
  `Item_Torch` (inventory only, `Pickup.canPutBack = false` -> one centred
  KEEP / CLOSE), `Fuse box` (`FuseBox : Usable`, steel tray
  with a recessed breaker face behind a hinged door — **not static** (static batching froze the
  door shut), on the hall's stair-side wall x -1.25, z 2.66, middle 1.55 m up — the user's spot,
  between the stair foot and the front door; its conduit runs up into the stair's ceiling pocket). Their inventory pictures
  are drawn in C# from distance fields (`Chapter1.KeyArt/TorchArt`; the print pipeline needs PIL),
  on a transparent ground with a soft shadow. The tray shows items on a subtle black wash
  (`Inventory.Wash`, 42 %, 60 % hovered) — user: no white card behind them.
- **Closing the front door is optional** (user: no effect on the story; `Scripts/DoorCloser.cs`, a
  Usable on the "Front door" hinge, verb "Close"): once she's in the hall (after the Threshold walk,
  or `Reach` to the hall or later) the walk allows it beside every task (`GuidedTour.Optional`,
  folded into `canInteract`) -- gaze dwell or E, she **slams it** (user: "not gently"): flung shut with
  an ease-in (0.42 s from wide open), two dying bounces off the frame (~4 deg, then ~1), no sound,
  no view shake -- and it can't be reopened
  during the walk. Off while she eases it ajar herself; a shut door skips that beat ("Door ajar"
  checks `target`). Free roam: off (E / click toggles it as any door). Test
  `SmokeTests.FrontDoorCanBeClosedBehindHer`.
- **Usable** (`Scripts/Usable.cs`): a dwell target other than items and doors (verb + label in the
  HUD); `PlayerController.LookedAtTarget` checks items, then usables, then closed doors.
- **The puzzle overlay** (`Inventory.ShowPuzzle`): the viewer's dimmed room and title over the
  opened box (1012 x 850 at 1080p, sized to its parts); no hint line
  (the instructions are a card inside the box); no buttons; Esc closes it unsolved.
- **Signifiers on the fuse box** (P8): in the hall its door is the tray's green enamel with a big
  `print_fuse_plate` and a visible handle, and the task's sheen crosses it (`Sheens`, `Sheen.Only` is
  now any Component); in the puzzle each lever has its room (25 pt), ON and OFF stamped on the plate
  with the true one lit, chevrons climbing it while it's live, and under the gaze the rim brightens,
  the label reddens and the lever comes forward.
- **The fuse box puzzle** (`Scripts/FusePuzzle.cs`, replaced the Among Us wiring `WirePuzzle`; user's
  references: a consumer unit's parts, old porcelain rewireable fuses in a green steel tray, knife
  switches with a copper frame and a ribbed bakelite handle). Box 1012 x 850 at 1080p, sized to its
  parts (user: shrink to fit): fuse tray top left; the meter top right with the **instructions card
  under it**; the four levers across the bottom. **No danger sign** (user). Lever plates are
  **steel in the tray's green enamel**, chipped and rusty — not wood (user). Eye-tracker only.
  1 **The fuse**: of three fuses the right one is out, lying in the tray under its bare holder;
  rest 0.8 s on the fuse **or** its holder -> it lifts, turns upright, is pushed home (0.5 s, a
  spark). Its zone stops short of the screen centre (the viewer warps the mouse there on opening).
  2 **The rooms**: a knife switch per room (HALL, STAIRS, UPSTAIRS, KITCHEN, any order), dead while
  the fuse is out, then glowing; 0.7 s throws one up (0.32 s, squashed through the throw), a spark
  at its jaws, its pilot lamp catches with a flicker and the meter's red drum ticks on. The last
  lever landed + 0.8 s -> the panel closes, the power comes back. The card ticks the steps off
  (current step bold) and says "rest your eyes on a part to use it". Targets: the fuse 200 x 160
  + holder 140 x 220, levers 224 x 308 (plate and label); 0.25 s slips forgiven; whatever can be
  used pulses amber, brighter with the dwell; the reticle shrinks.
  **Art** (`Scripts/FuseBoxArt.cs` on `Scripts/PaintKit.cs` — the house's look in plain C#, shared
  with the family photo; user: the game's art style should shape it): drawn in C# from
  distance fields, then painted like the house — lit by the torch in 4 soft bands with brushy
  edges (`Torch`, Painterly/Lit's SoftBands), red-brown shadows and warm shade (never black), and
  the house's brush filter (`Painted`: Kuwahara radius 4, wobble 2, paper grain 0.05 — Style.cs's
  PaintFilter settings) with crisp detail (`Img.Keep`: the moulded ratings, the card's tick boxes)
  painted a quarter. Glows, lamps, sparks and the uGUI text (labels, drums, card) are not painted
  (like the house's sheen and prints). No UnityEngine in it: previews render outside Unity with
  the editor's bundled `dotnet`. The static box is one texture drawn on a worker thread at
  startup (~0.4 s); moving parts are separate RawImages tinted by the torch at their centre.
  Snapshots: `ui_fuse_puzzle(_fuse|_levers).png`. Tests: `SmokeTests.FuseBoxWithTheGaze` (gaze
  only: a dead lever, a too-short glance at the fuse, the holder, each lever, the power); the walk
  test uses `FusePuzzle.SolveAll`.
- **Power on** (`HouseLights.PowerOn`): a keyed surge — nothing, a stutter, a dark gap, a buzzing
  surge, a dip, settling by 2.8 s — each fixture 0-70 ms out of step, a quarter of them slow to
  catch; the window glow follows the average. Glow materials are cached (edit mode uses shared
  ones: `renderer.materials` leaked copies).
- **The one flicker** (`HouseLights.Flicker(zones, seconds, depth, randomness)`, P11, P14, for P23): the
  fixtures of those `RoomZones` dip on their own, sometimes a stutter, sometimes a long calm, and end at
  full; off with the power off, and anything that takes the lights over (`PowerFail`, `SetLights`)
  ends it. The climb (`ClimbZones`), walking into Ren's room, and now and then while she searches it
  (`RoomUnease`, stopped when she sits). Test `FlickerStaysInItsZoneAndLandingFacesRensDoor`.
- **Ren's desk** (P15, blockouts for art review): the mouse turned nose and cord to the PC (it faced the
  player); the CRT (`PropsTech.Monitor`, for every monitor in the house) has a moulded front, a
  shroud, a hood tapering to a neck with slots, glass that bulges (`Grid`; its rectangle is what
  `Terminal` maps onto, the note stands 3 mm prouder for it) and a mask rounding its corners, 0.21 m
  deep at most (it stands 0.21 from the corkboard: moving it means moving the desk and every pose
  round it); the case has seams, screws, vents, drive doors and buttons; leads over the desk's back
  edge.
- **The headset** (P15d/P19, `PropsTech.Headset`, homemade but built): boards on brackets and brass
  stand-offs, 14 electrode posts with colour-coded leads tacked along the shell to the crown (his
  drawing's), the bundle sleeved and cable-tied to the modem board, a project box with its lead and
  DB-25 lying on the desk, a rubber rim, a chin strap. The viewer's `InspectStage` sheen down to 0.42.
- **The accent** (P16, P18a; `Scripts/Accent.cs`, shader `Painterly/Glow`, built by `Sheens.AddAccent`; on Ren's
  note and the cream book, a stronger signifier than the sheen): while that item is the walk's task, a
  ring of warm light round it facing the eye, breathing, and a small lamp. The book also stands 4 cm
  proud of its row. Test `AccentFollowsTheTaskAndTheDrawingLineReads`. Preview `x_accent_book|note`.
- **The torch sinks when the power's back** (P17, `HouseLights.DimTorch`: to 12 % over 1 s); she clicks
  it off later as before, and on again it's at full.
- **The torch** (`Scripts/TorchAim.cs` on the camera's Flashlight): in the right hand, its beam
  aimed at the surface under the reticle (the eye pointer), slerped at 16/s — a slight trail after
  a quick look, centred again in ~0.1 s. Beam 62° / inner 30° (was 48 / 22; user: wider).
  `HouseLights.TorchOn` (a stutter, an old contact); F toggles it once it is in the tray.
- **The dark house**: with the power off the rooms' shadow fill is `PainterlyMood.unpowered`
  (60 %) of the mood's; it follows the power-on flicker back up (`SetRoomGlow`).
- **The sunset sky** (`PainterlyMood.Dusk`, `Painterly/Sky`): user: yellowish-orange, subtle. The
  glow (#F0A55C) is wide but low (`glowPower` 3.4, `glowHeight` 0.4) in one sector of the
  horizon right of the house (glowDir), a hazy sun disc (HDR, its lower edge on the horizon,
  veiled by cloud), cloud undersides near it lit #D99A78 (`cloudLit`); the zenith stays dusk blue
  (#2A3160) so it stays rain-grey, not a postcard. Day has no disc.
- **Dark windows** (`Painterly/RainGlass`): with the power off the panes show a dim reflection of
  the dusk sky (the rooms behind them read as empty); before, the transparent glass showed the
  rooms' ambient fill — a warm-looking house with the power off.
- **Eye height 1.3 m** above the feet (user's call; was 1.62, then 1.0), crouched 0.55: `PlayerController.eyeHeight`
  / `crouchEye`, the one value the tour, the scene camera and the tour snapshots read. **Body 1.4 m** (briefly 1.1)
  (crouched 0.65; was 1.72 / 1.0): `PlayerController.standHeight` sizes the scene's capsule, the walk
  test's probe (copied from the Player) and the tour's leash check. Tour framings re-aimed for it
  (front door pitch 8, was 2.5 at 1.62 and 14 at 1.0; doorway -8.5, was -13.4 and -4) — `Shots` and the `Walk` end pitches together.
- **Gaze model** (`PlayerController`, G toggles gaze / mouse look): the pointer stands in for the
  gaze. The view turns only when the gaze rests near a screen edge (per-axis calm zone 0.5 x
  0.55 of the half screen, eased ramp ^1.6 to 45/40 deg/s; 70 deg/s yaw was too twitchy); a gaze
  off the screen or an unfocused window is "lost" and doesn't turn. **Corners don't spiral**: the
  old radial pan tilted and turned at once, pitch ran to the 85° clamp and the turn spun the
  picture round the pole. Now the tilt fades as the sideways push grows (x0.15 in a corner: ~2 deg/s) and
  gaze tilt is capped at 40° up / 50° down (`gazeTilt`, slowing over the last 15°; mouse look
  keeps ±85). Aim and dwell use the gaze point, not the screen centre.
- **HUD text never reacts to the pointer** (`GuiText.Colour/Shadowed`): IMGUI labels have hover
  states — with the gaze over a label the dark shadow copy took the skin's light hover colour and
  the text read doubled. New HUD styles: set colours through `GuiText`.
- **The camera operator's rules**: **no letterbox bars** (user: the view stays the same size); the
  player's turn gets a one-line task ("Open the door"); during walks the view eases back toward travel only
  when the player isn't panning; at tasks it stays where they put it. Help escalates: Ren's door
  leaks his monitor's cool light (below) -> after 7 s a hand-drawn chalk arrow at the screen's edge (P24,
  `Tools/ui_cue.py`, `Resources/UiCue/chalk_arrow.png`, on a dark halo: it reads on the amber wallpaper; it was
  a chevron of cyan squares; only if the goal is off screen; it
  stays put, doesn't chase the eye) -> after 12 s the view drifts slowly toward
  it, never while panning. The HUD help box hides during the walk (H shows it).
- **Ren's door light** (`Editor/Spill.cs`, `Scripts/DoorSpill.cs`, shader `Painterly/LightSpill`,
  additive, drawn after the brush filter): a line in the 2 cm latch slit, a halo, a glow under the
  door and a wedge on the landing floor (narrow end at the door), phosphor cyan — the landing's
  only cool colour. It swells and fades as the door opens (gone by 55 %).
- **The walk's camera eases, never steps** (`SmokeTests.GuidedWalkViewIsSmooth`, 60 fps: turn-rate
  change < 8 deg/s and eye-velocity change < 0.25 m/s per frame, per beat). Walking into Ren's room
  was jittery: the heading copied each 5 cm path segment and a capped `MoveTowardsAngle` chased it
  stop-go (50 deg/s jumps), the desk guide started/stopped dead, each step up (porch, threshold, the
  stair ramp's first riser) started rising at full speed in one frame (a lerp), and the bob was cut
  at a walk's end. Now: heading toward a point 0.6 m ahead, `GuidedTour.Frame` (SmoothDamp, same
  top speeds) for all framing, `Glide` to a stop while the player pans, SmoothDamp floor following
  (0.3 s) that keeps settling after the walk, bob and breath fade/start at mid-swing.
- **Ren's CRT** (`Scripts/Terminal.cs` on "Ren's computer (monitor)"): the build gives the screen a
  standby picture (`print_screen_standby`: the tube lit, no signal); at runtime it draws a live
  512 x 384 text screen on the glass — a 5 x 7 font at 3x (capitals, lowercase, digits,
  punctuation), phosphor bleed, scanlines, a blinking block cursor; grey only (the material's
  emission tints it), its haze at 0.2 (0.045 read as black once linear). `Line`, `Type(prefix,
  text, cps, human)`, `Boot()`, `Cli()`; `Preview` / `EndPreview` for editor snapshots
  (`x_ren_boot`, `x_ren_cli`, `x_ren_cli_room`) -- **through a MaterialPropertyBlock on the
  renderer, never the saved `ren_screen` material**: a preview left open (a scratch script without
  EndPreview) saved it with no textures and the tube glowed white before the PC was on. Its glow light brightens a little with the text.
- **The family photo** (`Clue_FamilyPhoto`, face down on the hall table, its back "Sato family -
  Lake Alder, summer 1991"): the user's picture (`SourceArt/family_photo.jpg`, from
  `Instructions/Photo.jpg`: Ren riding his bike down a woodland path, Chiro on the seat behind)
  restyled to the game (user) by `Editor/FamilyPhotoArt.cs` at build time ->
  `Generated/ui_family_photo.png`: cropped to the two of them, graded like an old print in a warm
  house (saturation down, greens to olive/teal, yellowed, blacks lifted to red-brown, a sun-faded
  corner), painted with the house's brush (`PaintKit.Painted`), in a cream mat and the prop's
  mahogany frame behind glass. `Chapter1.FamilyPhoto` makes the frame takeable (hit box, Pickup,
  `FramedPhoto`: picture, glass/window rects, the people's ellipses, the question and lines); the
  hall table's collider is fitted to the table (round the lamp it hid the photo from the aim).
  Picking it up opens `PhotoView` in the item viewer (no buttons): **1 wipe** — a thin dust film
  (heavier along the frame, specks) comes off wherever the gaze rests or passes (brush 80 px; **one
  look clears a point completely, at once** -- user; it took ~0.4 s and left faint streaks; the
  rim's last fifth feathered); once `wipeEnough` (35 %) of the print is clear -> **2 "Point out
  your brother"** — 1.2 s on a person points them out (while the gaze rests, the photo starts to
  go out of focus round them); Chiro: "That's me." (not again until the eye leaves her); **Ren:
  "Ren."**, a 1.9 s beat with **only him in focus** — the rest of the photo soft (a blurred copy
  per person baked at build, `Person.soft`, clear over them) and a gentle warm vignette round him
  over the room, max 0.42 (user: no gold ring — tacky; nothing should go dark) — then she puts it
  back face down (not kept; Esc puts it back unanswered). **Carried on screen both ways** (P9;
  `Inventory.ApplyCarry`, `PhotoView.SetCarry`, eased): 0.65 s up from where it lay, 0.85 s back down
  to it, the room coming back as it lands; it's on the table again only then, and `Inventory.Open`
  stays true till then. Test `FramedPhotoIsCarriedBackOnScreen`. Picked up again later:
  the photo as left, and PUT BACK. The tour's task waits for `FramedPhoto.answered`. Snapshots:
  `ui_photo_dusty|question|point_out|ren.png`, `tour_4_family_photo.png`. Test:
  `SmokeTests.FamilyPhotoWithTheGaze` (gaze only: the dwell picks it up, one spot isn't enough,
  a look across is, Chiro's line, Ren, put back); the walk test uses `PhotoView.SolveAll`.
- **The pause menu** (P6c, `Scripts/PauseMenu.cs`): Esc or P -- not over the viewer, where Esc means
  put back; it runs first so that Esc doesn't do both -- freezes time and sound (`DevPause.Menu`, one
  freeze for both pauses), RESUME / SETTINGS (a stub) / QUIT, the viewer's pixel buttons, gaze dwell 2 s
  or click. Test `PauseMenuFreezesAndResumesWithTheGaze`.
- **Voice** (P7a, `Scripts/Voice.cs`): `Voice.Say(id, who, text, subtitle)` plays `Resources/Voice/<id>`,
  or is silent and warns once; it returns the line's length (clip, or estimated) and Terminal.Type's
  `fit` stretches the typing to it (x0.45-1.6, the rhythm kept). Chat and photo lines have no
  subtitle: their text is on screen already. The clips are PLACEHOLDERS, macOS text-to-speech
  (`Tools/voice_placeholders.py`, Chiro Samantha, Ren Reed; TODO(MANUAL: P7b): recordings, same file
  names). Test `VoiceLinesPlayOrFallBackToSilence`.
- **Review as played**: `Builder.BuildMacPlayer` -> `Builds/Mac/TheLastLogin.app`; run with
  `open -g -W -n Builds/Mac/TheLastLogin.app --args -tourCapture "$PWD/Snapshots/tour_play"
  -screen-width 1600 -screen-height 900 -screen-fullscreen 0`. `TourCapture` plays the chapter with
  a scripted gaze (`PlayerController.GazeOverride`, also the hook for the Tobii bridge) and saves 60
  frames (sky, key in the tray, torch, fuse box and its puzzle, the power flicker, the family photo
  (dusty, wiping, the question, resting on Ren), ... in Ren's room each clue's task, dwell and
  viewer with the gaze on KEEP, the computer, the talk leaned in) incl. the IMGUI layer (bars, task lines, cue, the reticle and its dwell) that editor snapshots can't show.
- Player builds: runtime `Shader.Find` finds nothing unless a scene material uses the shader (the
  rain drew magenta) — reference a saved material instead (`RainFX.template`).

## Not built yet

Garage interior (exterior only, door closed), subtitles, chapters 2-8. (Real Tobii input: built,
`TobiiGaze` above.) 

## Polaroid give-aways (user, 2026-11-14)

Five game frames as real-size instant prints for visitors: `Editor/PolaroidShots.cs` (menu The Last
Login > Polaroid Frames, or `-executeMethod LastLogin.Build.PolaroidShots.Run`; renders the built scene,
saves nothing) -> `Snapshots/polaroid/raw_1_house|2_rens_door|3_rens_room|4_doorway|5_workshop.png`
(2400 px square); `Tools/polaroid.ps1` (Windows PowerShell, compiles `Tools/Polaroid.cs`, System.Drawing
only) -> `Print/Polaroids/`: each card at 3.483 x 4.233 in (88.5 x 107.5 mm; 79 mm square picture, 6 /
4.7 / 22.5 mm borders) as a 600 dpi PNG and an exact-size PDF, the same in `no caption/`, and
`A3_sheet_10_polaroids.pdf` (ten, 2 mm apart on grey, crop marks, a 100 mm check line). Film look
(lifted teal blacks, cream highlights, soft lens, uneven development, vignette, grain, rim) and a
felt-tip caption in Ink Free; captions DRAFT in the ps1. Print at 100 % / actual size, never fit to page.
