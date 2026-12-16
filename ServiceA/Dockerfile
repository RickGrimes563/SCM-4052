
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ServiceA/ServiceA.csproj ServiceA/
COPY ServiceB/Protos/ ServiceB/Protos/

RUN dotnet restore ServiceA/ServiceA.csproj

COPY ServiceA/ ServiceA/
WORKDIR /src/ServiceA

RUN dotnet publish ServiceA.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "ServiceA.dll"]
