# SIC - Next Step Plan

## Context

The repository already has a working minimal end-to-end pipeline:

- `.sic` binary loading
- structural validation
- execution of a reduced instruction subset
- rendering to a final raster image
- a CLI that can generate a sample `.sic` file and render it to `.ppm`

That means the next logical step is not a new demo, but hardening the current flow so it becomes a reusable developer workflow instead of a single hardcoded sample.

## Next Logical Step

Expand the current minimal pipeline into a real, file-driven validation path that can be exercised manually and in tests with external `.sic` files, while gradually widening support toward the documented minimal implementable profile.

## Why this is the next step

The current state proves the pipeline works, but only for a synthetic sample built in code. The next milestone should validate the system against files on disk, make inspection easier, and reduce the gap between the demo flow and the documented SIC profile.

## Scope for the next milestone

1. Keep the current working flow intact.
2. Add a CLI inspection command to show header, chunks, and instruction summary.
3. Add file-based fixtures for valid and invalid `.sic` inputs.
4. Improve validation errors so they are actionable from the CLI.
5. Extend support from the current reduced subset toward the documented minimum profile, in small increments.

## Recommended implementation order

1. Add `inspect` to the CLI.
2. Add sample files under a test fixtures folder.
3. Add tests that load `.sic` from disk instead of building bytes inline.
4. Expand parser and validator coverage for additional minimal-profile instructions.
5. Add rendering assertions for more than one shape and state change.

## Acceptance criteria

- A developer can point the CLI at a real `.sic` file and see what is inside it.
- The integration tests can use actual fixture files from disk.
- Invalid files fail with clear messages.
- The current minimal flow still renders correctly.

## Non-goals

- PNG to SIC compilation.
- Format selection logic.
- Benchmarking tooling.
- Full ISA coverage.
- UI/editor tooling.

## Suggested file locations

- `Plans/next_step_minimal_profile_hardening.md`
- `tests/fixtures/`
- `src/SIC.Cli/`

## Outcome expected from this step

A solid development loop for SIC: load a real file, inspect it, validate it, render it, and test it using persistent fixtures.