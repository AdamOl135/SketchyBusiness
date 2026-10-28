using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>Base for overlays that show during certain match phases and refresh when state changes.</summary>
    public abstract class PhasePanel : MonoBehaviour
    {
        [SerializeField] protected MatchNetworkState state;
        [SerializeField] protected GameObject root;

        protected virtual void OnEnable()
        {
            state.Changed += Refresh;
            Refresh();
        }

        protected virtual void OnDisable()
        {
            state.Changed -= Refresh;
        }

        /// <summary>The panel is about to hide because its phase ended.</summary>
        protected virtual void OnHiding() { }

        /// <summary>The panel just appeared because its phase began (before the first <see cref="Redraw"/>).</summary>
        protected virtual void OnShown() { }

        protected abstract bool ShowsIn(MatchPhase phase);

        protected void Refresh()
        {
            bool visible = state.IsActive && ShowsIn(state.Phase);
            if (root.activeSelf != visible)
            {
                if (!visible)
                    OnHiding();
                root.SetActive(visible);
                if (visible)
                    OnShown();
            }
            if (visible)
                Redraw();
        }

        /// <summary>Update contents; only called while visible.</summary>
        protected abstract void Redraw();
    }
}
