# Ren's computer: every line on screen

Everything the visitor reads on Ren's CRT (and on Chiro's laptop at the end), in the order it appears, along with Chiro's thoughts during the talk.

**Voice:** Chiro's recorded lines and thoughts are in the game (picked takes, cleaned: `Tools/vo_clean.py`). Ren's lines and Chiro's B choices at lines 5 and 7 have no recordings yet.

**How to edit:** change the text in this file and send it back to me. I'll copy your changes into the game. The game reads its lines from the code, not from this file.

**Before you change anything:**
- The screen is narrow, about 28 characters per row. Long lines wrap onto more rows, and the talk scrolls.
- **Reply choices** (the "Option A / Option B" pairs) sit in a narrow column of about 17 characters, so keep them short: one or two short sentences.
- Thoughts appear as italic subtitles at the bottom of the screen, not on the computer.
- The voice files are placeholders. Any line you change will need a new recording (its file name is in the **Voice** column).

---

## 1. Switching it on: the boot screen

Typed by the machine. No voices.

```
BIOS V1.02  (C) 1990

MEMORY TEST   640K OK
EXTENDED     3072K OK
DRIVE C:   120 MB

C:\>DOORWAY
LOADING DOORWAY..........
```

*(The house lights fail here and the room goes dark.)*

---

## 2. DOORWAY opens

```
DOORWAY  V2.0
(C) 1992  R. SATO

CHANNELS   14
LINK       OPEN
```

| # | Who | Line | Voice |
|---|-----|------|-------|
| – | REN | Who is this? | `ren_who` |

---

## 3. The talk

Lines are numbered as in the game (0–13). A **thought** plays just before the line it's listed with.
At lines **5 and 7** the visitor chooses what Chiro says. **Option A** is the original line; **Option B** is the alternative. Both lead to the same next line from Ren.
At line **13** there's no choice, just one button that has Chiro answer.
Lines marked **✎ shorter** are Ren's shortened lines (2026-11-14, from "Ren's Computer Dialogue - Shorter.md"), now in the game; lines 2 and 9 were merged into the line before and are skipped (their numbers are kept so Chiro's recordings keep theirs). Chiro's lines are recorded and unchanged. Until they are recorded they play silent (the old placeholder clips are in `SourceArt/voice_outdated/`).

| # | Who | Line | Voice |
|---|-----|------|-------|
| 0 | *thought* | *It can't be him.* | `thought_0` |
| 0 | CHIRO | Ren? It's Chiro. Where are you? | `talk_00` |
| 1 | REN ✎ shorter | I'm not sure. I was testing my headset. Is it still Sunday? | `talk_01` |
| 2 | *(empty: merged into 1)* | | |
| 3 | *thought* | *He doesn't know. How can he not know?* | `thought_3` |
| 3 | CHIRO | No, Ren. It's 1999. | `talk_03` |
| 4 | REN ✎ shorter | That's not funny. It's only been a few hours. | `talk_04` |
| 5 | *thought* | *A few hours. I counted every day of it.* | `thought_5` |
| 5 | CHIRO — **Option A** | You've been gone for seven years. | `talk_05` |
| 5 | CHIRO — **Option B** | Ren, I was twelve. I'm nineteen now. | `talk_05b` |
| 6 | REN ✎ shorter | Seven years? Chiro, I'm sorry. What happened to me? | `talk_06` |
| 7 | *thought* | *That's what they all asked me.* | `thought_7` |
| 7 | CHIRO — **Option A** | You tell me. What do you remember? | `talk_07` |
| 7 | CHIRO — **Option B** | Nobody knows. They stopped looking. | `talk_07b` |
| 8 | REN ✎ shorter | I put on the headset... and the computer pulled me in. | `talk_08` |
| 9 | *(empty: merged into 8)* | | |

*(Right after line 8 the machine starts failing, and the screen shows:)*

```
READ FAULT ON DRIVE C
RETRYING...
```

| # | Who | Line | Voice |
|---|-----|------|-------|
| 10 | REN | Chiro, the machine's dying. | `talk_10` |
| 11 | *thought* | *Not again. I'm not losing him twice.* | `thought_11` |
| 11 | CHIRO | Can you get out? | `talk_11` |
| 12 | REN ✎ shorter | I don't know how. But I could move. Another machine? | `talk_12` |
| 13 | CHIRO — **one button, no choice** | Yeah, I know what to do. *(changed to match the recording)* | `talk_13` |

*(She opens her bag, takes out her laptop and connects it to Ren's PC.)*

---

## 4. The copy window

Ren's screen turns into a window in colour.

**Window "DOORWAY"**
```
Laptop found on COM1.
Ren's files: C:\DOORWAY
Copy them to the laptop?
          [ Copy ]
```

**Window "Transfer Files..."**
```
Destination:
LAPTOP:\REN
NN% Copying...
```

**Pop-up "Transfer"**
```
Copy successful.      [ OK ]
```

---

## 5. Chiro's laptop: the last message

```
C:\>DIR REN

 REN        <DIR>
 1 DIR, 14 FILES
```

| # | Who | Line | Voice |
|---|-----|------|-------|
| – | REN | I am here Chiro, always with you | `ren_always` |

*(Then a slow fade to black, and back to the title.)*

---

## Your notes

*Add any other changes here (new lines, lines to remove, a different order).*

