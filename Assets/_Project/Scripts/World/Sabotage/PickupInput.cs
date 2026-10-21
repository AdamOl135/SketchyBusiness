using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>
    /// Local pickups: finds the nearest available pickup within reach of our avatar (never for the drawer at work)
    /// and asks the host for it when Pick up (E / X) is pressed. Plays a blip when our carried count goes up.
    /// </summary>
    public sealed class PickupInput : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private InputActionReference pickUpAction;

        private int lastCarried;

        /// <summary>Slot of the pickup in reach, or -1.</summary>
        public int NearestSlot { get; private set; } = -1;

        /// <summary>A pickup is in reach but we can't carry more.</summary>
        public bool HandsFull { get; private set; }

        private void OnEnable()
        {
            pickUpAction.action.Enable();
            sabotage.LocalAmmoChanged += HandleAmmoChanged;
        }

        private void OnDisable()
        {
            sabotage.LocalAmmoChanged -= HandleAmmoChanged;
        }

        private void Update()
        {
            NearestSlot = FindNearest();
            HandsFull = NearestSlot >= 0 && sabotage.LocalAmmo.Carried >= sabotage.Config.Rules.MaxCarried;

            if (NearestSlot >= 0 && !HandsFull && !TextInputFocus.IsTyping && pickUpAction.action.WasPressedThisFrame())
                sabotage.RequestPickUp(NearestSlot);
        }

        private int FindNearest()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            if (local == null || !sabotage.IsSpawned || !sabotage.Enabled)
                return -1;
            if (state.Phase == MatchPhase.Drawing && state.Drawer == sabotage.LocalPlayerId)
                return -1;

            float reach = sabotage.Config.PickupRadius;
            float best = reach * reach;
            int nearest = -1;
            Vector3 position = local.transform.position;
            for (int slot = 0; slot < sabotage.PickupCount; slot++)
            {
                PickupState pickup = sabotage.GetPickup(slot);
                if (!pickup.Available)
                    continue;

                Vector3 offset = pickup.Position - position;
                offset.y = 0f;
                if (offset.sqrMagnitude <= best)
                {
                    best = offset.sqrMagnitude;
                    nearest = slot;
                }
            }
            return nearest;
        }

        private void HandleAmmoChanged()
        {
            int carried = sabotage.LocalAmmo.Carried;
            if (carried > lastCarried && SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.PickUp, 0.8f);
            lastCarried = carried;
        }
    }
}
