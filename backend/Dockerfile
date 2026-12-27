FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Finlay.PharmaVigilance.API/Finlay.PharmaVigilance.API.csproj", "Finlay.PharmaVigilance.API/"]
COPY ["Finlay.PharmaVigilance.Application/Finlay.PharmaVigilance.Application.csproj", "Finlay.PharmaVigilance.Application/"]
COPY ["Finlay.PharmaVigilance.Domain/Finlay.PharmaVigilance.Domain.csproj", "Finlay.PharmaVigilance.Domain/"]
COPY ["Finlay.PharmaVigilance.Infrastructure/Finlay.PharmaVigilance.Infrastructure.csproj", "Finlay.PharmaVigilance.Infrastructure/"]

RUN dotnet restore "Finlay.PharmaVigilance.API/Finlay.PharmaVigilance.API.csproj"

COPY . .
RUN dotnet publish "Finlay.PharmaVigilance.API/Finlay.PharmaVigilance.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# The API binds to $PORT (injected by the hosting platform) and defaults to 5137.
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 5137
# Without administrator rights inside the container.
USER $APP_UID
ENTRYPOINT ["dotnet", "Finlay.PharmaVigilance.API.dll"]
