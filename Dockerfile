# Builds and runs the website (Hotel.Web). The WPF back office is Windows-only, so it is not here.

# ---- build stage: the SDK compiles and publishes ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copy the project files first, so the restore step is cached until a package changes.
COPY src/Hotel.Domain/Hotel.Domain.csproj src/Hotel.Domain/
COPY src/Hotel.Application/Hotel.Application.csproj src/Hotel.Application/
COPY src/Hotel.Infrastructure/Hotel.Infrastructure.csproj src/Hotel.Infrastructure/
COPY src/Hotel.Web/Hotel.Web.csproj src/Hotel.Web/
RUN dotnet restore src/Hotel.Web/Hotel.Web.csproj
COPY src/ src/
RUN dotnet publish src/Hotel.Web/Hotel.Web.csproj -c Release -o /app --no-restore

# ---- run stage: only the runtime and the published files ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Hotel.Web.dll"]
