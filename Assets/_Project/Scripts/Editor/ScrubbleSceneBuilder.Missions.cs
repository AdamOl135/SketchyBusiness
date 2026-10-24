using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>Missions: the networked controller on the match object and the mission panel and banner on the HUD.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string MissionConfigPath = ConfigFolder + "/MissionConfig.asset";

        private static MissionController BuildMissions(GameObject match, MatchController controller, SabotageController sabotage)
        {
            var missions = match.AddComponent<MissionController>();
            Wire(missions, ("controller", controller), ("sabotage", sabotage), ("config", LoadOrCreate<MissionConfig>(MissionConfigPath)));
            return missions;
        }

        /// <summary>A small panel under the top bar (what to do, progress, reward) and a banner in the middle when it is finished.</summary>
        private static void CreateMissionHud(Transform parent, MissionController missions, SabotageController sabotage)
        {
            RectTransform holder = CreateRect("Mission HUD", parent);
            Stretch(holder);
            var hud = holder.gameObject.AddComponent<MissionHud>();

            Image panel = CreatePanel("Mission Panel", holder, ThemeColor.HudPanel);
            panel.raycastTarget = false;
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            panel.rectTransform.pivot = new Vector2(0.5f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(420f, 92f);
            panel.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, -SideTop);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = 0f;
            AddVerticalLayout(panel.gameObject, 6, 2f, TextAnchor.MiddleCenter);

            TMP_Text title = CreateText("Title", panel.transform, string.Empty, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            title.color = new Color(1f, 1f, 1f, 0.6f);
            Size(title, height: 18f);
            TMP_Text description = CreateText("Description", panel.transform, string.Empty, 24f, FontStyles.Bold, TextAlignmentOptions.Center);
            description.textWrappingMode = TextWrappingModes.NoWrap;
            Size(description, height: 32f);

            RectTransform progressRow = CreateRect("Progress", panel.transform);
            Size(progressRow, height: 24f);
            Image track = CreateImage("Track", progressRow, new Color(0f, 0f, 0f, 0.45f), false);
            track.sprite = UiSprite;
            track.type = Image.Type.Sliced;
            Stretch(track.rectTransform);
            Image fill = CreateImage("Fill", progressRow, new Color(0.98f, 0.8f, 0.3f), false);
            fill.sprite = UiSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.rectTransform, 2f);
            TMP_Text progress = CreateText("Text", progressRow, string.Empty, 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            progress.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(progress.rectTransform);

            TMP_Text banner = CreateText("Complete Banner", holder, string.Empty, 44f, FontStyles.Bold, TextAlignmentOptions.Center);
            banner.color = new Color(0.45f, 0.95f, 0.55f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            banner.rectTransform.sizeDelta = new Vector2(760f, 70f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, 150f);
            banner.gameObject.SetActive(false);

            Wire(hud, ("missions", missions), ("sabotage", sabotage), ("panel", group), ("title", title), ("description", description),
                ("progressText", progress), ("fill", fill), ("banner", banner));
        }
    }
}
