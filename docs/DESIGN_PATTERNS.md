# Design Patterns in EduEscape VR

Phase 3 requires at least two Software Design Patterns. EduEscape VR implements:

| # | Pattern | Category | Where |
|---|---------|----------|-------|
| 1 | **Repository** | Structural | `Interfaces/I*Repository.cs`, `Repositories/*Repository.cs` |
| 2 | **Strategy** | Behavioral | `Interfaces/IServices.cs` (`IPassPolicy`), `Services/AllCorrectPassPolicy.cs`, `Services/ThresholdPassPolicy.cs`, used by `Services/QuizService.cs` |
| 3 | **Observer** | Behavioral | Unity: `QuizController.Passed`/`Changed`, heard by `ExitDoor` and `QuizPanel`; `ContentService.Changed`, heard by `StationLabel`, `DeviceInfoController`, `GameManager` |

Patterns 1 and 2 are the two required ones. Both are covered by unit tests in `backend/EduEscape.Api.Tests/Unit`.

---

## 1. Repository Pattern

### Where
- Interfaces: `IComponentRepository`, `IQuestionRepository`, `IAdminRepository`
- Implementations: `ComponentRepository`, `QuestionRepository`, `AdminRepository`
- Consumers: `ComponentService`, `QuestionService`, `QuizService`, `AuthService`

```mermaid
classDiagram
  class QuizService
  class QuestionService
  class IQuestionRepository {
    <<interface>>
    +GetAllWithOptionsAsync()
    +GetByIdWithOptionsAsync(id)
    +SaveChangesAsync()
  }
  class QuestionRepository
  class AppDbContext
  QuizService ..> IQuestionRepository
  QuestionService ..> IQuestionRepository
  QuestionRepository ..|> IQuestionRepository
  QuestionRepository --> AppDbContext
```

### Problem it solves
Without it, controllers and services would contain EF Core queries (`Include`, `Where`, `SaveChanges`).
Business rules (quiz evaluation, validation) would be tangled with data access and could not be tested without a real database.

### Why we chose it
- **Separation of concerns:** services contain business logic only; only repositories know about EF Core/MySQL.
- **Testability:** unit tests replace `IQuestionRepository` with a mock, so `QuizService` is tested in isolation (required by the Phase 3 testing section).
- **Single place for queries:** e.g. "questions with their options" is written once in `QuestionRepository` and reused by API-02, API-03, API-06 and API-07.
- **Maintainability:** changing the database or a query does not touch the services or controllers.

### Request flow (API-02)
`QuestionsController` -> `IQuestionService` -> `IQuestionRepository` -> `AppDbContext` -> MySQL -> DTO (without `isCorrect`).

---

## 2. Strategy Pattern

### Where
- Strategy interface: `IPassPolicy.IsPassed(score, totalQuestions)`
- Concrete strategies: `AllCorrectPassPolicy` (default, 5/5) and `ThresholdPassPolicy` (minimum score)
- Context: `QuizService` (calls `passPolicy.IsPassed(...)`)
- Selection: `Program.cs` registers the strategy from configuration (`Quiz:MinPassScore`)

```mermaid
classDiagram
  class QuizService {
    -IPassPolicy passPolicy
    +EvaluateAsync(request)
  }
  class IPassPolicy {
    <<interface>>
    +IsPassed(score, total) bool
  }
  class AllCorrectPassPolicy
  class ThresholdPassPolicy
  QuizService o--> IPassPolicy
  AllCorrectPassPolicy ..|> IPassPolicy
  ThresholdPassPolicy ..|> IPassPolicy
```

### Problem it solves
The rule "what counts as passing" (BR-12: 5/5) is a business decision that may change (for example 4/5 for an easier level).
If it were hard-coded as `score == 5` inside `QuizService`, every change would modify tested evaluation code (violating the Open/Closed Principle).

### Why we chose it
- **Open/Closed:** a new passing rule is a new class implementing `IPassPolicy`; `QuizService` is not modified.
- **No `if/else` chains** for pass rules inside the service.
- **Easy to test:** each policy is a tiny pure class with its own unit tests (e.g. `IsPassed(5,5)` true, `IsPassed(4,5)` false).
- **Current behavior is unchanged:** the default is `AllCorrectPassPolicy`, which follows BR-12 exactly. `ThresholdPassPolicy` is only used if `Quiz:MinPassScore` is configured.

### Example
```csharp
// default (BR-12): passes only at 5/5
new AllCorrectPassPolicy().IsPassed(4, 5);      // false
// alternative: pass at 4/5 or better
new ThresholdPassPolicy(4).IsPassed(4, 5);      // true
```

---

## 3. Observer Pattern (Unity)

`QuizController` raises events and does not know who listens. `QuizPanel` draws the new state; `ExitDoor` unlocks.

- **Problem it solves:** without it the quiz would have to call the door and the screen directly, and every error path would
  need code that keeps the door closed.
- **Why we chose it:** the door reacts to one event only, `Passed`, which is raised after a valid 5/5 reply. All other results
  leave it locked without extra code (NFR-07). The Play Mode tests check every error type.

---

## Likely questions in the defense

**Why Repository and not calling `DbContext` directly?**
`DbContext` is already a unit of work, but using it directly in services couples business logic to EF Core and makes unit testing require a database. The repository gives a small interface that can be mocked.

**Is Repository over-engineering for a 4-table database?**
The database is small, but the pattern costs little and gives us isolated unit tests for the quiz logic, which is the most important logic in the system.

**Why is `ThresholdPassPolicy` in the code if the SRS requires 5/5?**
It demonstrates that the rule can change without editing `QuizService`. It is disabled by default, so system behavior still matches BR-12.

**Is Dependency Injection a design pattern?**
We do not count it as one of the two patterns. It is the mechanism ASP.NET Core uses to supply the repository and strategy implementations to the services.

**Where is the pattern code, in one sentence?**
Repository: `Repositories/` folder. Strategy: `IPassPolicy` and the two `*PassPolicy` classes in `Services/`, used by `QuizService`.
