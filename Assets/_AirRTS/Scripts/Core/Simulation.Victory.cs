using System;

namespace AirRTS.Core
{
    public sealed partial class Simulation
    {
        public int Winner { get; private set; } = -1;
        public string WinReason { get; private set; } = "";
        public event Action<int, string> MatchEnded;
        public int VictoryTarget => Rules != null ? Rules.victoryPointTarget : 1000;
        int _hqWinner = -1;

        // Resolve after scoring. Losing an HQ takes precedence even on a scoring tick.
        void ResolveVictory()
        {
            if (Winner >= 0) return;
            Winner = _hqWinner;
            if (Winner < 0)
                for (int f = 0; f < FactionCount; f++)
                    if (VictoryPoints[f] >= VictoryTarget) { Winner = f; break; }
            if (Winner < 0) return;
            WinReason = _hqWinner >= 0 ? "hq destroyed" : "victory points";
            MatchEnded?.Invoke(Winner, WinReason);
        }
    }
}
