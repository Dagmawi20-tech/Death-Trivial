# Death Trivial — current handoff
Start with [README](README.md) for setup, controls, features, and contribution ownership.

Open Assets/scene1.unity using Unity 6000.3.24f1. Enter Play mode and choose BETA VERSION. Generated chambers appear at runtime.

## Current game
- Five connected riddle trials and three lives.
- Twelve randomized clue candidates with varied heights and small tilts.
- Four randomized deaths, including the imported golem and spike pit; generated/optional audio supports deaths.
- Twin-door deception in trial three, resetting progress without a life penalty.
- Smooth lifting question doors, one-way gates, hanging lamps, and portal effects.
- White escape room; entering it shows the styled victory panel and RETURN.

The previous handoff describing six clue ledges, the procedural monster as the primary attacker, and no death sound is superseded.

## Repository polish
Formatting is behavior-preserving. The unused trigger/empty callback was removed. ImportedMonsterMotion has its own script. Recovery files remain local but are excluded from version control.

Follow [testing](docs/TESTING.md) before submission. The technical video is linked in README. Viewer access, team review, fresh-clone playtest, and asset redistribution review still require confirmation.
