using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Shows broken necks on every machine: the avatar leans and its head flops to one side, and the victim's own view rolls sideways
    /// (slowly lolling; the loll stops with the Screen shake accessibility setting). A crack plays when a neck breaks.
    /// </summary>
    public sealed class NeckVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private float rollSpeedDegreesPerSecond = 140f;

        private readonly HashSet<PlayerId> shown = new();
        private readonly HashSet<PlayerId> current = new();
        private readonly List<PlayerId> scratch = new();
        private float roll;

        private void OnEnable()
        {
            sabotage.NecksChanged += HandleChanged;
            HandleChanged();
        }

        private void OnDisable()
        {
            sabotage.NecksChanged -= HandleChanged;
            foreach (PlayerId player in shown)
                PlayerAvatar.Find(player)?.Animator.SetNeckBroken(false, 1, 0f, 0f);
            shown.Clear();
            current.Clear();
            roll = 0f;
            cameraController.SetNeckRoll(0f);
        }

        private static int SideOf(PlayerId player) => (player.Value & 1UL) == 0UL ? 1 : -1;

        private void HandleChanged()
        {
            current.Clear();
            if (sabotage.IsSpawned)
            {
                for (int i = 0; i < sabotage.NeckCount; i++)
                    current.Add(sabotage.GetNeck(i).Player);
            }

            foreach (PlayerId player in current)
            {
                if (!shown.Add(player) || SfxPlayer.Instance == null)
                    continue;
                PlayerAvatar avatar = PlayerAvatar.Find(player);
                if (player == sabotage.LocalPlayerId)
                    SfxPlayer.Instance.Play2D(Sfx.NeckCrack, 1f);
                else if (avatar != null)
                    SfxPlayer.Instance.PlayAt(Sfx.NeckCrack, avatar.transform.position + Vector3.up, 0.9f);
            }
        }

        private void Update()
        {
            SabotageConfig config = sabotage.Config;

            // Healed (or gone) necks stand up again.
            scratch.Clear();
            foreach (PlayerId player in shown)
            {
                if (!current.Contains(player))
                    scratch.Add(player);
            }
            foreach (PlayerId player in scratch)
            {
                PlayerAvatar.Find(player)?.Animator.SetNeckBroken(false, 1, 0f, 0f);
                shown.Remove(player);
            }

            foreach (PlayerId player in current)
            {
                PlayerAvatar avatar = PlayerAvatar.Find(player);
                if (avatar == null)
                    continue;
                avatar.Animator.SetNeckBroken(true, SideOf(player), config.NeckLeanDegrees, config.NeckHeadTiltDegrees);
                shown.Add(player);
            }

            float target = 0f;
            PlayerId local = sabotage.LocalPlayerId;
            if (local.IsValid && current.Contains(local))
            {
                float loll = PlayerSettingsStore.Current.ScreenShake ? Mathf.Sin(Time.time * 2.1f) * 4f : 0f;
                target = (config.NeckRollDegrees * sabotage.Intensity + loll) * SideOf(local);
            }
            roll = Mathf.MoveTowards(roll, target, rollSpeedDegreesPerSecond * Time.deltaTime);
            cameraController.SetNeckRoll(roll);
        }
    }
}
