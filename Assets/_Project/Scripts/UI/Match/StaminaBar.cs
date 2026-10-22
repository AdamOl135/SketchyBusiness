using Scrubble.World;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>The sprint stamina bar: appears while sprinting or recovering, red while locked out, hidden when full.</summary>
    public sealed class StaminaBar : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;
        [SerializeField] private Color normal = new(0.35f, 0.85f, 0.5f);
        [SerializeField] private Color exhausted = new(0.9f, 0.3f, 0.25f);
        [SerializeField] private float fadeSpeed = 6f;

        private void Update()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            bool show = local != null && local.Motor.Stamina.InUse;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            if (local == null)
                return;

            fill.fillAmount = local.Motor.Stamina.Value;
            fill.color = local.Motor.Stamina.Exhausted ? exhausted : normal;
        }
    }
}
