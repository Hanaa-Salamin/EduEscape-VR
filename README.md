# EduEscape VR

## Project Overview

EduEscape VR is an interactive educational virtual reality escape room designed to help users learn about networking components using Meta Quest headsets.

The game combines interactive 3D component exploration with an educational quiz in a virtual room.

## Networking Components

The virtual room contains five networking components:

- Router
- Switch
- Wireless Access Point (AP)
- Network Interface Card (NIC)
- Ethernet Cable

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

## Technology Stack

| Technology | Purpose |
|---|---|
| Unity | VR game development |
| C# | Gameplay and backend programming |
| XR Interaction Toolkit | VR interaction |
| OpenXR | Headset integration |
| Meta Quest | Target VR platform |
| ASP.NET Core | REST API development |
| HTML, CSS, JavaScript | Web administration interface |
| MySQL | Database management |
| GitHub | Version control |
| Jira | Agile project management |

## Academic Information

- University: Palestine Polytechnic University
- College: Information Technology and Computer Engineering
- Course: Software Engineering

## Project Status

Phase 2: Software Requirements Specification (SRS), GitHub Repository, and Jira Setup.

The system is currently in the planning and design stage. Implementation and integration are planned for future development sprints.

## GitHub–Jira Integration

The EduEscape VR repository is connected to Jira using GitHub for Atlassian.

All team members should include the corresponding Jira issue key in branch names, commit messages, and pull request titles to support development tracking and traceability.

Example: EV-11 — Initialize GitHub Repository.
