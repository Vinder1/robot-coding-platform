FROM node:24-alpine AS frontend
WORKDIR /src/RobotCodingPlatform.Frontend

COPY ["RobotCodingPlatform.Frontend/package.json", "RobotCodingPlatform.Frontend/package-lock.json", "./"]
RUN npm ci

COPY ["RobotCodingPlatform.Frontend/", "./"]
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["RobotCodingPlatform.Web/RobotCodingPlatform.Web.csproj", "RobotCodingPlatform.Web/"]
COPY ["RobotCodingPlatform.Core/RobotCodingPlatform.Core.csproj", "RobotCodingPlatform.Core/"]
COPY ["RobotCodingPlatform.CodeGeneration/RobotCodingPlatform.CodeGeneration.csproj", "RobotCodingPlatform.CodeGeneration/"]

RUN dotnet restore "RobotCodingPlatform.Web/RobotCodingPlatform.Web.csproj"

COPY . .

RUN rm -rf RobotCodingPlatform.Web/wwwroot
COPY --from=frontend /src/RobotCodingPlatform.Web/wwwroot ./RobotCodingPlatform.Web/wwwroot

WORKDIR "/src/RobotCodingPlatform.Web"
RUN dotnet publish "RobotCodingPlatform.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "RobotCodingPlatform.Web.dll"]
