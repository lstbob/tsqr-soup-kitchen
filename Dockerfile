FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY --from=common . ./tsqr-common
RUN rm -f ./tsqr-common/nuget.config && \
    dotnet pack ./tsqr-common/src/TSQR.Common/TSQR.Common.csproj -c Release -o /tmp/nupkg

COPY nuget.config .
RUN dotnet nuget remove source github-lstbob && \
    dotnet nuget add source /tmp/nupkg --name local-common
COPY TSQR.SoupKitchen.sln .
COPY src/TSQR.SoupKitchen.WebApi/ ./src/TSQR.SoupKitchen.WebApi/
COPY src/TSQR.SoupKitchen.Application/ ./src/TSQR.SoupKitchen.Application/
COPY src/TSQR.SoupKitchen.Domain/ ./src/TSQR.SoupKitchen.Domain/
COPY src/TSQR.SoupKitchen.Infrastructure/ ./src/TSQR.SoupKitchen.Infrastructure/

RUN dotnet restore ./src/TSQR.SoupKitchen.WebApi/TSQR.SoupKitchen.WebApi.csproj
RUN dotnet publish ./src/TSQR.SoupKitchen.WebApi/TSQR.SoupKitchen.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y curl --no-install-recommends && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TSQR.SoupKitchen.WebApi.dll"]
