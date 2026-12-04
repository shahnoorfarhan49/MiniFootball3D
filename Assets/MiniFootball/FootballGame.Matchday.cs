using System;
using UnityEngine;

namespace MiniFootball
{
    public sealed partial class FootballGame
    {
        static Texture2D Circle(bool outline)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                float edge = Mathf.Clamp01(31.5f - radius);
                if (outline) edge *= Mathf.Clamp01(radius - 27.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * edge));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static void Icon(Texture texture, Rect bounds, Color color)
        {
            Color original = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, texture);
            GUI.color = original;
        }

        void OpenTeams()
        {
            teamReturn = page;
            exhibition = season == null
                ? League.NewSeason("Riverside", 7, 0, 0, new[] { 42, 43, 45, 47, 46, 48 }, true)
                : CopySeason(season);
            if (season == null) exhibition.Format = MatchFormat.SixASide;
            friendlyHome = League.UserClub;
            friendlyAway = 0;
            feedback = "";
            page = ScreenPage.Teams;
        }

        void TeamSelect()
        {
            Label(R(52, 28, 900, 78), "Friendly match", title);
            if (Button(R(1060, 47, 165, 44), "Back")) { page = teamReturn; return; }
            TeamCard(52, true);
            TeamCard(654, false);
            Label(R(52, 624, 564, 32), "Friendly results are separate from your career.", normal, Muted);
            if (Button(R(646, 614, 248, 56), "Match tactics")) { OpenTactics(); return; }
            if (Button(R(914, 614, 311, 56), "Kick off", true))
            {
                var fixture = new Fixture { Home = friendlyHome, Away = friendlyAway };
                LaunchMatch(exhibition, fixture, friendlyHome, Competition.Exhibition);
            }
            Feedback(52, 670, 1000);
        }

        void TeamCard(float x, bool home)
        {
            int club = home ? friendlyHome : friendlyAway;
            Fill(R(x, 132, 571, 444), PanelColor);
            Color kit = ClubKit(exhibition, club);
            Fill(R(x, 132, 571, 8), kit);
            Label(R(x + 22, 160, 510, 33), home ? "Your team" : "Opponent", small, Muted);
            Crest(R(x + 28, 212, 108, 108), club == League.UserClub ? exhibition.Badge : club % 3, kit);
            Label(R(x + 151, 210, 405, 106), exhibition.Team(club), heading);
            int[] squad = League.Squad(exhibition, club);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 2; col++)
            {
                int id = squad[row * 2 + col];
                Label(R(x + 24 + col * 270, 335 + row * 43, 263, 36), RoleName(League.Players[id].Position) + "   " + exhibition.Player(id), small);
            }
            if (Button(R(x + 25, 495, 248, 50), "Previous club")) CycleTeam(home, -1);
            if (Button(R(x + 297, 495, 248, 50), "Next club")) CycleTeam(home, 1);
        }

        void CycleTeam(bool home, int delta)
        {
            int other = home ? friendlyAway : friendlyHome;
            int choice = ((home ? friendlyHome : friendlyAway) + delta + 8) % 8;
            if (choice == other) choice = (choice + delta + 8) % 8;
            if (home) friendlyHome = choice;
            else friendlyAway = choice;
        }

        void OpenTactics()
        {
            tacticsReturn = page;
            Season data = page == ScreenPage.Teams ? exhibition : season;
            draftFormat = data.Format;
            draftShape = data.Shape;
            draftDifficulty = data.Difficulty;
            feedback = "";
            page = ScreenPage.Tactics;
        }

        static readonly string[] FormatLabels = { "5v5 with substitute", "6v6" };
        static readonly string[] ShapeLabels = { "Balanced", "Compact", "Attacking" };
        static readonly string[] DifficultyLabels = { "Club", "Rookie", "Elite" };

        void TacticsScreen()
        {
            Label(R(115, 54, 970, 76), "Match tactics", title);
            Fill(R(115, 160, 1050, 378), PanelColor);
            draftFormat = (MatchFormat)ChoiceRow(199, "Team size", FormatLabels, (int)draftFormat);
            draftShape = (TacticalShape)ChoiceRow(281, "Formation", ShapeLabels, (int)draftShape);
            draftDifficulty = (FootballDifficulty)ChoiceRow(363, "Opponent difficulty", DifficultyLabels, (int)draftDifficulty);
            Label(R(145, 465, 990, 36), draftFormat == MatchFormat.SixASide ?
                "All six registered players start in six-a-side." : "Five players start. The sixth player is available as a substitute.", normal, Muted);
            if (Button(R(713, 567, 188, 53), "Cancel")) { page = tacticsReturn; return; }
            if (Button(R(918, 567, 247, 53), "Save tactics", true))
            {
                bool friendly = tacticsReturn == ScreenPage.Teams;
                var data = friendly ? exhibition : CopySeason(season);
                data.Format = draftFormat;
                data.Shape = draftShape;
                data.Difficulty = draftDifficulty;
                if (friendly || Persist(data)) page = tacticsReturn;
            }
            Feedback(115, 635, 1050);
        }

        int ChoiceRow(float y, string label, string[] options, int selected)
        {
            Label(R(145, y, 308, 52), label, normal, Muted);
            float w = 657f / options.Length;
            for (int i = 0; i < options.Length; i++)
                if (Button(R(473 + w * i, y, w - 9, 52), options[i], i == selected)) selected = i;
            return selected;
        }

        void SettingsPanel()
        {
            Label(R(115, 28, 920, 72), "Match settings", title);
            Fill(R(115, 116, 1050, 486), PanelColor);
            int preset = ChoiceRow(138, "Graphics quality", GraphicsPresets, MatchPresentation.Preset);
            if (preset != MatchPresentation.Preset) MatchPresentation.Preset = preset;
            int rate = ChoiceRow(211, "Frame rate limit", FrameLabels, MatchPresentation.FrameRate == 60 ? 1 : 0);
            int fps = rate == 0 ? 30 : 60;
            if (fps != MatchPresentation.FrameRate) MatchPresentation.FrameRate = fps;
            string[] resolutions = MatchPresentation.ResolutionLabels;
            int res = MatchPresentation.ResolutionIndex;
            if (resolutions.Length > 0)
            {
                res = Mathf.Clamp(res, 0, resolutions.Length - 1);
                int next = Stepper(284, "Resolution", resolutions[res], res, 0, resolutions.Length - 1);
                if (next != res) MatchPresentation.ResolutionIndex = next;
            }
            int height = Mathf.RoundToInt(MatchPresentation.CameraHeight);
            int selectedHeight = Stepper(357, "Broadcast camera height", height + " m", height, 10, 22);
            if (selectedHeight != height) MatchPresentation.CameraHeight = selectedHeight;
            int volume = Mathf.RoundToInt(MatchPresentation.AudioVolume * 10);
            int nextVolume = Stepper(430, "Stadium and menu volume", (volume * 10) + "%", volume, 0, 10);
            if (nextVolume != volume) MatchPresentation.AudioVolume = nextVolume * .1f;
            int replay = ChoiceRow(503, "Goal replays", ReplayLabels, MatchPresentation.Replays ? 1 : 0);
            if ((replay == 1) != MatchPresentation.Replays) MatchPresentation.Replays = replay == 1;
            if (Button(R(443, 625, 385, 49), "Laptop · Low / 720p / 30 FPS")) MatchPresentation.ApplyLaptopPreset();
            if (Button(R(115, 625, 297, 49), "Controls")) { OpenControls(); return; }
            if (Button(R(903, 625, 262, 49), settingsReturn == ScreenPage.Pause ? "Back to pause menu" : "Main menu", true)) page = settingsReturn;
        }

        static readonly string[] FrameLabels = { "30 FPS", "60 FPS" };
        static readonly string[] ReplayLabels = { "Off", "On" };

        int Stepper(float y, string label, string value, int index, int min, int max)
        {
            Label(R(145, y, 320, 52), label, normal, Muted);
            if (Button(R(473, y, 88, 52), "−", false, index > min)) return index - 1;
            Label(R(581, y, 414, 52), value, normal, Text, TextAnchor.MiddleCenter);
            if (Button(R(1033, y, 88, 52), "+", false, index < max)) return index + 1;
            return index;
        }

        void MatchHud()
        {
            if (match.IntroActive)
            {
                Fill(R(52, 442, 728, 188), Background);
                Fill(R(52, 442, 8, 188), Accent);
                Label(R(82, 460, 655, 32), CompetitionTitle + "    /    " + match.VenueName, small, Accent);
                Label(R(82, 498, 650, 53), MatchTeam(0), heading);
                Label(R(82, 551, 650, 53), MatchTeam(1), heading);
                Label(R(82, 602, 655, 24), FootballControls.Hint(FootballButton.GroundPass) + " to skip introduction", small, Muted);
                return;
            }
            Fill(R(35, 26, 424, 87), Background);
            Fill(R(35, 26, 6, 43), match.TeamColor(0));
            Fill(R(35, 70, 6, 43), match.TeamColor(1));
            Fill(R(378, 26, 81, 87), Accent);
            Label(R(53, 27, 310, 41), MatchTeam(0));
            Label(R(53, 70, 310, 41), MatchTeam(1));
            Label(R(378, 26, 81, 44), match.UserScore.ToString(), heading, Background, TextAnchor.MiddleCenter);
            Label(R(378, 69, 81, 44), match.OpponentScore.ToString(), heading, Background, TextAnchor.MiddleCenter);
            Fill(R(35, 113, 100, 32), RowColor);
            Label(R(35, 113, 100, 32), match.Clock, small, Text, TextAnchor.MiddleCenter);
            if (match.IsReplaying)
            {
                Fill(R(157, 113, 145, 32), RowColor);
                Label(R(157, 113, 145, 32), "Goal replay", small, Accent, TextAnchor.MiddleCenter);
                return;
            }
            if (!string.IsNullOrWhiteSpace(match.Notice))
            {
                Fill(R(477, 31, 518, 48), PanelColor);
                Label(R(487, 31, 498, 48), match.Notice, normal, Accent, TextAnchor.MiddleCenter);
            }
            Fill(R(35, 603, 341, 80), Background);
            int id = match.SelectedId;
            Label(R(51, 611, 55, 44), League.Players[id].Number.ToString("00"), heading, Accent);
            Label(R(108, 609, 251, 42), ActiveSeason.Player(id));
            Label(R(51, 655, 79, 21), match.ShotCharge > 0 ? "Power" : "Stamina", small, Muted);
            Fill(R(130, 662, 224, 6), RowColor);
            Fill(R(130, 662, 224 * (match.ShotCharge > 0 ? match.ShotCharge : match.Energy), 6), match.ShotCharge > 0 ? Alert : Accent);
            Radar(R(1031, 539, 212, 139));
        }

        void Radar(Rect box)
        {
            Fill(box, new Color(.04f,.10f,.12f,.84f));
            Rect field = R(box.x + 11, box.y + 10, box.width - 22, box.height - 20);
            Color line = new Color(.70f,.83f,.76f,.55f);
            Fill(R(field.x,field.y,field.width,1),line);
            Fill(R(field.x,field.yMax,field.width,1),line);
            Fill(R(field.x,field.y,1,field.height),line);
            Fill(R(field.xMax,field.y,1,field.height + 1),line);
            Fill(R(field.center.x,field.y,1,field.height),line);
            Icon(ring,R(field.center.x-14,field.center.y-14,28,28),line);
            Vector2 Map(Vector3 position) => new Vector2(
                Mathf.Lerp(field.xMax, field.x, Mathf.InverseLerp(-FootballArt.HalfLength,FootballArt.HalfLength,position.z)),
                Mathf.Lerp(field.yMax, field.y, Mathf.InverseLerp(-FootballArt.HalfWidth,FootballArt.HalfWidth,position.x)));
            for (int team = 0; team < 2; team++)
            for (int i = 0; i < match.SideSize; i++)
            {
                if (!match.OnPitch(team, i)) continue;
                Vector2 pt = Map(match.PlayerPosition(team, i));
                if (team == 0 && i == match.SelectedSlot) Icon(ring,R(pt.x-6,pt.y-6,12,12),Text);
                if (team == 0) Icon(disc,R(pt.x-3.5f,pt.y-3.5f,7,7),Accent);
                else Fill(R(pt.x-3,pt.y-3,6,6), Alert);
            }
            Vector2 ball = Map(match.BallPosition);
            Icon(disc,R(ball.x-3,ball.y-3,6,6),Color.white);
        }

        void MatchComparison(float x, float y, float width)
        {
            void Row(int row, string label, int left, int right)
            {
                float top = y + row * 36;
                Fill(R(x,top,width,31), RowColor);
                Label(R(x+12,top,80,31), left.ToString(), normal, Accent);
                Label(R(x+82,top,width-164,31), label, small, Muted, TextAnchor.MiddleCenter);
                Label(R(x+width-92,top,80,31), right.ToString(), normal, Text, TextAnchor.MiddleRight);
            }
            Row(0,"Possession %",match.Numbers.Possession(0),match.Numbers.Possession(1));
            Row(1,"Shots",match.Numbers.Shots(0),match.Numbers.Shots(1));
            Row(2,"Pass attempts",match.Numbers.Passes(0),match.Numbers.Passes(1));
            Row(3,"Completed passes",match.Numbers.Completions(0),match.Numbers.Completions(1));
            Row(4,"Fouls",match.Fouls(0),match.Fouls(1));
            Row(5,"Offsides",match.Offsides(0),match.Offsides(1));
            Row(6,"Yellow cards",match.YellowCards(0),match.YellowCards(1));
            Row(7,"Red cards",match.RedCards(0),match.RedCards(1));
        }

        void PausePanel()
        {
            Fill(R(0,0,1280,720),new Color(.02f,.06f,.07f,.86f));
            Label(R(74,34,1120,65),"Match paused",title);
            Fill(R(74,119,528,492),PanelColor);
            Fill(R(620,119,586,492),PanelColor);
            Label(R(97,140,483,40),MatchTeam(0),heading);
            Label(R(97,196,480,32), match.SideSize == 6 ? "Six-a-side · all six registered players start" :
                match.SubUsed ? "Substitution used" : "Send on " + ActiveSeason.Player(match.ReserveId), normal, Muted);
            if (match.SideSize == 5 && !match.SubUsed)
            {
                for (int slot = 1; slot < match.SideSize; slot++)
                    if (Button(R(97,248+slot*47-47,479,40),"Replace " + ActiveSeason.Player(match.StarterId(slot)),false,match.CanSub(slot))) match.Substitute(slot);
            }
            Label(R(97,451,480,36),"Pass   " + FootballControls.Hint(FootballButton.GroundPass),small,Muted);
            Label(R(97,489,480,36),"Hold to shoot   " + FootballControls.Hint(FootballButton.Shoot),small,Muted);
            Label(R(97,527,480,36),"Switch player   " + FootballControls.Hint(FootballButton.Switch),small,Muted);
            Label(R(646,140,535,40),"Match statistics",heading);
            Label(R(646,192,263,32),MatchTeam(0),small,Accent);
            Label(R(913,192,264,32),MatchTeam(1),small,Text,TextAnchor.MiddleRight);
            MatchComparison(646,241,532);
            if (confirmExit)
            {
                Label(R(75,626,565,60),"Leave this game and discard its current result?",normal,Alert);
                if (Button(R(680,629,235,54),"Keep playing",true)) { SetPause(false); return; }
                if (Button(R(935,629,270,54),"Leave match")) EndMatchView();
            }
            else
            {
                if (Button(R(74,628,269,54),"Resume",true)) { SetPause(false); return; }
                if (Button(R(357,628,240,54),"Match settings")) { OpenSettings(); return; }
                if (Button(R(611,628,331,54),"Frame timing")) { OpenFrameReport(); return; }
                if (Button(R(958,628,247,54),"Leave match")) confirmExit = true;
            }
        }

        void ResultsPanel()
        {
            Fill(R(0,0,1280,720),new Color(.02f,.06f,.07f,.88f));
            Fill(R(225,41,830,636),PanelColor);
            Label(R(252,62,775,33),CompetitionTitle,small,Accent,TextAnchor.MiddleCenter);
            Label(R(252,96,775,66),"Full time",title,Text,TextAnchor.MiddleCenter);
            Label(R(254,174,290,50),MatchTeam(0),normal,Accent,TextAnchor.MiddleRight);
            Label(R(558,162,164,74),ResultLine,heading,Text,TextAnchor.MiddleCenter);
            Label(R(738,174,291,50),MatchTeam(1));
            MatchComparison(285,245,710);
            if (Button(R(285,595,310,50),"Frame timing")) { OpenFrameReport(); return; }
            if (savedResult)
            {
                if (competition == Competition.Cup && match.UserScore == match.OpponentScore)
                    Label(R(270,540,740,36),"Drawn tie · cup replay required",normal,Alert,TextAnchor.MiddleCenter);
                if (Button(R(685,595,310,50),competition == Competition.Exhibition ? "Finish friendly" : "Return to club",true)) EndMatchView();
            }
            else
            {
                Feedback(315,544,670);
                if (Button(R(685,595,310,50),"Retry save",true)) CommitResult();
            }
        }
    }
}
