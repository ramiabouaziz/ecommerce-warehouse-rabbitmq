# E-Commerce Store + Warehouse Back-Office

Advanced Programming project 2026-2027. Two ASP.NET Core MVC apps that communicate only through RabbitMQ.

## Structure

| Project | Purpose |
|---|---|
| `src/Client.Web` | Online store (customers), own database |
| `src/Warehouse.Web` | Warehouse operations and reports (staff), own database |
| `src/Shared.Contracts` | Message classes shared by both apps |

## Run RabbitMQ

```
docker compose up -d
```

Management UI: http://localhost:15672 (default login guest / guest, change it via a `.env` file).

## Run the apps

```
dotnet run --project src/Client.Web
dotnet run --project src/Warehouse.Web
```

## Team

- Member 1: Online store
- Member 2: Warehouse operations
- Member 3: Reporting and RabbitMQ integration
