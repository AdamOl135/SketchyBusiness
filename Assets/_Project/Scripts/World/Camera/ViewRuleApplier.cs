using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Feeds the host's first/third person rule (a replicated lobby setting) to the local camera.</summary>
    public sealed class ViewRuleApplier : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private CameraModeController cameraController;

        private void OnEnable()
        {
            state.Changed += Apply;
            Apply();
        }

        private void OnDisable() => state.Changed -= Apply;

        private void Apply()
        {
            if (state.IsActive)
                cameraController.SetViewRule(state.Settings.View);
        }
    }
}
