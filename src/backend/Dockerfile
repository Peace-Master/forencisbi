FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ForensicPlatform.sln .
COPY ForensicPlatform.Domain/ ForensicPlatform.Domain/
COPY ForensicPlatform.Application/ ForensicPlatform.Application/
COPY ForensicPlatform.Infrastructure/ ForensicPlatform.Infrastructure/
COPY ForensicPlatform.API/ ForensicPlatform.API/
RUN dotnet restore ForensicPlatform.sln
RUN dotnet publish ForensicPlatform.API/ForensicPlatform.API.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ForensicPlatform.API.dll"]
