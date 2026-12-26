FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ShoppingAssistant.Api/ShoppingAssistant.Api.csproj ./ShoppingAssistant.Api/
RUN dotnet restore ShoppingAssistant.Api/ShoppingAssistant.Api.csproj
COPY ShoppingAssistant.Api/. ./ShoppingAssistant.Api/
RUN dotnet publish ShoppingAssistant.Api/ShoppingAssistant.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "ShoppingAssistant.Api.dll"]
