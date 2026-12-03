# MiniFootball3D v3

MiniFootball is a single-player football game for Windows. Play a three-minute friendly, take a custom club through a seven-game league season, or enter the eight-club knockout cup. The project uses Unity **6000.5.8f1**, URP and the Unity Input System.

## Open the game

1. Open branch `codex/minifootball-v3` in Unity **6000.5.8f1** and allow package import and script compilation to finish.
2. Save open scene edits. Choose **MiniFootball > Build Complete Game**, including when upgrading a v2 checkout. Run **MiniFootball > Validate Generated Game** and check the Console.
3. Open `Assets/MiniFootballGenerated/MiniFootball.unity`, enter Play Mode and click the Game view. To run standalone, activate Windows in **File > Build Profiles**, confirm that the generated scene is first and choose **Build and Run**.

The builder owns `Assets/MiniFootballGenerated`. Keep authored assets outside it. The rigged FBX and six original audio clips are included. Their procedural sources are [the Blender character generator](Tools/Art/build_athlete.py) and [the audio synthesizer](Tools/Audio/synthesize.py). [Player model preview rendered in Blender](Docs/Footballer.jpg)

## Choose a match

- **Friendly** lets you choose two different clubs and control the home team. The result stays outside career progression.
- **League** includes seven AI clubs plus your custom club. Draft six players from eight candidates. Each league round comprises one user-played fixture and three simulated AI fixtures. Wins earn three points, draws one. Goal difference and goals scored break points ties.
- **Tactics** selects five-a-side with one substitute or six-a-side with all six registered players on the pitch. Keep a goalkeeper in slot one and a defender, midfielder and forward in the starting five. Choose Balanced, Compact or Attacking shape and Rookie, Club or Elite opponent difficulty.
- **Career** includes a match ledger, wages and receipts, paid training, player experience, free-agent exchanges and the club cup. Exchange one registered player for one free agent while keeping a valid lineup. Cup draws give the user a playable replay. AI-only ties resolve through simulation.

**Continue Game** loads the existing club, roster, fixtures and player stats. Existing v2 saves start with their five-a-side format. Completing a fixture saves its result. Leaving early discards that fixture’s in-progress play. Keep a copy of your previous save if you plan to test upgrades or replace your club.

## Controls

| Input | Action |
| --- | --- |
| WASD | Move and aim relative to the broadcast camera |
| Shift | Sprint while stamina permits |
| J / U / I | Ground pass / through pass / lofted pass |
| K | Tap to shoot or hold and release for power. Challenge for a header near a high, loose ball. |
| C + release K | Apply bend to a shot |
| Space / E | With possession, roll the ball sideways / knock it ahead. Space also skips the match introduction. |
| L / Q | Attempt a tackle / switch player |
| Esc | Pause or resume. Review match statistics, adjust settings or use the five-a-side substitute. |

Throw-ins, corners and goal kicks depend on where the whole ball crossed the line and who touched it last. Late or dangerous challenges can award a free kick, penalty, caution or dismissal. In six-a-side, offside position is assessed at delivery and penalized when the flagged player touches the ball. Direct throw-ins, corners and goal kicks are exempt.

Match Settings includes Low, Medium and High presets, 30 or 60 FPS caps, output resolution, broadcast height, replay and audio volume. Test output resolution in the Windows standalone player.

## Validation

Run `dotnet run --project Tests/League/LeagueChecks.csproj -c Release` for the standalone C# regressions. Unity compilation, runtime asset validation, match feel and Intel UHD frame times require local testing. [V3 audit, Windows acceptance and performance checklist](Docs/Version3Validation.md)
