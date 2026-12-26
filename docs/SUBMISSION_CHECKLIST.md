# Submission checklist

State on 26 December 2026. "Team" marks steps that need a person: an approval, a login, a headset or Jira.

## Phase 2: requirements, GitHub, Jira
| Item | Where | State |
|---|---|---|
| Scope, business rules, actors, FR, NFR | [SRS](EduEscape_VR_SRS.pdf) 2.1 to 2.4 | Done |
| User stories with acceptance criteria, use cases | SRS 2.5, 2.6 | Done |
| Traceability with Jira tickets and test cases | SRS 2.7, kept current in [REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md) | Done |
| Architecture, ERD, tables, API | SRS chapter 3 | Done |
| Public repository, members, folders | SRS 4.1, this repository | Done |
| Backlog, story points, owners, sprints | SRS 4.2 to 4.5 with the link to the board | Done in the SRS |
| The instructor can open the Jira board | Jira > project settings > access | Team: check |

## Phase 3: implementation
| Item | Where | State |
|---|---|---|
| Schema, migrations, seed data, ORM | `backend/EduEscape.Api/Data`, `Migrations`, `database/schema.sql` | Done |
| API for two actors, JWT, roles, validation | `backend/EduEscape.Api` | Done |
| "Full CRUD" | Read and update only, SRS rule BR-20; decided by the team | Explain it in the defense |
| Two design patterns | [DESIGN_PATTERNS.md](DESIGN_PATTERNS.md) | Done |
| VR game and admin panel with live data, loading and error states | `vr-app`, `admin-panel` | Done |
| Unit and integration tests | `backend/EduEscape.Api.Tests`, `vr-app/Assets/EduEscape/Tests` | Done |
| Docker Compose | `docker-compose.yml` | Done; Team: run it once on each member's computer |
| Branches, reviewed pull requests | Pull requests 1, 2 and 3 | Merged |
| Jira tickets moved to Done with the real sprint dates | Jira | Team |

## Phase 4: deployment and defense
| Item | Where | State |
|---|---|---|
| Production container, settings outside the code | `Dockerfile`, `docker-compose.prod.yml` | Done |
| CI: lint, build, unit, integration, API and browser tests | `.github/workflows/ci.yml` | Runs on pull request 4 |
| CD: image and deployment | `.github/workflows/cd.yml` | Starts after the merge; needs the secret `RAILWAY_TOKEN` |
| Live server | [Panel](https://app-production-27529d7c.up.railway.app), [Swagger](https://app-production-27529d7c.up.railway.app/swagger) | Online; Team: log in to the panel once and save an edit |
| API documentation | Swagger, `docs/postman` | Done |
| Quest APK in GitHub Releases | `scripts/release-apk.ps1` | Built; published after the merge |
| Presentation | [DEFENSE_GUIDE.md](DEFENSE_GUIDE.md) | Team: rehearse, every member answers the pattern questions |
| Jira velocity, points per member | Jira > Reports | Team |

## Only the team can do
1. Review and merge pull request 4. A member who did not write it approves it.
2. After that merge, open a pull request from `main` to `develop`, so that both branches are equal (SRS 4.1.4).
3. Quest headset: the nine steps in [IMPLEMENTATION_REPORT.md](IMPLEMENTATION_REPORT.md) section 9, then five users with [USER_TEST_FORM.md](USER_TEST_FORM.md). Without them NFR-01, 03, 04 and 12 stay open.
4. Jira, as in the tables above.
5. About 24 January 2027: choose Railway's Free plan, see [DEPLOYMENT.md](DEPLOYMENT.md). Otherwise the live server stops.
