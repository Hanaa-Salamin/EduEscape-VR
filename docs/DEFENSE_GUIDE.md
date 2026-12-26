# Final demonstration and defense

## Before the presentation
1. Ten minutes before: open [Swagger](https://app-production-27529d7c.up.railway.app/swagger). The free server sleeps, and this wakes it up (8 seconds in our test). Repeat right before the start.
2. Open: admin panel, Swagger, GitHub **Actions**, GitHub **Releases**, Jira reports, the game (headset or laptop).
3. Plan B if the internet fails: `docker compose up -d` and the laptop game (`DEMO_GUIDE.md`).

## Order (suggestion for three speakers)
| Speaker | Shows |
|---|---|
| 1 | Player: pick up a device, INFO, quiz with one wrong answer, retry, 5/5, the door opens |
| 2 | Administrator: login, change a text, REFRESH in the game shows it. Swagger: the same call with and without the token (200 and 401) |
| 3 | GitHub Actions: a green CI run with its jobs, the CD run after a merge, the release. Then Jira |

Every member should be able to answer the questions below, not only the one who presents that part.

## Design patterns: where and why
| Pattern | Open these files | One sentence |
|---|---|---|
| Repository | `backend/EduEscape.Api/Interfaces/IQuestionRepository.cs`, `Repositories/QuestionRepository.cs`, used in `Services/QuizService.cs` | Services do not know EF Core, so the quiz rules are tested without a database |
| Strategy | `Interfaces/IServices.cs` (`IPassPolicy`), `Services/AllCorrectPassPolicy.cs`, `Services/ThresholdPassPolicy.cs`, chosen in `Program.cs` | The rule for passing can change without changing `QuizService` |
| Observer (Unity) | `vr-app/Assets/EduEscape/Scripts/Quiz/QuizController.cs` (`event Action Passed`), `Door/ExitDoor.cs` (`quiz.Passed += Unlock`) | The door reacts to one event only, so every error leaves it locked |

| Question | Answer |
|---|---|
| Why not `DbContext` in the services? | The rules would depend on EF Core, and unit tests would need a database |
| Why not `if (score == 5)`? | Every new rule would change tested code. Now it is a new class |
| Why an event and not a direct call to the door? | The quiz would have to know the door, and each error path would need code to keep it closed |

More: `DESIGN_PATTERNS.md`.

## DevOps questions
| Question | Answer |
|---|---|
| Why three stages in the Dockerfile? | Build tools and source code do not reach the final image: smaller, and less to attack |
| Where are the passwords? | In the hosting settings and GitHub secrets. The code only has names of variables |
| What stops broken code? | CI runs on every pull request; CD runs only after a green CI on `main` |
| How is there no downtime? | The old version stays online until `/health` of the new one answers, and that checks the database too |
| Integration or unit test? | Unit: one class with mocks. Integration: the real API with a temporary MySQL 8 |
| Why no add and delete in the API? | SRS rule BR-20: the room always has five devices and five questions |
| Why is there no player login? | The SRS defines the player without an account, and nothing about players is stored |

## Agile metrics
- Jira: **Reports > Velocity** and **Burndown**, and the board filtered by *Done* with story points per member.
- GitHub: **Insights > Contributors** and **Insights > Pulse**. Contributors counts commits on `main` only, by the email of each commit.
