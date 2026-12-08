# User Service

Small ASP.NET minimal API for user registration, login, account updates, deletion, and service-to-service user checks.

## arc42 summary

### 1. Introduction and Goals
The service owns user accounts and provides the frontend and other webshop services with a small HTTP API.

### 2. Constraints
ASP.NET minimal API, EF Core, MySQL, and container startup through Compose or Podman Compose.

### 3. Context and Scope
The frontend calls registration, login, update, and delete endpoints. Other services call the existence and session endpoints. Only this service accesses the user database.

### 4. Solution Strategy
Passwords are stored as PBKDF2 hashes. Login creates a short-lived opaque bearer session token; only its SHA-256 hash is stored. Update and delete require that session token.

### 5. Building Block View
- **UserController**: routes, request validation, authorization, and HTTP responses.
- **UserService**: registration, login, account updates, deletion, password verification, and session validation.
- **UserRepository**: EF Core CRUD against MySQL.

### 6. Runtime View
Register creates a user. Login verifies credentials and replaces the user session. An update changes email and/or password. A delete removes the authenticated user. A session check validates the bearer token for the requested user.

### 7. Deployment View
`docker-compose.yaml` starts MySQL and the API. MySQL data is kept in the `user_mysql_data` volume.

### 8. Cross-cutting Concepts
Email addresses are normalized to lowercase. Password changes invalidate the current session. Database schema creation is performed on startup for this small project.

### 9. Architecture Decisions
An opaque session token keeps the implementation small and lets the service revoke the current login without a separate identity provider.

### 10. Quality Requirements
The API validates input, protects account changes with a session token, never stores plain-text passwords or session tokens, and exposes `/health` for container checks.

### 11. Risks and Technical Debt
Use migrations, a managed secret, refresh tokens, and distributed session storage before production deployment.

### 12. Glossary
**User**: account owned by this service. **Session token**: bearer credential returned by login.

## Automated tests

Run unit and HTTP acceptance tests with:

```bash
dotnet test SERVL_microservices.slnx
```

The automated acceptance tests use an isolated EF Core in-memory database, so MySQL and containers are not required.

After starting the Docker Compose stack, open `SERVL_microservices/AcceptanceTests.http` in Rider and run the requests from top to bottom. The script targets `http://localhost:8080`, captures response values, and asserts the complete user lifecycle.

## Run

```bash
podman compose up --build
```

The API is available at `http://localhost:8080` in the container setup. Local development uses `http://localhost:5160` and the connection string in `appsettings.json`.
