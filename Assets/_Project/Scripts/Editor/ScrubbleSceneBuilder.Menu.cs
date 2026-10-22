using Scrubble.Game;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    public static partial class ScrubbleSceneBuilder
    {
        private static void BuildMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateBootstrapGuard();
            CreateCamera();
            CreateEventSystem();
            AvatarPreview preview = BuildAvatarPreview(addLight: true);

            Canvas canvas = CreateCanvas("Menu Canvas");
            Image background = CreateImage("Background", canvas.transform, ThemeColor.Background, false);
            Stretch(background.rectTransform);

            TMP_Text title = CreateText("Title", canvas.transform, MatchText.GameTitle, 72f, FontStyles.Bold, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), 0f, -170f, 0f, 60f);

            // Left: name, join, host.
            Image left = CreatePanel("Play Panel", canvas.transform, ThemeColor.Panel);
            Place(left.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 0f, 0f);
            left.rectTransform.sizeDelta = new Vector2(620f, 620f);
            left.rectTransform.anchoredPosition = new Vector2(-340f, -60f);
            AddVerticalLayout(left.gameObject, 32, 12f);

            Size(CreateText("Name Label", left.transform, MatchText.YourName, 22f), height: 30f);
            RectTransform nameRow = CreateRect("Name Row", left.transform);
            AddHorizontalLayout(nameRow.gameObject, 0, 12f);
            Size(nameRow, height: 52f);
            TMP_InputField nameField = CreateInputField("Name Field", nameRow, MatchText.YourName, 24f);
            Size(nameField, height: 52f, flexibleWidth: 1f);
            Button customize = CreateTextButton("Customize Button", nameRow, MatchText.Customize, Vector2.zero, 20f);
            Size(customize, 150f, 52f);

            Size(CreateText("Join Label", left.transform, MatchText.JoinCodeOrIp, 22f), height: 30f);
            TMP_InputField joinField = CreateInputField("Join Field", left.transform, MatchText.JoinPlaceholder, 24f);
            Size(joinField, height: 52f);

            Button joinButton = CreateTextButton("Join Button", left.transform, MatchText.Join, Vector2.zero, 26f);
            Size(joinButton, height: 60f);

            Size(CreateRect("Spacer", left.transform), height: 16f);
            RectTransform hostRow = CreateRect("Host Row", left.transform);
            AddHorizontalLayout(hostRow.gameObject, 0, 12f);
            Size(hostRow, height: 60f);
            Button hostButton = CreateTextButton("Host Button", hostRow, MatchText.HostAGame, Vector2.zero, 26f);
            Size(hostButton, height: 60f, flexibleWidth: 1f);
            Button viewButton = CreateTextButton("View Button", hostRow, MatchText.ViewButton(ViewMode.ThirdPerson), Vector2.zero, 18f);
            Size(viewButton, 230f, 60f);

            TMP_Text status = CreateText("Status", left.transform, string.Empty, 20f, FontStyles.Italic);
            Size(status, height: 90f);

            // Right: LAN games.
            Image right = CreatePanel("LAN Panel", canvas.transform, ThemeColor.Panel);
            Place(right.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 0f, 0f);
            right.rectTransform.sizeDelta = new Vector2(620f, 620f);
            right.rectTransform.anchoredPosition = new Vector2(340f, -60f);
            AddVerticalLayout(right.gameObject, 32, 12f);

            Size(CreateText("LAN Title", right.transform, SessionMessages.SearchingLan, 26f, FontStyles.Bold), height: 36f);
            RectTransform listContent = CreateScrollList("LAN List", right.transform, out ScrollRect scroll);
            Size(scroll, flexibleHeight: 1f);
            Button template = CreateTextButton("Listing Template", listContent, "Game", Vector2.zero, 22f);
            template.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;
            Size(template, height: 52f);
            TMP_Text empty = CreateText("No Games", right.transform, SessionMessages.NoLanGames, 20f, FontStyles.Italic);
            Size(empty, height: 30f);

            Button settings = CreateTextButton("Settings Button", canvas.transform, MatchText.Settings, Vector2.zero, 22f);
            Place((RectTransform)settings.transform, Vector2.one, Vector2.one, 0f, 0f, 0f, 0f);
            ((RectTransform)settings.transform).sizeDelta = new Vector2(180f, 56f);
            ((RectTransform)settings.transform).anchoredPosition = new Vector2(-(Margin + 90f), -(Margin + 28f));

            AddFocusRoot(canvas.gameObject, 0, modal: true, first: hostButton);
            var menu = canvas.gameObject.AddComponent<MenuScreen>();
            Wire(menu,
                ("nameField", nameField), ("joinField", joinField), ("hostButton", hostButton), ("joinButton", joinButton),
                ("viewButton", viewButton), ("viewLabel", viewButton.GetComponentInChildren<TMP_Text>()),
                ("rules", AssetDatabase.LoadAssetAtPath<MatchRulesConfig>(MatchRulesPath)),
                ("statusText", status), ("listingContainer", listContent), ("listingTemplate", template), ("noListingsText", empty));

            CreateCustomizePanel(canvas.transform, preview, customize);
            CreateSettingsPanel(canvas.transform, settings);
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }
    }
}
