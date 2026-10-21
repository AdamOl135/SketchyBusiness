using Scrubble.Core;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// A static label that shows a string table entry and follows language changes. Runs early, so code that fills in
    /// dynamic text (button labels that change with state) still has the last word.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;
        [SerializeField] private TMP_Text text;

        public void Configure(string tableKey, TMP_Text target)
        {
            key = tableKey;
            text = target;
        }

        private void Awake()
        {
            Refresh();
            Loc.LanguageChanged += Refresh;
        }

        private void OnDestroy() => Loc.LanguageChanged -= Refresh;

        private void Refresh()
        {
            if (text != null && !string.IsNullOrEmpty(key))
                text.text = Loc.Get(key);
        }
    }
}
