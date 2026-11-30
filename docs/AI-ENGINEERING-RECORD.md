# AI-Assisted Engineering Record

This record is included as an honest template for the candidate to finalize. The candidate should retain the actual prompts and outputs from their own AI session and should not claim tool execution that did not occur.

## Activity 1 — Requirements decomposition
**Prompt used:** Review the supplied Course Waitlist assessment and extract the required behaviors, invariants, edge cases, and deliverables for a minimal .NET service implementation.

**AI contribution summary:** Identified enrollment, duplicate prevention, prerequisite checks, FIFO promotion, ineligible-waitlist policy, invalid drops, focused tests, and proportionate architecture documentation.

**Disposition:** Accepted as a checklist, then translated into the bounded single-offering design in `docs/DESIGN-SPECIFICATION.md`.

**Verification:** Cross-check the checklist against the acceptance criteria in the supplied assessment PDF and the tests in `CourseRegistrationServiceTests.cs`.

## Activity 2 — Concurrency/design review
**Prompt used:** Review a single-offering in-memory course registration service for race conditions. Identify the critical section required to make enrollment, drop, and promotion atomic, and explain the limits of an in-process lock.

**AI contribution summary:** Recommended protecting the complete validation/read/write/promotion operation with one shared lock and documenting that this is not a distributed lock.

**Disposition:** Accepted for this single-process prototype. A database transaction/locking strategy is documented as the next step for multi-instance deployments.

**Verification:** Review the singleton registrations in `Program.cs`, the `_gate` lock in `CourseRegistrationService.cs`, and run the concurrent enrollment test.

## Candidate completion checklist
- [ ] Replace/add these entries with the exact prompts used during your own engineering session.
- [ ] Record a short excerpt of the actual AI response, not only this summary.
- [ ] Note any suggestions edited or rejected and why.
- [ ] Run `dotnet restore`, `dotnet build`, and `dotnet test` locally; record SDK version and results here.
- [ ] Review the implementation line-by-line and record any changes made after AI assistance.
- [ ] Do not report tests as passing until they have been run in your environment.
