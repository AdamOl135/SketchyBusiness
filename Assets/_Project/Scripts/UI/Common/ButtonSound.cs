using Scrubble.World;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Plays the interface click when this button is pressed.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(Play);

        private static void Play()
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.UiClick, 0.8f);
        }
    }
}
