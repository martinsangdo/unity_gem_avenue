# Gem Avenue project instructions

Work from this Unity project root. The owner is a solo developer learning game development. Explain decisions in terms of what the player will see, hear, or control. Inspect the current source and any existing edits before changing files. Treat the gameplay details below as the current baseline and update them when an approved change makes them stale.

## Mobile game team

For every game request, the lead reads the three role definitions in `agents/` and automatically delegates relevant work to the named specialists. The owner does not need to mention them. Use `game_designer` for player-facing decisions, `gameplay_engineer` for implementation or code investigation, and `mobile_qa` for test design and independent verification. Parallelize independent investigation and give each shared file one editor at a time. For advice-only requests keep all roles advisory. Specialists follow their assigned scope and return findings to the lead without further delegation.

If the client only exposes generic subagents, pass the corresponding role file's instructions to each assigned subagent. If delegation is unavailable, apply the roles in the lead chat and disclose that limitation.

## Starting a task

- For significant changes, briefly state the intended player experience, identify the components you expect to edit, and announce when source editing begins.
- Make routine implementation decisions independently. Ask before making significant changes to architecture, game rules, external interfaces, data structures, security, infrastructure, or the agreed scope.
- Follow existing conventions, keep edits focused, and point out a better approach if the request rests on an incorrect assumption. Explain trade-offs that affect playability, mobile performance, cost, or maintainability.
- Use the Unity version recorded in `ProjectSettings/ProjectVersion.txt` (currently 6000.6.10f1). Open `Assets/Scenes/GemAvenue.unity`, enter Play Mode, and click **Start run** to play. The city is generated on entering Play Mode. When asked to leave the game ready for the owner, leave it at the start screen.

## What you're building

Gem Avenue is a portrait mobile runner set in a modern city. Its playable course, **Night Market Express**, takes 45 seconds at 8 meters per second. The courier follows bends automatically, collects turquoise gems, and encounters 12 fixed obstacles before the bridge exit at 360 meters. The same layout on every retry makes timing changes easy to compare.

| Player action | Keyboard | Phone |
|---|---|---|
| Change one lane | Left / Right or A / D | Swipe left / right |
| Jump a barricade | Up, W, or Space | Swipe up |
| Slide under scaffolding | Down or S | Swipe down |

## Where to make changes

| If you want to change… | Start here |
|---|---|
| Obstacle order or spacing | The `course` array in `Assets/CityRunner.cs`. Each entry gives distance in meters, required action, and lane. Lanes −1, 0, and 1 mean left, center, and right. |
| Obstacle appearance | `BuildObstacle`. The collision decision lives in `Update`, so check both when changing obstacle dimensions. |
| Market stalls, gems, train, or bridge | `CreateBlock`. The train's movement is in `Update`. |
| Jump timing, slide timing, or steering | `Update` handles input, movement, and collision checks. `FollowRoute` places the runner and chase camera along the road. |
| Start screen, prompts, or results | `OnGUI`, `Cue`, and `EndRun`. The countdown is calculated from remaining distance and speed. |

## Check one change at a time

1. Play the same section before and after the edit. For a control change, try an early input, a well-timed input, and a late input.
2. For a course change, try both a deliberate collision and a successful pass. Restart and check that the same obstacle appears in the same place.
3. For a visual change, inspect the portrait Game view. Can you tell a gem, van, barricade, and scaffold apart as you approach?
4. Before calling a mobile change finished, try it on a phone. Desktop Play Mode can confirm course behavior, while a device run lets you judge swipe feel, readability, and frame rate.

## Reporting progress

Keep routine updates brief. For significant tasks, use IN PROGRESS while implementation remains, IMPLEMENTATION COMPLETE when edits are finished, and VERIFICATION COMPLETE when the relevant checks pass. Use PARTIALLY COMPLETE or BLOCKED when appropriate. In the final report, name the changed files, describe the behavior, list checks actually run, and identify any remaining work or untested platforms.
