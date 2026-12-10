# Contributing
Work on genuine features or fixes, keep changes reviewable, and preserve each contributor's authorship.

1. Save the Unity scene and exit Play mode before changing branches.
2. Fetch and pull main. Commit or otherwise preserve your own local edits before switching.
3. Create a descriptive feature branch, such as feature/clue-feedback or fix/door-collision.
4. Make a focused change and use a descriptive commit message: “Prevent clue panel opening during death”.
5. Push the branch and open a pull request explaining the problem, final behavior, and checks performed.
6. Ask the other teammate to review. Coordinate scene edits so both people do not edit scene1.unity independently.
7. Run the relevant checks in docs/TESTING.md. Resolve conflicts deliberately; do not blindly accept one whole scene.
8. Merge the reviewed branch and have both teammates pull main.

Do not manufacture historical branches, backdate commits, or create empty merges for assessment. Existing history records the actual development process.

## C# conventions
Use four-space indentation, consistent braces and spaces, descriptive method names, and one main component per matching file. Keep serialized field names stable. Comment nonobvious constraints and reasons, not each obvious assignment. Format team scripts without rewriting imported vendor code.

## Unity files
Commit Assets with their .meta files, Packages, and ProjectSettings. Do not commit Library, Temp, Logs, local recovery scenes, IDE caches, or credentials. Preserve third-party notices and review asset distribution terms before public release.

## Pull request checklist
- Explain what changed and why.
- Confirm no accidental scene, material, or package edits.
- Record compilation and actual Play-mode tests separately.
- Update setup, credits, or feature documentation when affected.
- Have the other teammate review the integrated game.
