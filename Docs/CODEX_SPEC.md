# CODEX_SPEC.md

## Illusion Lab — Current Development Specification

This specification replaces the old 3-stage/7-day demo assumptions for current development work.

---

# 1. PROJECT GOAL

Illusion Lab is a 2–4 player multiplayer optical-illusion experience.

Core loop:
1. players enter the same stage,
2. observe the same illusion,
3. answer or manipulate the experiment independently,
4. submit,
5. see the Reveal,
6. compare the real result and player responses,
7. continue to the next stage.

The key experience is sharing and comparing how the same illusion was perceived by different players.

---

# 2. CURRENT CORE TECH

- Unity 6
- Netcode for GameObjects
- Unity Relay / Multiplayer Services
- Host–Client architecture
- 2–4 players
- Host/server-authoritative scoring and stage progression
- ServerTime-based synchronized stage/question timing
- reconnect support through logical player identity / SessionPlayerData rebinding
- FPS-style 3D movement
- no host migration

---

# 3. CRITICAL SOURCE-OF-TRUTH RULE

The CURRENT manually edited scenes and prefabs are authoritative.

Older stage/map builder scripts are NOT authoritative.

If old builder code and the current prefab disagree:

**KEEP THE CURRENT PREFAB.**

Do not use a builder to restore, synchronize, repair, or recreate an existing current map.

This rule exists because executing old builders can revert manually edited maps to an older design.

---

# 4. ABSOLUTE BUILDER BAN

Do not execute or invoke:
- `FinalDemoStageBuilder`
- `Milestone5SceneBuilder`
- any stage/map builder
- any prefab regeneration command
- any scene reconstruction tool
- any legacy generator that rewrites current map/stage prefabs

Do not run builders:
- during validation
- before/after editing
- before a Unity Player Build
- as a shortcut for making a new stage

New stages must be created by duplicating the CURRENT intended base prefab and modifying the copy directly.

A Unity Player Build does NOT grant permission to execute any stage/map builder.

---

# 5. CURRENT PLAYABLE STAGE FLOW

At the start of a new gameplay session, the Host/server creates one shuffled permutation containing all 8 active playable stages exactly once.

Stepping Feet is a normal stage and may appear first, in the middle, or last.

Current flow:

`8 Host-shuffled playable stages`
→ `actual final map's FinalExitAnchor`
→ `FinalExit_WallButton or FinalExit_Portal`
→ `Results`

Clients do not independently generate stage order. Reconnect preserves the active session's authoritative permutation and sequence index.

---

# 6. FINAL TARGET: 8 STAGES

1. Grey Strawberries
2. Cafe Wall
3. Stepping Feet
4. Ebbinghaus
5. Vertical–Horizontal
6. Shepard Tables
7. Hering Illusion
8. Poggendorff Illusion

---

# 7. BASE MAP DUPLICATION MILESTONE

Before/while adding new illusion content, establish two safe base-map duplication patterns.

## A. Cafe Wall Base

Duplicate the CURRENT manually edited `CafeWall` prefab.

Use that spatial structure for:
- Ebbinghaus
- Vertical–Horizontal
- Poggendorff
- Hering

Reason:
These experiments benefit from stable frontal viewing, controlled distance, and a centered experiment display.

Rules:
- original CafeWall prefab stays untouched
- no builder regeneration
- preserve room/corridor/walkway structure unless a specific new stage needs a minimal change

## B. Grey Strawberries Base

Duplicate the CURRENT manually edited `GreyStrawberries` prefab.

Use that spatial structure for:
- Shepard Tables

Rules:
- original GreyStrawberries prefab stays untouched
- no builder regeneration
- replace experiment-specific content only

---

# 8. EXISTING STAGE SPECIFICATIONS

## 8.1 Grey Strawberries

Interaction:
- palette selection

Current palette concept:
- Red
- Pink
- Orange
- Gray
- Purple
- Blue

Correct:
- Gray

Score:
- Correct: +100
- Incorrect: 0
- No Answer: 0

Reveal:
- display switches from `GreyStrawberries` to `GreyStrawberries_After`

Do not restore the old unscored Perception behavior.

---

## 8.2 Cafe Wall

Interaction:
- memory + angle reconstruction

Question flow:
- 30 seconds total
- first 15 seconds: observe pattern
- last 15 seconds: pattern hidden, adjustable answer line visible

Current target:
- 2nd horizontal divider line from the top

Visual rule:
- all horizontal mortar/divider lines use the same gray appearance
- no special 4th-line highlight
- no target-line highlight

Preserve the CURRENT manually edited pattern/layout/size unless explicitly asked to change it.

---

## 8.3 Stepping Feet

Existing stage.

It is a normal playable stage with no forced sequence position.

Question:
`파란색 점에 집중해주세요. 두 물체는 일정한 속도로 움직이나요?`

Answers:
- `일정한 속도`
- `멈췄다가 움직인다`

Correct:
- `일정한 속도`

Preserve:
- current circular experiment
- current Yellow/Blue geometry
- current constant synchronized motion
- current angular speed
- current room/map structure

The End Portal / final Results transition belongs to the independent `FinalExitModule`, not to Stepping Feet.

---

# 9. NEW STAGE SPECIFICATIONS

## 9.1 Ebbinghaus

Base:
- Cafe Wall-type spatial map

Experiment:
- two Ebbinghaus groups side by side

LEFT group:
- center circle is player-adjustable
- surrounding circles are large

RIGHT group:
- center circle is fixed
- surrounding circles are small relative to the center

Player goal:
- adjust LEFT center circle until it appears equal in size to the RIGHT center circle

Scoring:
- compare submitted LEFT center size to the true RIGHT center size
- use a defined tolerance
- within tolerance = Correct (+100)
- outside tolerance = Incorrect (0)

Reveal:
1. freeze the player-submitted size
2. hide/remove surrounding circles on both sides
3. leave the two center circles only
4. show their actual size relationship directly

Do not automatically move the player’s circle to the correct answer before comparison.

---

## 9.2 Vertical–Horizontal Illusion

Base:
- Cafe Wall-type spatial map

Experiment:
- one fixed horizontal line
- one player-adjustable vertical line

Player goal:
- adjust vertical line length until it appears equal to the horizontal line

Scoring:
- target = actual horizontal-line length
- use a defined tolerance
- within tolerance = Correct (+100)
- outside tolerance = Incorrect (0)

Reveal:
1. freeze submitted vertical length
2. animate/move the horizontal line beside the vertical line
3. position them for direct visual comparison
4. show actual mismatch or match

The reveal should explain the illusion visually rather than only through text.

---

## 9.3 Shepard Tables

Base:
- Grey Strawberries-type spatial map

Question:
- Are the two tabletops the same shape?

Answers:
- Same
- Different

Correct:
- Same

Reveal:
1. isolate one tabletop if needed
2. rotate it
3. move it toward the other tabletop
4. overlay it exactly
5. visibly prove that both tabletop shapes match

The overlap animation is the main reveal.

---

## 9.4 Hering Illusion

Base:
- Cafe Wall-type spatial map

Question:
- Are the center lines straight or curved?

Answers:
- Straight
- Curved

Correct:
- Straight

Reveal:
1. preserve the central lines
2. hide/remove the radial black lines spreading from the center
3. leave only the central lines
4. clearly show that they are straight

Use a frontal, centered viewing setup.

---

## 9.5 Poggendorff Illusion

Base:
- Cafe Wall-type spatial map

Experiment:
- central occluding strip/region
- fixed right diagonal segment
- movable left short diagonal segment

Player interaction:
- drag the LEFT short segment vertically only

Constraints:
- X fixed
- rotation fixed
- scale fixed
- Y only
- use discrete integer/grid-snapped Y positions
- do not submit unrestricted floating-point positions

Example snap values:
`..., -2, -1, 0, 1, 2, ...`

The true correct position must also correspond to one exact snap/grid position.

Scoring:
- exact snapped-position match = Correct (+100)
- any other snapped position = Incorrect (0)

Reveal:
1. freeze the player’s submitted segment position
2. recolor that player-positioned segment to a distinct comparison color
3. hide/remove the central occluding strip/region
4. extend the fixed right diagonal through the previously hidden region
5. clearly show the true continuation relative to the player’s chosen segment

Do NOT move the player-submitted segment to the correct location during Reveal.

The player’s error should remain visible.

---

# 10. NETWORK/STAGE REQUIREMENTS FOR ALL NEW STAGES

Every new stage must integrate with the existing architecture.

Preserve:
- Host/server-authoritative progression
- ServerTime timing
- immutable answer submission
- answer privacy before Reveal
- reconnect restoration
- SessionPlayerData score/result integration
- ranking integration
- Collection integration where applicable
- Question → Reveal → Completed flow
- current map entry/exit architecture

Do not create an unrelated second stage-state framework.

Extend existing systems minimally.

---

# 11. PLAYABLE STAGE REGISTRATION RULE

The playable registry contains exactly the 8 active illusion stages. Stage identity and question/scoring configuration remain Map-ID-based; sequence position comes only from the authoritative shuffled order.

`FinalExitModule`, base/template prefabs, and deprecated/reserved Map IDs are not playable registry entries and are never shuffled.

---

# 12. FINALIZED RANDOMIZATION ARCHITECTURE

Final-only End Portal/result-transition behavior is separate from Stepping Feet. Stepping Feet is a normal stage.

## Final Exit presentations
Use one shared Host-authoritative end-game/results flow with two spatial presentations selected by the actual final shuffled map.

- `FinalExit_WallButton`: Cafe Wall, Ebbinghaus, Vertical–Horizontal, Hering, and Poggendorff.
- `FinalExit_Portal`: Grey Strawberries, Shepard Tables, and Stepping Feet.

Every playable map owns a serialized `FinalExitAnchor`. Runtime creates only the selected presentation at the actual final map's anchor. Non-final maps do not display a final exit, and their normal NextStage behavior is unchanged.

Both presentations use the same completion sequence:

`Host control interaction → authoritative portal open → portal crossing → Results`

The Cafe-style presentation shows only an empty, traversable frame before activation. Its wall-mounted Host control reveals the portal and activates the shared end trigger; the wall control never enters Results directly.

Conceptually:

`Any Final Stage → its FinalExitAnchor → selected presentation → shared EndGame logic → Results`

## Host-authoritative shuffle
Host generates one shuffled order containing all 8 stages exactly once.

Example:

`Hering`
→ `Grey Strawberries`
→ `Poggendorff`
→ `Stepping Feet`
→ `Cafe Wall`
→ `Shepard Tables`
→ `Ebbinghaus`
→ `Vertical–Horizontal`
→ `Final Exit`

## Synchronization
Synchronize the Host-selected order to all Clients.

Clients must NOT independently shuffle.

Reconnect/late-join recovery must reuse the existing authoritative order rather than generate a new one.

## Validation
Verify:
- all 8 stages appear exactly once
- no duplicates
- no missing stage
- final exit appears after stage 8
- reconnect returns to the same stage order
- no client creates its own order

---

# 13. ARCHITECTURE LIMITS

- do not refactor all maps into a new framework
- do not replace NGO
- do not replace Relay
- do not change player movement
- do not redesign scoring globally
- do not rebuild existing stages from a builder
- do not synchronize legacy builders with current prefab state

---

# 14. CODEX WORK STYLE

For every task:
1. inspect the CURRENT target prefab/script first,
2. identify the smallest required change,
3. preserve unrelated systems,
4. modify current assets/scripts directly,
5. never regenerate a current map,
6. never run builders,
7. validate requested behavior plus critical regressions,
8. report exact modified files/assets.

For every stage/map task, finish the report with:

`FinalDemoStageBuilder was NOT run.`

`No stage/map prefab was regenerated from a builder.`

This is mandatory because preventing accidental reversion of manually edited maps/stages is a project-critical requirement.
