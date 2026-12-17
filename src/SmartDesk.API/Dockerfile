# ── Stage 1: Build ───────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore — cached unless csproj files change
COPY SmartDesk.Domain/SmartDesk.Domain.csproj             SmartDesk.Domain/
COPY SmartDesk.Application/SmartDesk.Application.csproj   SmartDesk.Application/
COPY SmartDesk.Infrastructure/SmartDesk.Infrastructure.csproj SmartDesk.Infrastructure/
COPY SmartDesk.API/SmartDesk.API.csproj                   SmartDesk.API/
COPY SmartDesk.ML/SmartDesk.ML.csproj                     SmartDesk.ML/
RUN dotnet restore SmartDesk.API/SmartDesk.API.csproj
RUN dotnet restore SmartDesk.ML/SmartDesk.ML.csproj

# Copy all source code
COPY SmartDesk.Domain/         SmartDesk.Domain/
COPY SmartDesk.Application/    SmartDesk.Application/
COPY SmartDesk.Infrastructure/ SmartDesk.Infrastructure/
COPY SmartDesk.API/            SmartDesk.API/
COPY SmartDesk.ML/             SmartDesk.ML/

# Train ML models — saves .zip files to SmartDesk.Infrastructure/MLModels/
RUN dotnet run --project SmartDesk.ML/SmartDesk.ML.csproj

# Publish API — the .csproj Content item copies MLModels/*.zip into publish output
RUN dotnet publish SmartDesk.API/SmartDesk.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# ── Stage 2: Runtime ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5089
ENV ASPNETCORE_URLS=http://+:5089
ENTRYPOINT ["dotnet", "SmartDesk.API.dll"]
