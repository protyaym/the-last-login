using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace LastLogin
{
    /// An empty place in the chapter for a cutscene (instructions P26a): GuidedTour plays it at its
    /// trigger point and waits until it's over. Chapter 1's is "after_copy": Ren's files have gone to her
    /// laptop and he has typed to her from it -- then this, then she sits back.
    ///
    /// TODO(MANUAL: P26b): the cutscene itself (concept, storyboard, content) is the team's to make. To
    /// fill the slot, give `director` a PlayableDirector with a Timeline (the tour waits for it to
    /// finish), and/or hang things off `onStart` / `onEnd`. Empty, it plays nothing in a player build;
    /// in the editor and dev builds a labelled card stands in for it for a moment, so the place shows.
    public class CutsceneSlot : MonoBehaviour
    {
        public string id = "after_copy";
        [Tooltip("TODO(MANUAL: P26b): the cutscene's Timeline; empty = the placeholder")]
        public PlayableDirector director;
        public UnityEvent onStart, onEnd;
        [Tooltip("How long the placeholder card stands in (editor and dev builds only)")]
        public float placeholderSeconds = 2.5f;

        /// Every slot's start and end, by id (other systems can hang off these).
        public static event System.Action<string> Started, Ended;

        public bool Playing { get; private set; }
        /// Times it has played this session (tests).
        public int Plays { get; private set; }
        public bool Filled => director && director.playableAsset;

        float cardUntil;

        public IEnumerator Play()
        {
            Plays++;
            Playing = true;
            Started?.Invoke(id);
            onStart?.Invoke();
            if (Filled)
            {
                director.time = 0;
                director.Play();
                yield return null;
                while (director && director.state == PlayState.Playing) yield return null;
            }
            else if (DevPause.Allowed)
            {
                Debug.Log($"[Cutscene] '{id}': the slot is empty (TODO(MANUAL: P26b))");
                cardUntil = Time.time + placeholderSeconds;
                while (Time.time < cardUntil) yield return null;
            }
            onEnd?.Invoke();
            Ended?.Invoke(id);
            Playing = false;
        }

        void OnGUI()
        {
            if (Time.time >= cardUntil || PauseMenu.IsOpen) return;
            GUI.depth = 4;
            float k = Screen.height / 1080f;
            var r = new Rect(Screen.width / 2f - 420f * k, Screen.height * 0.42f, 840f * k, 110f * k);
            var was = GUI.color;
            GUI.color = new Color(0.03f, 0.02f, 0.04f, 0.85f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(28 * k), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GuiText.Shadowed(r, $"CUTSCENE SLOT \"{id}\"\nempty: to be made (P26b)", st, new Color(0.95f, 0.85f, 0.6f), new Color(0, 0, 0, 0.8f));
        }
    }
}
