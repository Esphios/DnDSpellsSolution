# D&D 5e Spells

A full-stack reference application for importing, storing, searching, and browsing Dungeons & Dragons 5e spells.

The project demonstrates a layered .NET backend, relational modeling with Entity Framework Core, background processing, and a Vue frontend.

![Spell list filtered by the word fire](docs/spell-list.png)

<details>
<summary>Spell details</summary>

![Details of the Delayed Blast Fireball spell](docs/spell-details.png)

</details>

## Highlights

- ASP.NET Core Web API on .NET 10
- Layered separation between domain, infrastructure, and hosts
- Entity Framework Core with SQL Server
- Many-to-many spell, class, and subclass relationships
- Paginated, filtered, and sortable spell queries
- Background processing projects with Worker Service and Hangfire
- Vue 3, TypeScript, Pinia, Axios, Vite, and Tailwind CSS frontend

## Architecture

```mermaid
flowchart TD
    UI[Vue frontend] --> API[ASP.NET Core API]
    Worker[Worker service] --> Core[Application core]
    API --> Core
    API --> Infra[Infrastructure]
    Worker --> Infra
    Infra --> DB[(SQL Server)]
    Jobs[Hangfire jobs] --> Infra
```

## Repository structure

| Project | Responsibility |
| --- | --- |
| `ApplicationCore` | Domain entities, DTOs, and repository contracts |
| `Infrastructure` | EF Core context, SQL Server persistence, and repositories |
| `WebAPIHost` | HTTP API and composition root |
| `WorkerServiceHost` | Background worker host |
| `HangfireJobs` | Scheduled/background jobs |
| `FrontEnd` | Vue 3 user interface |
| `Tests` | xUnit tests for the repository and the import job |

## API

| Method | Endpoint | Purpose |
| --- | --- | --- |
| `GET` | `/api/spells` | Paginated spell list with filtering and sorting |
| `GET` | `/api/spells/{id}` | Spell details |
| `POST` | `/api/spells` | Create or update a spell |

List parameters:

- `page`, default `1`
- `pageSize`, default `10`
- `filter`
- `sortBy`, default `name`
- `sortDirection`, default `asc`

## Running the backend

Requirements:

- .NET 10 SDK
- SQL Server
- EF Core command-line tools

```bash
git clone https://github.com/Esphios/DnDSpellsSolution.git
cd DnDSpellsSolution
dotnet restore
dotnet build --configuration Release
```

Configure `ConnectionStrings:DefaultConnection` using user secrets or an environment-specific configuration file. Do not commit production credentials.

```bash
dotnet ef database update --project Infrastructure --startup-project WebAPIHost
dotnet run --project WebAPIHost
```

## Tests

```bash
dotnet test
```

The tests use an in-memory SQLite database and stubbed HTTP responses, so they need neither SQL Server nor internet access.

## Running the frontend

```bash
cd FrontEnd
npm install
npm run dev
```

For a production build:

```bash
npm run build
```

Configure `VITE_API_URL` to point to the API spell endpoint.

## Running with Docker

Requirements: Docker Engine with Docker Compose and at least 2 GB of memory available to SQL Server.

Create the local environment file, review its development-only password, and start the stack:

```powershell
Copy-Item .env.example .env
docker compose up --build -d
docker compose ps
```

The frontend is available at `http://localhost:8080`, the API at `http://localhost:8090/api/spells`, and the Hangfire dashboard at `http://localhost:8090/hangfire`. Override `FRONTEND_PORT` or `API_PORT` in `.env` if either host port is already in use.

On a fresh database, the API creates the schema and the worker queues an initial synchronization from `https://www.dnd5eapi.co`. Set `RUN_SYNC_ON_STARTUP=false` to skip that initial import; the daily recurring Hangfire job remains registered.

Stop the containers while preserving SQL Server data with:

```powershell
docker compose down
```

To intentionally remove the persisted database as well, run `docker compose down --volumes`. The Docker workflow creates the schema with EF Core's `EnsureCreated`, which does not record migrations, so it cannot upgrade an existing database. Use `dotnet ef database update`, as shown above, for a database you want to upgrade later.

## Data model

The `Spell` aggregate includes its descriptive and casting properties, belongs to one school, and maintains many-to-many relationships with classes and subclasses. Optional damage data models damage type and slot-level scaling.

## Known limitations

- The solution currently targets SQL Server only.
- Automated tests cover the repository and the import job, not the API host or the frontend.
- There is no hosted demonstration yet.
- The create/update operation currently shares one `POST` endpoint.

## License

Distributed under the MIT License. See [`LICENSE`](LICENSE).
