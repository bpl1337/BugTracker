FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BugTracker.csproj .
RUN dotnet restore BugTracker.csproj
COPY . .
RUN dotnet publish BugTracker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY frontend ./frontend
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /app/files && chown -R $APP_UID /home/app/.aspnet /app/files
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BugTracker.dll"]
