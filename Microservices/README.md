# Lab 6: Social Network REST API as microservices

The REST API of lab 5 (users, groups, User–Group memberships) split into a separate
service for each model. Every service has its own SQLite database, and no service reads another one's database.

```
                    client (Swagger UI, curl, ...)
                                 │
                                 ▼
         ┌────────────────────────────────────────────────┐
         │ ApiGateway :5300 (YARP)                        │
         │   /api/users/**        → UsersService          │
         │   /api/groups/**       → GroupsService         │
         │   /api/memberships/**  → MembershipsService    │
         │   /api/aggregates/*      API composition       │
         │   /swagger               docs of all services  │
         └──────┬─────────────────┬──────────────────┬────┘
                ▼                 ▼                  ▼
       ┌────────────────┐ ┌────────────────┐ ┌────────────────────┐
       │ UsersService   │ │ GroupsService  │ │ MembershipsService │
       │ :5301          │ │ :5302          │ │ :5303              │
       │ users.db       │ │ groups.db      │ │ memberships.db     │
       └────────────────┘ └────────────────┘ └────────────────────┘

  HTTP checks:  GroupsService ──GET /api/users/{id}──▶ UsersService
                MembershipsService ──GET user / group──▶ UsersService, GroupsService
  Events:       UsersService  ──UserDeleted──────────────▶ MembershipsService
  (outbox)      GroupsService ──GroupCreated, GroupDeleted─▶ MembershipsService
```

| Service | Port | Owns | Talks to |
|---|---|---|---|
| ApiGateway | 5300 | nothing (stateless) | all three: routing and composition |
| UsersService | 5301 | `users.db`: Users, Outbox | publishes `UserDeleted` |
| GroupsService | 5302 | `groups.db`: Groups, Outbox | checks the founder in UsersService; publishes `GroupCreated`, `GroupDeleted` |
| MembershipsService | 5303 | `memberships.db`: Memberships, Inbox | checks the user and group in their services; receives events |
| BuildingBlocks | | class library | validation, repository base, outbox, typed HTTP clients, service defaults |

## How the services work together

* **Synchronous checks.** `POST /api/memberships` asks UsersService and GroupsService
  whether the user and the group exist, which gives 404 if not. These calls go through typed
  `HttpClient`s with `Microsoft.Extensions.Http.Resilience` (timeouts, retries, circuit breaker).
  If a service does not answer, the caller returns **503** instead of 500.
* **No foreign keys between databases.** Deletions travel as events. UsersService deletes a
  profile and writes `UserDeleted` to its outbox in the same transaction. A background
  `OutboxDispatcher` posts it to MembershipsService, which removes the memberships.
  If MembershipsService is down, the event is retried until it is delivered (at-least-once).
  The receiver records event ids in the Inbox, so a repeated delivery is ignored.
* **API composition.** Names in `GET /api/memberships` come from two batch calls
  (`/api/users?ids=…`, `/api/groups?ids=…`). The gateway's `/api/aggregates/*` combine data of
  all services: a user with their groups, a group with its members, and lists with counts.
* `/internal/events` is not routed by the gateway: only services post events.

## Run

Locally (.NET 10 SDK):

```bash
./run-all.sh      # build, start all 4 processes, wait for health
./stop-all.sh
```

In Docker:

```bash
docker compose up --build        # only the gateway is published: localhost:5300
docker compose down -v
```

Then open http://localhost:5300/swagger and pick the service in the top-right list.
`GET /api/aggregates/health` shows the state of every service.
Each database is created and filled with the demo data of the main project (5 users, 4 groups, 10 memberships) on first start.
