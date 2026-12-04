using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The chainsaw on everyone's screen: it appears in the right hand of whoever holds one (and in the local player's first-person arms),
    /// and every chop the host announces plays the swing, the rev, and on a hit the growl and a puff of sawdust. The victim's shrinking is
    /// <see cref="ShrinkVisuals"/>.
    /// </summary>
    public sealed class ChainsawVisuals : MonoBehaviour
    {
        private static readonly Color Sawdust = new(0.93f, 0.8f, 0.5f);
        private static readonly Color Sparks = new(1f, 0.78f, 0.2f);

        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private FirstPersonArms firstPersonArms;
        [Tooltip("Inactive chainsaw model; cloned into the holders' hands and the first-person arms.")]
        [SerializeField] private GameObject chainsawTemplate;
        [SerializeField] private Vector3 handPosition = new(0.03f, -0.2f, 0.06f);
        [SerializeField] private Vector3 handEuler = new(15f, 0f, 8f);
        [SerializeField] private Vector3 firstPersonPosition = new(0f, 0.18f, 0.05f);
        [SerializeField] private Vector3 firstPersonEuler = new(10f, 0f, 0f);

        private readonly Dictionary<PlayerId, GameObject> held = new();
        private readonly List<PlayerId> scratch = new();
        private GameObject firstPersonSaw;

        private void OnEnable() => sabotage.ChainsawUsed += HandleUsed;

        private void OnDisable()
        {
            sabotage.ChainsawUsed -= HandleUsed;
            foreach (GameObject saw in held.Values)
            {
                if (saw != null)
                    Destroy(saw);
            }
            held.Clear();
            if (firstPersonSaw != null)
                Destroy(firstPersonSaw);
            firstPersonSaw = null;
        }

        private void Update()
        {
            bool localHolds = false;
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                PlayerId id = avatar.PlayerId;
                if (!id.IsValid)
                    continue;

                bool has = sabotage.IsSpawned && sabotage.HasChainsaw(id);
                bool shown = held.TryGetValue(id, out GameObject saw) && saw != null;
                if (has && !shown)
                    held[id] = Hold(avatar);
                else if (!has && shown)
                {
                    Destroy(saw);
                    held.Remove(id);
                    avatar.RefreshBodyHidden();
                }
                localHolds |= has && avatar == PlayerAvatar.Local;
            }

            // Forget holders whose avatar is gone.
            scratch.Clear();
            foreach (PlayerId id in held.Keys)
            {
                if (PlayerAvatar.Find(id) == null)
                    scratch.Add(id);
            }
            foreach (PlayerId id in scratch)
            {
                if (held[id] != null)
                    Destroy(held[id]);
                held.Remove(id);
            }

            UpdateFirstPersonSaw(localHolds);
        }

        private GameObject Hold(PlayerAvatar holder)
        {
            GameObject saw = Instantiate(chainsawTemplate, holder.Rig.RightArm, false);
            saw.transform.localPosition = handPosition;
            saw.transform.localRotation = Quaternion.Euler(handEuler);
            SetLayers(saw.transform, holder.gameObject.layer);
            saw.SetActive(true);
            holder.RefreshBodyHidden();
            return saw;
        }

        private void UpdateFirstPersonSaw(bool localHolds)
        {
            if (localHolds && firstPersonSaw == null && firstPersonArms != null)
            {
                firstPersonSaw = Instantiate(chainsawTemplate, firstPersonArms.RightArm, false);
                firstPersonSaw.transform.localPosition = firstPersonPosition;
                firstPersonSaw.transform.localRotation = Quaternion.Euler(firstPersonEuler);
            }
            else if (!localHolds && firstPersonSaw != null)
            {
                Destroy(firstPersonSaw);
                firstPersonSaw = null;
            }

            if (firstPersonSaw != null)
            {
                bool show = cameraController.IsFirstPerson;
                if (firstPersonSaw.activeSelf != show)
                    firstPersonSaw.SetActive(show);
            }
        }

        private void HandleUsed(ChainsawResult result)
        {
            PlayerAvatar chopper = PlayerAvatar.Find(result.Chopper);
            if (chopper != null)
            {
                // Our own chop already swung the moment we clicked.
                if (chopper != PlayerAvatar.Local)
                    chopper.Animator.PlaySwing();
                Play(Sfx.ChainsawRev, chopper.transform.position + Vector3.up, 0.85f);
            }

            if (!result.Applied)
                return;

            Play(Sfx.ChainsawCut, result.Point, 1f);
            if (BurstEffects.Instance != null)
            {
                PlayerAvatar victim = PlayerAvatar.Find(result.Target);
                Vector3 cutPoint = victim != null ? victim.transform.position + Vector3.up * 0.15f : result.Point;
                BurstEffects.Instance.Spawn(cutPoint, Vector3.up, Sawdust, 30, 1.2f);
                BurstEffects.Instance.Spawn(cutPoint, Vector3.up, Sparks, 18, 1.6f);
            }
            if (result.OutOfFuel)
                Play(Sfx.BatBreak, result.Point, 0.6f); // The engine gives out.
        }

        private static void SetLayers(Transform target, int layer)
        {
            target.gameObject.layer = layer;
            foreach (Transform child in target)
                SetLayers(child, layer);
        }

        private static void Play(Sfx sfx, Vector3 position, float volume)
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.PlayAt(sfx, position, volume);
        }
    }
}
