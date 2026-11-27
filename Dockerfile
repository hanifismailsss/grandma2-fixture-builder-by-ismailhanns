FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Ma2FixtureBuilder.csproj ./
RUN dotnet restore Ma2FixtureBuilder.csproj

COPY Program.cs AttributeLibrary.cs GeminiScannerService.cs grandma2-fixture-builder.html ./
RUN dotnet publish Ma2FixtureBuilder.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080

COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "Ma2FixtureBuilder.dll"]
