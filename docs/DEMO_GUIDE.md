# Demonstration Guide (about 6 minutes)

## Before
1. Start Docker Desktop, then `docker compose up -d`. Check that http://localhost:8081 opens.
2. If the network changed: `scripts\configure-unity-api.ps1`.
3. Open Unity, `Assets/Scenes/EduEscapeRoom.unity`. Keep the admin panel open in a browser.

Keys: `W A S D` walk, mouse looks, `E` picks up / puts back / starts the quiz, `I` information, `1`-`4` and `Enter` answer.
All keys: `UNITY_GUIDE.md`.

## Script
| # | Do | Shows |
|---|---|---|
| 1 | Press Play | No login; the device names come from the API (FR-01) |
| 2 | Walk to the Router, look at it, press `E` | Movement, grab, INFO button beneath the device (FR-02 to FR-04) |
| 3 | Press `I` | Name, description, function (FR-05) |
| 4 | Admin panel: log in, change the Router description, save | FR-14 to FR-16 |
| 5 | In VR: REFRESH on the panel | New text without a rebuild (NFR-13) |
| 6 | Press `E` again | It returns to its stand by itself |
| 7 | Select the exit door | Five questions, submit only after all five (FR-06, FR-07) |
| 8 | Answer one wrong, submit | Red, 4/5, TRY AGAIN, door locked (FR-10, FR-12) |
| 9 | TRY AGAIN | All answers are cleared (FR-11) |
| 10 | Answer all correctly, submit | Green, 5/5, PASS, door opens (FR-09) |
| 11 | Walk through the door | "You escaped!" (FR-13) |
| 12 | Admin panel: restore the text, log out | FR-19 |

## Optional: errors
- During the quiz run `docker compose stop backend`, then submit: error with TRY AGAIN, door locked (NFR-06, NFR-07).
  Run `docker compose start backend`, wait about 15 seconds, select TRY AGAIN: the same answers are sent.
- During the quiz save a question in the admin panel, then submit: "QUIZ UPDATED", reload (BR-22).

## If the simulator is difficult to use
`docs/images/game-*.png` show each step, and `scripts\run-unity-tests.ps1 -Live` plays the whole story against the real server.
