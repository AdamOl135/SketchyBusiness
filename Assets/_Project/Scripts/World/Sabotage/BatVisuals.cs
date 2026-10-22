using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The bat on everyone's screen: it appears in the holder's right hand (and in the local player's first-person
    /// arms), and every bat swing the host announces plays its swing animation, sound and, for the victim, the fall.
    /// The victim's own machine also applies the knockback and the loss of control, since each player moves their own
    /// avatar.
    /// </summary>
    public sealed class BatVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private FirstPersonArms firstPersonArms;
        [Tooltip("Inactive bat model; cloned into the holder's hand and the first-person arms.")]
        [SerializeField] private GameObject batTemplate;
        [SerializeField] private Vector3 handPosition = new(0.03f, -0.2f, 0.06f);
        [SerializeField] private Vector3 handEuler = new(15f, 0f, 8f);
        [SerializeField] private Vector3 firstPersonPosition = new(0f, 0.18f, 0.05f);
        [SerializeField] private Vector3 firstPersonEuler = new(10f, 0f, 0f);

        private GameObject heldBat;
        private PlayerAvatar heldBy;
        private GameObject firstPersonBat;

        private void OnEnable()
        {
            sabotage.BatSwung += HandleSwung;
        }

        private void OnDisable()
        {
            sabotage.BatSwung -= HandleSwung;
            DestroyHeld();
        }

        private void Update()
        {
            PlayerAvatar holder = sabotage.IsSpawned && sabotage.BatHolder.IsValid ? PlayerAvatar.Find(sabotage.BatHolder) : null;
            if (holder != heldBy || (holder != null && heldBat == null))
                Rebind(holder);

            bool localFirstPerson = holder != null && holder == PlayerAvatar.Local && cameraController.IsFirstPerson;
            if (firstPersonBat != null && firstPersonBat.activeSelf != localFirstPerson)
                firstPersonBat.SetActive(localFirstPerson);
        }

        private void Rebind(PlayerAvatar holder)
        {
            DestroyHeld();
            heldBy = holder;
            if (holder == null)
                return;

            heldBat = Instantiate(batTemplate, holder.Rig.RightArm, false);
            heldBat.transform.localPosition = handPosition;
            heldBat.transform.localRotation = Quaternion.Euler(handEuler);
            heldBat.layer = holder.gameObject.layer;
            SetLayers(heldBat.transform, holder.gameObject.layer);
            heldBat.SetActive(true);
            holder.RefreshBodyHidden();

            if (holder == PlayerAvatar.Local && firstPersonArms != null)
            {
                firstPersonBat = Instantiate(batTemplate, firstPersonArms.RightArm, false);
                firstPersonBat.transform.localPosition = firstPersonPosition;
                firstPersonBat.transform.localRotation = Quaternion.Euler(firstPersonEuler);
                firstPersonBat.SetActive(false);
            }
        }

        private void DestroyHeld()
        {
            if (heldBat != null)
                Destroy(heldBat);
            if (firstPersonBat != null)
                Destroy(firstPersonBat);
            heldBat = null;
            firstPersonBat = null;
            heldBy = null;
        }

        private void HandleSwung(BatSwingResult result)
        {
            PlayerAvatar swinger = PlayerAvatar.Find(result.Swinger);
            if (swinger != null)
            {
                // Our own swing already played the moment we clicked.
                if (swinger != PlayerAvatar.Local)
                    swinger.Animator.PlaySwing();
                Play(Sfx.BatSwing, swinger.transform.position + Vector3.up, 0.8f);
            }

            if (!result.Applied)
                return;

            Play(Sfx.BatHit, result.Point, 1f);
            if (result.Broke)
                Play(Sfx.BatBreak, result.Point, 1f);

            PlayerAvatar victim = PlayerAvatar.Find(result.Target);
            if (victim == null)
                return;

            victim.Animator.PlayTumble(result.Direction, result.TumbleSeconds);
            if (victim.IsOwner)
                victim.Motor.StartTumble(result.Direction, result.KnockbackMeters, result.KnockbackSeconds, result.TumbleSeconds);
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
