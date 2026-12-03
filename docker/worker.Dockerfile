FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY src/Eqlio.Core/Eqlio.Core.csproj src/Eqlio.Core/
COPY src/Eqlio.Scanner/Eqlio.Scanner.csproj src/Eqlio.Scanner/
COPY src/Eqlio.Worker/Eqlio.Worker.csproj src/Eqlio.Worker/
RUN dotnet restore src/Eqlio.Worker/Eqlio.Worker.csproj
COPY src/Eqlio.Core/ src/Eqlio.Core/
COPY src/Eqlio.Scanner/ src/Eqlio.Scanner/
COPY src/Eqlio.Worker/ src/Eqlio.Worker/
RUN dotnet publish src/Eqlio.Worker/Eqlio.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /app
COPY --from=build /app ./
ENV PLAYWRIGHT_BROWSERS_PATH=/ms-playwright
# The Playwright driver needs libatomic before it can install the browser and its system libraries.
# Only the headless shell is installed (see install-browsers); documentation and caches are left out.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libatomic1 \
    && dotnet Eqlio.Worker.dll install-browsers \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/* /var/cache/apt/* /var/log/apt /var/log/dpkg.log /usr/share/doc/* /usr/share/man/* /tmp/* \
    && chmod -R a+rX /ms-playwright /app/.playwright \
    && chmod a+x /app/.playwright/node/*/node
# The storage volume takes this directory's owner when it is first created.
RUN mkdir -p /app/storage && chown $APP_UID /app/storage
# The worker touches this file while it can reach the database; the container's health check reads its age.
ENV Health__FilePath=/tmp/eqlio-worker-healthy
USER $APP_UID
ENTRYPOINT ["dotnet", "Eqlio.Worker.dll"]
