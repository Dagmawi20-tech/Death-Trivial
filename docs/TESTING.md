# Verification and submission checklist

## Repository cleanup verification — December 10, 2026
- PASS: all team gameplay scripts compile against the installed Unity 6000.3.24f1 assemblies.
- PASS: Roslyn token comparison confirms every retained class has the same code tokens as before cleanup. The only excluded method was the already-empty ResolveAnswer callback.
- PASS: formatting itself preserves all code tokens; ImportedMonsterMotion was moved without changing its implementation.
- PASS: the legacy trigger's scene component was removed without deleting its GameObject or collider.
- PASS: git diff --check reports no whitespace errors.
- PASS: the GDD and three screenshots are included under docs.
- Existing warning: two TextMesh Pro enableWordWrapping assignments use an obsolete property. They were preserved to keep this change behavior-neutral.
- NOT RUN: a new Unity Play-mode regression pass, fresh-clone import, and exported-build test.

Compilation is not a substitute for playing the game. This record does not mark the manual checks below as complete.

## Fresh-clone setup
- [ ] A teammate clones the repository into a new folder.
- [ ] Unity 6000.3.24f1 restores packages and imports assets without compilation errors.
- [ ] Assets/scene1.unity opens and BETA VERSION starts.
- [ ] The golem renders correctly and Resources assets load.
- [ ] The reviewer has repository access and README links work.

## Gameplay regression
- [ ] WASD, mouse look, collision, and gravity work.
- [ ] Q opens the riddle only near a valid door.
- [ ] Selecting an answer does not commit it until Confirm Answer.
- [ ] Clue inspection requires looking at a nearby board; I/Escape close it.
- [ ] Clue and riddle panels do not overlap or leave movement locked.
- [ ] Correct answers advance only after hallway traversal.
- [ ] A wrong answer removes exactly one life and respawns in the current chamber.
- [ ] All four death sequences complete without leaving the camera or collider broken.
- [ ] The third-trial deceptive route resets progress without removing a life.
- [ ] Doors close only after the player is clear; gates and portals reset correctly.
- [ ] All clue candidates are visible and reachable.
- [ ] Zero lives shows game over; restart restores three lives.
- [ ] Final correct answer unlocks the white room; entering it shows victory.
- [ ] RETURN restarts the run and resets world and UI state.

## Submission requirements still requiring people or external evidence
- [x] Add the team-supplied technical demonstration video URL to README.
- [ ] Confirm the instructor can access the SharePoint video link.
- [ ] Dagmawi and Farouk review the documentation and contribution descriptions together.
- [ ] Farouk reviews this real cleanup branch before merge.
- [ ] Complete future features on genuine branches with descriptive commits and meaningful reviewed merges.
- [ ] Verify exact third-party licenses and distribution permissions before making source assets public.
- [ ] Confirm the submitted build and repository represent the same revision.

Do not check an item simply because its code exists. Record the tester, date, revision, result, and any defect when the test is actually run.
