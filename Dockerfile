FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json .
COPY eLearning/eLearning.csproj eLearning/
RUN dotnet restore eLearning
COPY eLearning/ eLearning/
RUN dotnet publish eLearning -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build --chown=app:app /out .
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R app:app /home/app/.aspnet
USER app
EXPOSE 8080
CMD ["sh","-ec","dotnet eLearning.dll --migrate && exec dotnet eLearning.dll"]
