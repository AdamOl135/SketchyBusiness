using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// The physical questions the host's <see cref="SabotageController"/> needs answered (where avatars are, what a
    /// flight segment hits, where a pickup may appear). Implemented by the 3D theater, so this assembly stays free of
    /// avatar and level code.
    /// </summary>
    public abstract class SabotageWorldBehaviour : MonoBehaviour
    {
        public abstract bool TryGetPlayerPosition(PlayerId player, out Vector3 position);

        /// <summary>Sweeps a sphere from <paramref name="from"/> to <paramref name="to"/>, ignoring the thrower's own avatar.</summary>
        public abstract bool Cast(Vector3 from, Vector3 to, float radius, PlayerId ignore, out SabotageCastHit hit);

        /// <summary>The floor point straight below <paramref name="point"/> (where a stink cloud or a dropped bat sits).</summary>
        public abstract Vector3 GroundAt(Vector3 point);

        /// <summary>The host's speed check ignores <paramref name="player"/> for a while (carried and thrown players move faster than anyone can walk).</summary>
        public abstract void GrantSpeedGrace(PlayerId player, float seconds);

        /// <summary>A random free spot for a pickup, at least <paramref name="spacing"/> from every point in <paramref name="avoid"/>.</summary>
        public abstract bool TryPickPickupSpot(System.Random random, IReadOnlyList<Vector3> avoid, float spacing, out Vector3 spot);
    }
}
