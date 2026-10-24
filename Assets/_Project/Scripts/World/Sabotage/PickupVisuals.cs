using System.Collections.Generic;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Shows the replicated pickup slots as props on the floor, gently bobbing and turning.</summary>
    public sealed class PickupVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [Tooltip("Inactive prop templates, one per variant (crate, cabbage, big tomato...).")]
        [SerializeField] private GameObject[] variantTemplates;
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float bobSpeed = 2.2f;
        [SerializeField] private float turnDegreesPerSecond = 40f;

        private readonly List<GameObject> views = new();
        private readonly List<int> viewVariants = new();

        private void OnEnable()
        {
            sabotage.PickupsChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            sabotage.PickupsChanged -= Refresh;
        }

        private void Refresh()
        {
            int count = sabotage.IsSpawned ? sabotage.PickupCount : 0;
            for (int slot = 0; slot < Mathf.Max(count, views.Count); slot++)
            {
                if (slot >= count)
                {
                    if (views[slot] != null)
                        views[slot].SetActive(false);
                    continue;
                }

                PickupState pickup = sabotage.GetPickup(slot);
                GameObject view = ViewFor(slot, pickup.Variant % Mathf.Max(1, variantTemplates.Length));
                view.SetActive(pickup.Available);
                view.transform.position = pickup.Position;
            }
        }

        private GameObject ViewFor(int slot, int variant)
        {
            while (views.Count <= slot)
            {
                views.Add(null);
                viewVariants.Add(-1);
            }

            if (views[slot] != null && viewVariants[slot] == variant)
                return views[slot];

            if (views[slot] != null)
                Destroy(views[slot]);
            views[slot] = Instantiate(variantTemplates[variant], transform);
            views[slot].transform.rotation = Quaternion.Euler(0f, slot * 73f, 0f);
            viewVariants[slot] = variant;
            return views[slot];
        }

        private void Update()
        {
            for (int slot = 0; slot < views.Count; slot++)
            {
                GameObject view = views[slot];
                if (view == null || !view.activeSelf || slot >= sabotage.PickupCount)
                    continue;

                PickupState state = sabotage.GetPickup(slot);
                Vector3 basePosition = state.Position;
                // About to vanish: blink.
                double left = state.ExpiresAt > 0d ? state.ExpiresAt - sabotage.ServerTime : double.MaxValue;
                bool blinkOff = left < sabotage.Config.PickupWarnSeconds && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
                view.transform.localScale = blinkOff ? Vector3.zero : Vector3.one;
                view.transform.position = basePosition + Vector3.up * (bobHeight * (1f + Mathf.Sin(Time.time * bobSpeed + slot)));
                view.transform.Rotate(0f, turnDegreesPerSecond * Time.deltaTime, 0f, Space.World);
            }
        }
    }
}
