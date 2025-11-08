# Running Locally (without Docker) - quick notes

- You need .NET 8 SDK installed.
- You need PostgreSQL and RabbitMQ running locally.
- Set environment variables:
  - ConnectionStrings__DefaultConnection=Host=localhost;Database=electropi;Username=...;Password=...
  - RabbitMq__Host=localhost
  - Jwt__Key=some-secret
- For API: `cd src/Api && dotnet run`
- For Consumer: `cd src/Consumer && dotnet run`
- For Producer: `cd src/Producer && dotnet run` (ensure mock_data/ files are accessible at /data or modify paths)
