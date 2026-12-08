using System.Collections;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>The shared chat and guess box. Press Enter to send; focus stays in the field for fast guessing.</summary>
    public sealed class ChatView : MonoBehaviour
    {
        [SerializeField] private MatchChat chat;
        [SerializeField] private MatchRulesConfig rules;
        [SerializeField] private TMP_Text log;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button sendButton;
        [Tooltip("Key that jumps into the chat box (Enter), so players can guess without the mouse.")]
        [SerializeField] private InputActionReference focusChatAction;
        [SerializeField] private int maxLines = 100;

        private readonly List<string> lines = new();

        private void Start()
        {
            input.characterLimit = rules.MaxChatLength;
            input.onSubmit.AddListener(Submit);
            sendButton.onClick.AddListener(() => Submit(input.text));
        }

        private void OnEnable()
        {
            // Rebuild from history, then follow live lines (avoids showing a line twice).
            lines.Clear();
            foreach (ChatLine line in chat.History)
                AddLine(line);
            Render();
            chat.LineReceived += HandleLine;

            if (focusChatAction != null)
            {
                focusChatAction.action.Enable();
                focusChatAction.action.performed += HandleFocusChat;
            }
        }

        private void OnDisable()
        {
            chat.LineReceived -= HandleLine;
            if (focusChatAction != null)
                focusChatAction.action.performed -= HandleFocusChat;
        }

        private void HandleFocusChat(InputAction.CallbackContext _)
        {
            if (!TextInputFocus.GameplayPaused)
                input.ActivateInputField();
        }

        private void Submit(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
                chat.Send(text);

            input.SetTextWithoutNotify(string.Empty);
            input.ActivateInputField();
        }

        private void HandleLine(ChatLine line)
        {
            AddLine(line);
            Render();
        }

        private void AddLine(ChatLine line)
        {
            lines.Add(MatchText.FormatChat(line, PlayerVisuals.NameOf(line.PlayerId), PlayerVisuals.ColorHexFor(line.PlayerId)));
            if (lines.Count > maxLines)
                lines.RemoveAt(0);
        }

        private void Render()
        {
            // Follow new lines unless the reader scrolled up to look at older ones.
            bool follow = scroll.verticalNormalizedPosition <= 0.02f || log.text.Length == 0;
            log.text = string.Join("\n", lines);
            if (follow && isActiveAndEnabled)
                StartCoroutine(ScrollToBottom());
        }

        private IEnumerator ScrollToBottom()
        {
            // Wait for the layout to grow the content before snapping to the newest line.
            yield return null;
            scroll.verticalNormalizedPosition = 0f;
        }
    }
}
