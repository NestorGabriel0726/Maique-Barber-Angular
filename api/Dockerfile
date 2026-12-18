FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY MaiqueBarber.Api/MaiqueBarber.Api.csproj MaiqueBarber.Api/
RUN dotnet restore MaiqueBarber.Api/MaiqueBarber.Api.csproj
COPY MaiqueBarber.Api/ MaiqueBarber.Api/
RUN dotnet publish MaiqueBarber.Api/MaiqueBarber.Api.csproj -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /out/ .
# Public Supabase CA; only Npgsql trusts this CA for its database connections.
COPY certs/supabase-root-2021.crt /app/certs/supabase-root-2021.crt
ENV PGSSLROOTCERT=/app/certs/supabase-root-2021.crt
USER $APP_UID
ENTRYPOINT ["dotnet", "MaiqueBarber.Api.dll"]
