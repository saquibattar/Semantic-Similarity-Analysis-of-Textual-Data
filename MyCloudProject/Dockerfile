# ----------------------
# STAGE 1: Build
# ----------------------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj and restore
COPY MyCloudProject.sln ./
COPY MyCloudProject/*.csproj ./MyCloudProject/
COPY MyCloudProject.Common/*.csproj ./MyCloudProject.Common/
COPY MyExperiment/*.csproj ./MyExperiment/
RUN dotnet restore

# Copy the rest of the code
COPY . .

# Publish the main project
RUN dotnet publish MyCloudProject/MyCloudProject.csproj -c Release -o /app/publish

# ----------------------
# STAGE 2: Runtime
# ----------------------
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "MyCloudProject.dll"]
