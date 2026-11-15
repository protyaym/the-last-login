"""PLACEHOLDER voices (instructions P7b): macOS text-to-speech for every dialogue line, so the
pipeline (Scripts/Voice.cs) can be played through. TODO(MANUAL: P7b): the final recordings. Put a wav
with the same name in Assets/LastLogin/Resources/Voice/ and it plays instead; delete the folder and
every line is silent (with one warning a line).

The ids and words here mirror Terminal.Talk ("talk_NN"), the two lines round it, and FramedPhoto's.

    python3 Tools/voice_placeholders.py      (macOS: say, afconvert)
"""
import os, subprocess, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'LastLogin', 'Resources', 'Voice')
CHIRO, REN, THINK = ('Samantha', 175), ('Reed (English (US))', 170), ('Samantha', 150)
LINES = [
    ('ren_who', REN, 'Who is this?'),
    ('talk_00', CHIRO, "Ren? It's Chiro. Where are you?"),
    ('talk_01', REN, "I'm... not sure. I was using the PC last time I remember."),
    ('talk_02', REN, 'Wait, what day is it? Is it Sunday already?'),
    ('talk_03', CHIRO, "No, Ren. It's 1999."),
    ('talk_04', REN, "What? That's not funny. I've only been gone a few hours."),
    ('talk_05', CHIRO, "You've been gone for seven years."),
    ('talk_06', REN, 'Seven years? Chiro, what happened that night?'),
    ('talk_07', CHIRO, 'You tell me. What do you remember?'),
    ('talk_08', REN, 'I put on the headset...'),
    ('talk_09', REN, 'I think the computer pulled me in.'),
    ('talk_10', REN, "Chiro, the machine's dying."),
    ('talk_11', CHIRO, 'Can you get out?'),
    ('talk_12', REN, 'No. Do you have your laptop with you?'),
    ('talk_13', CHIRO, 'Yeah. I know what to do.'),
    ('ren_always', REN, 'I am here Chiro, always with you.'),
    ('chiro_thats_me', CHIRO, "That's me."),
    ('chiro_ren', CHIRO, 'Ren.'),
    # Chiro's inner voice (P22): the words are a DRAFT awaiting approval (Voice.Thoughts); TODO(MANUAL: P22c)
    ('thought_0', THINK, "It can't be him."),
    ('thought_3', THINK, "He doesn't know. How can he not know?"),
    ('thought_5', THINK, "A few hours. I counted every day of it."),
    ('thought_7', THINK, "That's what they all asked me."),
    ('thought_11', THINK, "Not again. I'm not losing him twice."),
    ('thought_13', THINK, "Why did I bring it? I think I knew."),
]


def main():
    os.makedirs(OUT, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        for name, (voice, rate), text in LINES:
            aiff = os.path.join(tmp, name + '.aiff')
            subprocess.run(['say', '-v', voice, '-r', str(rate), '-o', aiff, text], check=True)
            subprocess.run(['afconvert', '-f', 'WAVE', '-d', 'LEI16@22050', aiff, os.path.join(OUT, name + '.wav')], check=True)
    print(len(LINES), 'lines in', os.path.normpath(OUT))


if __name__ == '__main__':
    main()
