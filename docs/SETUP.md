# Setup guide

This guide gets both apps and RabbitMQ running on a new Windows machine. Every command is run from the repository root, the folder that contains `EcommerceWarehouse.slnx`. If a `dotnet` command says it cannot find a project file, you are in the wrong folder.

## What you need

| Item | Needed? | Why |
|---|---|---|
| .NET 10 SDK | Required | Builds and runs both apps (`global.json` pins the 10.0.100 band) |
| SQL Server LocalDB | Required | Each app has its own database: `OnlineStoreDb` and `WarehouseDb` |
| Docker Desktop | Required | Runs the RabbitMQ broker from `docker-compose.yml` |
| Development HTTPS certificate | Required | The apps use secure cookies, so they only work over HTTPS |
| User secrets (RabbitMQ login, first admin) | Required | Keeps credentials out of Git |
| Gemini API key | Optional | Powers the AI restock advice. Without it the page shows a rule-based list instead |
| SMTP settings | Optional | Real emails. In development, emails are stored locally |
| SSMS, Node 22 | Optional | A database viewer, and the frontend tests |

## Step by step

1. **Check the SDK.** Run `dotnet --list-sdks` and look for a 10.x entry.
2. **Trust the HTTPS certificate** (once per machine): `dotnet dev-certs https --trust`
3. **Restore the tools and packages:**
   ```powershell
   dotnet tool restore
   dotnet restore EcommerceWarehouse.slnx
   ```
   `dotnet tool restore` installs the pinned `dotnet-ef` tool that creates the databases.
4. **Start RabbitMQ:** `docker compose up -d`. Open http://localhost:15672 and sign in with `guest` / `guest` to confirm it is running.
5. **Create the warehouse database:**
   ```powershell
   dotnet ef database update --project src/Warehouse.Web
   ```
   The warehouse fills its 36 products and their stock the first time it starts.
6. **Create the store database.** Use either route from [STORE_SETUP.md](STORE_SETUP.md): run `Database/OnlineStore_Schema_and_Seed.sql` in SSMS, or run `dotnet ef database update --project src/Client.Web --startup-project src/Client.Web`. The store never creates its own tables, so skipping this step makes it fail on start.
7. **Set the secrets.** Run these once. Replace the values in capitals with your own.
   ```powershell
   dotnet user-secrets set "RabbitMq:UserName" "guest" --project src/Client.Web
   dotnet user-secrets set "RabbitMq:Password" "guest" --project src/Client.Web
   dotnet user-secrets set "Integration:Transport" "RabbitMq" --project src/Client.Web

   dotnet user-secrets set "RabbitMq:UserName" "guest" --project src/Warehouse.Web
   dotnet user-secrets set "RabbitMq:Password" "guest" --project src/Warehouse.Web
   dotnet user-secrets set "Integration:Transport" "RabbitMq" --project src/Warehouse.Web
   dotnet user-secrets set "InitialAdmin:Email" "YOUR_ADMIN_EMAIL" --project src/Warehouse.Web
   dotnet user-secrets set "InitialAdmin:Password" "YOUR_ADMIN_PASSWORD" --project src/Warehouse.Web
   ```
   The admin password needs at least 8 characters with an uppercase letter, a lowercase letter, a digit and a symbol.
8. **Optional: add the Gemini key.**
   ```powershell
   dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY" --project src/Warehouse.Web
   ```
   Get a free key at https://aistudio.google.com/apikey. Never paste it into a file or a screenshot.
9. **Start both apps in two terminals:**
   ```powershell
   dotnet run --project src/Client.Web --launch-profile https
   dotnet run --project src/Warehouse.Web
   ```
   The store is at https://localhost:7143 and the warehouse at https://localhost:53006.

## What each secret does

- `RabbitMq:UserName` and `RabbitMq:Password` are the broker login. They match the defaults in `docker-compose.yml`.
- `Integration:Transport` set to `RabbitMq` turns messaging on. Without it each app runs alone and the store keeps its messages in its outbox table without sending them. This is the first thing to check when orders do not arrive.
- `InitialAdmin:Email` and `InitialAdmin:Password` create the first warehouse Admin on startup. Without them nobody can sign in to the warehouse. The Admin then creates Manager and Staff accounts from Staff Management.
- `Gemini:ApiKey` is only for the AI restock advice.

Secrets live in your Windows user profile, not in the repository, so each teammate sets their own.

## Check that it works

1. Open the RabbitMQ page, Queues tab. After both apps start you should see the `warehouse.orders.v1` and `store.updates.v1` queues, plus their retry and dead-letter queues.
2. Place a test order in the store. It should appear on the warehouse dashboard without a refresh.
3. On the warehouse Reports page, click **Get restock advice**. The source line says "Gemini AI" with a key, or "Rule-based fallback" without one.

The full demo flow, including the offline test, is in the main [README](../README.md).

## Common problems

| Symptom | Fix |
|---|---|
| "Could not find a MSBuild project file" | You are in the wrong folder. Go to the repository root and keep `--project` in the command |
| Browser warns about the certificate | Run `dotnet dev-certs https --trust` and restart the browser |
| Cannot connect to the database | Run `sqllocaldb start MSSQLLocalDB`, and check that you ran the database steps above |
| Orders never reach the warehouse | Check that Docker is running and that `Integration:Transport` is `RabbitMq` in both apps. Messages waiting in a queue are safe and will be processed once the receiving app is up |
| Cannot sign in to the warehouse | The `InitialAdmin` secrets were missing on the first start, or the password broke the rules. Set them and restart |
| Restock advice says "rule-based fallback" | The Gemini key is missing, or the API could not be reached. The note next to the source says which |
