# I Unit Movement Plan

Date: 2026-05-14
Spec: `docs/specs/2026-05-14-i-unit-movement-design.md`

## Objective

Build the first deterministic lane movement slice on top of H combat core.

## Tasks

- [x] Add I movement design document.
- [x] Replace diagonal target-chasing movement with lane-forward movement.
- [x] Let units advance when no target exists.
- [x] Block movement at board bounds when a board is present.
- [x] Add EditMode tests for lane direction, no-target advance, bounds, and row preservation.
- [x] Run UnitTests and full EditMode suite.
- [x] Smoke test Bootstrap -> Game.
- [x] Commit I movement update.

## Implementation Notes

- Keep movement in `Unit` for this slice; avoid introducing a separate movement
  system until occupancy and formations are defined.
- Keep `moveSpeed = 0` as the default so existing tests and stationary units
  remain unchanged.
- Use existing `GridCoord`, `Board`, and `TickManager` patterns.
