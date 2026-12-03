using UnityEngine;
using UnityEngine.UI;

namespace LastLogin
{
    /// ABOUT (user, 2026-12-03: "About this project ... should be added in the title page and pause
    /// menu"): the game's lettering, the story in four lines, who designed it, for which course,
    /// under whom, and where it was shown -- the user's own words -- and BACK. On the title
    /// (StartScreen: ABOUT under START) and in the pause menu (PauseMenu). With no eye tracker
    /// running, one line more under the story: the mouse pointer stands in for the eyes.
    public class AboutPage
    {
        public const string Story = "In July 1992 a sixteen-year-old boy went to his room for the night\nand was never seen again. Seven years later his sister comes home\nto the dark house to find out what happened.\nYou play her with nothing but your eyes.";
        public const string MouseLine = "No eye tracker here: the mouse pointer stands in for your eyes.";
        public static readonly string[] Designers = { "Aakash Singh", "Duwarakeswar D S", "Protyay Mukhopadhyay", "Maheedhar Sai K" };
        public const string Course = "For DES638 Human-Machine Interaction\nFirst Semester, Masters in Design\nDepartment of Design, IIT Kanpur";
        public const string Supervisor = "Supervised by Dr. Gowdham Prabhakar\nIn-Charge of HIVE Lab (Harmony, Interaction, and Versatile Exploration Lab)";
        public const string Exhibition = "As part of the HMI Horizon '26 Exhibition\nat Department of Design, IIT Kanpur on 14th November 2026";

        /// The page's text (rich text); `mouse`: the line about the mouse pointer, under the story.
        public static string Body(bool mouse) =>
            $"<i>{Story}</i>\n" +
            (mouse ? $"<size=22><color=#E8B27A>{MouseLine}</color></size>\n" : "") +
            "\n<size=22><color=#E8B27A>DESIGNED BY</color></size>\n" +
            string.Join("   ·   ", Designers) + "\n\n" +
            Course + "\n\n" + Supervisor + "\n\n" + Exhibition;

        public readonly RectTransform Page;
        internal readonly Inventory.PixelButton Back;
        readonly Text body;

        /// BACK sits where no button of the page under it is (the pause menu's lowest, EXIT, ends at
        /// -418; the title's ABOUT is re-armed anyway): a rest on it doesn't run on into one.
        public static readonly Vector2 BackAt = new Vector2(0, -470);

        /// The page under `parent`, hidden; `opaque`: on its own black (the title's logo is under it).
        public AboutPage(Inventory inv, RectTransform parent, bool opaque)
        {
            Page = new GameObject("About", typeof(RectTransform)).GetComponent<RectTransform>();
            Page.SetParent(parent, false);
            Page.gameObject.layer = 5;
            Page.anchorMin = Vector2.zero; Page.anchorMax = Vector2.one; Page.offsetMin = Page.offsetMax = Vector2.zero;
            if (opaque)
            {
                var black = Page.gameObject.AddComponent<Image>();
                black.color = Color.black; black.raycastTarget = false;
            }
            inv.TitleImage("The Last Login", Page, new Vector2(0, 410), 860f);
            body = inv.PlainLabel("About text", Page, Body(false), 27);
            body.supportRichText = true;
            body.alignment = TextAnchor.UpperCenter;
            body.lineSpacing = 1.1f;
            body.rectTransform.sizeDelta = new Vector2(1300, 700);
            body.rectTransform.anchoredPosition = new Vector2(0, -10);
            Back = new Inventory.PixelButton(Page, "BACK", BackAt) { HitArea = PauseMenu.MenuHitArea };
            Page.gameObject.SetActive(false);
        }

        public bool Showing => Page && Page.gameObject.activeSelf;

        public void Show(bool on)
        {
            if (on) { body.text = Body(!TobiiGaze.Active); Page.SetAsLastSibling(); }
            Page.gameObject.SetActive(on);
            Back.SetHot(false); Back.SetProgress(0f);
        }
    }
}
