# Death Trivial
A first-person horror puzzle game by **Dagmawi and Farouk**, built in Unity and C#.

Explore five dungeon chambers, find clues hidden in plain sight, and commit to an answer before discovering its consequence in the hallway. Three lives stand between you and a fresh attempt.

![Dungeon chamber with the question door, stone walls, and lives counter](docs/images/chamber.png)

## Playable beta
- Five authored riddles, each with four answers and a separate confirmation step.
- First-person movement and nearby clue inspection.
- Twelve possible clue locations, varied heights, and no immediate repeated location.
- Connected chambers, smooth lifting doors, one-way gates, hanging lights, and golden portals.
- Four randomized death sequences: crushing walls, falling blade, golem attack, and spike pit.
- A third-trial deception route that returns the player to the beginning without removing a life.
- A white escape room, victory screen, and RETURN button to restart.

The menu's separate OFFLINE, ONLINE, and MULTIPLAYER entries are locked placeholders, not implemented game modes. The beta itself is single-player. Animated hearts are optional; the current default is the numerical lives counter.

## Open and run
1. Obtain access to this repository, then clone it with GitHub Desktop or Git:
   `git clone https://github.com/Dagmawi20-tech/Death-Trivial.git`
2. Install **Unity 6000.3.24f1** through Unity Hub. The exact version is recorded in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
3. In Unity Hub, choose **Add project from disk** and select the cloned folder containing Assets, Packages, and ProjectSettings.
4. Open the project and allow Unity to restore the packages and import assets. Do not overwrite Packages/manifest.json with another project's settings.
5. Open **Assets/scene1.unity**, press **Play**, and choose **BETA VERSION**.
6. Wait for the awakening introduction, then click inside the Game view to capture the mouse.

This is a Unity source project, not a packaged installer. Windows is the development platform; no cross-platform validation is claimed. Runtime-generated chambers appear after Play starts. The original hand-built room is visible in Edit mode.

### Controls
| Input | Action |
| --- | --- |
| W / A / S / D | Move |
| Mouse | Look around |
| Q near the question door | Open or close the riddle panel |
| Left click | Select an answer and confirm it |
| I while looking at a nearby clue | Inspect the clue |
| I or Escape with a clue open | Close the clue |
| Escape during exploration | Release the cursor; click to capture it again |
| RETURN on the victory panel | Restart the run |

![Riddle panel with a selected answer](docs/images/riddle.png)

## Technologies and structure
Unity 6.3 LTS, C#, Universal Render Pipeline, Input System, TextMesh Pro, CharacterController, and Unity Playables.

| Directory | Purpose |
| --- | --- |
| Assets/Scripts | Team gameplay and presentation scripts |
| Assets/Resources/DeathTrivial | Runtime-loaded art, animation, and sound |
| Assets/DeathTrivialArt | Team-created gothic decoration |
| Assets/MonsterPack3D, Assets/DungeonModularPack, Assets/PRJ0818_Murakami | Imported vendor assets |
| Packages | Package manifest and dependency lock |
| ProjectSettings | Unity configuration |
| docs | Design, architecture, screenshots, credits, and verification notes |

Library, Temp, Logs, IDE output, and recovery copies are local/generated material and should not be committed.

## Team contributions
| Contributor | Work |
| --- | --- |
| Dagmawi | Original chamber and controller; riddle selection and confirmation; lives and restart; connected dungeon; randomized deaths; imported art integration and material fixes; audio feedback; smooth doors; hidden clues; white escape room and victory interface |
| Farouk | Clue inspection; five-level sequence; Oath Keeper deception cutscene; main menu and introduction; flickering-light effects; environment and journey contributions |

Both developers shared and integrated work through GitHub. AI assistance supported specific coding, troubleshooting, and design iteration. Imported art and audio are credited separately from team-authored work.

## Portfolio and development documents
- [Game design document](docs/Death_Trivial_GDD.docx) — December 8 design snapshot, with gameplay screenshots.
- [Architecture and key functions](docs/ARCHITECTURE.md).
- [Asset and audio acknowledgments](docs/ASSET_CREDITS.md).
- [Verification record and final playtest checklist](docs/TESTING.md).
- [Contribution workflow](CONTRIBUTING.md).
- [Technical demonstration video](https://mnscu-my.sharepoint.com/:v:/g/personal/aj2945hh_go_minnstate_edu/IQBGyu5KkiCbSqhqmOIzwqKEAQ7B1pUlXaiiyCqin26w6BY?nav=eyJyZWZlcnJhbEluZm8iOnsicmVmZXJyYWxBcHAiOiJPbmVEcml2ZUZvckJ1c2luZXNzIiwicmVmZXJyYWxBcHBQbGF0Zm9ybSI6IldlYiIsInJlZmVycmFsTW9kZSI6InZpZXciLCJyZWZlcnJhbFZpZXciOiJNeUZpbGVzTGlua0NvcHkifX0&e=qqO77M) — SharePoint link supplied by the team; viewers may need school-account access.

The GDD's description of the legacy AnswerTrigger reflects the pre-cleanup snapshot; the unused trigger has since been removed without changing hallway answer evaluation.

## Known limitations
This repository does not claim a fresh-clone playtest, accessibility audit, performance benchmark, or completed multiplayer implementation. Follow the verification checklist before submission. Do not infer a finished feature from a disabled menu entry or an optional script.

![Escape screen with the RETURN button](docs/images/escape.png)

## Assets and redistribution
See [asset credits](docs/ASSET_CREDITS.md). Third-party assets retain their own terms; repository access is not a blanket redistribution license. Keep this project restricted to authorized collaborators until redistribution permissions are reviewed.
