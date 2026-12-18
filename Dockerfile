FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Clinica_odonto_compII.csproj", "./"]
RUN dotnet restore "Clinica_odonto_compII.csproj"

COPY . .
RUN dotnet publish "Clinica_odonto_compII.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 10000
ENTRYPOINT ["sh", "-c", "dotnet Clinica_odonto_compII.dll --urls http://0.0.0.0:${PORT:-10000}"]