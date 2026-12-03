FROM node:24-slim AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM node:24-slim AS toolbar
WORKDIR /toolbar
COPY toolbar/package.json toolbar/package-lock.json ./
RUN npm ci
COPY toolbar/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY src/Eqlio.Core/Eqlio.Core.csproj src/Eqlio.Core/
COPY src/Eqlio.Api/Eqlio.Api.csproj src/Eqlio.Api/
RUN dotnet restore src/Eqlio.Api/Eqlio.Api.csproj
COPY src/Eqlio.Core/ src/Eqlio.Core/
COPY src/Eqlio.Api/ src/Eqlio.Api/
RUN dotnet publish src/Eqlio.Api/Eqlio.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app ./
COPY --from=web /web/dist ./wwwroot
# The visitor toolbar, for sites that load it from this installation.
COPY --from=toolbar /toolbar/dist/eqlio-toolbar.js ./wwwroot/toolbar/eqlio-toolbar.js
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# The storage and keys volumes take these directories' owner when they are first created.
RUN mkdir -p /app/storage /app/keys && chown $APP_UID /app/storage /app/keys
USER $APP_UID
ENTRYPOINT ["dotnet", "Eqlio.Api.dll"]
