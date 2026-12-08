# One Dockerfile for every service: docker build --build-arg SERVICE=UsersService .
ARG SERVICE=UsersService

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG SERVICE
WORKDIR /src
COPY BuildingBlocks/BuildingBlocks.csproj BuildingBlocks/
COPY ${SERVICE}/${SERVICE}.csproj ${SERVICE}/
RUN dotnet restore ${SERVICE}/${SERVICE}.csproj
COPY BuildingBlocks/ BuildingBlocks/
COPY ${SERVICE}/ ${SERVICE}/
RUN dotnet publish ${SERVICE}/${SERVICE}.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG SERVICE
ENV SERVICE_DLL=${SERVICE}.dll \
    ASPNETCORE_HTTP_PORTS=8080
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /data && chown app /data
USER app
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet \"$SERVICE_DLL\""]
