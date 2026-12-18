FROM node:24-slim AS web
# A dropped connection to the registry is retried instead of failing the build.
ENV npm_config_fetch_retries=5 npm_config_fetch_retry_mintimeout=20000 npm_config_fetch_retry_maxtimeout=120000
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM node:24-slim AS toolbar
ENV npm_config_fetch_retries=5 npm_config_fetch_retry_mintimeout=20000 npm_config_fetch_retry_maxtimeout=120000
WORKDIR /toolbar
COPY toolbar/package.json toolbar/package-lock.json ./
RUN npm ci
COPY toolbar/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/Eqlio.Core/Eqlio.Core.csproj src/Eqlio.Core/packages.lock.json src/Eqlio.Core/
COPY src/Eqlio.Api/Eqlio.Api.csproj src/Eqlio.Api/packages.lock.json src/Eqlio.Api/
RUN dotnet restore src/Eqlio.Api/Eqlio.Api.csproj --locked-mode
COPY src/Eqlio.Core/ src/Eqlio.Core/
COPY src/Eqlio.Api/ src/Eqlio.Api/
# Rule texts and the list of rule help pages, shared with the web interface and built into Eqlio.Core.
COPY web/src/rules/locales/ web/src/rules/locales/
COPY web/src/help/rules/en/ web/src/help/rules/en/
COPY web/src/guided/ web/src/guided/
COPY web/src/workspace/ web/src/workspace/
COPY web/src/rgaa/ web/src/rgaa/
RUN dotnet publish src/Eqlio.Api/Eqlio.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app ./
COPY --from=web /web/dist ./wwwroot
# The visitor toolbar, for sites that load it from this installation.
COPY --from=toolbar /toolbar/dist/eqlio-toolbar.js ./toolbar/eqlio-toolbar.js
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# The storage and key ring volumes take these directories' owner when they are first created.
RUN mkdir -p /app/storage /app/keys /app/site-keys && chown $APP_UID /app/storage /app/keys /app/site-keys
USER $APP_UID
ENTRYPOINT ["dotnet", "Eqlio.Api.dll"]
