# Production image: REST API + admin panel in one container (docs/DEPLOYMENT.md).
# Only the last stage is published, so the image has no SDK, Node, source code or secrets.

# ---- Stage 1: build the backend ----
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS backend
WORKDIR /src
# The project file alone first: packages are downloaded again only when it changes.
COPY backend/EduEscape.Api/EduEscape.Api.csproj ./
RUN dotnet restore
COPY backend/EduEscape.Api/ ./
RUN dotnet publish -c Release -o /app --no-restore -p:UseAppHost=false

# ---- Stage 2: build the admin panel (minified files) ----
FROM node:22-alpine AS panel
WORKDIR /src
COPY admin-panel/package.json admin-panel/package-lock.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY admin-panel/ ./
RUN npm run build

# ---- Stage 3: runtime only ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine
WORKDIR /app
COPY --from=backend /app ./
COPY --from=panel /src/dist ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_gcServer=0
EXPOSE 8080
# Not root: a break-in could not change the application files.
USER app
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s \
    CMD wget -qO /dev/null "http://127.0.0.1:${PORT:-8080}/health" || exit 1
ENTRYPOINT ["dotnet", "EduEscape.Api.dll"]
