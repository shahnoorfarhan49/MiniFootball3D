using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MiniFootball
{
    public sealed partial class FootballGame : MonoBehaviour
    {
        [HideInInspector] public int GeneratedVersion;
        public Camera MatchCamera;
        public GameObject CharacterPrefab, BallPrefab;
        public Material HighlightMaterial;

        enum ScreenPage { Main, Arena, Create, Hub, Match, Pause, Result, Champion, Settings, Teams, Tactics, FrameReport, Controls }
        enum HubTab { Standings, Fixtures, Squad, Statistics, CareerDesk }

        static readonly Color Background = new Color32(12, 26, 31, 255);
        static readonly Color PanelColor = new Color32(21, 40, 45, 255);
        static readonly Color RowColor = new Color32(33, 54, 59, 255);
        static readonly Color Muted = new Color32(178, 199, 193, 255);
        static readonly Color Accent = new Color32(210, 244, 103, 255);
        static readonly Color Alert = new Color32(255, 182, 136, 255);
        static readonly Color Text = new Color32(244, 244, 229, 255);

        enum Competition { League, Cup, Exhibition }
        Competition competition;
        ScreenPage page, settingsReturn, teamReturn, tacticsReturn;
        Season exhibition;
        Season ActiveSeason => competition == Competition.Exhibition ? exhibition : season;
        int friendlyHome, friendlyAway;
        MatchFormat draftFormat;
        TacticalShape draftShape;
        FootballDifficulty draftDifficulty;
        static readonly string[] HubLabels = { "Table", "Fixtures", "Squad", "Players", "Club office" };
        Texture2D ring, disc;
        string CompetitionTitle => competition == Competition.Exhibition ? "Friendly" :
            competition == Competition.Cup ? "Club cup" : $"League  /  Round {match.Fixture.Round + 1}";
        string MatchTeam(int side) => ActiveSeason.Team(side == 0 ? match.ControlledClub : match.Opponent);
        static Color ClubKit(Season data, int club) => League.Kits[club == League.UserClub ? data.Primary : club];
        static Season CopySeason(Season data) => JsonUtility.FromJson<Season>(JsonUtility.ToJson(data));
        static readonly string[] GraphicsPresets = { "Low", "Medium", "High" };
        HubTab tab;
        Season season;
        Match match;
        string clubInput = "", feedback = "";
        int primary = 7, trim = 0, badge, selectedSlot = -1, fixtureRound, statsClub = League.UserClub;
        bool fictional, confirmReset, confirmExit, savedResult;
        bool ignoreFocusReturnInput;
        readonly List<int> selection = new List<int>();
        int[] lineup = Array.Empty<int>();
        GUIStyle normal, small, title, heading, button, field;
        Texture2D[] badgeTextures;
        string ResultLine => $"{match.UserScore}  –  {match.OpponentScore}";

        void Awake()
        {
            Time.timeScale = 1;
            FootballControls.Load();
            MatchPresentation.Initialize(MatchCamera);
            season = League.Load();
            SetBackdrop();
        }

        void OnDisable()
        {
            match?.Dispose();
            match = null;
            Time.timeScale = 1;
        }

        void Update()
        {
            if (!Application.isFocused) return;
            // The Input System synchronizes device state on focus return. Consume that frame
            // so a key used in another window cannot start a strike or confirm a binding.
            if (ignoreFocusReturnInput)
            {
                ignoreFocusReturnInput = false;
                return;
            }
            if (page == ScreenPage.Controls) { UpdateControls(); return; }
            bool back = FootballControls.Pressed(FootballButton.Pause);
            if (page == ScreenPage.FrameReport && back) { page = reportReturn; return; }
            if (page == ScreenPage.Arena && back) { page = ScreenPage.Main; return; }
            if (page == ScreenPage.Teams && back) { page = teamReturn; return; }
            if (page == ScreenPage.Tactics && back) { page = tacticsReturn; return; }
            if (page == ScreenPage.Settings && back)
            {
                page = settingsReturn;
                return;
            }
            if (page == ScreenPage.Match && back)
            {
                SetPause(true);
                return;
            }
            if (page == ScreenPage.Pause && back)
            {
                SetPause(false);
                return;
            }
            if (page != ScreenPage.Match) return;
            if (match.IsPractice)
            {
                if (FootballControls.Pressed(FootballButton.Retry)) { match.RetryPractice(); return; }
                if (match.PracticeComplete) return;
            }
            if (match.Finished)
            {
                Time.timeScale = 0;
                page = ScreenPage.Result;
                savedResult = false;
                CommitResult();
                return;
            }
            match.Input();
        }

        void FixedUpdate()
        {
            if (page == ScreenPage.Match) match.Tick(Time.fixedDeltaTime);
        }

        void LateUpdate()
        {
            if (page == ScreenPage.Match) match.UpdateCamera();
            CaptureFrame();
        }

        void SetBackdrop()
        {
            MatchCamera.transform.SetPositionAndRotation(new Vector3(-21, 18, -23), Quaternion.LookRotation(new Vector3(21, -18, 26)));
            MatchCamera.fieldOfView = 50;
        }

        bool Persist(Season data)
        {
            try
            {
                League.Save(data);
                season = data;
                feedback = "";
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                feedback = "Save failed. Check storage permissions and try again.";
                Debug.LogWarning(exception.Message);
                return false;
            }
        }

        void CommitResult()
        {
            if (competition == Competition.Exhibition) { savedResult = true; return; }
            var copy = CopySeason(season);
            if (competition == Competition.Cup)
            {
                if (!Career.FinishCup(copy, match.Fixture, match.UserScore, match.OpponentScore,
                        match.Appearances, match.Goals, match.Assists))
                {
                    feedback = "This cup fixture no longer matches the saved bracket.";
                    return;
                }
            }
            else
                League.FinishRound(copy, copy.Next, match.UserScore, match.OpponentScore, match.Appearances, match.Goals, match.Assists);
            savedResult = Persist(copy);
        }

        void OpenEditor()
        {
            clubInput = "";
            primary = 7; trim = 0; badge = 0; selectedSlot = -1; fictional = true;
            draftFormat = MatchFormat.SixASide;
            selection.Clear();
            lineup = Array.Empty<int>();
            feedback = "";
            confirmReset = false;
            page = ScreenPage.Create;
        }

        void OpenHub()
        {
            tab = HubTab.Standings;
            fixtureRound = season.Next?.Round ?? 6;
            statsClub = League.UserClub;
            lineup = (int[])season.Squad.Clone();
            selectedSlot = -1;
            confirmReset = false;
            page = ScreenPage.Hub;
        }

        void StartMatch()
        {
            if (season.Next == null) return;
            LaunchMatch(season, season.Next, League.UserClub, Competition.League);
        }

        void StartCupMatch(Fixture fixture) => LaunchMatch(season, fixture, League.UserClub, Competition.Cup);

        void LaunchMatch(Season data, Fixture fixture, int controlledClub, Competition kind)
        {
            if (GeneratedVersion < 3 || !CharacterPrefab || !BallPrefab || !MatchCamera || !GetComponent<MatchAudio>() ||
                !CharacterPrefab.GetComponent<FootballMotion>())
            {
                feedback = "Regenerate this scene with MiniFootball > Build Complete Game in the Editor.";
                return;
            }
            feedback = "";
            competition = kind;
            frameHistory.Reset();
            match = new Match(data, fixture, CharacterPrefab, BallPrefab, MatchCamera, HighlightMaterial, controlledClub);
            Time.timeScale = 1;
            page = ScreenPage.Match;
        }

        void SetPause(bool paused)
        {
            match.ClearInput();
            confirmExit = false;
            page = paused ? ScreenPage.Pause : ScreenPage.Match;
            Time.timeScale = paused ? 0 : 1;
        }

        void EndMatchView()
        {
            match.Dispose();
            match = null;
            Time.timeScale = 1;
            SetBackdrop();
            if (competition == Competition.Exhibition) { page = teamReturn; exhibition = null; }
            else
            {
                OpenHub();
                if (competition == Competition.Cup) tab = HubTab.CareerDesk;
            }
            competition = Competition.League;
        }

        void InitStyles()
        {
            normal = new GUIStyle(GUI.skin.label) { fontSize = 18, clipping = TextClipping.Clip };
            small = new GUIStyle(normal) { fontSize = 14 };
            heading = new GUIStyle(normal) { fontSize = 26, fontStyle = FontStyle.Bold };
            title = new GUIStyle(heading) { fontSize = 54 };
            button = new GUIStyle(normal) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16 };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 22, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 12, 0, 0) };
            field.normal.textColor = Text;
            field.focused.textColor = Text;
            disc = Circle(false); ring = Circle(true);
            badgeTextures = Enumerable.Range(0, League.Badges.Length).Select(BuildBadge).ToArray();
        }

        static Texture2D BuildBadge(int pattern)
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (2f * x / (size - 1)) - 1, ny = (2f * y / (size - 1)) - 1;
                bool inside = pattern == 0 ? Mathf.Abs(nx) + Mathf.Abs(ny) < .91f :
                    pattern == 1 ? ny > -.91f && ny < .83f && Mathf.Abs(nx) < Mathf.Lerp(.13f, .78f, Mathf.Clamp01((ny + .92f) * 1.3f)) :
                    nx * nx + ny * ny < .78f;
                if (!inside) continue;
                bool slash = Mathf.Abs(nx - ny * .62f) < .14f || (ny > .38f && Mathf.Abs(nx) < .37f);
                pixels[y * size + x] = slash ? new Color32(86, 104, 108, 255) : new Color32(255, 255, 255, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        void OnDestroy()
        {
            MatchPresentation.Shutdown();
            if (disc) Destroy(disc);
            if (ring) Destroy(ring);
            if (badgeTextures == null) return;
            foreach (Texture2D texture in badgeTextures) Destroy(texture);
        }

        static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);
        static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Label(Rect rect, string text, GUIStyle style = null, Color? color = null, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            style ??= normal;
            style.alignment = alignment;
            style.normal.textColor = color ?? Text;
            GUI.Label(rect, text, style);
        }

        bool Button(Rect rect, string label, bool highlight = false, bool enabled = true)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, !enabled ? PanelColor : highlight ? (hover ? Color.Lerp(Accent, Color.white, .2f) : Accent) :
                hover ? Color.Lerp(RowColor, Muted, .19f) : RowColor);
            button.normal.textColor = !enabled ? Muted : highlight ? Background : Text;
            button.hover.textColor = button.normal.textColor;
            button.active.textColor = button.normal.textColor;
            button.normal.background = null;
            if (enabled && hover) Fill(R(rect.x, rect.y, 3, rect.height), highlight ? Background : Accent);
            using (new GuiEnabled(enabled))
            {
                if (!GUI.Button(rect, label, button)) return false;
                MatchAudio.Menu();
                return true;
            }
        }

        readonly struct GuiEnabled : IDisposable
        {
            readonly bool old;
            public GuiEnabled(bool value) { old = GUI.enabled; GUI.enabled = old && value; }
            public void Dispose() => GUI.enabled = old;
        }

        void Crest(Rect rect, int pattern, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, badgeTextures[pattern], ScaleMode.ScaleToFit, true);
            GUI.color = old;
        }

        void OnGUI()
        {
            // Live overlays only draw. The drill result card also accepts button clicks.
            if (page == ScreenPage.Match && !(match.IsPractice && match.PracticeComplete) &&
                Event.current.type != EventType.Repaint) return;
            if (normal == null) InitStyles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            bool overlay = page == ScreenPage.Match || page == ScreenPage.Pause || page == ScreenPage.Result;
            if (!overlay)
                Fill(R(0, 0, Screen.width, Screen.height), page == ScreenPage.Main ? new Color(.03f,.08f,.095f,.28f) : Background);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2), Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                switch (page)
                {
                    case ScreenPage.Main: MainMenu(); break;
                    case ScreenPage.Teams: TeamSelect(); break;
                    case ScreenPage.Tactics: TacticsScreen(); break;
                    case ScreenPage.Controls: ControlsPanel(); break;
                    case ScreenPage.Settings: SettingsPanel(); break;
                    case ScreenPage.Create: CreateClub(); break;
                    case ScreenPage.Hub: Hub(); break;
                    case ScreenPage.Arena: ArenaMenu(); break;
                    case ScreenPage.Match: if (match.IsPractice) PracticeHud(); else MatchHud(); break;
                    case ScreenPage.Pause: if (match.IsPractice) PracticePause(); else PausePanel(); break;
                    case ScreenPage.Result: ResultsPanel(); break;
                    case ScreenPage.FrameReport: FrameReportPanel(); break;
                    case ScreenPage.Champion: Champion(); break;
                }
            }
            finally { GUI.matrix = old; }
        }

        void MainMenu()
        {
            Fill(R(0, 0, 575, 720), Background);
            Fill(R(575, 0, 5, 720), Accent);
            Label(R(60, 75, 450, 42), "Match centre", heading, Accent);
            Label(R(56, 138, 515, 85), "MiniFootball", title);
            if (confirmReset)
            {
                Label(R(60, 260, 480, 45), "Start a new season?", heading);
                Label(R(61, 307, 470, 50), "Your current league results will be replaced.", normal, Muted);
                if (Button(R(60, 384, 446, 56), "Keep current club", true))
                {
                    if (Persist(League.RenewSeason(season))) OpenHub();
                    return;
                }
                if (Button(R(60, 453, 446, 48), "Create another club")) { OpenEditor(); return; }
                if (Button(R(60, 515, 446, 48), "Cancel")) confirmReset = false;
                Feedback(60, 584, 460);
                return;
            }
            string summary = season == null ? "Create a club and enter the league." :
                season.ClubName + "   /   " + (season.Next == null ? "Season complete" : $"Round {season.Next.Round + 1} of 7");
            Label(R(60, 232, 500, 50), summary, normal, Muted);
            if (Button(R(60, 320, 445, 60), season == null ? "Create club" : "Continue career", true))
            {
                if (season == null) OpenEditor(); else OpenHub();
                return;
            }
            if (Button(R(60, 396, 445, 52), "Friendly match")) { OpenTeams(); return; }
            if (Button(R(60, 461, 445, 52), "Match settings")) { OpenSettings(); return; }
            if (Button(R(60, 526, 445, 52), "Practice arena")) { feedback = ""; page = ScreenPage.Arena; return; }
            if (season != null && Button(R(60, 602, 445, 44), "New season")) confirmReset = true;
        }

        void OpenSettings()
        {
            settingsReturn = page;
            page = ScreenPage.Settings;
        }

        void CreateClub()
        {
            Label(R(52, 36, 840, 66), "Create your club", title);
            if (Button(R(1080, 59, 145, 40), "Main Menu")) { page = ScreenPage.Main; return; }
            Fill(R(52, 128, 350, 485), PanelColor);
            Fill(R(418, 128, 365, 485), PanelColor);
            Fill(R(799, 128, 426, 485), PanelColor);

            Label(R(72, 147, 310, 30), "Club identity", heading);
            GUI.SetNextControlName("ClubName");
            clubInput = GUI.TextField(R(72, 193, 310, 45), clubInput, 24, field);
            if (string.IsNullOrWhiteSpace(clubInput) && GUI.GetNameOfFocusedControl() != "ClubName")
                Label(R(86, 193, 280, 45), "Enter club name", small, Muted);
            Crest(R(189, 250, 76, 76), badge, League.Kits[primary]);
            for (int i = 0; i < League.Badges.Length; i++)
                if (Button(R(72 + i * 104, 336, 99, 36), League.Badges[i], badge == i)) badge = i;
            Palette(386, "Primary jersey color", ref primary);
            Palette(457, "Trim and shorts color", ref trim);
            if (Button(R(72, 540, 310, 42), fictional ? "Player names: Fictional" : "Player names: Real", fictional)) fictional = !fictional;

            Label(R(438, 147, 310, 30), "Selection pool", heading);
            Label(R(438, 185, 310, 24), $"{selection.Count} of 6 selected", small, Accent);
            for (int i = 0; i < 8; i++)
            {
                int id = 42 + i;
                Footballer player = League.Players[id];
                bool chosen = selection.Contains(id);
                string name = fictional ? player.FictionalName : player.Name;
                if (!Button(R(438, 218 + i * 46, 325, 39), $"{(chosen ? "✓" : "+")}   {name}  ·  {RoleName(player.Position)}", chosen,
                    chosen || selection.Count < 6)) continue;
                if (chosen) selection.Remove(id); else selection.Add(id);
                lineup = selection.OrderBy(item => League.Players[item].Position).ToArray();
                selectedSlot = -1;
                feedback = "";
            }

            Label(R(819, 147, 380, 30), draftFormat == MatchFormat.SixASide ? "Starting six" : "Starting five & reserve", heading);
            Label(R(819, 185, 380, 24), "Select two rows to swap their places.", small, Muted);
            Lineup(819, 218, 385, id => fictional ? League.Players[id].FictionalName : League.Players[id].Name);
            Label(R(819, 505, 385, 24), "First five slots require a keeper, defender, mid and forward.", small, Muted);
            if (Button(R(819, 543, 186, 40), "5v5 + reserve", draftFormat == MatchFormat.FiveASide)) draftFormat = MatchFormat.FiveASide;
            if (Button(R(1013, 543, 191, 40), "6v6", draftFormat == MatchFormat.SixASide)) draftFormat = MatchFormat.SixASide;

            bool valid = League.ValidSquad(lineup) && !string.IsNullOrWhiteSpace(clubInput) && primary != trim;
            if (Button(R(934, 635, 291, 50), "Start season", true, valid))
            {
                var created = League.NewSeason(clubInput.Trim(), primary, trim, badge, lineup, fictional);
                created.Format = draftFormat;
                if (Persist(created)) OpenHub();
            }
            if (selection.Count == 6 && !League.ValidSquad(lineup) && feedback.Length == 0)
                Label(R(52, 641, 850, 32), "Adjust the starting positions or select a different squad.", small, Alert);
            else if (primary == trim && feedback.Length == 0)
                Label(R(52, 641, 850, 32), "Choose different primary and trim colors.", small, Alert);
            else Feedback(52, 641, 850);
        }

        void Palette(float y, string caption, ref int color)
        {
            Label(R(72, y, 310, 24), caption, small, Muted);
            for (int i = 0; i < League.Kits.Length; i++)
            {
                Rect swatch = R(72 + 38 * i, y + 28, 32, 26);
                Fill(swatch, League.Kits[i]);
                if (color == i) Label(swatch, "✓", small, FootballArt.Ink, TextAnchor.MiddleCenter);
                if (GUI.Button(swatch, GUIContent.none, GUIStyle.none))
                {
                    color = i;
                    MatchAudio.Menu();
                }
            }
        }

        static string RoleName(Role role) => role switch
        {
            Role.Keeper => "GK", Role.Defender => "DEF", Role.Midfielder => "MID", _ => "FWD"
        };

        void Lineup(float x, float y, float w, Func<int, string> playerName)
        {
            for (int i = 0; i < 6; i++)
            {
                if (i >= lineup.Length)
                {
                    Fill(R(x, y + i * 46, w, 39), RowColor);
                    Label(R(x + 12, y + i * 46, w - 24, 39), SlotName(i) + "   —", small, Muted);
                    continue;
                }
                Footballer player = League.Players[lineup[i]];
                if (!Button(R(x, y + i * 46, w, 39), $"{SlotName(i)}   #{player.Number}  {playerName(player.Id)}   {RoleName(player.Position)}", selectedSlot == i)) continue;
                if (selectedSlot < 0) selectedSlot = i;
                else
                {
                    (lineup[selectedSlot], lineup[i]) = (lineup[i], lineup[selectedSlot]);
                    selectedSlot = -1;
                }
            }
        }

        string SlotName(int slot) => slot == 0 ? "GK" :
            slot == 5 && (page == ScreenPage.Create ? draftFormat : season.Format) == MatchFormat.FiveASide ? "SUB" : $"{slot + 1:00}";

        void Hub()
        {
            Crest(R(52, 37, 64, 64), season.Badge, League.Kits[season.Primary]);
            Label(R(128, 39, 770, 61), season.ClubName, title);
            if (Button(R(1080, 52, 145, 43), "Main Menu")) { page = ScreenPage.Main; return; }
            if (Button(R(749, 52, 147, 43), "Friendly")) { OpenTeams(); return; }
            if (Button(R(911, 52, 152, 43), "Tactics")) { OpenTactics(); return; }
            for (int i = 0; i < HubLabels.Length; i++)
            {
                if (!Button(R(52 + 236 * i, 128, 225, 44), HubLabels[i], (int)tab == i)) continue;
                if ((HubTab)i == HubTab.Squad && tab != HubTab.Squad)
                {
                    lineup = (int[])season.Squad.Clone();
                    selectedSlot = -1;
                }
                tab = (HubTab)i;
                feedback = "";
            }
            Fill(R(52, 190, 1173, 423), PanelColor);

            switch (tab)
            {
                case HubTab.CareerDesk: CareerPanel(); break;
                case HubTab.Standings: Standings(); break;
                case HubTab.Fixtures: Fixtures(); break;
                case HubTab.Squad: Squad(); break;
                case HubTab.Statistics: Statistics(); break;
            }

            Fixture next = season.Next;
            if (next == null)
            {
                if (Button(R(914, 634, 311, 51), "Champion Celebration", true)) page = ScreenPage.Champion;
            }
            else
            {
                int opponent = next.Home == League.UserClub ? next.Away : next.Home;
                Label(R(56, 634, 720, 51), $"Round {next.Round + 1} of 7  /  vs {season.Team(opponent)}", heading);
                if (Button(R(914, 634, 311, 51), "Play Next Match", true)) StartMatch();
                if (tab != HubTab.Squad) Feedback(56, 681, 1140);
            }
        }

        void Standings()
        {
            string[] labels = { "P", "W", "D", "L", "GF", "GA", "GD", "PTS" };
            Label(R(110, 206, 420, 34), "Club", small, Muted);
            for (int i = 0; i < labels.Length; i++) Label(R(580 + 74 * i, 206, 67, 34), labels[i], small, Muted, TextAnchor.MiddleCenter);
            Standing[] table = League.Table(season);
            for (int i = 0; i < table.Length; i++)
            {
                Standing row = table[i];
                float y = 242 + i * 44;
                Fill(R(66, y, 1145, 39), row.Club == League.UserClub ? new Color32(37, 68, 73, 255) : RowColor);
                Label(R(80, y, 42, 39), (i + 1).ToString(), small, row.Club == League.UserClub ? Accent : Muted);
                Label(R(128, y, 430, 39), season.Team(row.Club));
                int[] numbers = { row.Played, row.Won, row.Drawn, row.Lost, row.For, row.Against, row.Difference, row.Points };
                for (int j = 0; j < numbers.Length; j++)
                    Label(R(580 + 74 * j, y, 67, 39), numbers[j].ToString(), normal, j == 7 ? Accent : Text, TextAnchor.MiddleCenter);
            }
        }

        void Fixtures()
        {
            for (int i = 0; i < 7; i++)
                if (Button(R(75 + i * 160, 209, 148, 39), $"Round {i + 1}", fixtureRound == i)) fixtureRound = i;
            int index = 0;
            foreach (Fixture f in season.Fixtures.Where(f => f.Round == fixtureRound))
            {
                float y = 268 + 70 * index++;
                bool own = f.Home == League.UserClub || f.Away == League.UserClub;
                Fill(R(75, y, 1126, 55), own ? new Color32(37, 68, 73, 255) : RowColor);
                Label(R(94, y, 412, 55), season.Team(f.Home), normal, Text, TextAnchor.MiddleRight);
                Label(R(517, y, 241, 55), f.Played ? $"{f.HomeGoals}  –  {f.AwayGoals}" : "vs", heading, own ? Accent : Text, TextAnchor.MiddleCenter);
                Label(R(772, y, 410, 55), season.Team(f.Away));
            }
        }

        void Squad()
        {
            Label(R(75, 207, 520, 34), season.Format == MatchFormat.SixASide ? "Starting six" : "Starting five & substitute", heading);
            Lineup(75, 254, 514, season.Player);
            Label(R(620, 208, 570, 34), "Free agents", heading);
            int j = 0;
            foreach (int id in Enumerable.Range(42, 8).Except(season.Squad))
            {
                float y = 255 + j++ * 49;
                Fill(R(620, y, 570, 41), RowColor);
                Label(R(637, y, 536, 41), season.Player(id) + "   ·   " + RoleName(League.Players[id].Position), normal, Muted);
            }
            Label(R(620, 371, 570, 29), "Select two roster rows to swap their places.", small, Muted);
            Label(R(620, 406, 570, 29), "First five slots require a keeper, defender, mid and forward.", small, Muted);
            bool dirty = !lineup.SequenceEqual(season.Squad);
            if (Button(R(620, 454, 239, 44), "Save Lineup", true, dirty && League.ValidSquad(lineup)))
            {
                var copy = JsonUtility.FromJson<Season>(JsonUtility.ToJson(season));
                copy.Squad = (int[])lineup.Clone();
                if (Persist(copy)) feedback = "Lineup saved.";
            }
            if (Button(R(873, 454, 237, 44), "Reset changes", false, dirty))
            {
                lineup = (int[])season.Squad.Clone();
                selectedSlot = -1;
                feedback = "";
            }
            Label(R(620, 523, 570, 28), feedback, small, feedback == "Lineup saved." ? Accent : Alert);
        }

        void Statistics()
        {
            if (Button(R(75, 207, 65, 40), "<")) statsClub = (statsClub + 8) % 9;
            if (Button(R(482, 207, 65, 40), ">")) statsClub = (statsClub + 1) % 9;
            Label(R(153, 207, 314, 40), statsClub == 8 ? "Free agents" : season.Team(statsClub), heading, Text, TextAnchor.MiddleCenter);
            string[] columns = { "POS", "SPD", "SHO", "PAS", "DEF", "STA", "GK", "APP", "G", "A" };
            float start = 430, step = 76;
            for (int i = 0; i < columns.Length; i++) Label(R(start + step * i, 254, step, 32), columns[i], small, Muted, TextAnchor.MiddleCenter);
            int[] players = statsClub == 8 ? Enumerable.Range(42, 8).Except(season.Squad).ToArray() : League.Squad(season, statsClub);
            for (int i = 0; i < players.Length; i++)
            {
                Footballer p = Career.Player(season, players[i]);
                float y = 289 + 49 * i;
                Fill(R(75, y, 1126, 42), RowColor);
                Label(R(90, y, 325, 42), $"#{p.Number}   {season.Player(p.Id)}");
                string[] values = { RoleName(p.Position), p.Speed.ToString(), p.Shooting.ToString(), p.Passing.ToString(), p.Defending.ToString(),
                    p.Stamina.ToString(), p.Goalkeeping.ToString(), season.Appearances[p.Id].ToString(), season.Goals[p.Id].ToString(), season.Assists[p.Id].ToString() };
                for (int n = 0; n < values.Length; n++) Label(R(start + n * step, y, step, 42), values[n], small, n >= 7 ? Accent : Text, TextAnchor.MiddleCenter);
            }
        }

        void Champion()
        {
            Standing winner = League.Table(season)[0];
            for (int i = 0; i < 84; i++)
            {
                float x = (i * 113) % 1280;
                float y = Mathf.Repeat((i * 193) % 720 + Time.unscaledTime * (27 + i % 6 * 10), 720);
                Fill(R(x, y, 4 + i % 6, 7 + i % 3), League.Kits[i % League.Kits.Length]);
            }
            Fill(R(288, 96, 704, 528), PanelColor);
            int pattern = winner.Club == League.UserClub ? season.Badge : winner.Club % 3;
            Color color = League.Kits[winner.Club == League.UserClub ? season.Primary : winner.Club];
            Crest(R(552, 124, 176, 176), pattern, color);
            Label(R(312, 311, 656, 45), "League Champion", heading, Accent, TextAnchor.MiddleCenter);
            Label(R(312, 367, 656, 68), season.Team(winner.Club), title, Text, TextAnchor.MiddleCenter);
            Label(R(312, 449, 656, 31), $"{winner.Points} points  ·  {winner.Won} wins  ·  {winner.For} goals", normal, Muted, TextAnchor.MiddleCenter);
            if (Button(R(459, 537, 362, 45), "Back to Standings", true)) OpenHub();
        }

        void Feedback(float x, float y, float width)
        {
            if (!string.IsNullOrEmpty(feedback)) Label(R(x, y, width, 30), feedback, small, Alert);
        }
    }
}
