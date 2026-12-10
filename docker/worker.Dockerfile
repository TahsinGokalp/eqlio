# The restore stage changes only with the project files and lock files, so the browser layer below, which
# takes minutes to build, is reused from the cache until the Playwright package version changes.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS restore
WORKDIR /source
COPY Directory.Build.props ./
COPY src/Eqlio.Core/Eqlio.Core.csproj src/Eqlio.Core/packages.lock.json src/Eqlio.Core/
COPY src/Eqlio.Scanner/Eqlio.Scanner.csproj src/Eqlio.Scanner/packages.lock.json src/Eqlio.Scanner/
COPY src/Eqlio.Worker/Eqlio.Worker.csproj src/Eqlio.Worker/packages.lock.json src/Eqlio.Worker/
RUN dotnet restore src/Eqlio.Worker/Eqlio.Worker.csproj --locked-mode
# The Playwright driver from the restored package, for installing the browser before the application is built.
RUN mkdir -p /playwright-driver/node \
    && driver=$(echo /root/.nuget/packages/microsoft.playwright/*/.playwright) \
    && cp -r "$driver/package" /playwright-driver/ \
    && cp -r "$driver/node/linux-x64" "$driver/node/linux-arm64" /playwright-driver/node/

FROM restore AS build
COPY src/Eqlio.Core/ src/Eqlio.Core/
COPY src/Eqlio.Scanner/ src/Eqlio.Scanner/
COPY src/Eqlio.Worker/ src/Eqlio.Worker/
# Rule texts and the list of rule help pages, shared with the web interface and built into Eqlio.Core.
COPY web/src/rules/locales/ web/src/rules/locales/
COPY web/src/help/rules/en/ web/src/help/rules/en/
COPY web/src/guided/ web/src/guided/
COPY web/src/workspace/ web/src/workspace/
COPY web/src/rgaa/ web/src/rgaa/
RUN dotnet publish src/Eqlio.Worker/Eqlio.Worker.csproj -c Release -o /app --no-restore \
    && chmod -R a+rX /app/.playwright \
    && chmod a+x /app/.playwright/node/*/node

FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /app
ENV PLAYWRIGHT_BROWSERS_PATH=/ms-playwright
# The Playwright driver needs libatomic before it can install the browser and its system libraries.
# Only the headless shell is installed, as the worker's install-browsers command does; documentation and
# caches are left out.
RUN --mount=type=bind,from=restore,source=/playwright-driver,target=/playwright-driver \
    apt-get update \
    && apt-get install -y --no-install-recommends libatomic1 \
    && case "$(dpkg --print-architecture)" in arm64) platform=linux-arm64 ;; *) platform=linux-x64 ;; esac \
    && /playwright-driver/node/$platform/node /playwright-driver/package/cli.js install --with-deps --only-shell chromium \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/* /var/cache/apt/* /var/log/apt /var/log/dpkg.log /usr/share/doc/* /usr/share/man/* /tmp/* \
    && chmod -R a+rX /ms-playwright
# The storage and keys volumes take these directories' owner when they are first created.
RUN mkdir -p /app/storage /app/site-keys && chown $APP_UID /app/storage /app/site-keys
COPY --from=build /app ./
# The worker touches this file while it can reach the database; the container's health check reads its age.
ENV Health__FilePath=/tmp/eqlio-worker-healthy
USER $APP_UID
ENTRYPOINT ["dotnet", "Eqlio.Worker.dll"]
