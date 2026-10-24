using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>Emotes: the networked controller (on the match object), the world side (animation and icon bubble) and the hold-to-open wheel.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string EmoteSpriteMaterialPath = MaterialFolder + "/EmoteSprite.mat";
        private const float EmoteWheelSlotRadius = 150f;
        private const float EmoteWheelSlotSize = 84f;

        private static void CreateEmotes(GameObject match, Transform hud)
        {
            Sprite[] icons = EmoteIcons.BuildAll();
            var controller = match.AddComponent<EmoteController>();

            // World side: every avatar plays the animation and shows the bubble.
            var director = new GameObject("Emotes").AddComponent<EmoteDirector>();
            var bubbleMaterial = AssetDatabase.LoadAssetAtPath<Material>(EmoteSpriteMaterialPath);
            if (bubbleMaterial == null)
            {
                bubbleMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(bubbleMaterial, EmoteSpriteMaterialPath);
            }
            Wire(director, ("controller", controller), ("spriteMaterial", bubbleMaterial),
                ("avatarConfig", AssetDatabase.LoadAssetAtPath<AvatarConfig>(AvatarConfigPath)));
            WireArray(director, "icons", icons);

            // The wheel: a disc of eight icons around the middle of the screen, a dot that follows the mouse or stick, and the picked name.
            RectTransform holder = CreateRect("Emote Wheel", hud);
            var wheel = holder.gameObject.AddComponent<EmoteWheel>();
            RectTransform panel = CreateCentered("Wheel", holder, new Vector2(2f * EmoteWheelSlotRadius + EmoteWheelSlotSize + 40f, 2f * EmoteWheelSlotRadius + EmoteWheelSlotSize + 40f));

            Image disc = CreateImage("Disc", panel, Color.white, raycastTarget: false);
            disc.sprite = EmoteIcons.Disc("WheelDisc", new Color(0.05f, 0.06f, 0.1f, 0.62f));
            Stretch(disc.rectTransform);

            var slots = new RectTransform[Emotes.Count];
            for (int i = 0; i < Emotes.Count; i++)
            {
                float angle = i * 360f / Emotes.Count * Mathf.Deg2Rad;
                Image icon = CreateImage($"Slot {(EmoteKind)i}", panel, Color.white, raycastTarget: false);
                icon.sprite = icons[i];
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                icon.rectTransform.sizeDelta = Vector2.one * EmoteWheelSlotSize;
                icon.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * EmoteWheelSlotRadius;
                slots[i] = icon.rectTransform;
            }

            Image dot = CreateImage("Pointer", panel, Color.white, raycastTarget: false);
            dot.sprite = EmoteIcons.Disc("WheelDot", new Color(1f, 1f, 1f, 0.9f));
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dot.rectTransform.sizeDelta = Vector2.one * 16f;

            TMP_Text label = CreateText("Picked", panel, string.Empty, 30f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(200f, 44f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -40f);

            Wire(wheel, ("controller", controller), ("emoteAction", PlayerAction("Emote")), ("lookAction", PlayerAction("Look")),
                ("root", panel.gameObject), ("pointerDot", dot.rectTransform), ("label", label));
            WireArray(wheel, "slots", slots);
        }
    }
}
