# Multi-tenant API starter for .NET 10

Build an ASP.NET Core API where users can create organizations, invite members and manage access. The starter includes JWT authentication, PostgreSQL persistence with EF Core and an optional Redis cache.

## Run the tests

Install the .NET 10 SDK and run these commands from the repository root.

```sh
dotnet restore MyTemplateX.slnx
dotnet test MyTemplateX.slnx -c Release --no-restore
```

Both solution formats contain the same ten projects. The four test suites cover the API, application services, domain and infrastructure.

## Architecture

Arrows indicate project references. For example, the API uses application services and wires up their infrastructure dependencies at startup.

```mermaid
flowchart LR
    API --> Contracts
    API --> Application
    API --> Infrastructure
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

To trace an invitation, start in [InvitationsController](MyTemplateX.API/Controllers/InvitationsController.cs), follow the [invitation services](MyTemplateX.Application/Services/Invitations) and inspect the [persistence layer](MyTemplateX.Infrastructure/Persistence).

## Run locally

1. Provision a PostgreSQL database. This repository does not include an initial migration. Create and apply a schema for your development database before exercising endpoints that use storage.
2. Review the [development settings](MyTemplateX.API/appsettings.Development.json). Supply local values through environment variables or a secret store. Set `ConnectionStrings__DefaultConnection` to your PostgreSQL connection string. Set `ConnectionStrings__Redis` for a shared cache or leave it empty for in-memory caching.
3. Configure authentication and any integrations you need. The [startup extensions](MyTemplateX.API/Bootstrap) show how the API loads configuration, registers services and sets up telemetry.
4. Run `dotnet run --project MyTemplateX.API --launch-profile http` and open [Swagger UI](http://localhost:5000/swagger).

## Adapt the starter

Replace `MyTemplateX` in directory names, project and solution filenames, namespaces and references. Run the tests again before adding your own features. Review organization access rules, invitation delivery and storage settings before deploying.
