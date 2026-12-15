# Hatchigo project instructions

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

In Level 1, the courier takes eggs from four guarded nests and brings them back to the hatchery. Sun, Jade, and Amethyst guardians chase the courier carrying their egg. The Coral rooster winds up, charges along a fixed line, and recovers, giving the courier a chance to dodge sideways. Hatching each kind unlocks the Tidal Islands. There the courier brings four distinct treasures to the delivery dock to discover wildlife. Each successful Harbor hatch, first Tidal discovery and expedition delivery immediately adds 5 coins to the saved wallet. Repeat Tidal deliveries pay 12, 25, 45 or 75 coins instead. The optional video bonus is separate. Discovering all four tidal animals also opens Lantern Mangroves. Follow the kingfisher across the first creek’s dry root for a feather. Cross the second creek on the turtle for an otter shell. On the last return trip, carry the turtle egg through the third creek’s crocodile ford and back across the turtle. Dragonflies rise by the feather arch, fish jump by the shell skiff, and crabs scuttle toward the reed hide as the courier approaches. Each saved delivery hangs a matching lantern at the dock. The courier follows the height of the sculpted banks. Keep the creek landings and the dock aligned with their visual surfaces. At the third lantern the child can stay at the dock or sail directly to Windward Cliffs, and three condor eggs open Ember Caldera. The first feather and shell returns are quiet. A heron chases the final egg along the open bank. On the Cliffs, the courier can walk down to the sheltered shelf with an egg. The eagle sweeps the final exposed ridge before the ram bend. In the Caldera, a drake demonstrates a charge against cracked basalt. Two more gates open optional shortcuts when the courier lures the drake into them.

Three ember eggs open Beaver Bend. Fit the paddle, steer to either landing, and bring back the bell and lifebuoy. The illustrated ferry card marks each fitted part. The satchel holds upgrades, pets and settings in this region. Both landing orders persist. The completed ferry opens Snowcap Rookery, where the courier hunts for three fossils and steers downhill past penguins and the Frost Puff. Completing the exhibit opens Moonflower Cavern. Play the drum, flute and chime while carrying them, then conduct all three at the restored stage. Each of these three destinations offers a local outfit on a peg. The third delivery grants permanent ownership. Cycle through earned outfits at the harbor wardrobe. On the second and final returns in each expedition, test at half joystick deflection with no speed upgrades. Wait for the hand to change to footprints at the crossings and check that a pursuing bird peels away before the landing or ram encounter. Banked deliveries persist. Losing a carried item returns the courier to the previous delivery point or the arrival dock.

Each region has an optional flower-marked path that rejoins the main route. A local animal appears near the middle. Keep wildlife and hidden shortcuts off the chart. Check the winding main journeys and shorter returns at half stick.

Orchard hedges, reef plants and mangrove roots turn the first three journeys. The cliff route doubles back before the ram and the ash trail climbs around two lava tubes. The final regions extend into the outer banks, upper snowfield and cave galleries. Follow the wide route first, then look for passages between flowers or capped stones. Run `ScenicRoutes.Run` in batch Play Mode to check both directions on the flower paths and their visitor reveals.

The paw opens a paused picture book in every region. The first hatch chooses a companion. Tap an owned pet to swap, type a name beside the pencil or tap the dice for a suggestion, and tap the sleeping chick to travel alone. Locked cards show egg or treasure clues. Pet, Feed and Play earn hearts. Three hearts give that pet a bow and a spinning play trick. Each flower trail visitor adds one permanent album picture. Album cards show the destination thumbnail and trail flower color. A hand demonstrates tapping a decoration on the left and then a village plot on the right. Village edits use six shared plots with free decorations, an eraser and a one-step Undo arrow. The miniature village and its residents appear behind the Harbor hatchery. Friends save in the existing progress slot. Run FriendsCheck.Run in landscape batch Play Mode for migration, travel, discovery, care and restoration. Check the paw, name keyboard, all tabs and Back on a touch device.

Across all eight regions the objective badge pairs a picture and a direction arrow with progress sockets. The shoe buys speed, the display stand buys four more slots, and the Display button manages the pets on show. A plus means affordable, a lock means more coins are needed and a check means fully upgraded. Beaver Bend keeps these controls in the satchel and shows the wallet below the closed bag. Ferry postcards use a pin for the current island, a ferry for travel and a padlock for unavailable places. Keep the reset warning and cancellation step in Settings. FriendsCheck.Run exercises the menu targets, upgrades and Back as well as the book.

## Where to make changes

- `EggRaid.Hud.cs` draws shared action controls, upgrade prices, wallet and pet display. Keep the screen-space hit rectangles in sync with the pictures.
- `EggRaid.Friends.cs` handles the book and saved choices. `PocketArt.cs` draws stickers. `EggRaid.Companion.cs` follows the courier. `EggRaid.Village.cs` and `VillageArt.cs` handle residents and plots.
- `Assets/Scripts/EggRaid.Guide.cs` pairs objective pictures with a camera-relative direction arrow. `TrailSignal.cs` shows a raised hand or footprints using the crossing’s hazard state. Keep both cues usable with sound muted.
- `Assets/Scripts/EggRaid.cs` handles movement, camera, egg raids, pet displays, and saved progress.
- `Assets/Scripts/EggRaid.Tidepool.cs` handles region travel, treasure discoveries, hints, and the island minimap.
- `Assets/Scripts/EggRaid.Expeditions.cs` handles the destination menu, expedition cargo, checkpoints, and unlocks. Keep the north-up thumbnails in `Assets/Resources/DestinationMaps.png` in destination order when routes change or a level is added. `MangroveTrail.cs`, `CliffTrail.cs`, and `CalderaTrail.cs` build each trail and its encounters.
- `DiscoveryTrail` and its region-specific partials build Beaver Bend, Snowcap Rookery and Moonflower Cavern. `EggRaid.Wardrobe.cs` handles outfit selection and instrument buttons.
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
| Beaver Bend | The striped canopy marks home. From the ferry, look for the swinging brass bell on the gravel bank and the orange ring in the forked roots. Keep the sailing channel and crown shadows clear against the wooded shore. |
| Snowcap Rookery | The blue ice arch marks the fossil station below two downhill lanes. A soft pocket separates the Puff and penguin crossings. |
| Moonflower Cavern | Three passages return to the stage beneath a sinkhole. Ripples, moths and moonflowers show the instruments’ effects. |

- Shape the foreground, playable surface and distant skyline. Let paths follow the terrain. Match visible banks, slopes and ledges to movement and collision heights. Ground feet, trunks and rocks at their contact points.
- Group native-looking trees, understory, stones and animals where water, exposure and shelter explain them. Vary size, spacing and silhouette. Give wildlife a recognizable pose or behavior such as foraging, perching or patrolling.
- Frame the next destination from the child's approach and return direction. Reserve the strongest contrast and motion for cargo, landmarks, hazards and crossing cues. Show a safe crossing with shape, pose or movement that a six-year-old can read with sound muted and limited English.
- Share materials and batch stationary scenery by region. Use dedicated water materials and keep animated surface effects off the ground. Join adjoining terrain surfaces and filter distant fine detail to prevent blinking as the camera moves. Keep decorative geometry out of the camera's sightline. Measure frame time and allocations in the Unity Profiler when adding dense scenery or animated animals.

### Before accepting a region

Open EggRaid in landscape Play Mode at the player's normal camera distance. Walk the first pickup and the final return, turn the camera at the busiest crossing, and check the closest and farthest supported zoom. Watch the terrain continuously for flashing, exposed seams, floating props and hidden destinations. With audio off, check that the player can distinguish wait from go and find the checkpoint after a capture. Where applicable, inspect high and low tide and carrying and empty-handed states. Capture the approach and crossing from the game camera so later changes can be compared. Record what was checked in the Editor and which device checks remain.

## Check one change at a time

Exercise pickup, capture, successful delivery, and retry in the same scene. For harbor and island balance changes, run the Unity batch Play Mode check `RaidSmokeTest.RunHalfSpeed` from a fresh game. Walk all four eggs and all four treasures home at half joystick input without a speed upgrade, including a sideways Coral dodge and the tidal wildlife encounters. For a tidepool change, also check low and high tide, and restore a saved collection. Run `RaidSmokeTest.Run` for expedition progression and wardrobe restoration. Run `DiscoveryRoutes.Run` for the half-stick ferry, fossil and instrument trips in Levels 6–8. Use a landscape Android device to check touch input, chart readability, sound, and system Back behavior.

## Reporting progress

Keep routine updates brief. For significant tasks, use IN PROGRESS while implementation remains, IMPLEMENTATION COMPLETE when edits are finished, and VERIFICATION COMPLETE when the relevant checks pass. Use PARTIALLY COMPLETE or BLOCKED when appropriate. In the final report, name the changed files, describe the behavior, list checks actually run, and identify any remaining work or untested platforms.

## Side note
This game is suitable for player from age 6, even for non-native English speaker.
Do not to build apk each time, because I test in Unity.

## AdMob test mode

Use the Egg Raid object's Inspector for ad timing, caps and offline simulation. In Play Mode use Sunegg > Test Ads > Prepare offers and next departure to prepare a delivery bonus, clear the cooldown, reset test counters and arm an unlocked milestone crossing. Use Sunegg > Play Level for disposable progress. The Editor simulates ads locally. Android uses the registered app ID with Google sample ad units by default, child treatment and G-rated requests. Only non-development Android builds with the SUNEGG_LIVE_ADS scripting define use the three production units. Keep real ads off pending device and Families review.

The Bonus button opens a paused choice in every region from launch. A daily +15 and a +5 for the last saved delivery share six rewarded attempts per UTC day. The delivery offer lasts until the next pickup or departure. Only the chosen video pays, once. Automatic ads are eligible only on the first confirmed 2→3, 4→5 and 6→7 trips after newly completing the source region. The pending destination saves with progress. A different departure, an unavailable ad or a cooldown skips the opportunity permanently. No initial timer applies. Wait three active minutes after any ad and cap automatic ads at two per session and five per UTC day. Never show one at delivery, completion, first automatic crossing, capture, menu open or cancellation. Normal rewards must already be banked.

Tap the Settings title five times to see AdMob mode, SDK state, each placement’s session counts, eligibility, retry and last error. Android preloads and retries after 60 seconds. Use AdCheck.Run in landscape batch Play Mode. Confirm impression and reward callbacks on a registered Android test device before enabling production ads.
