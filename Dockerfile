FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY LojaDigital/LojaDigital.csproj LojaDigital/
RUN dotnet restore LojaDigital/LojaDigital.csproj
COPY LojaDigital/ LojaDigital/
RUN dotnet publish LojaDigital/LojaDigital.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "LojaDigital.dll"]
