# Design Specification — Course Waitlist

## 1. Scope and service boundary
This service implements only one course offering's enrollment, drop, and waitlist promotion. The API is an adapter; business rules live in the application service and domain model. There is no UI, catalog, payment, identity integration, database, or term management.

## 2. Data/API design
`CourseOffering` contains course ID, fixed capacity, enrolled learner IDs, waitlisted learner IDs, and the prerequisite-qualified learner set. The application boundary is `ICourseRegistrationService`; storage is accessed through `ICourseRepository`. API endpoints:
- `POST /api/enrollments` with `{ "learnerId": "..." }`
- `DELETE /api/enrollments/{learnerId}`
- `GET /api/course`

Responses include a `RegistrationStatus`, human-readable message, learner ID, and optional promoted learner ID. Status returns capacity, available seats, and both ordered learner lists.

## 3. Invariants
- Enrollment count never exceeds capacity.
- Available seats equal capacity minus enrollment count.
- A learner is in at most one active state.
- Duplicate requests are idempotent with explicit duplicate statuses.
- Waitlist order is FIFO.
- A successful drop/promotion is atomic with respect to other requests handled by this process.

## 4. Workflow
### Enroll
Validate learner ID; reject blank values. Under the service lock, check enrolled duplicate, waitlist duplicate, and prerequisite eligibility. If eligible and a seat exists, enroll; otherwise append once to the waitlist.

### Drop
Validate learner ID. Under the service lock, remove from waitlist if present (no seat created); otherwise remove from enrolled. If not enrolled, return `NotRegistered`. After a successful enrolled drop, inspect the waitlist from its head. Remove ineligible entries and continue; enroll the first eligible entry. If no eligible entry remains, the seat stays available.

## 5. Assumptions and tradeoffs
Prerequisite qualification is a fixed allow-list seeded in infrastructure because the assessment supplies no prerequisite data model. Ineligible learners are skipped and discarded during promotion; they cannot block later eligible learners. The implementation uses a single process-wide service lock, appropriate for the in-memory single-instance prototype. A database-backed multi-instance deployment would require transactional coordination.

## 6. Concurrency/persistence
The application service is singleton-scoped and serializes each full state transition and status read using `lock`. This prevents two concurrent enrollments from claiming the same final seat and prevents drop/promotion interleaving. This guarantee is process-local only. State is volatile and reset at startup.

## 7. Verification plan
Run `dotnet test`. Tests cover available capacity, full capacity, duplicate enrollment/waitlist requests, FIFO promotion, prerequisite failure, invalid and repeated drops, changed eligibility skip behavior, and concurrent enrollment capacity bounds.

## Optional browser UI
A responsive static dashboard is served from the API project's `wwwroot` directory and consumes the existing REST endpoints. This is an optional presentation layer outside the supplied assessment's stated scope boundary.
