# Requirements Traceability

Source: SRS tables 2.3, 2.4, 2.15, 2.16 and section 2.4. "Verified" is used only for tests that were run (see `IMPLEMENTATION_REPORT.md`).
"Editor" means the real scene in Unity's Play Mode with simulated input, **not** a headset. Test names are in `vr-app/Assets/EduEscape/Tests`.

## Functional requirements
| ID | Requirement | Implementation | Test case | Status |
|---|---|---|---|---|
| FR-01 | Start without login | GameManager, scene | TC-01 | Verified in the Editor: Room_HasFiveDevices..., NoServer_ShowsError... |
| FR-02 | Move with VR controllers | XR Origin rig, room colliders | TC-02 | Verified in the Editor: WalkingAgainstTheLockedDoor..., Teleport_... |
| FR-03 | Grab, rotate, release five devices | NetworkDevice, XRGrabInteractable | TC-03 | Verified in the Editor: Grip_PicksUpTheDevice..., DroppedDevice_...; rotation follows the hand, check by eye on the headset |
| FR-04 | Information button beneath held device | InfoButton, DeviceInfoController | TC-04 | Verified in the Editor: HeldDevice_ShowsButtonBelow... (all five) |
| FR-05 | Show name, description, function | ContentService, InfoPanel, API-01 | TC-05 | Verified in the Editor: HeldDevice_... (all five), LiveTests |
| FR-06 | Five questions when leaving | ExitDoor, QuizController, API-02 | TC-06 | Verified in the Editor: SelectingTheDoor_StartsTheQuiz... |
| FR-07 | One answer per question, submit after all five | QuizSession, QuizPanel | TC-07 | Verified in the Editor: SelectingTheDoor_... , QuizSessionTests |
| FR-08 | Backend evaluates | QuizService, API-03 | TC-08 | Verified in the Editor: LiveTests; backend tests |
| FR-09 | Green score and PASS | QuizPanel | TC-09 | Verified in the Editor: FiveCorrect_ShowsPass... |
| FR-10 | Red score and TRY AGAIN | QuizPanel | TC-10 | Verified in the Editor: FourCorrect_ShowsScoreAndTryAgain... |
| FR-11 | Retry clears all answers | QuizController.Retry | TC-11 | Verified in the Editor: FourCorrect_..._RetryStartsOver |
| FR-12 | Door locked until passed | ExitDoor | TC-12 | Verified in the Editor: FailedRequest_KeepsDoorLocked..., Teleport_..., Walking... |
| FR-13 | Game ends on exit | ExitZone, GameManager | TC-13 | Verified in the Editor: FiveCorrect_..._LeavingEndsTheGame, WholeGame_WithControllers |
| FR-14 | Admin login | AuthService, auth.js, API-04 | TC-14 | Verified: integration tests + browser |
| FR-15 | View components | dashboard.js, API-01 | TC-15 | Verified: browser |
| FR-16 | Update component | ComponentService, API-05 | TC-16 | Verified: integration tests + browser |
| FR-17 | View questions and correct answers | dashboard.js, API-06 | TC-17 | Verified: browser |
| FR-18 | Update question | QuestionService, API-07 | TC-18 | Verified: unit, integration, browser |
| FR-19 | Logout | dashboard.js | TC-19 | Verified: browser |

## Jira tickets
From SRS table 2.15. The test case of FR-01 is TC-01, and so on.

| Requirement | User story | Use case | Jira |
|---|---|---|---|
| FR-01 | US-01 | UC-01 | EV-15 |
| FR-02 | US-02 | UC-02 | EV-16 |
| FR-03 | US-03 | UC-02 | EV-18 |
| FR-04 | US-04 | UC-02 | EV-19 |
| FR-05 | US-05 | UC-03 | EV-20 |
| FR-06 | US-06 | UC-04 | EV-21 |
| FR-07 | US-07 | UC-04 | EV-22 |
| FR-08 | US-08 | UC-04 | EV-33 |
| FR-09 | US-09 | UC-04 | EV-23 |
| FR-10 | US-10 | UC-04 | EV-24 |
| FR-11 | US-11 | UC-05 | EV-25 |
| FR-12 | US-12 | UC-04, UC-06 | EV-26 |
| FR-13 | US-13 | UC-06 | EV-27 |
| FR-14 | US-14 | UC-07 | EV-34 |
| FR-15 | US-15 | UC-08 | EV-35 |
| FR-16 | US-16 | UC-08 | EV-36 |
| FR-17 | US-17 | UC-09 | EV-37 |
| FR-18 | US-18 | UC-09 | EV-38 |
| FR-19 | US-19 | UC-10 | EV-39 |

## Non-functional requirements
| ID | Requirement | Implementation | Status |
|---|---|---|---|
| NFR-01 | 72 FPS on Quest | Low-poly meshes, shared materials, baked light | Open: needs the headset |
| NFR-02 | 95% of requests < 2 s | API | Verified on this computer: p95 15 ms; live server over the internet: p95 0.34 s. The first request after the free server slept took 8.3 s. Open: from the headset |
| NFR-03 | 4 of 5 users start and find information | Welcome board, labels | Open: needs five users |
| NFR-04 | 4 of 5 users can read panels | Large text, fixed distance | Open: needs five users |
| NFR-05 | Camera moves only by the player | No scripted camera; panels are placed once | Verified in the Editor: Camera_NeverMovesWithoutThePlayer. Comfort open: headset |
| NFR-06 | Error message and retry | MessagePanel, InfoPanel, QuizPanel | Verified in the Editor: NoServer_..., ApiError_..., FailedRequest_..., QuestionsNotAvailable_... |
| NFR-07 | Door locked if evaluation fails | ExitDoor listens only to QuizController.Passed | Verified in the Editor: FailedRequest_KeepsDoorLocked (4 error types), ChangedContent_... |
| NFR-08 | HTTPS | web service; certificate pinning in Unity | Verified: LiveTests use HTTPS; wrong certificate and plain HTTP are refused |
| NFR-09 | bcrypt, cost >= 10 | DbSeeder (cost 12) | Verified: integration test |
| NFR-10 | Protected endpoints reject invalid tokens | [Authorize] | Verified: integration tests |
| NFR-11 | No stored player data, also not in logs | No table; no body logging; nginx access log off | Verified: table test, log search |
| NFR-12 | Runs on Quest with OpenXR | OpenXR + Meta Quest feature group | Open: needs the headset |
| NFR-13 | Content updates without rebuild | Content read from the API | Verified: AdminUpdate_AppearsInTheLab... against the real server |
| NFR-14 | Reject invalid quiz updates | QuestionService | Verified: unit + integration tests |

## Phase 3 assignment
| Item | Status |
|---|---|
| 2.1 Schema, migrations, seed, ORM | Verified |
| 2.2 Two actors, JWT, roles | Verified |
| 2.2 "Full CRUD" | Read and update through the API, as SRS BR-20 requires (no add/delete). Decided by the team on 25 December 2026. Insert/retrieve/update/delete is tested at database level |
| 2.3 Two design patterns | Verified: Repository, Strategy (also Observer in Unity) |
| 2.4 Dynamic UI/VR data, loading and error states | Verified |
| 3 Unit and integration tests | Verified; headset open |
| 4 Docker Compose | Verified |
| 5 Jira, branches, pull requests, review | Team action |

## Phase 4 assignment
| Item | Status |
|---|---|
| Production container, secrets outside the code | Verified: run locally with 0.5 GB for each service, and live |
| CI on pull requests | Verified: pull request 4 |
| CD after a merge to `main` | Verified: 26 December 2026, second attempt; the live server answers with the merged commit |
| Cloud server with HTTPS | Verified as player; admin endpoints refuse calls without a token. Open: admin login on the live panel |
| Admin change reaches the player | Verified: browser test against the production image |
| Swagger and Postman for both actors | Verified: integration test; 23 requests, 40 checks |
| APK for the live server | Verified: built, signature checked, published as v1.0.0. Open: start it on a headset |
| Jira reports, presentation | Team action |
