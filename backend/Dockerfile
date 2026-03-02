FROM mcr.microsoft.com/dotnet/sdk:8.0

WORKDIR /src

ENV ASPNETCORE_URLS=http://0.0.0.0:5008

EXPOSE 5008

CMD ["dotnet", "watch", "run", "--no-launch-profile", "--project", "API/API.csproj", "--urls", "http://0.0.0.0:5008"]
