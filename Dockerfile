FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS build
ARG TARGETARCH
COPY . /source
WORKDIR /source/QSM.Web
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet publish -a "${TARGETARCH/amd64/x64}" --use-current-runtime --self-contained false -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine AS final
WORKDIR /app
USER app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "QSM.Web.dll"]
