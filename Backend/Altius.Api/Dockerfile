# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Altius.Api.csproj ./
RUN dotnet restore Altius.Api.csproj
COPY . .
RUN dotnet publish Altius.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
# PDFsharp needs real font files on Linux; AltiusFontResolver reads these paths.
RUN apt-get update \
 && apt-get install -y --no-install-recommends fonts-dejavu-core \
 && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_NOLOGO=1
EXPOSE 8080
USER app
COPY --from=build --chown=app:app /app/publish .
ENTRYPOINT ["dotnet", "Altius.Api.dll"]
