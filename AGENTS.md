# Sunegg Sprint project instructions

Work from this Unity project root. The owner is a solo developer learning game development. Explain decisions in terms of what the player will see, hear, or control. Inspect the current source and any existing edits before changing files. Treat the gameplay details below as the current baseline and update them when an approved change makes them stale.

## Mobile game team

For every game request, the lead reads the role definitions in `agents/` and automatically delegates relevant work to the named specialists. The owner does not need to mention them. Consult `game_growth_consultant` when proposing or evaluating features, store appeal, onboarding, or reasons for new players to return. Bring its recommendation into the feature discussion before implementation. Use `game_designer` for player-facing decisions, `gameplay_engineer` for implementation or code investigation, and `mobile_qa` for test design and independent verification. Parallelize independent investigation and give each shared file one editor at a time. For advice-only requests keep all roles advisory. Specialists follow their assigned scope and return findings to the lead without further delegation.

If the client only exposes generic subagents, pass the corresponding role file's instructions to each assigned subagent. If delegation is unavailable, apply the roles in the lead chat and disclose that limitation.

## Starting a task

- For significant changes, briefly state the intended player experience, identify the components you expect to edit, and announce when source editing begins.
- Make routine implementation decisions independently. Ask before making significant changes to architecture, game rules, external interfaces, data structures, security, infrastructure, or the agreed scope.
- Follow existing conventions, keep edits focused, and point out a better approach if the request rests on an incorrect assumption. Explain trade-offs that affect playability, mobile performance, cost, or maintainability.
- Use the Unity version recorded in `ProjectSettings/ProjectVersion.txt` (currently 6000.6.10f1). Open `Assets/Scenes/EggRaid.unity` and enter Play Mode. Use the landscape Game view.

## What you're building

In Level 1, the courier takes eggs from four guarded nests and brings them back to the hatchery. Sun, Jade, and Amethyst guardians chase the courier carrying their egg. The Coral rooster winds up, charges along a fixed line, and recovers, giving the courier a chance to dodge sideways. Hatching each kind unlocks the Tidal Islands. There the courier brings four distinct treasures to the delivery dock to discover wildlife. After the collection is complete, repeat deliveries pay coins. Discovering all four tidal animals also opens Lantern Mangroves. Follow the kingfisher across the first creek’s dry root for a feather. Cross the second creek on the turtle for an otter shell. On the last return trip, carry the turtle egg through the third creek’s crocodile ford and back across the turtle. Dragonflies rise by the feather arch, fish jump by the shell skiff, and crabs scuttle toward the reed hide as the courier approaches. Each saved delivery hangs a matching lantern at the dock. The courier follows the height of the sculpted banks. Keep the creek landings and the dock aligned with their visual surfaces. Three deliveries there open Windward Cliffs, and three condor eggs open Ember Caldera. Every pickup in Levels 3–5 starts a chase. A heron pursues mangrove cargo, an eagle pursues condor eggs, and an ember drake pursues ember eggs. Pursuers give the courier a head start and leave room at marked hazards. On the second and final returns in each expedition, test at half joystick deflection with no speed upgrades. Wait for the hand to change to footprints at the crossings and check that a circling bird gives the courier room to leave. Banked deliveries persist. Losing a carried item returns the courier to the previous delivery point or the arrival dock.

## Where to make changes

- `Assets/Scripts/EggRaid.Guide.cs` pairs objective pictures with a camera-relative direction arrow. `TrailSignal.cs` shows a raised hand or footprints using the crossing’s hazard state. Keep both cues usable with sound muted.
- `Assets/Scripts/EggRaid.cs` handles movement, camera, egg raids, pet displays, and saved progress.
- `Assets/Scripts/EggRaid.Tidepool.cs` handles region travel, treasure discoveries, hints, and the island minimap.
- `Assets/Scripts/EggRaid.Expeditions.cs` handles the destination menu, expedition cargo, checkpoints, and unlocks. Keep the north-up thumbnails in `Assets/Resources/DestinationMaps.png` in destination order when routes change or a level is added. `MangroveTrail.cs`, `CliffTrail.cs`, and `CalderaTrail.cs` build each trail and its encounters.
- `Assets/Scripts/TidalIslands.cs` builds the islands, animates coastal wildlife, and handles tides and encounters.
- `Assets/Scripts/SuneggArt.cs` builds the courier and harbor art. `Treasures.cs` builds treasure and reward animals.

Terrain builders live in `HarborLandscape.cs`, `TidalCoast.cs`, `MangroveTerrain.cs`, `WindwardLandscape.cs` and `CalderaLandscape.cs` under `Assets/Scripts/`. The shared ground material is `Assets/Resources/BiomeGround.mat`. Creek and tidal water have their own materials and shader variants in `MeadowTint.shader`.

## Art direction for every level

Apply this standard when building a new region or revising an existing one. Before placing encounters, choose a real habitat, identify the landform that shapes the route, and choose a landmark a child can recognize on the return trip. Describe what a local animal does there. Use references for geology, plant growth and animal silhouettes. Keep the game's stylized shapes and use original or appropriately licensed assets.

| Region | What players should recognize at gameplay zoom |
| --- | --- |
| Harbor | Grass gives way to dunes and a beach. Worn paths lead through the orchard to the guarded nests. |
| Tidal Islands | Sand, exposed rock and tidal flats show where the sea retreats. Shore animals occupy different parts of the beach. |
| Lantern Mangroves | Prop roots hold muddy banks above three creeks. The turtle and crocodile crossings are recognizable from the approach. |
| Windward Cliffs | Follow the lower wind crossing up to the waterfall overlook and along the high ridge. Use the cliff strata, rock spires and wind-shaped pines to make each bend recognizable in both directions. |
| Ember Caldera | An ash trail links the first vents to the lava-tube bend and crater rim. Show the cooler walking surface against the broken basalt and keep the stomp gap and steam signals visible on approach. |

- Shape the foreground, playable surface and distant skyline. Let paths follow the terrain. Match visible banks, slopes and ledges to movement and collision heights. Ground feet, trunks and rocks at their contact points.
- Group native-looking trees, understory, stones and animals where water, exposure and shelter explain them. Vary size, spacing and silhouette. Give wildlife a recognizable pose or behavior such as foraging, perching or patrolling.
- Frame the next destination from the child's approach and return direction. Reserve the strongest contrast and motion for cargo, landmarks, hazards and crossing cues. Show a safe crossing with shape, pose or movement that a six-year-old can read with sound muted and limited English.
- Share materials and batch stationary scenery by region. Use dedicated water materials and keep animated surface effects off the ground. Join adjoining terrain surfaces and filter distant fine detail to prevent blinking as the camera moves. Keep decorative geometry out of the camera's sightline. Measure frame time and allocations in the Unity Profiler when adding dense scenery or animated animals.

### Before accepting a region

Open EggRaid in landscape Play Mode at the player's normal camera distance. Walk the first pickup and the final return, turn the camera at the busiest crossing, and check the closest and farthest supported zoom. Watch the terrain continuously for flashing, exposed seams, floating props and hidden destinations. With audio off, check that the player can distinguish wait from go and find the checkpoint after a capture. Where applicable, inspect high and low tide and carrying and empty-handed states. Capture the approach and crossing from the game camera so later changes can be compared. Record what was checked in the Editor and which device checks remain.

## Check one change at a time

Exercise pickup, capture, successful delivery, and retry in the same scene. For harbor and island balance changes, run the Unity batch Play Mode check `RaidSmokeTest.RunHalfSpeed` from a fresh game. Walk all four eggs and all four treasures home at half joystick input without a speed upgrade, including a sideways Coral dodge and the tidal wildlife encounters. For a tidepool change, also check low and high tide, and restore a saved collection. Use a landscape Android device to check touch input, chart readability, sound, and system Back behavior.

## Reporting progress

Keep routine updates brief. For significant tasks, use IN PROGRESS while implementation remains, IMPLEMENTATION COMPLETE when edits are finished, and VERIFICATION COMPLETE when the relevant checks pass. Use PARTIALLY COMPLETE or BLOCKED when appropriate. In the final report, name the changed files, describe the behavior, list checks actually run, and identify any remaining work or untested platforms.

## Side note
This game is suitable for player from age 6, even for non-native English speaker.
Do not to build apk each time, because I test in Unity.