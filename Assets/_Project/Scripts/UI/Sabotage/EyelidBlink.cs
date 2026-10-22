using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The slow-blink effect after being hit by the bat: two lids close over the view from top and bottom and open
    /// again, a couple of times over the time you are down, with soft edges. Only the victim's screen; the canvas and
    /// everyone else are untouched.
    /// </summary>
    public sealed class EyelidBlink : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private RectTransform topLid;
        [SerializeField] private RectTransform bottomLid;
        [SerializeField] private Image topImage;
        [SerializeField] private Image bottomImage;

        private float elapsed;
        private float duration;
        private float closed;
        private int blinks;

        private void Awake()
        {
            Sprite lid = SplatSprites.CreateLid();
            topImage.sprite = lid;
            bottomImage.sprite = lid;
            topImage.raycastTarget = false;
            bottomImage.raycastTarget = false;
            Hide();
        }

        private void OnEnable() => sabotage.BatSwung += HandleSwung;

        private void OnDisable() => sabotage.BatSwung -= HandleSwung;

        /// <summary>
        /// How shut the eyes are at <paramref name="elapsed"/> of <paramref name="duration"/>: 0 open, up to
        /// <paramref name="closed"/> at the darkest, easing smoothly through <paramref name="blinks"/> slow blinks.
        /// </summary>
        public static float Closure(float elapsed, float duration, float closed, int blinks)
        {
            if (elapsed <= 0f || elapsed >= duration || blinks <= 0)
                return 0f;
            return closed * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * blinks * elapsed / duration));
        }

        private void HandleSwung(BatSwingResult result)
        {
            if (!result.Applied || result.Target != sabotage.LocalPlayerId)
                return;

            SabotageConfig config = sabotage.Config;
            duration = result.TumbleSeconds;
            closed = config.BlinkClosed * Mathf.Lerp(0.6f, 1f, sabotage.Intensity);
            blinks = config.BlinkCount;
            elapsed = 0.0001f;
        }

        private void Update()
        {
            if (elapsed <= 0f)
                return;

            elapsed += Time.deltaTime;
            float closure = Closure(elapsed, duration, closed, blinks);
            if (elapsed >= duration)
            {
                elapsed = 0f;
                Hide();
                return;
            }

            // Each lid covers up to half the screen (plus its soft edge) at full closure.
            float height = ((RectTransform)transform).rect.height;
            float cover = closure * 0.5f * height;
            topLid.gameObject.SetActive(cover > 1f);
            bottomLid.gameObject.SetActive(cover > 1f);
            topLid.sizeDelta = new Vector2(0f, cover);
            bottomLid.sizeDelta = new Vector2(0f, cover);
        }

        private void Hide()
        {
            topLid.gameObject.SetActive(false);
            bottomLid.gameObject.SetActive(false);
        }
    }
}
