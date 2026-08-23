FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/Bjj.Api/Bjj.Api.csproj backend/Bjj.Api/
RUN dotnet restore backend/Bjj.Api/Bjj.Api.csproj
COPY backend/Bjj.Api/ backend/Bjj.Api/
RUN dotnet publish backend/Bjj.Api/Bjj.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Bjj.Api.dll"]
