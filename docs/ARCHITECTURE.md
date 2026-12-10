# Architecture and key functions

## Game flow
Explore → inspect an optional clue → select and confirm an answer → enter the hallway → advance or die → enter the white room after the final correct answer.

RiddleUI owns answer and life state. DungeonJourney owns world construction and spatial checkpoints. Presentation components render feedback without deciding whether an answer is correct.

| Script | Responsibility | Main entry points |
| --- | --- | --- |
| PlayerMovement | WASD, gravity, and collision movement | Awake, Update |
| MouseLook | Mouse look and cursor capture | Update, LockCursor |
| RiddleData | Serialized level name, question, answers, correct index, clue | Data only |
| RiddleUI | Selection, commitment, evaluation, lives, respawn, victory | SelectAnswer, ConfirmAnswer, ResolveHallwayAnswer, RestartGame |
| ClueInspection | Camera raycast and clue panel | Update, OpenClue, CloseClue |
| DungeonJourney | Runtime dungeon, gates, portals, clue positions, death sequences | Initialize, EnterRoom, DressRoom, PlayDeath, RestartJourney |
| SmoothDungeonDoor | Door movement and collision timing | Open, Close, Apply |
| JourneyArt | Procedural props, lantern flicker, spike geometry | Room, HangingLamp, Monster, Pit |
| ImportedGameArt | Load and size vendor art | Model, Surface, Monster |
| ImportedMonsterMotion | Blend walk and attack clips | Start, Update, OnDestroy |
| DeceptionCutscene | Voice and timed subtitle sequence | PlaySequence, StopAndHide |
| DeathTrivialMainMenu | Menu and awakening introduction | OnBetaClicked, PlayDreamAwakening |
| HeartLivesUI | Optional hearts or numerical counter | SetLives, RefreshHUDVisibility |
| HauntedDungeonFog | Apply and restore optional scene fog | ApplyFog, RestoreFog |

## Important invariants
- Confirmation opens the door but does not yet resolve the answer.
- Only hallway evaluation decides whether to advance or trigger death.
- A normal death consumes one life; third-trial deception consumes progress, not a life.
- Clue reading and riddle reading must not compete for player controls.
- Victory requires entering the escape room.
- Restart resets gates, doors, lives, and riddle progress.
- Unity serialized field names and script GUIDs are part of the scene contract. Renaming them requires migration.

## Maintenance boundaries
DungeonJourney is still large: construction, audio synthesis, and trap choreography are candidates for future extraction. Do not combine a structural rewrite with gameplay changes. Introduce one responsibility at a time and validate the invariants above.

The retired AnswerTrigger only called an empty method. Its scene component and source were removed; no active outcome logic was moved or replaced. ImportedMonsterMotion is now in its own matching source file.

Vendor scripts are outside the team's formatting scope.
