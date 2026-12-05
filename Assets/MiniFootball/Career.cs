using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MiniFootball
{
    public enum TrainingFocus { Technique, Athletics, Defending }

    [Serializable]
    public sealed class ClubCareer
    {
        public int Schema, Year;
        public long Balance, Income, Expenses;
        public int[] Experience, Technique, Athletics, Defending;
        public List<Fixture> Cup;
        public List<AccountEntry> Ledger;
    }

    [Serializable]
    public sealed class AccountEntry
    {
        public string Description;
        public int Amount;
    }

    public static class Career
    {
        const int InitialFunds = 18000;
        public const int TrainingCap = 6;
        const int MatchLevelCap = 4;

        public static ClubCareer Open()
        {
            var data = new ClubCareer {
                Schema = 1, Year = 1, Experience = new int[50], Technique = new int[50],
                Athletics = new int[50], Defending = new int[50], Ledger = new List<AccountEntry>()
            };
            Book(data, "Club funding", InitialFunds);
            StartCup(data);
            return data;
        }

        public static bool Load(Season season)
        {
            // JsonUtility can materialize a zero-filled object for an absent inline field.
            if (season.Career == null || season.Career.Schema == 0) season.Career = Open();
            ClubCareer c = season.Career;
            if (c.Schema != 1 || c.Year < 1 || c.Balance < 0 || c.Income < 0 || c.Expenses < 0 ||
                c.Income - c.Expenses != c.Balance || c.Ledger == null || c.Ledger.Count > 20 ||
                c.Ledger.Any(entry => entry == null || string.IsNullOrWhiteSpace(entry.Description)) ||
                c.Experience?.Length != 50 || c.Experience.Any(v => v < 0 || v > 120) ||
                !ValidDrills(c.Technique) || !ValidDrills(c.Athletics) || !ValidDrills(c.Defending)) return false;
            if (c.Cup == null || (c.Cup.Count != 4 && c.Cup.Count != 6 && c.Cup.Count != 7)) return false;
            for (int i = 0; i < c.Cup.Count; i++)
            {
                Fixture f = c.Cup[i];
                int round = i < 4 ? 0 : i < 6 ? 1 : 2;
                if (f == null || f.Round != round || f.HomeGoals < 0 || f.AwayGoals < 0 || f.CupAttempt < 0 ||
                    (f.Played && f.HomeGoals == f.AwayGoals)) return false;
                if (i < 4)
                {
                    if (f.Home != i || f.Away != 7-i) return false;
                }
                else
                {
                    int a = 2 * (i - 4);
                    if (!c.Cup[a].Played || !c.Cup[a+1].Played ||
                        f.Home != Winner(c.Cup[a]) || f.Away != Winner(c.Cup[a+1])) return false;
                }
            }
            return true;
        }

        static bool ValidDrills(int[] values) => values?.Length == 50 && values.All(v => v >= 0 && v <= TrainingCap);

        static void Book(ClubCareer c, string reason, int amount)
        {
            c.Balance += amount;
            if (amount >= 0) c.Income += amount;
            else c.Expenses -= amount;
            c.Ledger.Add(new AccountEntry { Description = reason, Amount = amount });
            if (c.Ledger.Count > 20) c.Ledger.RemoveAt(0);
        }

        public static ClubCareer NextYear(ClubCareer old)
        {
            var next = JsonUtility.FromJson<ClubCareer>(JsonUtility.ToJson(old));
            next.Year++;
            StartCup(next);
            return next;
        }

        static void StartCup(ClubCareer c)
        {
            c.Cup = new List<Fixture>(7);
            for (int i = 0; i < 4; i++) c.Cup.Add(new Fixture { Home = i, Away = 7-i });
        }

        public static Footballer Player(Season season, int id)
        {
            Footballer p = League.Players[id];
            ClubCareer c = season?.Career;
            if (c == null || c.Schema == 0) return p;
            int level = Math.Min(MatchLevelCap, c.Experience[id] / 30);
            int technique = c.Technique[id], athletic = c.Athletics[id], defense = c.Defending[id];
            if (level + technique + athletic + defense == 0) return p;
            int Rated(int value, int drill) => Math.Min(99, value + level + drill);
            return new Footballer(id, p.Name, p.FictionalName, p.Position, p.Number,
                Rated(p.Speed, athletic), Rated(p.Shooting, technique), Rated(p.Passing, technique),
                Rated(p.Defending, defense), Rated(p.Stamina, athletic), Rated(p.Goalkeeping, defense));
        }

        static int[] Sessions(ClubCareer c, TrainingFocus focus) => focus switch {
            TrainingFocus.Technique => c.Technique, TrainingFocus.Athletics => c.Athletics,
            TrainingFocus.Defending => c.Defending, _ => throw new ArgumentOutOfRangeException(nameof(focus))
        };

        public static int DrillLevel(Season s, int id, TrainingFocus focus) => Sessions(s.Career, focus)[id];
        public static int TrainingFee(Season s, int id, TrainingFocus focus) => 600 + 250 * DrillLevel(s,id,focus);

        public static bool Train(Season s, int id, TrainingFocus focus)
        {
            if (!s.Squad.Contains(id)) return false;
            var sessions = Sessions(s.Career, focus);
            int fee = TrainingFee(s,id,focus);
            if (sessions[id] >= TrainingCap || s.Career.Balance < fee) return false;
            sessions[id]++;
            Book(s.Career, focus + " training · " + s.Player(id), -fee);
            return true;
        }

        public static int TransferFee(Season s, int incoming)
        {
            Footballer p = Player(s,incoming);
            return 1000 + 5 * (p.Speed + p.Passing + p.Shooting + p.Defending);
        }

        public static bool CanExchange(Season s, int slot, int incoming)
        {
            if (slot < 0 || slot >= 6 || incoming < 42 || incoming >= League.Players.Length ||
                s.Squad.Contains(incoming) || s.Career.Balance < TransferFee(s,incoming)) return false;
            int[] selection = (int[])s.Squad.Clone();
            selection[slot] = incoming;
            return League.ValidSquad(selection);
        }

        public static bool Exchange(Season s, int slot, int incoming)
        {
            if (!CanExchange(s,slot,incoming)) return false;
            int fee = TransferFee(s,incoming);
            int released = s.Squad[slot];
            s.Squad[slot] = incoming;
            Book(s.Career, "Signed " + s.Player(incoming) + " · released " + s.Player(released), -fee);
            return true;
        }

        static void AwardExperience(Season s, int[] appearances, int[] goals, int[] assists)
        {
            foreach (int id in s.Squad)
                if (appearances[id] > 0)
                    s.Career.Experience[id] = Math.Min(120, s.Career.Experience[id] + 5 + goals[id] * 2 + assists[id]);
        }

        public static void SettleLeague(Season s, Fixture f, int userGoals, int opponentGoals,
            int[] appearances, int[] goals, int[] assists)
        {
            int receipts = (f.Home == League.UserClub ? 2200 : 1400) +
                (userGoals > opponentGoals ? 600 : userGoals == opponentGoals ? 200 : 0);
            Book(s.Career, "League match receipts", receipts);
            Book(s.Career, "Squad match wages", -720);
            AwardExperience(s, appearances, goals, assists);
        }

        public static Fixture CupMatch(Season s) => s.Career.Cup.FirstOrDefault(f => !f.Played &&
            (f.Home == League.UserClub || f.Away == League.UserClub));
        public static int CupChampion(Season s) => s.Career.Cup.Count == 7 && s.Career.Cup[6].Played ? Winner(s.Career.Cup[6]) : -1;
        public static string Stage(int round) => round == 0 ? "Quarterfinal" : round == 1 ? "Semifinal" : "Final";
        static int Winner(Fixture f) => f.HomeGoals > f.AwayGoals ? f.Home : f.Away;

        public static bool FinishCup(Season s, Fixture original, int userGoals, int opponentGoals,
            int[] appearances, int[] goals, int[] assists)
        {
            Fixture f = CupMatch(s);
            if (f == null || original == null || original.Round != f.Round || original.Home != f.Home ||
                original.Away != f.Away || original.CupAttempt != f.CupAttempt) return false;
            f.HomeGoals = f.Home == League.UserClub ? userGoals : opponentGoals;
            f.AwayGoals = f.Away == League.UserClub ? userGoals : opponentGoals;
            for (int id=0; id<50; id++)
            {
                s.Appearances[id] += appearances[id];
                s.Goals[id] += goals[id];
                s.Assists[id] += assists[id];
            }
            AwardExperience(s,appearances,goals,assists);
            if (userGoals == opponentGoals)
            {
                f.CupAttempt++;
                return true;
            }
            f.Played = true;
            int prize = userGoals > opponentGoals ? new[]{2200,3800,6500}[f.Round] : 900;
            Book(s.Career, Stage(f.Round) + " prize", prize);
            Book(s.Career, "Cup match wages", -720);
            CompleteBracket(s);
            return true;
        }

        static void CompleteBracket(Season s)
        {
            // Resolve AI ties once, create the next round, and stop when the user has a match.
            List<Fixture> bracket = s.Career.Cup;
            while (true)
            {
                foreach (Fixture f in bracket)
                {
                    if (f.Played || f.Home == League.UserClub || f.Away == League.UserClub) continue;
                    f.HomeGoals = League.SimulateTeam(s, f.Home);
                    f.AwayGoals = League.SimulateTeam(s, f.Away);
                    if (f.HomeGoals == f.AwayGoals)
                    {
                        // Golden-goal extra time. Give the decider to a registered forward.
                        int club = UnityEngine.Random.value < .5f ? f.Home : f.Away;
                        if (club == f.Home) f.HomeGoals++; else f.AwayGoals++;
                        int scorer = League.Squad(s,club).First(id => League.Players[id].Position == Role.Forward);
                        s.Goals[scorer]++;
                    }
                    f.Played = true;
                }
                if (bracket.Count == 7 || bracket.Any(f => !f.Played)) return;
                int start = bracket.Count == 4 ? 0 : 4, end = bracket.Count;
                for (int i = start; i < end; i+=2)
                    bracket.Add(new Fixture { Round = bracket[i].Round + 1, Home = Winner(bracket[i]), Away = Winner(bracket[i+1]) });
            }
        }
    }
}
