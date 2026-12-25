@echo off
rem Stops the server and keeps its data.
docker compose --env-file "%LOCALAPPDATA%\EduEscapeVR\server.env" -f "%~dp0laptop\docker-compose.yml" stop
pause
