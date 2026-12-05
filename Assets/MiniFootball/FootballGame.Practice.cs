using UnityEngine;

namespace MiniFootball
{
    public sealed partial class FootballGame
    {
        static readonly string[] DrillNames = { "Receive and turn", "Moving pass gate", "Finish against the keeper" };
        static readonly string[] DrillBriefs = {
            "Meet a service from the side, turn and carry the ball between the two posts.",
            "Lead the moving target with a low pass. The ball must travel through the moving gate.",
            "Face a live goalkeeper from the edge of the area. Find a shooting angle and finish."
        };

        void ArenaMenu()
        {
            Label(R(64, 43, 890, 79), "Practice arena", title);
            if (Button(R(1040, 55, 174, 46), "Main menu")) { page = ScreenPage.Main; return; }
            Label(R(66, 129, 1090, 40), "Repeat any drill with your match controls. Practice is separate from your career.", normal, Muted);
            for (int i = 0; i < DrillNames.Length; i++)
            {
                float y = 205 + 139 * i;
                Fill(R(66, y, 1148, 119), PanelColor);
                Fill(R(66, y, 5, 119), Accent);
                Label(R(94, y + 14, 850, 39), DrillNames[i], heading);
                Label(R(94, y + 60, 855, 40), DrillBriefs[i], normal, Muted);
                if (Button(R(989, y + 34, 196, 51), "Start drill", true)) { StartDrill((PracticeDrill)i); return; }
            }
            Feedback(66, 644, 1100);
        }

        void StartDrill(PracticeDrill drill)
        {
            teamReturn = ScreenPage.Arena;
            exhibition = season == null
                ? League.NewSeason("Riverside", 7, 0, 0, new[] { 42, 43, 45, 47, 46, 48 }, true)
                : CopySeason(season);
            var fixture = new Fixture { Home = League.UserClub, Away = 0 };
            LaunchMatch(exhibition, fixture, League.UserClub, Competition.Exhibition);
            if (match != null) match.StartPractice(drill, HighlightMaterial);
        }

        void PracticeHud()
        {
            Fill(R(33, 28, 475, 108), Background);
            Fill(R(33, 28, 5, 108), Accent);
            Label(R(55, 39, 436, 40), DrillNames[(int)match.Drill], heading);
            Label(R(55, 84, 433, 31), "Attempt " + match.PracticeAttempts + "    ·    " + match.PracticeSuccesses +
                " successful    ·    " + Mathf.CeilToInt(PracticeRules.Limit - Mathf.Min(match.PracticeTime, PracticeRules.Limit)) + " s", normal, Muted);
            if (match.PracticeComplete)
            {
                Fill(R(290, 435, 700, 210), PanelColor);
                Label(R(317, 451, 646, 47), match.PracticeSucceeded ? "Drill complete" : "Try again", heading,
                    match.PracticeSucceeded ? Accent : Alert, TextAnchor.MiddleCenter);
                Label(R(305, 505, 670, 42), match.PracticeMessage, normal, Text, TextAnchor.MiddleCenter);
                if (Button(R(333, 567, 248, 52), "Choose drill")) { EndMatchView(); return; }
                if (Button(R(603, 567, 344, 52), "Retry  ·  " + FootballControls.Hint(FootballButton.Retry), true))
                    match.RetryPractice();
                return;
            }
            Fill(R(33, 574, 835, 115), Background);
            string cue = match.Drill == PracticeDrill.MovingGate ? "Ground pass  ·  " + FootballControls.Hint(FootballButton.GroundPass) :
                match.Drill == PracticeDrill.Finish ? "Hold and release shoot  ·  " + FootballControls.Hint(FootballButton.Shoot) : "Turn toward the marked gate.";
            Label(R(52, 582, 800, 36), cue, heading);
            Label(R(52, 625, 800, 36), "Retry  ·  " + FootballControls.Hint(FootballButton.Retry) +
                "       Pause  ·  " + FootballControls.Hint(FootballButton.Pause), normal, Muted);
            if (match.ShotCharge > 0)
            {
                Fill(R(53, 669, 300, 5), RowColor);
                Fill(R(53, 669, 300 * match.ShotCharge, 5), Accent);
            }
        }

        void PracticePause()
        {
            Fill(R(0, 0, 1280, 720), new Color(.02f, .06f, .07f, .86f));
            Fill(R(298, 98, 684, 515), PanelColor);
            Label(R(327, 131, 626, 66), "Practice paused", title, Text, TextAnchor.MiddleCenter);
            Label(R(328, 210, 624, 43), DrillNames[(int)match.Drill], heading, Accent, TextAnchor.MiddleCenter);
            if (Button(R(376, 279, 528, 51), "Resume", true)) { SetPause(false); return; }
            if (Button(R(376, 342, 528, 51), "Retry drill")) { SetPause(false); match.RetryPractice(); return; }
            if (Button(R(376, 405, 253, 51), "Settings")) { OpenSettings(); return; }
            if (Button(R(651, 405, 253, 51), "Frame report")) { OpenFrameReport(); return; }
            if (Button(R(376, 468, 528, 51), "Choose drill")) EndMatchView();
        }
    }
}
