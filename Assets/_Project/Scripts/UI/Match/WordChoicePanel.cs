using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>The drawer picks a word; everyone else sees who is choosing.</summary>
    public sealed class WordChoicePanel : PhasePanel
    {
        [SerializeField] private WordDelivery words;
        [SerializeField] private FocusRoot focusRoot;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Transform buttonContainer;
        [Tooltip("Inactive template; its first TMP_Text child shows the word.")]
        [SerializeField] private Button choiceTemplate;

        private readonly List<Button> buttons = new();
        private int builtForSerial = -1;

        protected override void OnEnable()
        {
            words.Changed += Refresh;
            Loc.LanguageChanged += Refresh;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            words.Changed -= Refresh;
            Loc.LanguageChanged -= Refresh;
        }

        protected override void OnHiding()
        {
            if (focusRoot != null)
                focusRoot.SetModal(false);
        }

        private void Awake()
        {
            choiceTemplate.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (root.activeSelf)
                timerText.text = Mathf.CeilToInt(state.RemainingSeconds).ToString();
        }

        protected override bool ShowsIn(MatchPhase phase) => phase == MatchPhase.ChoosingWord;

        protected override void Redraw()
        {
            SessionServices services = SessionServices.Instance;
            bool isDrawer = services != null && state.Drawer == services.Session.LocalPlayerId;
            if (focusRoot != null)
                focusRoot.SetModal(isDrawer);
            IReadOnlyList<string> choices = words.Choices;

            if (isDrawer && choices.Count > 0)
            {
                title.text = MatchText.ChooseAWord;
                if (builtForSerial != state.TurnSerial)
                    BuildButtons(choices);
            }
            else
            {
                title.text = isDrawer ? MatchText.ChooseAWord : MatchText.IsChoosing(PlayerVisuals.NameOf(state.Drawer));
                ClearButtons();
            }
        }

        private void BuildButtons(IReadOnlyList<string> choices)
        {
            ClearButtons();
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                Button button = Instantiate(choiceTemplate, buttonContainer);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = choices[i];
                button.onClick.AddListener(() => Choose(index));
                buttons.Add(button);
            }
            builtForSerial = state.TurnSerial;
        }

        private void Choose(int index)
        {
            foreach (Button button in buttons)
                button.interactable = false;
            words.RequestChooseWord(index);
        }

        private void ClearButtons()
        {
            foreach (Button button in buttons)
                Destroy(button.gameObject);
            buttons.Clear();
            builtForSerial = -1;
        }
    }
}
