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

In Level 1, the courier takes eggs from four guarded nests and brings them back to the hatchery. Sun, Jade, and Amethyst guardians chase the courier carrying their egg. The Coral rooster winds up, charges along a fixed line, and recovers, giving the courier a chance to dodge sideways. Hatching each kind unlocks the Tidal Islands. There the courier brings four distinct treasures to the delivery dock to discover wildlife. After the collection is complete, repeat deliveries pay coins. Discovering all four tidal animals also opens Lantern Mangroves. Three deliveries there open Windward Cliffs, and three condor eggs open Ember Caldera. Banked deliveries persist. Losing a carried item returns the courier to the previous delivery point or the arrival dock.

## Where to make changes

- `Assets/Scripts/EggRaid.Guide.cs` pairs objective pictures with a camera-relative direction arrow. `TrailSignal.cs` shows a raised hand or footprints using the crossing’s hazard state. Keep both cues usable with sound muted.
- `Assets/Scripts/EggRaid.cs` handles movement, camera, egg raids, pet displays, and saved progress.
- `Assets/Scripts/EggRaid.Tidepool.cs` handles region travel, treasure discoveries, hints, and the island minimap.
- `Assets/Scripts/EggRaid.Expeditions.cs` handles the destination menu, expedition cargo, checkpoints, and unlocks. `MangroveTrail.cs`, `CliffTrail.cs`, and `CalderaTrail.cs` build each trail and its encounters.
- `Assets/Scripts/TidalIslands.cs` builds the islands, animates coastal wildlife, and handles tides and encounters.
- `Assets/Scripts/SuneggArt.cs` builds the courier and harbor art. `Treasures.cs` builds treasure and reward animals.

## Check one change at a time

Exercise pickup, capture, successful delivery, and retry in the same scene. For a tidepool change, also check low and high tide, and restore a saved collection. Use a landscape Android device to check touch input, chart readability, sound, and system Back behavior.

## Reporting progress

Keep routine updates brief. For significant tasks, use IN PROGRESS while implementation remains, IMPLEMENTATION COMPLETE when edits are finished, and VERIFICATION COMPLETE when the relevant checks pass. Use PARTIALLY COMPLETE or BLOCKED when appropriate. In the final report, name the changed files, describe the behavior, list checks actually run, and identify any remaining work or untested platforms.

## Side note
This game is suitable for player from age 6, even for non-native English speaker.