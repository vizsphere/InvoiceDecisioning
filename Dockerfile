# The invoice decisioning agent as a container, for Azure Container Apps.
#   az acr build --registry <registry name> --image invoice-decisioning:1.0 .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
# The tests run during the build, so a broken change never becomes an image.
RUN dotnet test InvoiceDecisioning.sln -c Release \
 && dotnet publish src/InvoiceDecisioning -c Release -o /app --no-build

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir out && chown $APP_UID out
USER $APP_UID
ENTRYPOINT ["dotnet", "InvoiceDecisioning.dll"]
# The job in Azure passes its own arguments. Without any, the image only checks the audit log.
CMD ["--verify-audit"]
