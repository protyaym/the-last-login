# The Last Login (Illuminati Games)

An eye-tracking narrative game made in Unity. The Unity project is the `Last Login` folder. Read
`Last Login/CLAUDE.md` for how everything works.

## Run it on another computer (Windows)

1. Install these first:
   - **Git for Windows**: https://git-scm.com/download/win. Git LFS comes with it, and so does the
     sign-in window for GitHub.
   - **Unity Hub**: https://unity.com/download. In the Hub, go to **Installs > Install Editor** and
     install **Unity 6000.6.8f1**, the exact version this project uses. If it isn't listed, use
     **Archive > download archive** and find 6000.6.8f1.
   - Optional, for the eye tracker: **Tobii Experience** with the Tobii ET5 plugged in. Without it,
     the mouse stands in for the eyes.
2. Download the project. Open a terminal (PowerShell or Git Bash) in the folder you want it in, and run:

   ```
   git lfs install
   git clone https://github.com/protyaym/the-last-login.git
   ```

   The repository is private, so Git asks you to sign in to GitHub the first time.
   Check that the pictures and sounds came down in full: `git lfs pull` inside the folder fetches
   any that are missing. A `.png` that's only a few hundred bytes of text means LFS didn't run.
3. Open it in Unity: in Unity Hub, choose **Add > Add project from disk** and pick the
   **`Last Login`** folder inside the clone, not the clone's top folder. The first open takes a
   while (10-30 minutes) because Unity rebuilds its `Library` cache, which isn't uploaded.
4. In Unity, open the scene **`Assets/LastLogin/Scenes/SatoHouse.unity`** if it isn't already open,
   then press **Play**. The game fills the screen. F11 leaves fullscreen and Ctrl+P stops Play.

## Not in this repository (left out on purpose)

- `Last Login/Library`, `Library_mac`, `Logs`, `UserSettings`, `Temp`: Unity recreates them.
- `Last Login/Print`: the print-ready files (polaroids, newspaper, calendar, police photos).
- `Last Login/Snapshots`: screenshots and preview renders. The tools write new ones here.
- `Last Login/_previous_copy2_base`: the project's first version.
- `wetransfer_last-login-with-2-routes_2026-11-10_0529.zip`: an older copy of the project.

These stay on the original computer only. Back them up separately if you need them.

## Saving changes back to GitHub

From the top folder of the clone:

```
git add -A
git commit -m "What changed"
git push
```

Then, on the other computer: `git pull`.
