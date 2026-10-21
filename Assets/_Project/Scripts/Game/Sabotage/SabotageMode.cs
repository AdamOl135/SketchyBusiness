namespace Scrubble.Game
{
    /// <summary>
    /// Host lobby setting. Normal is the default (0), so preferences saved before sabotage existed load as Normal.
    /// </summary>
    public enum SabotageMode : byte
    {
        Normal = 0,
        /// <summary>Same rules, softer effects (lighter splats, gentler shake).</summary>
        Low = 1,
        Off = 2
    }

    public static class SabotageModes
    {
        /// <summary>Lobby button order: Normal → Low → Off → Normal.</summary>
        public static SabotageMode Next(SabotageMode mode) => mode switch
        {
            SabotageMode.Normal => SabotageMode.Low,
            SabotageMode.Low => SabotageMode.Off,
            _ => SabotageMode.Normal
        };
    }
}
