using System;

namespace Scrubble.Game
{
    /// <summary>
    /// How points are earned. Guessers score more the faster they guess (scaled between min and max by the
    /// fraction of drawing time left), the first correct guesser gets a bonus, and the drawer earns a share
    /// of everything the guessers earned that turn.
    /// </summary>
    public readonly struct ScoreRules
    {
        public readonly int MinGuesserPoints;
        public readonly int MaxGuesserPoints;
        public readonly int FirstGuessBonus;
        public readonly float DrawerShare;

        public ScoreRules(int minGuesserPoints, int maxGuesserPoints, int firstGuessBonus, float drawerShare)
        {
            MinGuesserPoints = Math.Max(0, minGuesserPoints);
            MaxGuesserPoints = Math.Max(MinGuesserPoints, maxGuesserPoints);
            FirstGuessBonus = Math.Max(0, firstGuessBonus);
            DrawerShare = Math.Max(0f, drawerShare);
        }

        public static ScoreRules Default => new(100, 300, 50, 0.5f);

        /// <param name="timeLeftFraction">Remaining drawing time divided by the full drawing time (clamped 0..1).</param>
        public int GuesserPoints(double timeLeftFraction, bool isFirstGuess)
        {
            double t = Math.Clamp(timeLeftFraction, 0d, 1d);
            int points = (int)Math.Round(MinGuesserPoints + (MaxGuesserPoints - MinGuesserPoints) * t);
            return points + (isFirstGuess ? FirstGuessBonus : 0);
        }

        public int DrawerPoints(int guesserPointsThisTurn) =>
            (int)Math.Round(Math.Max(0, guesserPointsThisTurn) * DrawerShare);
    }
}
