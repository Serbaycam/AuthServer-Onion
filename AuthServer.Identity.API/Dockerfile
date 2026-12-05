FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
RUN mkdir -p /var/lib/authserver/keys && chown -R "$APP_UID:$APP_UID" /var/lib/authserver/keys
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["AuthServer.Identity.API/AuthServer.Identity.API.csproj", "AuthServer.Identity.API/"]
COPY ["AuthServer.Identity.Application/AuthServer.Identity.Application.csproj", "AuthServer.Identity.Application/"]
COPY ["AuthServer.Identity.Persistence/AuthServer.Identity.Persistence.csproj", "AuthServer.Identity.Persistence/"]
COPY ["AuthServer.Identity.Infrastructure/AuthServer.Identity.Infrastructure.csproj", "AuthServer.Identity.Infrastructure/"]
COPY ["AuthServer.Identity.Domain/AuthServer.Identity.Domain.csproj", "AuthServer.Identity.Domain/"]

RUN dotnet restore "AuthServer.Identity.API/AuthServer.Identity.API.csproj"

COPY . .
WORKDIR "/src/AuthServer.Identity.API"
RUN dotnet publish "AuthServer.Identity.API.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .
USER $APP_UID

HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=3 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health/ready HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n" >&3 && grep -q "200 OK" <&3'

ENTRYPOINT ["dotnet", "AuthServer.Identity.API.dll"]
