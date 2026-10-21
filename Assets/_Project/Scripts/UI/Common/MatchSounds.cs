using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// Match cues: a chime when someone guesses the word (louder when it's you), a blip for your close guesses,
    /// a jingle when drawing starts, ticks in the last seconds, and a sting at game over.
    /// </summary>
    public sealed class MatchSounds : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchChat chat;
        [Tooltip("Tick each second once this few seconds are left in drawing.")]
        [SerializeField] private int tickSeconds = 5;

        private MatchPhase lastPhase = MatchPhase.Lobby;
        private int lastTick = -1;

        private void OnEnable()
        {
            state.Changed += HandleStateChanged;
            chat.LineReceived += HandleLine;
        }

        private void OnDisable()
        {
            state.Changed -= HandleStateChanged;
            chat.LineReceived -= HandleLine;
        }

        private void HandleStateChanged()
        {
            if (!state.IsActive || state.Phase == lastPhase)
                return;

            lastPhase = state.Phase;
            if (lastPhase == MatchPhase.Drawing)
                Play(Sfx.TurnStart, 0.8f);
            else if (lastPhase == MatchPhase.GameOver)
                Play(Sfx.GameOver, 0.9f);
        }

        private void HandleLine(ChatLine line)
        {
            if (line.Kind == ChatLineKind.Guessed)
                Play(Sfx.CorrectGuess, line.PlayerId == LocalPlayer() ? 1f : 0.5f);
            else if (line.Kind == ChatLineKind.CloseGuess)
                Play(Sfx.CloseGuess, 0.7f);
        }

        private void Update()
        {
            if (!state.IsActive || state.Phase != MatchPhase.Drawing)
            {
                lastTick = -1;
                return;
            }

            int remaining = Mathf.CeilToInt(state.RemainingSeconds);
            if (remaining > 0 && remaining <= tickSeconds && remaining != lastTick)
            {
                lastTick = remaining;
                Play(Sfx.TimerTick, 0.6f);
            }
        }

        private static Scrubble.Core.PlayerId LocalPlayer()
        {
            Scrubble.Networking.SessionServices services = Scrubble.Networking.SessionServices.Instance;
            return services != null ? services.Session.LocalPlayerId : default;
        }

        private static void Play(Sfx sfx, float volume)
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(sfx, volume);
        }
    }
}
