using Scrubble.Core;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>A banner for the local player while their legs are cut off and they cannot move, with the seconds left.</summary>
    public sealed class LegsCutHud : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private float fadeSpeed = 6f;

        private void Update()
        {
            double until = sabotage.IsSpawned && sabotage.LocalPlayerId.IsValid ? sabotage.LegsCutUntil(sabotage.LocalPlayerId) : 0d;
            double left = until - sabotage.ServerTime;
            bool show = left > 0d;
            panel.alpha = Mathf.MoveTowards(panel.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            if (show)
                label.text = Loc.Format("LegsCutBanner", Mathf.CeilToInt((float)left));
        }
    }
}
