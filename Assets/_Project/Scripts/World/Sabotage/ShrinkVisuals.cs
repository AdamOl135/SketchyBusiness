using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Shows chainsaw victims on every machine: the avatar eases down to half size (and back up when the time is over), loses its
    /// feet onto the floor with the egg body dropped down and movement locked for the leg-cut window, and walks slower once the
    /// legs regrow until the shrink ends. Everyone applies the same replicated list to their own copy of the avatar.
    /// </summary>
    public sealed class ShrinkVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CameraModeController cameraController;
        [Tooltip("How fast the size changes, in scale units per second.")]
        [SerializeField] private float sizeSpeed = 2.4f;

        private readonly Dictionary<PlayerId, ShrinkState> current = new();
        private readonly HashSet<PlayerId> shownShrunk = new();
        private readonly HashSet<PlayerId> shownLegless = new();
        private readonly Dictionary<PlayerId, List<GameObject>> severedFeet = new();
        private readonly List<PlayerId> scratch = new();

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
                RestoreFeet(avatar);
                avatar.Animator.SetLegsCut(false, 0f);
                if (avatar.IsOwner)
                {
                    avatar.Motor.SpeedFactor = 1f;
                    avatar.Motor.Rooted = false;
                }
            }
            ClearAllSeveredFeet();
            current.Clear();
            shownShrunk.Clear();
            shownLegless.Clear();
            cameraController.HeightScale = 1f;
        }

        private void HandleChanged()
        {
            current.Clear();
            if (sabotage.IsSpawned)
            {
                for (int i = 0; i < sabotage.ShrinkCount; i++)
                {
                    ShrinkState entry = sabotage.GetShrink(i);
                    current[entry.Player] = entry;
                }
            }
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
            double now = sabotage.ServerTime;

            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                PlayerId id = avatar.PlayerId;
                if (!id.IsValid)
                    continue;

                bool hasEntry = current.TryGetValue(id, out ShrinkState entry);
                bool small = hasEntry && entry.EndTime > now;
                bool legless = hasEntry && entry.LegsCutEndTime > now;

                if (small && shownShrunk.Add(id))
                    Pip(id);
                else if (!small && shownShrunk.Remove(id))
                    Pip(id);

                if (legless && shownLegless.Add(id))
                    DetachFeet(id, avatar);
                else if (!legless && shownLegless.Remove(id))
                {
                    ClearSeveredFeet(id);
                    RestoreFeet(avatar);
                    Pip(id);
                }

                float size = Mathf.MoveTowards(avatar.transform.localScale.y, small ? config.ShrinkScale : 1f, sizeSpeed * Time.deltaTime);
                avatar.transform.localScale = Vector3.one * size;
                avatar.Animator.SetLegsCut(legless, config.LegsCutBodyDrop);

                if (avatar.IsOwner)
                {
                    avatar.Motor.SpeedFactor = small ? config.ShrinkSpeedFactor : 1f;
                    avatar.Motor.Rooted = legless;
                }
                if (avatar == PlayerAvatar.Local)
                    cameraController.HeightScale = size;
            }

            // Clean up severed props if a victim despawned or left.
            if (severedFeet.Count > 0)
            {
                scratch.Clear();
                foreach (PlayerId id in severedFeet.Keys)
                {
                    if (!current.TryGetValue(id, out ShrinkState entry) || entry.LegsCutEndTime <= now || PlayerAvatar.Find(id) == null)
                        scratch.Add(id);
                }
                foreach (PlayerId id in scratch)
                {
                    ClearSeveredFeet(id);
                    shownLegless.Remove(id);
                }
            }
        }

        private void DetachFeet(PlayerId id, PlayerAvatar avatar)
        {
            ClearSeveredFeet(id);
            AvatarRig rig = avatar.Rig;
            if (rig == null)
                return;

            var props = new List<GameObject>(2);
            float floorY = FindFloorY(avatar);
            if (rig.LeftFoot != null)
            {
                props.Add(SeveredFootProp.Spawn(rig.LeftFoot, -avatar.transform.right + avatar.transform.forward * 0.25f, floorY));
                rig.LeftFoot.gameObject.SetActive(false);
            }
            if (rig.RightFoot != null)
            {
                props.Add(SeveredFootProp.Spawn(rig.RightFoot, avatar.transform.right + avatar.transform.forward * 0.25f, floorY));
                rig.RightFoot.gameObject.SetActive(false);
            }
            severedFeet[id] = props;
        }

        private static float FindFloorY(PlayerAvatar avatar)
        {
            Vector3 origin = avatar.transform.position + Vector3.up * 0.5f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            bool found = false;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || hit.collider.GetComponentInParent<PlayerAvatar>() != null)
                    continue;
                if (hit.point.y > best)
                {
                    best = hit.point.y;
                    found = true;
                }
            }
            return found ? best : avatar.transform.position.y;
        }

        private static void RestoreFeet(PlayerAvatar avatar)
        {
            AvatarRig rig = avatar.Rig;
            if (rig == null)
                return;
            bool changed = false;
            if (rig.LeftFoot != null && !rig.LeftFoot.gameObject.activeSelf)
            {
                rig.LeftFoot.gameObject.SetActive(true);
                changed = true;
            }
            if (rig.RightFoot != null && !rig.RightFoot.gameObject.activeSelf)
            {
                rig.RightFoot.gameObject.SetActive(true);
                changed = true;
            }
            if (changed)
                avatar.RefreshBodyHidden();
        }

        private void ClearSeveredFeet(PlayerId id)
        {
            if (!severedFeet.TryGetValue(id, out List<GameObject> props))
                return;
            foreach (GameObject prop in props)
            {
                if (prop != null)
                    Destroy(prop);
            }
            severedFeet.Remove(id);
        }

        private void ClearAllSeveredFeet()
        {
            foreach (List<GameObject> props in severedFeet.Values)
            {
                foreach (GameObject prop in props)
                {
                    if (prop != null)
                        Destroy(prop);
                }
            }
            severedFeet.Clear();
        }
    }
}
