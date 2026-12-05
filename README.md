# MiniFootball3D v3

MiniFootball is a single-player football game for Windows. Play a three-minute friendly, take a custom club through a seven-game league season, or enter the eight-club knockout cup. The project uses Unity **6000.5.8f1**, URP and the Unity Input System.

## Open the game

1. Open branch `codex/minifootball-v3` in Unity **6000.5.8f1** and allow package import and script compilation to finish.
2. Save open scene edits. Choose **MiniFootball > Build Complete Game**, including when updating a previously generated v2 or v3 scene. Run **MiniFootball > Validate Generated Game** and check the Console.
3. Open `Assets/MiniFootballGenerated/MiniFootball.unity`, enter Play Mode and click the Game view. To run standalone, activate Windows in **File > Build Profiles**, confirm that the generated scene is first and choose **Build and Run**.

The builder owns `Assets/MiniFootballGenerated`. Keep authored assets outside it. The rigged FBX and six original audio clips are included. Their procedural sources are [the Blender character generator](Tools/Art/build_athlete.py) and [the audio synthesizer](Tools/Audio/synthesize.py). [Player model preview rendered in Blender](Docs/Footballer.jpg)

## Choose a match

- **Practice arena** works before club creation. Receive a feed from the side and turn through a gate, lead a moving target with a pass between the posts, or finish against the match goalkeeper. Retry immediately from the pitch. Attempts use a temporary squad and leave your league save alone.
- **Friendly** lets you choose two different clubs and control the home team. The result stays outside career progression.
- **League** includes seven AI clubs plus your custom club. Draft six players from eight candidates. Each league round comprises one user-played fixture and three simulated AI fixtures. Wins earn three points, draws one. Goal difference and goals scored break points ties.
- **Tactics** selects five-a-side with one substitute or six-a-side with all six registered players on the pitch. Keep a goalkeeper in slot one and a defender, midfielder and forward in the starting five. Choose Balanced, Compact or Attacking shape and Rookie, Club or Elite opponent difficulty.
- **Career** includes a match ledger, wages and receipts, paid training, player experience, free-agent exchanges and the club cup. Exchange one registered player for one free agent while keeping a valid lineup. Cup draws give the user a playable replay. AI-only ties resolve through simulation.

**Continue Game** loads the existing club, roster, fixtures and player stats. Existing v2 saves start with their five-a-side format. Completing a fixture saves its result. Leaving early discards that fixture’s in-progress play. Keep a copy of your previous save if you plan to test upgrades or replace your club.

## Controls

Use the mouse for menus. On the pitch, either device can control the same player. The gamepad column uses Xbox-style labels.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move and aim relative to the broadcast camera | WASD | Left stick |
| Sprint | Shift | RT |
| Ground, through or lofted pass | J / U / I | A / Y / X |
| Shoot (hold for power, release to strike) or challenge for a header | K | B |
| Bend a shot | Hold C on release | Hold RB on release |
| Roll the ball sideways or knock it ahead | Space / E | Right stick click / Left stick click |
| Tackle or switch player | L / Q | LT / LB |
| Pause or resume | Esc | Menu / Start |
| Retry the current drill | R | D-pad down |

In **Match settings → Controls**, remap keyboard keys or gamepad buttons, set the stick deadzone, and choose Manual, Semi or Assisted passing. Binding an occupied button swaps the two actions. With Manual, the pass follows your aim or facing. With assistance, aiming toward a teammate lets the pass follow their run. An empty lane still lets you play into space.

Before receiving the ball, aim toward your next touch. Ease off sprint to cushion a fast delivery. Sprinting into a tight turn under pressure can leave the ball free. After releasing a short pass, watch the passer for a return run and the defenders for an interception.

Throw-ins, corners and goal kicks depend on where the whole ball crossed the line and who touched it last. Late or dangerous challenges can award a free kick, penalty, caution or dismissal. In six-a-side, offside position is assessed at delivery and penalized when the flagged player touches the ball. Direct throw-ins, corners and goal kicks are exempt.

Match Settings includes Low, Medium and High presets, 30 or 60 FPS caps, output resolution, broadcast height, replay and audio volume. Choose **Laptop · Low / 720p / 30 FPS** to apply the target profile in one step. Pause a match or open its full-time screen and select **Frame timing** to inspect the measured frame intervals and export them as CSV. The output resolution takes effect in the Windows standalone player.

## Validation

Run `dotnet run --project Tests/League/LeagueChecks.csproj -c Release` for the standalone C# regressions. Unity compilation, runtime asset validation, match feel and Intel UHD frame times require local testing. [V3 audit, Windows acceptance and performance checklist](Docs/Version3Validation.md)
