FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["UniversitySystem.csproj", "./"]
RUN dotnet restore "UniversitySystem.csproj"
COPY . .
RUN dotnet publish "UniversitySystem.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "UniversitySystem.dll"]