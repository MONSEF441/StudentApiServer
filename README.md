# StudentApiServer

A security-focused ASP.NET Core Web API built with C# and SQL Server. Initially developed as an open student CRUD API, the project evolved into a layered backend implementing JWT authentication, role-based and resource-based authorization, refresh token rotation with reuse detection, IP-based rate limiting, security logging, administrative auditing, and secure configuration management.

The project focuses on applying backend development and API security concepts through practical implementation.

## Architecture

The solution (`StudentApiServer.sln`) follows a three-layer architecture, separating API presentation, business logic, and data access responsibilities.

| Project | Layer | Responsibilities |
|---|---|---|
| `StudentApiServer` | Presentation | API controllers, JWT authentication, authorization policies, rate limiting, and middleware |
| `StudentAPIBusinessLayer` | Business Logic | Domain entities, business operations, token generation, and security workflows |
| `StudentDataAcessLayer` | Data Access | ADO.NET operations, DTOs, and SQL Server communication |
| `Database` | Database | SQL Server schema and table creation scripts |

### Main Components

- **Authentication:** `AuthController` handles login, refresh, and logout operations.
- **Student Management:** `StudentAPIController` exposes student-related endpoints.
- **Authorization:** Custom `StudentOwnerOrAdmin` policy implemented through an authorization requirement and handler.
- **Token Management:** `TokenHelper` handles cryptographic token generation and hashing.
- **Data Access:** Dedicated data access classes for students and refresh tokens.

## Security Implementation

The API incorporates multiple security mechanisms to protect authentication, authorization, and session management.

### 1. Authentication & Password Security

- JWT Bearer authentication.
- Password verification using `BCrypt.Net`.
- Short-lived JWT access tokens signed using HMAC-SHA256.
- User identity and role information stored in JWT claims.
- `ClockSkew` configured to `TimeSpan.Zero` for token expiration validation.

### 2. Role-Based & Resource-Based Authorization

Authorization is enforced at both the role and resource levels.

- **Role-Based Access Control (RBAC):** Restricts administrative operations using role-based authorization, such as `[Authorize(Roles = "Admin")]`.
- **Resource-Based Authorization:** Implements a custom `StudentOwnerOrAdmin` policy, allowing students to access their own records while administrators can access any student record.

### 3. Refresh Token Rotation & Reuse Detection

Implements refresh token lifecycle management with session-wide revocation on token reuse.

- Cryptographically random refresh tokens.
- SHA-256 hashing before storing refresh tokens in SQL Server.
- Refresh token rotation through `/api/Auth/refresh`.
- Revocation of active refresh tokens through `/api/Auth/logout`.
- **Reuse Detection:** Presenting an already-revoked refresh token triggers revocation of all active refresh tokens associated with that student.

### 4. Rate Limiting

Implements ASP.NET Core fixed-window rate limiting to protect authentication endpoints.

- Applied to `/api/Auth/login` and `/api/Auth/refresh`.
- Partitioned by client IP address.
- Maximum of 5 requests per minute per IP.
- Queue limit set to 0, rejecting excess requests immediately.
- Returns `429 Too Many Requests` when the configured limit is exceeded.

### 5. Security Logging & Auditing

Uses structured logging through `ILogger` to monitor security-related events and administrative operations.

Logged events include:

- Successful and failed login attempts.
- Refresh token failures and reuse detection.
- Unauthorized resource access attempts (`403 Forbidden`).
- Administrative operations: adding, updating, and deleting student records.

Sensitive information, including passwords, password hashes, and raw refresh tokens, is excluded from logs.

### 6. Transport Security

- HTTPS redirection enabled through `app.UseHttpsRedirection()` in the ASP.NET Core middleware pipeline.

### 7. Secrets Management & JWT Validation

- JWT signing key loaded through `IConfiguration`.
- Required signing key validated at application startup; application startup fails if it is missing.
- .NET User Secrets for local development.
- Environment variables for deployment configuration.
- JWT validation includes issuer, audience, lifetime, and signing key verification.

## API Endpoints

### Authentication — `/api/Auth`

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/Auth/login` | Public | Validates credentials and returns access and refresh tokens |
| POST | `/api/Auth/refresh` | Public | Rotates refresh tokens and detects token reuse |
| POST | `/api/Auth/logout` | Public | Attempts to revoke the supplied refresh token |

**Additional details:**

- Login and refresh endpoints are protected by the `AuthLimiter` rate-limiting policy.
- Logout does not require JWT authentication. It attempts to revoke the supplied refresh token if it matches an active database record.
- Logout returns `200 OK` even if the supplied token is missing, unknown, or already revoked.

### Student Management — `/api/Students`

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/Students/all` | Admin | Retrieves all student records |
| GET | `/api/Students/passed` | Anonymous | Retrieves students meeting the passing-grade threshold |
| GET | `/api/Students/{id}` | Owner or Admin | Retrieves an individual student record |
| POST | `/api/Students` | Admin | Creates a student record |
| PUT | `/api/Students/{id}` | Admin | Updates a student record |
| DELETE | `/api/Students/{id}` | Admin | Deletes a student record |

**Additional details:**

- The `/passed` endpoint accepts an optional `grade` query parameter, defaulting to `50.0`.
- Administrative student operations generate audit log entries.
- Individual student retrieval uses the custom `StudentOwnerOrAdmin` authorization policy.

## Technology Stack

| Category | Technologies |
|---|---|
| Language | C# |
| Framework | ASP.NET Core Web API |
| Database | Microsoft SQL Server |
| Data Access | ADO.NET, T-SQL |
| Authentication | JWT Bearer |
| Password Security | BCrypt |
| Cryptography | HMAC-SHA256, SHA-256 |
| Authorization | Role-Based & Policy-Based Authorization |
| API Documentation | Swagger / OpenAPI |
| Development Tools | Visual Studio, Git, GitHub |

## Getting Started

### Prerequisites

- .NET SDK compatible with the solution's target framework.
- Microsoft SQL Server.
- SQL Server Management Studio (SSMS) or another SQL client.
- Visual Studio or a compatible IDE.

### 1. Clone the Repository

```bash
git clone https://github.com/MONSEF441/StudentApiServer.git
cd StudentApiServer
```

### 2. Set Up the Database

1. Open SQL Server Management Studio.
2. Connect to your SQL Server instance.
3. Execute the SQL scripts located in the `Database` folder.
4. Ensure the `Students` table is created before the `RefreshTokens` table because of their foreign-key dependency.
5. Configure the database connection string using the configuration key expected by the application.

### 3. Configure User Secrets

Configure the JWT signing key using .NET User Secrets.

In Visual Studio:

1. Right-click the `StudentApiServer` project.
2. Select **Manage User Secrets**.
3. Add the following configuration:

```json
{
  "JwtSigningKey": "YOUR_RANDOM_SECRET_KEY_AT_LEAST_32_CHARS"
}
```

Use a cryptographically secure random key of at least 32 characters rather than the example placeholder.

Also configure the SQL Server connection string through the appropriate configuration mechanism.

### 4. Run the API

1. Open `StudentApiServer.sln` in Visual Studio.
2. Set `StudentApiServer` as the startup project.
3. Press `F5` to build and run the application.
4. Open the Swagger UI to explore and test the available endpoints.

## Project Goals

This project demonstrates practical implementation of:

- Layered backend architecture.
- RESTful API development.
- Database integration using ADO.NET.
- JWT-based authentication.
- Role-based and resource-based authorization.
- Secure refresh token lifecycle management.
- API rate limiting and security monitoring.
- Security logging and administrative auditing.
- Secure application configuration.

**Author:** [Monssef Bougaidan](https://github.com/MONSEF441)
