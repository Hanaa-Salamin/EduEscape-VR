# EduEscape VR

[![CI](https://github.com/Hanaa-Salamin/EduEscape-VR/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Hanaa-Salamin/EduEscape-VR/actions/workflows/ci.yml)

An educational VR escape room about five networking devices: Router, Switch, Wireless Access Point, Network Interface Card
and Ethernet Cable. The player picks up the devices, reads their information, and must answer all five quiz questions
correctly to open the exit door. An administrator edits the texts and questions on a web page; the game shows the new
content without being rebuilt.

![The lab](docs/images/room-start.png)

| Part | Technology | Folder |
|---|---|---|
| VR application | Unity 6000.3.31f1, XR Interaction Toolkit, OpenXR, URP | `vr-app` |
| REST API | ASP.NET Core 8, EF Core, JWT, bcrypt | `backend` |
| Admin panel | HTML, CSS, JavaScript | `admin-panel` |
| HTTPS entry point | nginx | `web` |
| Database | MySQL 8 | Docker volume |

## Main Features

### Player

- Access the game without registration or login.
- Move and interact within the virtual room.
- Grab, rotate, and examine networking components.
- View component descriptions and functions.
- Complete a five-question multiple-choice quiz.
- Retry the quiz if any answer is incorrect.
- Unlock the exit door after achieving a score of 5/5.

### Administrator

- Log in securely.
- View and update networking component information.
- View and update quiz questions and answer options.
- Manage correct answers.
- Log out securely.

## System Architecture

The system follows a three-tier client-server architecture:

- Presentation Layer: Unity VR Application and Web Admin Panel.
- Application Layer: ASP.NET Core REST API.
- Data Layer: MySQL Database.

Player accounts, scores, and gameplay history are not permanently stored.

## Start the server
Needs Docker Desktop. The first time, copy the settings file and replace every `<...>` value in it:

```powershell
copy .env.example .env
```
```powershell
docker compose up -d --build
```

| Address | Use |
|---|---|
| http://localhost:8081 | Admin panel on this computer |
| http://localhost:8080/swagger | API documentation |
| `https://<computer address>:8443` | Unity, Meta Quest and the admin panel over HTTPS |

`docker compose stop` stops the system and keeps the data. **Do not use `docker compose down -v`: `-v` deletes the database.**

## Connect Unity to the server
Once per computer, after the server has started (it creates the HTTPS certificate):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\configure-unity-api.ps1
```

This writes `vr-app/Assets/StreamingAssets/api-config.json` with the address and the certificate fingerprint. Run it again
if the computer gets another address. Details: [docs/UNITY_GUIDE.md](docs/UNITY_GUIDE.md).

## Play
Open `vr-app` in Unity 6000.3.31f1, open `Assets/Scenes/EduEscapeRoom.unity`, press Play. Mouse and keyboard work without a headset; the keys are shown on the screen.
Step-by-step demonstration: [docs/DEMO_GUIDE.md](docs/DEMO_GUIDE.md).

## Without Unity, and for teammates
`scripts\make-packages.ps1` makes two zip files: the Unity project, and a Windows program that needs no Unity. Both need Docker Desktop.
Instructions in Arabic: [laptop/GUIDE-AR.html](laptop/GUIDE-AR.html).

## Test
```powershell
dotnet test backend/EduEscape.sln
```
```powershell
powershell -ExecutionPolicy Bypass -File scripts\run-unity-tests.ps1 -Live
```
Docker must be running for the backend tests, and the Unity window must be closed for the Unity tests.

## Documents
| File | Content |
|---|---|
| [IMPLEMENTATION_REPORT.md](docs/IMPLEMENTATION_REPORT.md) | What was built, test results, limits, what is left |
| [REQUIREMENTS_TRACEABILITY.md](docs/REQUIREMENTS_TRACEABILITY.md) | Every SRS requirement, where it is implemented, how it was tested |
| [SUBMISSION_CHECKLIST.md](docs/SUBMISSION_CHECKLIST.md) | Every item of phases 2, 3 and 4, where it is, what is open |
| [DEPLOYMENT.md](docs/DEPLOYMENT.md) | Production image, CI/CD, cloud setup, APK release, API documentation |
| [DEFENSE_GUIDE.md](docs/DEFENSE_GUIDE.md) | Final presentation and likely questions |
| [UNITY_GUIDE.md](docs/UNITY_GUIDE.md) | Editor menu, connection settings, simulator keys, Android build, headset |
| [DEMO_GUIDE.md](docs/DEMO_GUIDE.md) | Demonstration script |
| [USER_TEST_FORM.md](docs/USER_TEST_FORM.md) | Form for the five-user test (NFR-03, NFR-04) |
| [DESIGN_PATTERNS.md](docs/DESIGN_PATTERNS.md) | Repository, Strategy, Observer |
| [ASSET_LICENSES.md](docs/ASSET_LICENSES.md) | Sources and licences |

Players have no accounts, and their answers and scores are never stored.

## Academic Information

- University: Palestine Polytechnic University
- College: Information Technology and Computer Engineering
- Course: Software Engineering

## Project Status

Phase 4: containers, CI/CD and cloud deployment, see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md). Phase 3 results and open points: [docs/IMPLEMENTATION_REPORT.md](docs/IMPLEMENTATION_REPORT.md).

## GitHub–Jira Integration

The EduEscape VR repository is connected to Jira using GitHub for Atlassian.

All team members should include the corresponding Jira issue key in branch names, commit messages, and pull request titles to support development tracking and traceability.

Example: EV-11 — Initialize GitHub Repository.
