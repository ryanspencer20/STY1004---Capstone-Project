FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY IoTPlatform.Web/IoTPlatform.Web.csproj IoTPlatform.Web/
COPY IoTPlatform.Application/IoTPlatform.Application.csproj IoTPlatform.Application/
COPY IoTPlatform.Domain/IoTPlatform.Domain.csproj IoTPlatform.Domain/
COPY IoTPlatform.Infrastructure/IoTPlatform.Infrastructure.csproj IoTPlatform.Infrastructure/
RUN dotnet restore IoTPlatform.Web/IoTPlatform.Web.csproj
COPY . .
RUN dotnet publish IoTPlatform.Web/IoTPlatform.Web.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "IoTPlatform.Web.dll"]
