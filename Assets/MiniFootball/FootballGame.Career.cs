using System;
using System.Linq;
using UnityEngine;

namespace MiniFootball
{
    public sealed partial class FootballGame
    {
        enum OfficePage { Accounts, Transfers, Training, Cup }
        OfficePage officePage;
        int careerSlot, transferChoice;
        TrainingFocus drill;
        static readonly string[] OfficeLabels = { "Accounts", "Transfers", "Training", "Club Cup" };
        static readonly string[] DrillLabels = { "Technique", "Athletics", "Defending" };

        static string Credits(long amount) => amount.ToString("N0") + " cr";

        void CareerPanel()
        {
            ClubCareer c = season.Career;
            Label(R(72, 200, 272, 42), "Club office", heading);
            Label(R(352, 204, 230, 36), "Season " + c.Year, normal, Muted);
            Label(R(872, 200, 326, 42), Credits(c.Balance), heading, Accent, TextAnchor.MiddleRight);
            for (int i = 0; i < OfficeLabels.Length; i++)
                if (Button(R(72 + i * 181, 252, 168, 37), OfficeLabels[i], (int)officePage == i))
                {
                    officePage = (OfficePage)i;
                    feedback = "";
                }
            switch (officePage)
            {
                case OfficePage.Accounts: Accounts(); break;
                case OfficePage.Transfers: Transfers(); break;
                case OfficePage.Training: Training(); break;
                case OfficePage.Cup: Cup(); break;
            }
            if (!string.IsNullOrEmpty(feedback)) Label(R(72, 579, 1120, 27), feedback, small, Alert);
        }

        void Accounts()
        {
            var c = season.Career;
            Label(R(72, 312, 335, 36), "Club finances", heading);
            Label(R(72, 371, 320, 30), "Lifetime receipts", small, Muted);
            Label(R(72, 404, 310, 44), Credits(c.Income), heading, Accent);
            Label(R(72, 465, 320, 30), "Lifetime spending", small, Muted);
            Label(R(72, 496, 310, 44), Credits(c.Expenses), heading);
            Label(R(452, 312, 710, 36), "Recent transactions", heading);
            for (int i = 0; i < Math.Min(5, c.Ledger.Count); i++)
            {
                var entry = c.Ledger[c.Ledger.Count - 1 - i];
                float y = 366 + 40 * i;
                Fill(R(452, y, 737, 34), RowColor);
                Label(R(466, y, 510, 34), entry.Description, small);
                Label(R(976, y, 193, 34), (entry.Amount > 0 ? "+" : "") + Credits(entry.Amount), small,
                    entry.Amount < 0 ? Muted : Accent, TextAnchor.MiddleRight);
            }
        }

        void SelectRegisteredPlayer(string action)
        {
            Label(R(72, 311, 465, 36), action, heading);
            for (int i = 0; i < season.Squad.Length; i++)
            {
                int id = season.Squad[i];
                if (Button(R(72, 352 + 37 * i, 391, 31), season.Player(id) + "  ·  " + RoleName(League.Players[id].Position), careerSlot == i))
                {
                    careerSlot = i;
                    feedback = "";
                }
            }
        }

        void Transfers()
        {
            SelectRegisteredPlayer("Select player to release");
            int[] market = Enumerable.Range(42,8).Except(season.Squad).ToArray();
            Label(R(506, 311, 650, 36), "Free agents", heading);
            for (int i = 0; i < market.Length; i++)
            {
                int id = market[i];
                if (Button(R(506, 366 + 46 * i, 653, 39), $"{season.Player(id)}   ·   {RoleName(League.Players[id].Position)}   ·   {Credits(Career.TransferFee(season,id))}",
                    transferChoice == i)) { transferChoice = i; feedback = ""; }
            }
            int incoming = market[transferChoice];
            bool possible = Career.CanExchange(season,careerSlot,incoming);
            Label(R(506, 472, 657, 32), possible ? "Signing releases the selected player into the free-agent pool." :
                "This exchange requires enough funds and a legal starting lineup.", small, Muted);
            if (Button(R(506, 522, 653, 44), "Sign " + season.Player(incoming) + " and release " + season.Player(season.Squad[careerSlot]), true, possible))
            {
                var copy = JsonUtility.FromJson<Season>(JsonUtility.ToJson(season));
                if (Career.Exchange(copy,careerSlot,incoming) && Persist(copy))
                {
                    lineup = (int[])copy.Squad.Clone();
                    feedback = "Registered " + copy.Player(incoming) + ".";
                }
            }
        }

        void Training()
        {
            SelectRegisteredPlayer("Select player to train");
            int id = season.Squad[careerSlot];
            Footballer p = Career.Player(season,id);
            Label(R(506, 311, 680, 36), season.Player(id), heading);
            for (int i=0; i<DrillLabels.Length; i++)
                if (Button(R(506 + 219*i, 366, 207, 39), DrillLabels[i], (int)drill == i)) { drill = (TrainingFocus)i; feedback = ""; }
            string attributes = drill == TrainingFocus.Technique ? $"Shooting {p.Shooting}    Passing {p.Passing}" :
                drill == TrainingFocus.Athletics ? $"Speed {p.Speed}    Stamina {p.Stamina}" : $"Defending {p.Defending}    Goalkeeping {p.Goalkeeping}";
            int level = Career.DrillLevel(season,id,drill), fee = Career.TrainingFee(season,id,drill);
            Label(R(506, 421, 660, 39), attributes);
            Label(R(506, 465, 660, 33), $"Drills {level}/{Career.TrainingCap}   ·   Match XP {season.Career.Experience[id]}/120", small, Muted);
            if (Button(R(506, 521, 646, 43), "Train both attributes +1   ·   " + Credits(fee), true,
                level < Career.TrainingCap && season.Career.Balance >= fee))
            {
                var copy = JsonUtility.FromJson<Season>(JsonUtility.ToJson(season));
                if (Career.Train(copy,id,drill) && Persist(copy)) feedback = "Training complete.";
            }
        }

        void Cup()
        {
            Fixture next = Career.CupMatch(season);
            for (int round = 0; round < 3; round++)
            {
                float x = 72 + 378*round;
                Label(R(x, 311, 363, 34), Career.Stage(round), heading);
                int index = 0;
                foreach (var f in season.Career.Cup.Where(f => f.Round == round))
                {
                    float y = 354 + index++ * 46;
                    Fill(R(x, y, 358, 40), RowColor);
                    string score = f.Played || f.CupAttempt > 0 ? $"{f.HomeGoals}–{f.AwayGoals}" : "vs";
                    Label(R(x + 10, y, 338, 40), $"{season.Team(f.Home)}  {score}  {season.Team(f.Away)}", small);
                }
            }
            int champion = Career.CupChampion(season);
            if (champion >= 0) Label(R(72, 533, 1115, 40), "Cup champions  ·  " + season.Team(champion), heading, Accent);
            else if (next != null)
            {
                string caption = next.CupAttempt == 0 ? "Play " + Career.Stage(next.Round) : "Play cup replay " + next.CupAttempt;
                if (Button(R(828, 530, 359, 42), caption, true)) StartCupMatch(next);
                Label(R(72, 540, 730, 28), "Knockout cup. A drawn user tie goes to a playable replay.", small, Muted);
            }
        }
    }
}
