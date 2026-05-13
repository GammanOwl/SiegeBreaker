# I Unit Movement Design

Date: 2026-05-14
Status: implementation slice
Depends on: H combat core

## Goal

Extend the H combat slice so units can advance along their lane before combat.
The first I slice keeps movement deterministic and grid-based:

- Units move at most one cell per movement step.
- Movement is tick-cooldown based, derived from `moveSpeed` cells per second.
- A unit attacks only while stationary and in range.
- A unit that moves during a tick does not attack in that same tick.

## Rules

### Lane Direction

Movement is lane-forward, not free target chasing.

- `Faction.Player` advances toward increasing `col`.
- `Faction.Enemy` advances toward decreasing `col`.
- `row` is preserved during this slice.

This replaces the previous temporary "step toward target" behavior, which could
move diagonally.

### Target Present

Each live unit still evaluates the nearest enemy.

- If the nearest enemy is in Chebyshev attack range, the unit tries to attack.
- If the nearest enemy is outside attack range, the unit tries to advance one
  lane-forward cell.
- If movement occurs, the unit spends the tick moving and cannot attack until a
  later tick.

### No Target Present

A live unit with no target still advances lane-forward if it has movement speed.
This supports enemy marching before player contact.

### Board Bounds

If `Board.Instance` exists, movement is blocked when the next cell would be out
of bounds. Blocked movement does not consume movement cooldown.

If no board exists, tests and pure logic may still move on the infinite grid.

### Occupancy

Cell occupancy and collision blocking are intentionally out of scope for this
slice. Multiple units may occupy the same cell until a later spawn/formation
slice introduces lane occupancy rules.

## Test Coverage

Add EditMode coverage for:

- enemy out of range advances left one cell;
- moving does not also attack;
- movement cooldown prevents moving on the next tick;
- in-range units attack without moving;
- enemy with no target advances;
- player advances right;
- board edge blocks movement out of bounds;
- movement preserves row.

## Out of Scope

- diagonal pursuit;
- pathfinding;
- lane occupancy;
- per-lane spawn waves;
- animation timing beyond triggering Walk;
- arrival or fortress damage.
