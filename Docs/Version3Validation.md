# MiniFootball3D v3 validation

## Upgrade baseline

Draft PR #2 at `819fdad` supplied the playable five-a-side game, six-player squads, league save, camera/replays and 21-bone athlete. V3 uses that branch and adds a six-on-field format alongside the original five starters and one substitute. League matches, cup fixtures and friendlies use the match engine. The competitions have separate result settlement paths. The scene builder generates runtime assets from the included FBX, materials, meshes, animation curves and audio.

| System | Implementation to inspect |
| --- | --- |
| Save, roster, finances and progression | `League.cs`, `Career.cs`, `FootballGame.Career.cs` |
| Match, tactics and measured statistics | `Match.cs`, `FootballTactics.cs`, `MatchTactics.cs`, `MatchNumbers.cs` |
| Ball delivery, skill actions and officiating | `BallDelivery.cs`, `MatchSkills.cs`, `MatchRules.cs`, `MatchReferee.cs` |
| Player model and animation | `Tools/Art/build_athlete.py`, `AthleteAppearance.cs`, `FootballMotion.cs`, `Editor/AthleteModel.cs`, `Editor/FootballAnimatorBuilder.cs` |
| First touch, passing assistance and input | `BallControl.cs`, `MatchSkills.cs`, `ControlMapping.cs`, `FootballControls.cs`, `FootballGame.Controls.cs` |
| Practice drills, timing and feedback | `PracticeRules.cs`, `MatchPractice.cs`, `FootballGame.Practice.cs`, `FrameHistory.cs`, `FootballGame.Performance.cs` |
| Venue, camera, settings, sound and UI | `FootballArt.cs`, `VenueAtmosphere.cs`, `BroadcastCamera.cs`, `MatchPresentation.cs`, `MatchAudio.cs`, `FootballGame*.cs` |

## Cloud verification

All ten .NET 8 Release regression groups passed on the practice update at `d43326f`. They cover league and save compatibility, boundaries, tactics, discipline, ball delivery and statistics, career progression, input mapping, first touch and directional passing, drill outcomes and frame timing. The standalone suite also passed at each of the seven incremental code commits since `69e5b8f`. Static checks parsed 46 C# files and found 64 unique Unity asset GUIDs. A geometry check of the generated crowd counted 617 spectators across four stands, with 13,574 triangles in the near tier and 2,468 in the far tier. In the earlier v3 asset check, Blender reimported the 21-bone FBX, including body meshes of 6,209 and 2,995 triangles. All six original PCM clips decoded successfully.

To measure the six-a-side tactical planner alone, run `dotnet run --project Tests/League/LeagueChecks.csproj -c Release -- --profile`. After 5,000 warm-up decisions, one Linux cloud run at the practice update took 203.0 ms for 50,000 decisions and allocated zero managed bytes on the measured thread. This measurement covers the CPU planner only. The Windows full-game frame-time and memory checks follow below.

## Windows acceptance

Use Unity **6000.5.8f1** and a copy of the existing season at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\MiniFootball3D\mini-football-season.json`. Record the Git commit, Unity version, GPU and driver, installed RAM, preset and output resolution with each run.

| Check | Procedure and expected outcome |
| --- | --- |
| Compile and regenerate | Open over a v2 checkout, allow import, run **Build Complete Game** and **Validate Generated Game** twice. Inspect the Console and active Windows build scene list. The game should open with valid mesh, controller, material, audio and camera references and a single generated build entry. |
| Migrate and persist | Use Continue Game on the v2 save. Compare club, roster, past results, stats and next opponent. Complete a league fixture and relaunch. Verify exactly four results for that round and a single settlement of income and expenses. Test New Season and a new club using a separate save. |
| Formats and team selection | Play a friendly with an AI club as the controlled team. Confirm that the league table and cash remain intact. In each match format count active models and minimap dots. Five-on-field allows one eligible outfield replacement. Six-on-field uses all registered players. |
| Characters and animations | Inspect home/away colors, keeper gloves, shirt names and numbers, face and hair variation, boot/toe motion and both LODs. Step through walk, sprint, dribble, pivot, all three pass types, roll, knock-on, header, shot, keeper dive and celebration. Check planted feet, ball contact, arm clipping and transitions into and out of each action. |
| Football and tactics | Compare a ground pass to feet, a through pass ahead of a runner and a lofted ball over defenders. Compare charged and bending shots, deflections and first touches. With identical squads compare compact and attacking shapes and Rookie/Elite pressing and keeper responses. Compare the pause and results statistics to a short series of counted touches, attempts and passes. |
| Practice arena | From a fresh launch with no club, start each drill. Receive side services from both directions. Compare cushioning to sprinting through the gate. Try a grounded pass inside, a wide pass, a high ball and carrying through the moving gate. Shoot past the live keeper, force a save and shoot wide. Verify the outcome and instant retry on keyboard and pad. Reopen a saved career and compare roster, fixture and finances before and after practice. |
| Passing and off-ball movement | In a 6v6 friendly, make the same diagonal ground pass on all three assistance levels. On Manual, play into unoccupied space and check the pass-attempt counter. Play short to a teammate and look for the passer breaking into the return lane, then block that lane with a defender. Repeat in 5v5 and after a restart. Check the planted support foot, receiving foot, turning steps and ball-facing keeper shuffle in slow motion. |
| Input devices | Start without a controller, then connect one. Rebind pass onto another action and verify the swap and on-screen hints. Set stick deadzone to 0%, 15% and 35% and check slow analog movement, full stride and diagonals. Charge a shot, release it, then repeat while unplugging the pad. Confirm pause, remapped retry, defaults and binding persistence across relaunch. Use the mouse for menu selection. |
| Rules | Cause a foul inside and outside the defending area. Take a penalty, direct free kick and indirect offside restart. Test cautions, a second caution and a straight red. Check numerical disadvantage, minimap and player switching after a dismissal. Compare a 6v6 offside reception to an onside run and a direct throw-in. Check both end lines after a save, block, shot and goal. |
| Cup and career | Buy training, check the improved attributes, exchange a player, relaunch and verify the ledger and six registrations. Attempt an invalid lineup and an unaffordable transaction. Play a user cup draw and its replay. Complete or lose a cup run, check the champion, then check the next league fixture. |
| Sound and broadcast | Watch and skip the introduction. Vary camera height and output aspect ratio. Test menu feedback, ambience, kick, whistle and goal roar, including mute, pause and repeated matches. Score with replays enabled and disabled. Verify that play returns to the correct kickoff without a duplicate goal. |
| Windows player | Build x86-64 and launch outside the Editor. Change preset, cap, resolution and volume, then relaunch. Check roster selection, full-time save, minimap, crowds, floodlights, net reaction, shadows and camera occlusion. Review `Player.log` beside the save. |

## Intel UHD profiling

On the target 8 GB laptop, record the exact Intel UHD model, graphics driver, power mode and display resolution. Warm up a standalone build. Select **Match settings → Laptop · Low / 720p / 30 FPS**, start a full 6v6 friendly and capture a baseline. At 720p test Low, Medium and High at both caps. Then measure the desired native resolution with the same clubs, format and camera height. Include a full 6v6 match, goal replay, restart, substitution in 5v5, and a second match after returning to the hub.

Open **Frame timing** from pause or full time. Record the reported GPU, actual output dimensions, frame count, duration, average FPS, median, 95th percentile and slowest frame. Choose **Export frame times as CSV** to save individual intervals in the `Performance` directory beside the season save. The report retains the most recent 32,768 active intervals. A new match or change of output dimensions, graphics preset or cap starts a fresh capture. Pause, lost focus and the drill results card suspend sampling. Intro and replay frames are included.

Check the four crowd stands at both mesh tiers and turn replays off, back on, then score after a substitution. Compare kits and replay poses with the live players. Record recurring spikes, peak process working set and memory growth between matches. The 30 FPS budget is 33.3 ms per frame and the 60 FPS budget is 16.7 ms. Use the Unity Profiler in a Development Build to identify CPU, rendering, animation, physics, audio and GC costs. Use the Frame Debugger to check batching, instancing and LOD switches. Repeat timing in a release build without the profiler attached. Actual Windows results and supported performance targets are pending.

## Release scope

The match rules implement a small-sided game. Six-a-side offside uses a positional snapshot and a subsequent touch. Cards apply to the current match. The transfer system exchanges free agents and registered players within the custom club’s selection pool. The cup uses playable replays for drawn user ties. These are the rules to communicate to players.

The repository supplies original procedural artwork and synthesized audio. The roster also includes real player and club names. Confirm intended identity usage and applicable rights before distributing a real-name edition. Review fictional naming, attribution, Unity and package terms, and distribution rights for the selected release. Commercial readiness also requires successful Windows QA and measured performance on the intended hardware.
