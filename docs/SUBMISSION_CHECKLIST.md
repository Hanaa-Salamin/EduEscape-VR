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
| Branches, reviewed pull requests | Pull requests 1 to 4 | Merged |
| Jira tickets moved to Done with the real sprint dates | Jira | Team |

## Phase 4: deployment and defense
| Item | Where | State |
|---|---|---|
| Production container, settings outside the code | `Dockerfile`, `docker-compose.prod.yml` | Done |
| CI: lint, build, unit, integration, API and browser tests | `.github/workflows/ci.yml` | Done: green on pull request 4 and on `main` |
| CD: image and deployment | `.github/workflows/cd.yml` | Done: [first run](https://github.com/Hanaa-Salamin/EduEscape-VR/actions/runs/51922948654) after the merge of pull request 4. The registry refused the image once; the repeated run passed |
| Live server | [Panel](https://app-production-27529d7c.up.railway.app), [Swagger](https://app-production-27529d7c.up.railway.app/swagger) | Online; Team: log in to the panel once and save an edit |
| API documentation | Swagger, `docs/postman` | Done |
| Quest APK in GitHub Releases | [Release v1.0.0](https://github.com/Hanaa-Salamin/EduEscape-VR/releases/tag/v1.0.0), `scripts/release-apk.ps1` | Published; not tried on a headset |
| Presentation | [DEFENSE_GUIDE.md](DEFENSE_GUIDE.md) | Team: rehearse, every member answers the pattern questions |
| Jira velocity, points per member | Jira > Reports | Team |

## Only the team can do
1. Review and merge the pull request from `main` to `develop`, so that `develop` has everything (SRS 4.1.4).
2. Quest headset: the nine steps in [IMPLEMENTATION_REPORT.md](IMPLEMENTATION_REPORT.md) section 9, then five users with [USER_TEST_FORM.md](USER_TEST_FORM.md). Without them NFR-01, 03, 04 and 12 stay open.
3. Jira, as in the tables above.
4. About 24 January 2027: choose Railway's Free plan, see [DEPLOYMENT.md](DEPLOYMENT.md). Otherwise the live server stops.
