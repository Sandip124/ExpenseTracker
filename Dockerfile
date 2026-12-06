# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ExpenseTracker.sln global.json ./
COPY src/ ./src/
RUN dotnet restore src/ExpenseTracker.Web/ExpenseTracker.Web.csproj
RUN dotnet publish src/ExpenseTracker.Web/ExpenseTracker.Web.csproj \
    -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
# Serilog writes logs/log.txt relative to /app; the non-root user needs a writable folder for it.
RUN mkdir -p /app/logs && chown app:app /app/logs
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ExpenseTracker.Web.dll"]
