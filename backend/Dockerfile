FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY backend/src/StackVeil.Domain/StackVeil.Domain.csproj backend/src/StackVeil.Domain/
COPY backend/src/StackVeil.Application/StackVeil.Application.csproj backend/src/StackVeil.Application/
COPY backend/src/StackVeil.Infrastructure/StackVeil.Infrastructure.csproj backend/src/StackVeil.Infrastructure/
COPY backend/src/StackVeil.API/StackVeil.API.csproj backend/src/StackVeil.API/
RUN dotnet restore backend/src/StackVeil.API/StackVeil.API.csproj

COPY backend/src/ backend/src/
RUN dotnet publish backend/src/StackVeil.API/StackVeil.API.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StackVeil.API.dll"]
