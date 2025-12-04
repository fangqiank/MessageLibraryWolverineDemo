# Use the official .NET 8 runtime as a parent image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5029
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore as distinct layers
COPY ["MessageLibraryWolverineDemo/MessageLibraryWolverineDemo.csproj", "./MessageLibraryWolverineDemo.csproj"]
COPY ["MessageLibraryWolverineDemo.ServiceDefaults/MessageLibraryWolverineDemo.ServiceDefaults.csproj", "./MessageLibraryWolverineDemo.ServiceDefaults/"]
RUN dotnet restore "./MessageLibraryWolverineDemo.csproj"

# Copy everything else and build
COPY MessageLibraryWolverineDemo/ ./MessageLibraryWolverineDemo/
COPY MessageLibraryWolverineDemo.ServiceDefaults/ ./MessageLibraryWolverineDemo.ServiceDefaults/
RUN dotnet build "./MessageLibraryWolverineDemo.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "./MessageLibraryWolverineDemo.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment variables for PostgreSQL
ENV USE_POSTGRES_FOR_WOLVERINE=true
ENV POSTGRES_HOST=postgres
ENV POSTGRES_PORT=5432
ENV POSTGRES_DB=wolverine_orders
ENV POSTGRES_USER=postgres
ENV POSTGRES_PASSWORD=postgres
ENV POSTGRES_SSL_MODE=prefer

ENTRYPOINT ["dotnet", "MessageLibraryWolverineDemo.dll"]