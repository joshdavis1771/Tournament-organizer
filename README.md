# Bracket Night

A web app for running small gaming tournaments with friends, a club or a stream community. You create a tournament, players sign up, and the app builds the bracket, tracks results as matches finish, and keeps a ranking of every player across all the tournaments they've played.

> **Status:** the app works end to end locally. The Terraform and pipeline for Azure are written and validated but not deployed yet (see the [roadmap](#roadmap)).
>
> **Live demo:** _coming soon_

Built with **C# / ASP.NET Core**, **SQL Server**, **React + TypeScript**, and deployed to **Azure** with **Terraform** and an **Azure DevOps** pipeline.

---

## Screenshots

| A finished tournament | Reporting a score |
| --- | --- |
| ![A finished 12-player bracket with byes for the top seeds, rating changes on every match and a banner saying Alex won](docs/screenshots/finished-bracket.png) | ![The organiser's view of a bracket in progress, with the score form open above it](docs/screenshots/report-score.png) |

| Leaderboard | Player profile | On a phone |
| --- | --- | --- |
| ![The Street Fighter 6 leaderboard, ranked by rating](docs/screenshots/leaderboard.png) | ![Alex's profile with tournaments won, ratings per game and recent matches](docs/screenshots/player-profile.png) | ![The bracket on a narrow screen, scrolling sideways](docs/screenshots/mobile-bracket.png) |

---

## Why I'm building this

I'm a full stack developer coming from React, TypeScript, Node and SQL, and I'm learning the Microsoft stack properly. I play a lot of games and wanted a project I'd actually use: running a Friday night tournament usually means a group chat, a hand-drawn bracket and arguments about who beat who. This app also has real logic to get right (seeding, byes when the player count isn't a power of two, advancing winners, rating players) that's worth writing tests for.

---

## Features

**Tournaments**
- Create a tournament with a game, a date, a format (single elimination to start) and a player limit
- Open sign-ups with a shareable join code, then close them when you're ready to start

**Players**
- Players sign up with an account and a gamer tag
- Each player has a profile with their rating, tournaments played, wins and recent matches

**Brackets**
- When sign-ups close, the app seeds players by rating and builds the bracket
- If the number of players isn't 4, 8, 16 and so on, the top seeds get byes into round two
- The bracket view shows every round, with finished, live and upcoming matches

**Results**
- The organiser (or both players, with the organiser settling disagreements) reports the score for a match
- The winner moves into their next match automatically, and the tournament finishes when the final is reported
- The organiser can correct a result, which undoes the matches that came after it

**Ratings and leaderboard**
- Every finished match updates both players' ratings using the Elo system, so beating a stronger player counts for more
- A leaderboard per game shows the top-rated players

**Accounts and roles**
- Sign up and sign in
- The person who creates a tournament is its organiser; only they can start it, change results or remove players

---

## Tech stack

| Layer | Choice | Why it's here |
| --- | --- | --- |
| API | **C# 14, ASP.NET Core (.NET 10 LTS)**, controllers | Controllers follow the MVC pattern and keep each resource's endpoints together. Strong typing and dependency injection are built in |
| Data access | **Entity Framework Core** | Code-first models and migrations, LINQ queries, and the same code runs against local SQL Server and Azure SQL |
| Database | **SQL Server** (Docker locally), **Azure SQL Database** in the cloud | The data is relational: matches belong to rounds, rounds to tournaments, and each match links two players and feeds into the next match |
| Auth | **ASP.NET Core Identity** with bearer tokens | Built into the framework, stores users in the same database, and works with a separate front end |
| Validation | **FluentValidation** | Keeps rules like "a tournament needs at least 2 players" out of the controllers and easy to test |
| Front end | **React + TypeScript**, Vite, TanStack Query | I already know React well, so the learning time goes into .NET and Azure. TanStack Query handles fetching, caching and loading states |
| Styling | **Plain CSS**, one stylesheet with CSS variables | No framework to learn, and laying out a bracket with flexbox is a good CSS exercise |
| Tests | **xUnit**, `WebApplicationFactory` for API integration tests, Vitest for the front end | Unit tests for seeding, byes, advancing and ratings; integration tests for each endpoint |
| Infrastructure | **Terraform** (`azurerm` provider) | Every Azure resource is defined in code, so the whole environment can be created or torn down with one command |
| CI/CD | **Azure DevOps Pipelines** (YAML) | Builds and tests every push, then runs Terraform and deploys the API and front end |
| Hosting | **Azure App Service** (API), **Azure Static Web Apps** (front end) | App Service runs .NET without managing servers. Static Web Apps serves the React build for free |
| Secrets and monitoring | **Azure Key Vault**, **Application Insights** | Connection strings stay out of the code, and requests, errors and slow queries are visible after deploy |
| Stretch | **Redis** (Azure Cache for Redis), **Azure Cosmos DB**, **SignalR** | Redis sorted sets for a fast leaderboard; Cosmos DB for a match event feed; SignalR so brackets update live. See [Stretch goals](#stretch-goals) |

---

## Architecture

```
                ┌──────────────────────────┐
  Browser  ───► │  React app               │  Azure Static Web Apps
                │  (Vite build)            │
                └────────────┬─────────────┘
                             │ HTTPS + JSON (bearer token)
                ┌────────────▼─────────────┐
                │  ASP.NET Core API        │  Azure App Service
                │  Controllers             │
                │   └► Services (rules)    │ ──► Application Insights
                │       └► EF Core         │ ──► Key Vault (secrets)
                └────────────┬─────────────┘
                             │
                ┌────────────▼─────────────┐
                │  SQL Server              │  Azure SQL Database
                └──────────────────────────┘
```

The solution is split so the tournament rules don't depend on the web layer or the database:

```
bracket-night/
├── src/
│   ├── BracketNight.Api/             # controllers, auth, startup, OpenAPI
│   ├── BracketNight.Core/            # entities, services, bracket builder, Elo ratings
│   └── BracketNight.Infrastructure/  # EF Core DbContext, migrations, repositories
├── tests/
│   ├── BracketNight.Core.Tests/      # unit tests (seeding, byes, advancing, ratings)
│   └── BracketNight.Api.Tests/       # integration tests with WebApplicationFactory
├── web/                              # React + TypeScript front end (Vite)
├── infra/                            # Terraform
│   ├── providers.tf                  # provider versions and the state backend
│   ├── main.tf                       # every Azure resource
│   ├── variables.tf
│   ├── outputs.tf
│   ├── envs/dev.tfvars
│   └── bootstrap.sh                  # one-off: storage for Terraform state
├── docker-compose.yml                # local SQL Server
├── azure-pipelines.yml               # Azure DevOps pipeline
├── .azure/terraform-steps.yml        # Terraform steps shared by the pipeline's stages
└── BracketNight.slnx
```

**How a request flows:** a controller receives the request and checks the user's role, a validator checks the input, a service in `Core` applies the rules (for example, advancing the winner and updating ratings), and EF Core saves the changes to SQL Server in one transaction. Controllers stay thin; the logic worth testing lives in `Core`.

**The bracket builder** is plain C# with no database or web code in it. Given a list of players sorted by rating, it works out the bracket size (the next power of two), gives byes to the top seeds, and pairs seeds so the top two can only meet in the final. That makes it easy to test with lots of player counts.

---

## Data model

```mermaid
erDiagram
    USER ||--|| PLAYER : "plays as"
    USER ||--o{ TOURNAMENT : organises
    GAME ||--o{ TOURNAMENT : "is played in"
    TOURNAMENT ||--o{ ENTRY : has
    PLAYER ||--o{ ENTRY : "signs up with"
    TOURNAMENT ||--o{ MATCH : contains
    ENTRY ||--o{ MATCH : "plays in"
    MATCH ||--o| MATCH : "winner goes to"
    PLAYER ||--o{ RATING : has
    GAME ||--o{ RATING : "is rated in"

    PLAYER {
        int Id
        string UserId
        string GamerTag
    }
    GAME {
        int Id
        string Name
    }
    TOURNAMENT {
        int Id
        int GameId
        string OrganiserId
        string Name
        datetime StartsAt
        string Format "SingleElimination"
        int MaxPlayers
        string JoinCode
        string Status "Open, InProgress, Finished"
    }
    ENTRY {
        int Id
        int TournamentId
        int PlayerId
        int Seed
    }
    MATCH {
        int Id
        int TournamentId
        int Round
        int Position
        int PlayerOneEntryId "nullable until known"
        int PlayerTwoEntryId "nullable, or a bye"
        int ScoreOne
        int ScoreTwo
        int WinnerEntryId
        int NextMatchId "nullable for the final"
        string Status "Waiting, Ready, Finished"
    }
    RATING {
        int PlayerId
        int GameId
        int Value "starts at 1000"
        int MatchesPlayed
    }
```

**A few rules the model enforces**
- A player can enter a tournament only once, and only while sign-ups are open
- A tournament can't start with fewer than 2 players
- A match can only be reported when both players are known, and a score can't be a draw
- Reporting a match fills the winner into the next match; reporting the final finishes the tournament
- Ratings are per game, so being good at one game doesn't change your rating in another
- Correcting a result clears the later matches that depended on it and recalculates the ratings affected

---

## API overview

All endpoints sit under `/api` and need a signed-in user, except sign-up, sign-in and the public bracket and leaderboard views. The full list is in the OpenAPI document at `/openapi/v1.json` when the API runs in development.

| Method | Route | What it does |
| --- | --- | --- |
| `POST` | `/api/auth/register`, `/api/auth/login` | Create an account, sign in |
| `GET` `PUT` | `/api/players/me` | Read or update your gamer tag |
| `GET` | `/api/players/{id}` | A player's profile, ratings and recent matches |
| `GET` `POST` | `/api/tournaments` | List or create tournaments |
| `GET` | `/api/tournaments/{id}` | A tournament with its entries and bracket |
| `POST` | `/api/tournaments/join` | Join a tournament with its join code |
| `POST` | `/api/tournaments/{id}/start` | Close sign-ups, seed players and build the bracket |
| `POST` | `/api/matches/{id}/result` | Report a match score |
| `PUT` | `/api/matches/{id}/result` | Correct a result (organiser only) |
| `GET` | `/api/games/{id}/leaderboard` | Top-rated players for a game |
| `GET` | `/health` | Whether the API is up and can reach the database. Used by App Service and the pipeline's smoke test |

Errors come back as standard `ProblemDetails` JSON with a clear message, for example a `400` for a drawn score, a `403` when a player tries to change a result, or a `409` when someone joins a tournament that's already full.

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (current LTS)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), for the local SQL Server. On an Apple Silicon Mac, turn on **Use Rosetta for x86_64/amd64 emulation** in Docker Desktop's settings, since the SQL Server image is built for x64
- The EF Core command line tool: `dotnet tool install --global dotnet-ef`

### 1. Clone and start the database

```sh
git clone https://github.com/<your-username>/bracket-night.git
cd bracket-night
docker compose up -d
```

`docker-compose.yml` starts SQL Server 2022 on port 1433. The SA password comes from a local `.env` file (copy `.env.example` to `.env` and set your own), which is in `.gitignore`.

### 2. Configure and run the API

```sh
cd src/BracketNight.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=BracketNight;User Id=sa;Password=<your-local-password>;TrustServerCertificate=True"
dotnet ef database update --project ../BracketNight.Infrastructure
dotnet watch
```

The API runs at `https://localhost:5001`. In development it seeds a few games, 12 demo players with different ratings and three tournaments (one finished, one in progress, one open for sign-ups), so the bracket and leaderboard have something to show.

### 3. Run the front end

```sh
cd web
npm install
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` calls to the local API, so the API needs to be running too.

To try it with the demo data, sign in as `sam@example.com` with the password `BracketNight1`. Sam organises the demo tournaments. The other demo players sign in the same way, for example `alex@example.com`.

### 4. Run the tests

```sh
dotnet test            # from the repo root
cd web && npm test     # front end tests
```

---

## Accessibility

I checked every page with [axe](https://github.com/dequelabs/axe-core) in a real browser (WCAG 2.2 AA rules), signed out and signed in as an organiser, including the error and score form states. There are no violations. I also checked the things axe can't see:

- **Keyboard:** the first Tab press reaches a "Skip to content" link, every control has a visible focus ring, and opening the score form moves focus into it. Saving moves focus to the result message so screen readers read it out, and closing the form puts focus back on the match's button
- **Screen readers:** each round of the bracket is a labelled region, winners are announced with "(winner)", and each match's button says which match it's for ("Report score: Casey v Jordan"), not just "Report score"
- **Small screens:** at 320 pixels wide nothing scrolls sideways except the bracket and tables, which scroll inside their own box

---

## Deployment

The cloud environment is defined in `infra/` and deployed by `azure-pipelines.yml`. Nothing is created by hand in the Azure portal, apart from the one-off setup below.

### What Terraform creates

| Resource | Purpose |
| --- | --- |
| Resource group | Holds everything for one environment, so it can be removed in one go |
| App Service plan (Linux, B1) and Web App | Runs the API |
| Azure SQL server and database (serverless) | The production database. It pauses after an hour with no queries, so an idle demo costs very little |
| Static Web App (free tier) | Hosts the React build |
| Key Vault | Stores the database connection string; the Web App reads it with its managed identity, and the pipeline reads it to run migrations |
| Log Analytics workspace and Application Insights | Logs, request traces and errors |
| Alerts and an action group (`alerts.tf`) | Email me when the API returns errors, throws exceptions, gets slow or fails its health check. Set `alert_email` in `envs/dev.tfvars` |

Terraform state is kept in an Azure Storage account so the pipeline and my laptop share the same state.

### One-off setup

You need the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) and [Terraform](https://developer.hashicorp.com/terraform/install) 1.9 or later.

1. **Terraform state.** Sign in with `az login`, then run `./infra/bootstrap.sh`. It creates a storage account for the state file and prints its name
2. **Service connection.** In Azure DevOps, create a project and import this repo (or connect it to GitHub). Add an **Azure Resource Manager service connection** named `bracketnight-azure`, using workload identity federation so no client secret is stored. In the Azure portal, give its identity **Contributor** and **Role Based Access Control Administrator** on the subscription. Terraform needs the second role to let the Web App read Key Vault
3. **Variable group.** Under Pipelines > Library, add a variable group named `bracketnight-dev` with `tfStateResourceGroup` and `tfStateStorageAccount` from step 1
4. **Approval.** Under Pipelines > Environments, create an environment named `bracketnight-dev` and add an **Approvals** check, so nothing is applied until someone has read the plan
5. **Pipeline.** Create a pipeline from `azure-pipelines.yml`

To run Terraform from your own machine instead (for the first deploy, say):

```sh
cd infra
terraform init \
  -backend-config="resource_group_name=<tfStateResourceGroup>" \
  -backend-config="storage_account_name=<tfStateStorageAccount>" \
  -backend-config="container_name=tfstate" \
  -backend-config="key=dev.tfstate"
terraform plan -var-file=envs/dev.tfvars -out=tfplan
terraform apply tfplan
```

### The pipeline

```
every push and pull request
   │
   └─ Build and test
         dotnet restore, build, test (with code coverage)
         npm ci, lint, test, build
         publish the API and an EF Core migration bundle as a pipeline artifact

push to main only
   │
   ├─ Plan
   │     terraform init, validate, plan (saved as an artifact)
   │
   └─ Apply and deploy (waits for approval on the bracketnight-dev environment)
         terraform apply the saved plan
         run the migration bundle against Azure SQL
         deploy the API to App Service
         build the front end with the API's address, deploy it to Static Web Apps
         smoke test: GET /health returns 200
```

The shared Terraform steps (install, sign in, `terraform init`) are in `.azure/terraform-steps.yml`. Terraform signs in with a short-lived token from the service connection, so there's no secret in the pipeline.

**Configuration in Azure.** Terraform sets these as App Service settings, so nothing environment-specific is in the code:

| Setting | Value |
| --- | --- |
| `ConnectionStrings__Default` | A Key Vault reference to the connection string |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Turns on Application Insights (it's off locally) |
| `Cors__AllowedOrigins__0` | The Static Web App's address, so the browser lets the React app call the API |

### Cost and clean-up

The setup is chosen to stay inside Azure's free offers where it can (Static Web Apps free tier, Azure SQL Database free offer). The App Service B1 plan has a small monthly cost. To remove everything:

```sh
cd infra
terraform destroy -var-file=envs/dev.tfvars
```

---

## Roadmap

I'm building this in stages, with each stage ending in something that runs.

- [x] **Stage 1: API skeleton.** Solution and projects, `Game`, `Player` and `Tournament` entities, CRUD controllers, OpenAPI document. In-memory data to start
- [x] **Stage 2: SQL Server and EF Core.** Docker Compose for SQL Server, `DbContext`, first migration, seed data, then entries and the join code
- [x] **Stage 3: Bracket builder.** Seeding, byes and pairing in plain C#, with unit tests for every player count from 2 to 32
- [x] **Stage 4: Results and ratings.** Report a score, advance the winner, finish the tournament, update Elo ratings. Unit tests for each, including correcting a result
- [x] **Stage 5: Validation, errors and integration tests.** FluentValidation, `ProblemDetails` errors, `WebApplicationFactory` tests against a test database
- [x] **Stage 6: Accounts and roles.** ASP.NET Core Identity, bearer tokens, organiser-only actions, a test proving a player can't change someone else's result
- [x] **Stage 7: React front end.** Sign in, create and join a tournament, the bracket view, report a result, player profiles, leaderboard
- [ ] **Stage 8: Azure with Terraform and Azure DevOps.** Write the Terraform, deploy once from my machine, then move build, Terraform and deploy into `azure-pipelines.yml` with an approval gate. Add the live link to the top of this README
- [x] **Stage 9: Polish.** Screenshots in this README, Application Insights alerts for errors, accessibility check on the front end

### Stretch goals

- [ ] **Live brackets with SignalR.** When a result is reported, everyone watching the bracket sees it update without refreshing
- [ ] **Redis leaderboard.** Keep each game's leaderboard in a Redis sorted set in Azure Cache for Redis and update it after each match. Measure the response time against the SQL query
- [ ] **Match feed in Cosmos DB.** Write an event ("Sam beat Alex 2–1", "Tournament finished") to Cosmos DB for each change and show a feed on each tournament. A good fit for a document store, since events don't need joins
- [ ] **Double elimination**, where you're only out after losing twice
- [ ] **A Vue version of one screen**, to compare it with React

---

## What I'm learning from this

_I'll fill this in as I go: what was hard, what I'd do differently, and what surprised me coming from Node._

---

## License

MIT
