FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY nuget.config .
COPY src/MesaAyuda.Api/MesaAyuda.Api.csproj src/MesaAyuda.Api/
RUN dotnet restore src/MesaAyuda.Api/MesaAyuda.Api.csproj
COPY src/ src/
RUN dotnet publish src/MesaAyuda.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "MesaAyuda.Api.dll"]
