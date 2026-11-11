using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Shows chainsaw victims shrunk on every machine: the avatar eases down to half size (and back up when the time is over), the
    /// victim's own camera sinks with them and they walk slower. Everyone applies the same replicated list to their own copy of the avatar
    /// (the avatar's scale is not synchronised), so the size always matches. A little "pip" plays when someone shrinks or grows back.
    /// </summary>
    public sealed class ShrinkVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CameraModeController cameraController;
        [Tooltip("How fast the size changes, in scale units per second.")]
        [SerializeField] private float sizeSpeed = 2.4f;

        private readonly HashSet<PlayerId> current = new();
        private readonly HashSet<PlayerId> shown = new();

        private void OnEnable()
        {
            sabotage.ShrinksChanged += HandleChanged;
            HandleChanged();
        }

        private void OnDisable()
        {
            sabotage.ShrinksChanged -= HandleChanged;
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                avatar.transform.localScale = Vector3.one;
                if (avatar.IsOwner)
                    avatar.Motor.SpeedFactor = 1f;
            }
            current.Clear();
            shown.Clear();
            cameraController.HeightScale = 1f;
        }

        private void HandleChanged()
        {
            current.Clear();
            if (sabotage.IsSpawned)
            {
                for (int i = 0; i < sabotage.ShrinkCount; i++)
                    current.Add(sabotage.GetShrink(i).Player);
            }

            foreach (PlayerId player in current)
            {
                if (shown.Add(player))
                    Pip(player);
            }
            shown.RemoveWhere(player =>
            {
                if (current.Contains(player))
                    return false;
                Pip(player);
                return true;
            });
        }

        private void Pip(PlayerId player)
        {
            if (SfxPlayer.Instance == null)
                return;
            PlayerAvatar avatar = PlayerAvatar.Find(player);
            if (player == sabotage.LocalPlayerId)
                SfxPlayer.Instance.Play2D(Sfx.ShrinkPop, 1f);
            else if (avatar != null)
                SfxPlayer.Instance.PlayAt(Sfx.ShrinkPop, avatar.transform.position + Vector3.up * 0.5f, 0.9f);
        }

        private void Update()
        {
            SabotageConfig config = sabotage.Config;
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                PlayerId id = avatar.PlayerId;
                if (!id.IsValid)
                    continue;

                bool small = current.Contains(id);
                float size = Mathf.MoveTowards(avatar.transform.localScale.y, small ? config.ShrinkScale : 1f, sizeSpeed * Time.deltaTime);
                avatar.transform.localScale = Vector3.one * size;
                if (avatar.IsOwner)
                    avatar.Motor.SpeedFactor = small ? config.ShrinkSpeedFactor : 1f;
                if (avatar == PlayerAvatar.Local)
                    cameraController.HeightScale = size;
            }
        }
    }
}
