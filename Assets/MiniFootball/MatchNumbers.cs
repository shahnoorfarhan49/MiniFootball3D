using System;

namespace MiniFootball
{
    // One instance per fixture, indexed by team (0 = user club). Count an attempt at
    // ball release; a reception belongs to the first different teammate to gain control.
    public sealed class MatchNumbers
    {
        readonly int[] shots = new int[2], passes = new int[2], completions = new int[2];
        readonly float[] controlled = new float[2];
        int pendingTeam = -1, passerId;

        public int Shots(int team) => shots[team];
        public int Passes(int team) => passes[team];
        public int Completions(int team) => completions[team];
        public int Possession(int team)
        {
            float total = controlled[0] + controlled[1];
            if (total <= 0) return 0;
            int user = (int)Math.Round(100 * controlled[0] / total);
            return team == 0 ? user : 100 - user;
        }

        internal void Hold(int team, float seconds) => controlled[team] += seconds;
        internal void Shot(int team) { shots[team]++; Loose(); }
        internal void Pass(int team, int id) { passes[team]++; pendingTeam = team; passerId = id; }
        internal void Loose() => pendingTeam = -1;
        internal void Touch(int team) { if (team != pendingTeam) Loose(); }
        internal void Gain(int team, int id)
        {
            if (pendingTeam == team && passerId != id) completions[team]++;
            Loose();
        }
    }
}
