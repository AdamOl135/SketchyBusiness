using Scrubble.Core;
using Scrubble.Gameplay;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The saboteur's single item slot: what is in hand and how many of it are left (for the bat, the hits it has left), or "Empty
    /// hands". Items come only from pickups, one kind at a time.
    /// </summary>
    public sealed class ItemBar : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private ItemSelection selection;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text itemName;
        [SerializeField] private TMP_Text count;
        [SerializeField] private Color filled = new(0.35f, 0.8f, 0.45f, 0.7f);
        [SerializeField] private Color empty = new(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color emptyText = new(1f, 1f, 1f, 0.55f);

        private static readonly string[] NameKeys = { "ItemTomato", "ItemPoop", "ItemShake", "ItemBat", "ItemNeedle", "ItemSerum", "ItemNeckBomb", "ItemPotion", "ItemChainsaw" };

        private void Update()
        {
            if (selection.IsEmpty)
            {
                background.color = empty;
                itemName.text = Loc.Get("ItemEmpty");
                itemName.color = emptyText;
                count.text = string.Empty;
                return;
            }

            background.color = filled;
            itemName.text = Loc.Get(NameKeys[(int)selection.Selected]);
            itemName.color = Color.white;
            count.text = ItemSelection.CountOf(sabotage.LocalAmmo, selection.Selected).ToString();
            count.color = Color.white;
        }
    }
}
