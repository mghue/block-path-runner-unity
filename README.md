# Block Path Runner

A Unity prototype for a Mario-like side-scroller where the player builds the path forward using limited blocks before each run.

## How to play

1. Open this folder in Unity.
2. Press Play in any empty scene. The game bootstraps itself automatically.
3. Pick blocks from the bottom toolbar, then click the grid ahead of the character to place them.
4. Press Run. The character auto-runs across the path you built.
5. Reach the green checkpoint to get the next limited block set.

## Blocks

- Normal: flat platform.
- Uphill: sloped platform that helps the runner climb.
- Downhill: sloped platform that drops the runner.
- Jump: launches the runner when touched.
- Speed: boosts forward speed when touched.
- Grow: makes the runner bigger and heavier.
- Shrink: makes the runner smaller and lighter.

## Combos

Blocks can be stacked on the same grid cell. Stacked effects combine:

- Jump + Speed launches higher and farther.
- Jump + Grow gives a heavier but powerful stomp jump.
- Speed + Shrink gives a nimble dash.
- Grow + Shrink together normalizes size but still consumes both inventory slots.

The prototype is intentionally code-driven and uses generated sprites, so it does not require imported art assets to run.
