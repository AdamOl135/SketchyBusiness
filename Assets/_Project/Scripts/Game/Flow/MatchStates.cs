using System.Collections.Generic;

namespace Scrubble.Game
{
    /// <summary>One phase of the match. States only touch the machine through its internal API.</summary>
    internal abstract class MatchState
    {
        protected readonly MatchStateMachine Machine;

        protected MatchState(MatchStateMachine machine)
        {
            Machine = machine;
        }

        public abstract MatchPhase Phase { get; }
        public virtual void Enter(double now) { }
        public virtual void Tick(double now) { }
        public virtual void Exit() { }

        protected bool Expired(double now) => now >= Machine.PhaseEndsAt;
    }

    /// <summary>Waiting for players to ready up; the host starts the match.</summary>
    internal sealed class LobbyState : MatchState
    {
        public LobbyState(MatchStateMachine machine) : base(machine) { }

        public override MatchPhase Phase => MatchPhase.Lobby;

        public override void Enter(double now)
        {
            Machine.PhaseEndsAt = 0;
            Machine.Drawer = default;
            Machine.ClearTurnState();
        }
    }

    /// <summary>"Round 2 of 3" banner; snapshots this round's drawing order.</summary>
    internal sealed class RoundIntroState : MatchState
    {
        public RoundIntroState(MatchStateMachine machine) : base(machine) { }

        public override MatchPhase Phase => MatchPhase.RoundIntro;

        public override void Enter(double now)
        {
            Machine.Drawer = default;
            Machine.ClearTurnState();
            Machine.TurnOrder.BeginRound(Machine.Players);
            Machine.PhaseEndsAt = now + Machine.Settings.RoundIntroSeconds;
        }

        public override void Tick(double now)
        {
            if (Expired(now))
                Machine.StartNextTurn();
        }
    }

    /// <summary>The drawer picks one of N words; a random one is taken when time runs out.</summary>
    internal sealed class ChoosingWordState : MatchState
    {
        public ChoosingWordState(MatchStateMachine machine) : base(machine) { }

        public override MatchPhase Phase => MatchPhase.ChoosingWord;

        public override void Enter(double now)
        {
            Machine.ClearTurnState();
            Machine.RequestCanvasClear();
            Machine.PhaseEndsAt = now + Machine.Settings.ChooseSeconds;

            IReadOnlyList<string> choices = Machine.Words.Pick(Machine.Settings.WordChoices, Machine.Settings.CustomWordsOnly);
            Machine.OfferWordChoices(choices);
        }

        public override void Tick(double now)
        {
            if (Expired(now) && Machine.WordChoices.Count > 0)
                Machine.ChooseWord(Machine.Random.Next(Machine.WordChoices.Count));
        }
    }

    /// <summary>The drawer draws; guessers guess; hint letters are revealed on a schedule.</summary>
    internal sealed class DrawingState : MatchState
    {
        private int[] revealPositions = System.Array.Empty<int>();
        private double[] revealTimes = System.Array.Empty<double>();
        private int nextHint;

        public DrawingState(MatchStateMachine machine) : base(machine) { }

        public override MatchPhase Phase => MatchPhase.Drawing;

        public override void Enter(double now)
        {
            MatchSettings settings = Machine.Settings;
            Machine.PhaseEndsAt = now + settings.DrawSeconds;
            Machine.BeginDrawing();

            revealPositions = HintRevealer.PickRevealPositions(Machine.CurrentWord, settings.Hints, Machine.Random);
            revealTimes = HintRevealer.RevealTimes(now, settings.DrawSeconds, revealPositions.Length);
            nextHint = 0;
        }

        public override void Tick(double now)
        {
            while (nextHint < revealPositions.Length && now >= revealTimes[nextHint])
            {
                Machine.SetHintMask(HintRevealer.Reveal(Machine.HintMask, Machine.CurrentWord, revealPositions[nextHint]));
                nextHint++;
            }

            if (Expired(now))
                Machine.EndTurn(TurnEndReason.TimeUp);
        }
    }

    /// <summary>Shows the word and how the turn ended, then moves to the next drawer.</summary>
    internal sealed class TurnResultsState : MatchState
    {
        public TurnResultsState(MatchStateMachine machine) : base(machine) { }

        public override MatchPhase Phase => MatchPhase.TurnResults;

        public override void Enter(double now)
        {
            Machine.PhaseEndsAt = now + Machine.Settings.ResultsSeconds;
        }

        public override void Tick(double now)
        {
            if (Expired(now))
                Machine.StartNextTurn();
        }
    }

    /// <summary>End-of-match screen (scores arrive in Phase 3), then back to the lobby.</summary>
    internal sealed class GameOverState : MatchState
    {
        public GameOverState(MatchStateMachine machine) : base(machine) { }

        public override MatchPhase Phase => MatchPhase.GameOver;

        public override void Enter(double now)
        {
            Machine.Drawer = default;
            Machine.ClearTurnState();
            Machine.PhaseEndsAt = now + Machine.Settings.GameOverSeconds;
        }

        public override void Tick(double now)
        {
            if (Expired(now))
                Machine.ReturnToLobby(LobbyReturnReason.GameFinished);
        }
    }
}
