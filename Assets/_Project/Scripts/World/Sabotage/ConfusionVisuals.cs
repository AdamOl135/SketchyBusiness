using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Applies reversed controls on every machine: the local player's inputs are scrambled (<see cref="InputScramble"/>) and every confused
    /// avatar staggers about, so everyone sees who has had the potion.
    /// </summary>
    public sealed class ConfusionVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;

        private readonly HashSet<PlayerId> shown = new();
        private readonly HashSet<PlayerId> current = new();
        private readonly List<PlayerId> scratch = new();

        private void OnEnable()
        {
            sabotage.ConfusionsChanged += HandleChanged;
            HandleChanged();
        }

        private void OnDisable()
        {
            sabotage.ConfusionsChanged -= HandleChanged;
            foreach (PlayerId player in shown)
                PlayerAvatar.Find(player)?.Animator.SetConfused(false);
            shown.Clear();
            current.Clear();
            InputScramble.Active = false;
        }

        private void HandleChanged()
        {
            current.Clear();
            if (!sabotage.IsSpawned)
                return;
            for (int i = 0; i < sabotage.ConfusionCount; i++)
                current.Add(sabotage.GetConfusion(i).Player);
        }

        private void Update()
        {
            InputScramble.Active = sabotage.LocalPlayerId.IsValid && current.Contains(sabotage.LocalPlayerId);

            scratch.Clear();
            foreach (PlayerId player in shown)
            {
                if (!current.Contains(player))
                    scratch.Add(player);
            }
            foreach (PlayerId player in scratch)
            {
                PlayerAvatar.Find(player)?.Animator.SetConfused(false);
                shown.Remove(player);
            }

            foreach (PlayerId player in current)
            {
                PlayerAvatar avatar = PlayerAvatar.Find(player);
                if (avatar == null)
                    continue;
                avatar.Animator.SetConfused(true);
                shown.Add(player);
            }
        }
    }
}
