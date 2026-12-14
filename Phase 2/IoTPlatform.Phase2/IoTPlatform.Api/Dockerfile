FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY IoTPlatform.Api/IoTPlatform.Api.csproj IoTPlatform.Api/
COPY IoTPlatform.Application/IoTPlatform.Application.csproj IoTPlatform.Application/
COPY IoTPlatform.Domain/IoTPlatform.Domain.csproj IoTPlatform.Domain/
COPY IoTPlatform.Infrastructure/IoTPlatform.Infrastructure.csproj IoTPlatform.Infrastructure/
RUN dotnet restore IoTPlatform.Api/IoTPlatform.Api.csproj
COPY . .
RUN dotnet publish IoTPlatform.Api/IoTPlatform.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "IoTPlatform.Api.dll"]
