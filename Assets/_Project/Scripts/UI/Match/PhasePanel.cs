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

        protected abstract bool ShowsIn(MatchPhase phase);

        protected void Refresh()
        {
            bool visible = state.IsActive && ShowsIn(state.Phase);
            if (root.activeSelf != visible)
                root.SetActive(visible);
            if (visible)
                Redraw();
        }

        /// <summary>Update contents; only called while visible.</summary>
        protected abstract void Redraw();
    }
}
