using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Takes this element's colour (and, for text, the font) from the <see cref="UiTheme"/>. Text colours set by code
    /// at runtime (status colours, chat names) win: text only gets the theme colour when <see cref="applyColor"/> is on.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public sealed class Themed : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private ThemeColor role;
        [SerializeField] private bool applyColor = true;

        private Graphic graphic;

        public void Configure(UiTheme uiTheme, ThemeColor colorRole, bool setColor)
        {
            theme = uiTheme;
            role = colorRole;
            applyColor = setColor;
            Apply();
        }

        private void OnEnable()
        {
            if (theme != null)
                theme.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (theme != null)
                theme.Changed -= Apply;
        }

        private void Apply()
        {
            if (theme == null)
                return;

            graphic ??= GetComponent<Graphic>();
            if (applyColor)
                graphic.color = theme.Get(role);
            if (graphic is TMP_Text text && theme.Font != null && text.font != theme.Font)
                text.font = theme.Font;
        }
    }
}
