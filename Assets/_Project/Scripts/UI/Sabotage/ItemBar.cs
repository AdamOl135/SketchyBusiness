using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The saboteur's six item slots (tomato, poop, shake bomb, bat, needle, serum) with what is left of each. The item in hand is
    /// highlighted; empty slots are dimmed. For the bat the number is the hits it has left.
    /// </summary>
    public sealed class ItemBar : MonoBehaviour
    {
        [System.Serializable]
        private struct Slot
        {
            public Image Background;
            public TMP_Text Name;
            public TMP_Text Count;
        }

        [SerializeField] private SabotageController sabotage;
        [SerializeField] private ItemSelection selection;
        [SerializeField] private Slot[] slots = new Slot[ItemSelection.ItemCount];
        [SerializeField] private Color normal = new(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color selected = new(0.35f, 0.8f, 0.45f, 0.7f);
        [SerializeField] private Color empty = new(1f, 1f, 1f, 0.45f);

        private static readonly string[] NameKeys = { "ItemTomato", "ItemPoop", "ItemShake", "ItemBat", "ItemNeedle", "ItemSerum" };

        private void Start()
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].Name.text = (i + 1) + "  " + Scrubble.Core.Loc.Get(NameKeys[i]);
        }

        private void Update()
        {
            SabotageAmmo ammo = sabotage.LocalAmmo;
            for (int i = 0; i < slots.Length; i++)
            {
                var item = (SabotageItem)i;
                int count = ItemSelection.CountOf(ammo, item);
                bool isSelected = selection.Selected == item;
                slots[i].Background.color = isSelected ? selected : normal;
                slots[i].Count.text = count.ToString();
                Color text = count > 0 || isSelected ? Color.white : empty;
                slots[i].Name.color = text;
                slots[i].Count.color = text;
            }
        }
    }
}
