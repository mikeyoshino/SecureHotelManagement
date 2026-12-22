# SecureManagement infrastructure design

Approved · 22 December 2026

## Intent

Build the local foundation for a multi-tenant hotel management SaaS serving independent medium and large hotels. Each hotel is one tenant. Make a use case easy to find, keep business rules in the owning module and test isolation between hotels from the first working feature.

The first milestone should let a developer sign in as staff at two fictional hotels, use the same room number at both and verify that neither account can see or change the other hotel's data. This is a proposed way to verify the infrastructure without handling real guest data.

## Approaches

| Approach | Trade-off | Decision |
| --- | --- | --- |
| Traditional Clean Architecture | Project references enforce layer boundaries, but one change spans several projects. | Considered |
| Vertical slices in one API project | Easy navigation and few projects, but less separation between business areas. | Considered |
| Modular monolith with vertical slices and Clean Architecture principles | More project wiring, but one deployment for the API and explicit boundaries between modules. | Selected for feature locality and module ownership |

Other agreed choices include a shared PostgreSQL database with row-level security (RLS) over managing a database per hotel, resource controllers over Minimal APIs or one controller per action, and MediatR over direct dispatch. Interactive Server with a backend for frontend (BFF) keeps API tokens on the server and requires a live connection. ASP.NET Core Identity with OpenIddict keeps identity management in the solution and makes the team responsible for operating it.

## First delivery

Use .NET 10 LTS, EF Core 10 and Npgsql. Run the API and Web locally as two HTTPS processes. Docker Compose runs only PostgreSQL with persistent storage, a health check and a loopback host binding. Use a pinned supported PostgreSQL major version. Document prerequisites, HTTPS trust, secrets, migrations, test data, start order, tests and shutdown. Restarting must preserve data.

Only Identity and Rooms are needed initially. Future modules such as Reservations, Guests and Billing follow the same layout when they have work to do. Avoid empty projects for future modules, a generic repository layer, separate read databases and an event bus.

```text
src/
  SecureManagement.Api/                 composition, HTTP policies, error mapping
  SecureManagement.Web/                 Interactive Server, BFF, typed API clients
    Features/Rooms/                     pages, components, RoomsApiClient
  SecureManagement.Contracts/           shared request and response records
    Common/BaseRequest.cs
    Rooms/RoomRequest.cs
    Rooms/CreateRoom/
    Rooms/ListRooms/
    Rooms/GetRoom/
  SecureManagement.SharedKernel/        small shared abstractions and primitives
  SecureManagement.Infrastructure/      tenant transactions, auditing, common behaviors
  Modules/
    SecureManagement.Identity/          staff sign-in, memberships, permissions, OIDC
    SecureManagement.Rooms/
      Controllers/RoomsController.cs
      Domain/Room.cs
      Features/CreateRoom/              command, handler, validator in separate files
      Features/ListRooms/               query and handler
      Features/GetRoom/                 query and handler
      Persistence/                      DbContext, mappings and migrations
      RoomsModule.cs
tests/                                  unit, architecture and PostgreSQL integration tests
compose.yaml
```

Web references only Contracts among solution projects. It has no database credentials. The API composes modules and discovers their MVC controllers and MediatR handlers. Modules depend on shared abstractions and Contracts. Infrastructure implements shared interfaces. Modules do not reference each other's internals. Use an interface for membership lookup implemented by Identity and registered by the host. Domain types stay independent of HTTP and EF Core. Each module owns its context and migrations in the shared database, with distinct migration histories. Use architecture tests to enforce boundaries within projects.

## Feature conventions

Use one controller per resource. Keep actions thin and pass typed commands or queries to MediatR. Validators live beside their handlers. Use FluentValidation, manual mapping and the module's EF Core context in handlers. Put business invariants used across features in the domain. Read and write operations share the same database.

Keep the unversioned route in the request contracts. Use a protected constant for the global prefix in BaseRequest and a protected resource prefix in RoomRequest. Each concrete request exposes a public const string Route, usable in HTTP attributes. For an ID route, derive BuildRoute(Guid id) from the same template, including replacement of the route constraint. Test that generated URLs match MVC routing. The client and controller must never repeat a route literal.

| Method | Route | Permission | Expected result |
| --- | --- | --- | --- |
| GET | `/api/rooms` | Rooms.View | 200 with only the current hotel's rooms, ordered by number |
| GET | `/api/rooms/{id:guid}` | Rooms.View | 200 with one room or 404 for an unknown or other hotel's ID |
| POST | `/api/rooms` | Rooms.Create | 201 with the created room and its Location |

Proposed room fields are a generated UUID, server-assigned tenant ID and required room number. Trim and normalize the number consistently, limit it to 32 characters and enforce uniqueness within a hotel in PostgreSQL. Return only ID and number. Use Problem Details for 400 validation failures, 401 unauthenticated, 403 insufficient permission and 409 duplicate room. Keep internal errors out of responses.

The Web app provides sign-in, sign-out, a room list, room details and a create form for authorized staff. Show clear validation, duplicate, access denied and session-expired states. Use the API for all hotel operations. Treat UI visibility as a convenience only.

## Identity and session boundary

Host Identity and the OpenIddict authorization server in the API process. The browser visits its sign-in page during redirects. Only the Web BFF calls hotel APIs on behalf of the user. Use separate cookie names and authentication schemes for Identity and Web. Hotel controllers explicitly require a validated API bearer token. An Identity cookie alone cannot call them.

1. Register Web as a confidential OpenID Connect client with exact HTTPS redirect and logout URIs. Require authorization code flow with PKCE and restrict client grants, scopes and API audience. Use Identity for password checks, lockout and authenticator-app MFA. Apply sign-in throttling, local return URL checks and antiforgery checks on cookie-authenticated forms.
2. Propose a global staff identity with hotel memberships. For the initial delivery, require exactly one active membership at sign-in. Deny missing or ambiguous memberships. Issue a token bound to that hotel and subject. Recheck active membership and permissions on each hotel operation. Never accept a tenant ID from a room request, query string or custom header.
3. Exchange codes server-side. Store tickets and tokens in a server-side session store keyed by an opaque Secure, HttpOnly cookie. In-memory storage is acceptable for local single-instance Web. Resolve the current session for each outgoing call, including during an interactive circuit. Never cache user tokens on a shared HTTP client or rely on a stale circuit principal for access. On expiration require sign-in again. Defer silent refresh.
4. Validate issuer, audience, scope, expiry and token status in the API. Revoke the current session's token on sign-out, clear both login sessions and invalidate the server ticket. Previously open tabs must lose API access. Keep development signing and encryption credentials separate from production. Never commit secrets, passwords, private keys or raw tokens.

Proposed MFA scope is authenticator enrollment and verification for enrolled accounts in development. Require MFA for privileged staff before any production pilot. Recovery, enrollment policy and multi-hotel switching need a separate production design.

## Tenant isolation and auditing

Identity owns a restricted set of shared authentication and membership tables used before the tenant is known. Allow only the identity data access role to read these tables at runtime. Hotel business tables carry a non-null tenant ID. Use separate migration and runtime credentials. The hotel runtime role must be a non-owner without superuser, BYPASSRLS, schema modification or TRUNCATE privileges.

For every tenant operation, including reads, run the following through the MediatR pipeline.

1. Resolve the validated subject and hotel, recheck membership and enforce the operation's permission. Reject missing context before business data access. Share permission definitions with controller policies.
2. Validate inputs. Begin a transaction on the module context and set a parameterized transaction-local PostgreSQL tenant setting on that same connection before the first tenant query.
3. Apply EF Core tenant filters and assign tenant IDs on writes. Enable and force PostgreSQL RLS with both USING and WITH CHECK policies tied to the transaction setting. Missing or empty context must expose no rows and permit no writes. Use tenant-aware unique keys and foreign keys for hotel-owned relationships.
4. Run the handler, save changes and record successful writes with actor, hotel, action, resource ID, time and correlation ID in the transaction. Roll back on failure. Record access denials separately in structured security logs. Exclude request bodies, credentials and tokens.

The transaction-local setting protects against accidentally omitted application filters. An attacker controlling the database session could change that setting. RLS alone cannot contain a compromised application role. Keep SQL parameterized, restrict privileges and test connection reuse across tenants.

## Verification and limits

- Provide a repeatable, development-only seed for two hotels, one manager at each and a read-only staff member. Provide credentials through local secrets. Never enable seeding by default outside development.
- Test the actual browser sign-in, Web-to-API calls, authorized creation, read-only denial, session expiry and logout. Verify the browser receives no API bearer token. Test authenticator enrollment and challenge.
- Against real PostgreSQL under the runtime role, test isolation with EF filters bypassed, missing context, foreign writes, pooled connections, transaction rollback, uniqueness across hotels and two concurrent creates for the same hotel and number.
- Test unauthenticated and wrong-audience requests, revoked tokens, membership removal, cross-hotel IDs, permission checks, route generation, validation and audit redaction. Include build and test commands and a local smoke test in the README.
- This milestone establishes local infrastructure. Production hosting, key rotation, distributed sessions, disaster recovery, compliance assessment, guest data, payments and complete hotel workflows are outside it. No production security certification is implied.

## Implementation discretion and references

The implementer selects compatible package patches, test libraries, local ports, namespace details and development scripts. Document MediatR licensing requirements without assuming Community eligibility. Approval includes the proposed Rooms feature, one active hotel per staff sign-in and local session behavior.

Implementation references include [OpenIddict server setup](https://documentation.openiddict.com/guides/getting-started/creating-your-own-server-instance), [local API validation](https://documentation.openiddict.com/guides/getting-started/implementing-token-validation-in-your-apis), [PKCE](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange), [token status validation](https://documentation.openiddict.com/configuration/token-storage), [Blazor server token handling](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/additional-scenarios?view=aspnetcore-10.0), [PostgreSQL RLS](https://www.postgresql.org/docs/current/ddl-rowsecurity.html) and [MediatR licensing](https://mediatr.io/).
