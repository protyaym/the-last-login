using UnityEngine;

namespace LastLogin
{
    /// Chiro's laptop's screen (its LCD in the lid): the same live text as Ren's CRT (Terminal),
    /// tinted a cool LCD white. Dark until the end of Chapter 1: with Ren's files copied onto it
    /// it wakes, shows his folder, and Ren types to her from inside it.
    public class LaptopScreen : Terminal
    {
        protected override string ScreenMaterial => "lcd_off";
        protected override Color? ScreenTint => new Color(0.72f, 0.82f, 1f);
        // only its own light: no torch or lamp on the glass (lit, it washed out tan), and kept crisp
        // under the brush filter (painted, the letters smeared) -- like the CRT, a Legible screen
        // (and no painted gloss: a round glint sat on the glass)
        protected override void Dress(Material m) { m.SetColor("_BaseColor", Color.black); m.SetFloat("_Crisp", 1f); m.SetFloat("_Sheen", 0f); }
        protected override void Dress(MaterialPropertyBlock b) { b.SetColor("_BaseColor", Color.black); b.SetFloat("_Crisp", 1f); b.SetFloat("_Sheen", 0f); }

        /// The copy is on her laptop: the screen lights on his folder.
        public void Wake()
        {
            if (glow) glow.enabled = true;
            Sfx.Burst("hdd_access", 1.8f, transform.position, 0.55f);   // its disk reads his folder
            Clear();
            Line("C:\\>DIR REN");
            Line("");
            Line(" REN        <DIR>");
            Line(" 1 DIR, 14 FILES");
            Line("");
        }

        /// The middle of its screen (the lid's frame: its hinge, the screen along +z, facing -y).
        public Vector3 Middle => transform.TransformPoint(new Vector3(0f, -0.002f, 0.11f));
    }
}
