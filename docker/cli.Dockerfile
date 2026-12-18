# The command-line tool with the scanner's browser, for CI and for machines without .NET:
#   docker run --rm -v "$PWD:/work" ghcr.io/tahsingokalp/eqlio-cli scan https://example.org/ --html report.html
# Built like the worker image: the browser layer is reused from the cache until the Playwright package changes.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS restore
WORKDIR /source
COPY Directory.Build.props ./
COPY src/Eqlio.Core/Eqlio.Core.csproj src/Eqlio.Core/packages.lock.json src/Eqlio.Core/
COPY src/Eqlio.Scanner/Eqlio.Scanner.csproj src/Eqlio.Scanner/packages.lock.json src/Eqlio.Scanner/
COPY src/Eqlio.Cli/Eqlio.Cli.csproj src/Eqlio.Cli/packages.lock.json src/Eqlio.Cli/
RUN dotnet restore src/Eqlio.Cli/Eqlio.Cli.csproj --locked-mode
RUN mkdir -p /playwright-driver/node \
    && driver=$(echo /root/.nuget/packages/microsoft.playwright/*/.playwright) \
    && cp -r "$driver/package" /playwright-driver/ \
    && cp -r "$driver/node/linux-x64" "$driver/node/linux-arm64" /playwright-driver/node/

FROM restore AS build
COPY src/Eqlio.Core/ src/Eqlio.Core/
COPY src/Eqlio.Scanner/ src/Eqlio.Scanner/
COPY src/Eqlio.Cli/ src/Eqlio.Cli/
# Rule texts and the list of rule help pages, shared with the web interface and built into Eqlio.Core.
COPY web/src/rules/locales/ web/src/rules/locales/
COPY web/src/help/rules/en/ web/src/help/rules/en/
COPY web/src/guided/ web/src/guided/
COPY web/src/workspace/ web/src/workspace/
COPY web/src/rgaa/ web/src/rgaa/
RUN dotnet publish src/Eqlio.Cli/Eqlio.Cli.csproj -c Release -o /app --no-restore \
    && chmod -R a+rX /app/.playwright \
    && chmod a+x /app/.playwright/node/*/node

FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /app
ENV PLAYWRIGHT_BROWSERS_PATH=/ms-playwright
RUN --mount=type=bind,from=restore,source=/playwright-driver,target=/playwright-driver \
    apt-get update \
    && apt-get install -y --no-install-recommends libatomic1 \
    && case "$(dpkg --print-architecture)" in arm64) platform=linux-arm64 ;; *) platform=linux-x64 ;; esac \
    && /playwright-driver/node/$platform/node /playwright-driver/package/cli.js install --with-deps --only-shell chromium \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/* /var/cache/apt/* /var/log/apt /var/log/dpkg.log /usr/share/doc/* /usr/share/man/* /tmp/* \
    && chmod -R a+rX /ms-playwright
COPY --from=build /app ./
# "eqlio" on the PATH, for CI systems that run a shell in the image instead of its entry point.
RUN printf '#!/bin/sh\nexec dotnet /app/eqlio.dll "$@"\n' > /usr/local/bin/eqlio && chmod a+rx /usr/local/bin/eqlio
# Reports are written relative to /work; mount the directory they should go to there.
RUN mkdir /work && chown $APP_UID /work
WORKDIR /work
USER $APP_UID
ENTRYPOINT ["dotnet", "/app/eqlio.dll"]
