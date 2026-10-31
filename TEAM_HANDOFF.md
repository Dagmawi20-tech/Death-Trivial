# Death Trivial — teammate handoff

Repository: https://github.com/Dagmawi20-tech/Death-Trivial
Unity: 6000.3.24f1. Open Assets/scene1.unity and press Play.

## Latest changes
- Added seven reusable gothic prop prefabs and ten URP materials under Assets/DeathTrivialArt: candelabrum, stone portal, banner, bookshelf, floor seal, clue altar trim and door brasswork. Placed these in the original chamber.
- Replaced the correct-answer teleport loop with connected chambers and dark hallways. Confirm at a door, walk into the hall, and continue to the next room if correct. Press Q near the next question door.
- Added four randomized first-person deaths with no consecutive repeats: crushing walls, falling blade, Oath Eater attack and falling into a spike pit.
- Designed the Oath Eater with antlers, bone mask, glowing eyes, exposed ribs and animated claw arms.
- Added carved walls, pointed arches, detailed doors and dim hanging cage lanterns to generated rooms/hallways.
- Randomized room dressing and clue locations among six reachable ledges. The original clue inspection controls still work.
- Kept the three-life system, Game Over, restart, final victory, UI mutual exclusion and existing sound setup. No new death sound effects yet.

## Code
- RiddleUI.cs: question flow, hallway outcomes, lives and restart.
- DungeonJourney.cs: generates the connected layout at runtime, places clues and runs death sequences.
- JourneyArt.cs: procedural room details, hanging lamps, monster and spike geometry.
- Other existing gameplay scripts remain unchanged.

The generated rooms appear during Play mode, not as saved editor scene objects. Models and death animations are procedural prototypes for further polish. The old OutcomeFloor is disabled at runtime so it cannot cover the pit.

## Validation and next steps
All eight gameplay scripts compile together against the installed Unity assemblies. Unity background validation could not initialize licensing; collision, lighting, camera movement and complete gameplay still need manual Play-mode verification.

Test correct-answer traversal, all four death variants, clue access in each room, losing all lives, winning the final hallway and restarting from both end screens. Check the first-room pit has no remaining platform over it. New death sounds and visual polish are the next work items.
