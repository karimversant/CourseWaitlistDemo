# Course Waitlist API (.NET 10)

A deliberately bounded implementation of the interview assessment: one course offering, enrollment, dropping, prerequisite checks, and FIFO waitlist promotion. No frontend, database, identity provider, payments, or multi-term registration are included.

## Prerequisites
- .NET 10 SDK
- Git (optional, for GitHub submission)

## Run locally
From the repository root:

```bash
dotnet restore
dotnet build
dotnet run --project src/CourseWaitlist.Api
```

Open the Swagger URL printed by ASP.NET Core (typically `http://localhost:5xxx/swagger` or `https://localhost:7xxx/swagger`).

## Run tests
```bash
dotnet test
```

## API
The demo offering is `COURSE-101`, capacity `2`. The in-memory prerequisite-qualified learner IDs are `learner-001` through `learner-010`.

| Method | Route | Body | Purpose |
|---|---|---|---|
| GET | `/api/course` | — | Current seats, enrolled learners, waitlist |
| POST | `/api/enrollments` | `{"learnerId":"learner-001"}` | Enroll or waitlist |
| DELETE | `/api/enrollments/{learnerId}` | — | Drop enrollment; attempt promotion |
| GET | `/health` | — | Health check |

Example:
```bash
curl -X POST http://localhost:5000/api/enrollments \
  -H "Content-Type: application/json" \
  -d '{"learnerId":"learner-001"}'
curl http://localhost:5000/api/course
```
Use the actual local URL printed by `dotnet run`.

## Assumptions and policy
1. There is exactly one seeded course offering.
2. Prerequisite eligibility is represented by a fixed allow-list in `InMemoryCourseRepository`. A learner not in the list is ineligible.
3. A learner can have at most one active registration state: enrolled OR waitlisted.
4. Duplicate enrollment attempts return `AlreadyEnrolled` or `AlreadyWaitlisted` and do not mutate state.
5. Ineligible learners are rejected at initial enrollment. If eligibility has changed while they are waiting, promotion scans from the head, removes ineligible entries, and promotes the earliest remaining eligible learner. Thus ineligible entries are **skipped and discarded**, not retained to block the queue.
6. Dropping a waitlisted learner removes that queue entry but does not create a seat. Dropping an enrolled learner opens a seat and immediately attempts promotion.
7. The service returns a structured result; API currently uses HTTP 200 for business outcomes, while malformed/empty learner IDs return an `InvalidRequest` result. This keeps outcome details in the response body for this small prototype.

## Architecture
- **Domain**: `CourseOffering` owns capacity, enrollment and waitlist collections, and prerequisite eligibility.
- **Application**: `CourseRegistrationService` orchestrates validation, state transitions, and FIFO promotion behind `ICourseRegistrationService` and `ICourseRepository`.
- **Infrastructure**: `InMemoryCourseRepository` supplies the single seeded offering.
- **API**: Minimal ASP.NET Core endpoints expose the application service and Swagger.
- **Tests**: xUnit tests exercise service behavior; Moq supplies the repository boundary; FluentAssertions improves assertions.

### Key invariants
- `0 <= enrolled count <= capacity`.
- A learner is not simultaneously enrolled and waitlisted.
- No learner appears more than once in either collection.
- Waitlist order is insertion order (FIFO).
- Promotion occurs within the same service critical section as dropping.
- Available seats are always `capacity - enrolled count`.

### Concurrency and persistence
The service is registered as a singleton and uses one private monitor lock around each complete state-changing workflow and status snapshot. This prevents interleaving between API requests in this single process. The repository is also a singleton and stores one in-memory object. State is lost on process restart. For multiple API instances or durable state, replace this approach with a database transaction/row lock or optimistic concurrency mechanism; an in-process `lock` is not distributed.

## GitHub submission
Create an empty GitHub repository, then from this folder run:
```bash
git init
git add .
git commit -m "Implement course enrollment and FIFO waitlist"
git branch -M main
git remote add origin https://github.com/<your-user>/<your-repository>.git
git push -u origin main
```
Do not commit secrets or local build output.

## Limitations / follow-up risks
- Fixed demonstration eligibility allow-list; no learner/prerequisite management API.
- One offering only; no course catalog or identity model.
- In-memory state resets on restart and is not shared across instances.
- Business outcomes currently use HTTP 200; a production API may map invalid requests and conflicts to 400/409.
- No authentication/authorization or audit history, intentionally outside the assessment scope.


## Responsive browser UI
A responsive dashboard is served from `src/CourseWaitlist.Api/wwwroot`; no separate frontend build is required. Run the API and open its root URL. The UI supports enrollment, roster viewing, waitlist order, learner drop/removal, capacity metrics, and refresh. Swagger remains at `/swagger`.

**Assessment scope note:** The supplied interviewer brief explicitly excludes a frontend. This UI is an optional demonstration layer added at your request; check whether the interviewer wants it included in the submitted assessment.
