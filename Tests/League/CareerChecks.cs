using System;
using System.Linq;
using System.IO;
using System.Text.Json.Nodes;
using MiniFootball;
using UnityEngine;

static class CareerChecks
{
    static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    public static void Run()
    {
        int[] squad = { 42, 43, 45, 47, 46, 48 };
        var season = League.NewSeason("Alba", 5, 0, 1, squad, true);
        season.Career = null;
        Check(Career.Load(season) && season.Squad.SequenceEqual(squad), "Older saves must gain a new career without losing their club.");
        // Read the pre-career JSON shape via the shipped file-load entry point.
        string temporarySave = Directory.CreateTempSubdirectory("minifootball-v2-upgrade-").FullName;
        string previousPath = Application.persistentDataPath;
        try
        {
            Application.persistentDataPath = temporarySave;
            League.Save(season);
            string savePath = Path.Combine(temporarySave, "mini-football-season.json");
            var v2 = JsonNode.Parse(File.ReadAllText(savePath)).AsObject();
            foreach (string field in new[] { "Career", "Format", "Shape", "Difficulty" }) v2.Remove(field);
            File.WriteAllText(savePath, v2.ToJsonString());
            var migrated = League.Load();
            Check(migrated != null && migrated.Career.Year == 1 && migrated.PlayersPerSide == 5 &&
                migrated.Fixtures.Count == 28 && migrated.Squad.SequenceEqual(squad),
                "Loading a v2 file must preserve its match format and competition.");
        }
        finally
        {
            Application.persistentDataPath = previousPath;
            Directory.Delete(temporarySave, true);
        }
        var wallet = season.Career;
        long balance = wallet.Balance;
        int fee = Career.TrainingFee(season, 43, TrainingFocus.Athletics);
        int originalSpeed = League.Players[43].Speed;
        Check(Career.Train(season, 43, TrainingFocus.Athletics), "A funded registration must be able to train.");
        Check(wallet.Balance == balance - fee && Career.Player(season, 43).Speed == originalSpeed + 1 &&
            League.Players[43].Speed == originalSpeed, "Training must charge once, improve the athlete and preserve base ratings.");
        Check(!Career.Train(season, 44, TrainingFocus.Athletics), "Free agents cannot use club training.");
        Check(!Career.Exchange(season, 0, 44), "Releasing the only goalkeeper must be rejected.");
        int transferCost = Career.TransferFee(season, 44);
        Check(Career.Exchange(season, 1, 44) && season.Squad[1] == 44 && !season.Squad.Contains(43), "Signed and released registrations must swap.");
        Check(wallet.Balance == balance - fee - transferCost && wallet.Income - wallet.Expenses == wallet.Balance, "Account balance or signing fee is incorrect.");
        Check(!Career.Exchange(season, 1, 44), "A player cannot be signed twice.");
        var apps = new int[50];
        var goals = new int[50];
        var assists = new int[50];
        apps[44] = 1;
        var leagueFixture = season.Next;
        League.FinishRound(season, leagueFixture, 1, 0, apps, goals, assists);
        long paid = wallet.Balance;
        League.FinishRound(season, leagueFixture, 1, 0, apps, goals, assists);
        Check(wallet.Balance == paid && wallet.Experience[44] == 5, "Repeated league settlement changed income or XP.");
        var quarter = Career.CupMatch(season);
        var stale = JsonUtility.FromJson<Fixture>(JsonUtility.ToJson(quarter));
        Check(Career.FinishCup(season, quarter, 1, 1, apps, goals, assists), "A drawn cup match requires a replay.");
        Check(Career.CupMatch(season).CupAttempt == 1 && !Career.FinishCup(season, stale, 1, 1, apps, goals, assists), "A stale replay result must be ignored.");
        for (int round = 0; round < 3; round++)
        {
            Fixture game = Career.CupMatch(season);
            Check(game.Round == round && Career.FinishCup(season, game, 2, 1, apps, goals, assists), "Cup winners must advance through three playable rounds.");
            Check(Career.Load(season), "Saved cup state must remain valid after every stage.");
        }
        Check(Career.CupChampion(season) == League.UserClub && season.Career.Cup.Count == 7 &&
            season.Fixtures.Count(f => f.Played) == 4, "Cup results must leave league standings separate.");
        Check(!Career.FinishCup(season, stale, 9, 0, apps, goals, assists), "Completed cup cannot settle twice.");
        var loaded = JsonUtility.FromJson<Season>(JsonUtility.ToJson(season));
        Check(Career.Load(loaded) && loaded.Career.Balance == wallet.Balance && Career.CupChampion(loaded) == League.UserClub, "Career save round trip failed.");
        var next = League.RenewSeason(loaded);
        Check(next.Career.Year == 2 && next.Career.Balance == wallet.Balance &&
            Career.DrillLevel(next,43,TrainingFocus.Athletics) == 1 && next.Next.Round == 0 && Career.CupMatch(next).Round == 0,
            "Season renewal must retain finances and progression and reopen competitions.");
        Check(Career.FinishCup(next, Career.CupMatch(next), 0, 2, apps, goals, assists) &&
            Career.CupChampion(next) >= 0 && Career.CupChampion(next) != League.UserClub,
            "Elimination must complete the AI side of the cup.");
        var emptyWallet = League.NewSeason("Alba", 5, 0, 1, squad, true);
        emptyWallet.Career.Balance = 0;
        Check(!Career.Exchange(emptyWallet, 1, 44) && !Career.Train(emptyWallet, 43, TrainingFocus.Athletics), "Transfers and training must respect budget.");
        Console.WriteLine("Career checks passed: migration, finances, training, registration, cup replays, bracket, persistence and season renewal.");
    }
}
