# Domain-Driven-Design-Framework

A set of .NET 10 projects for building domain-driven applications with commands, queries, domain events, Entity Framework Core persistence, and ASP.NET Core APIs. The public projects and namespaces use `DDD.Core.*`, `DDD.Infra.*`, and `DDD.Endpoints.*`.

The projects are source libraries in this repository. Add project references to the modules your application uses; there is no NuGet package published by this repository.

## Contents

- [Requirements and installation](#requirements-and-installation)
- [Choose modules](#choose-modules)
- [Quick start](#quick-start)
- [Domain model](#domain-model)
- [Contracts and application services](#contracts-and-application-services)
- [Persistence](#persistence)
- [Web API](#web-api)
- [Utility abstractions](#utility-abstractions)
- [Build and test](#build-and-test)

## Requirements and installation

- .NET 10 SDK
- ASP.NET Core for the Web API module
- SQL Server when using the command-side EF Core SQL Server provider

Run these commands from this repository's root, replacing `../MyApp/MyApp.csproj` with your application's project path:

```sh
dotnet add ../MyApp/MyApp.csproj reference Src/Core/DDD.Core.Domain/DDD.Core.Domain.csproj
dotnet add ../MyApp/MyApp.csproj reference Src/Core/DDD.Core.Contracts/DDD.Core.Contracts.csproj
dotnet add ../MyApp/MyApp.csproj reference Src/EndPoints/DDD.Endpoints.WebApi/DDD.Endpoints.WebApi.csproj
```

The framework projects reference their own dependencies. An application can reference the Web API project to access the registration extensions, and can reference individual domain or infrastructure projects where their types are used directly.

## Choose modules

| Project | What it provides |
| --- | --- |
| `DDD.Core.Domain` | `Entity<TPrimaryKey>`, `AggregateRoot<TPrimaryKey>`, domain events, value object base class, business rules, domain exceptions, and audit interfaces. |
| `DDD.Core.Domain.ToolKits` | Audited entity and aggregate bases plus common value objects such as `Title`, `Description`, `Email`, `BusinessId`, and `IranianPhoneNumber`. |
| `DDD.Core.Contracts` | Command, query, event, repository, unit-of-work, pagination, result, and presentation option contracts. |
| `DDD.Core.ApplicationServices` | Command and query handlers and dispatchers, event dispatcher, command validation and domain-exception decorators, and HTTP-aware application exceptions. |
| `DDD.Infra.Data.Sql.EntityFramework.Commands` | EF Core command context and repository, unit of work, audit timestamps, soft deletion, transactions, value converters, and row-version mapping. |
| `DDD.Infra.Sql.EntityFramework.Queries` | Read-only EF Core context, query repository base, and a paging helper. |
| `DDD.Infra.Data.Sql.EntityFramework` | Shared infrastructure project reference. It currently has no public implementation classes. |
| `DDD.Endpoints.WebApi` | Dependency registration, MVC filters, request and response middleware, and exception handling. |
| `Extensions.Dependencyinjection.Abstractions` | Marker interfaces for transient, scoped, and singleton service registration. |
| `Extensions.Serializers.Abstractions` | `IJsonSerializer` interface used by the legacy exception middleware. |

## Quick start

This example keeps the framework's existing command API. A command implements `ICommand` or `ICommand<TData>`; a handler returns a `CommandResult`.

```csharp
using DDD.Core.ApplicationServices.Commands;
using DDD.Core.Contracts.ApplicationServices.Commands;
using DDD.Core.Domain.Models.Entities;
using DDD.Core.Domain.ToolKits.ValueObjects;

public sealed class Product : AggregateRoot // long Id by default
{
    private Product() { } // EF Core

    public Product(string title) => Name = Title.FromString(title);

    public Title Name { get; private set; } = null!;
}

public sealed record CreateProduct(string Title) : ICommand<long>;

public sealed class CreateProductHandler : CommandHandler<CreateProduct, long>
{
    private readonly IProductRepository _products;

    public CreateProductHandler(IProductRepository products) => _products = products;

    public override async Task<CommandResult<long>> Handle(CreateProduct command)
    {
        var product = new Product(command.Title);
        await _products.InsertAsync(product);
        await _products.CommitAsync();
        return await OkAsync(product.Id);
    }
}
```

Here `IProductRepository` is an application-defined interface extending `ICommandRepository<Product, long>`. Implement it with the EF Core base repository described below. Register the handler and repository through `AddDependencies`, or register them directly with Microsoft dependency injection.

Dispatch a command with the registered `ICommandDispatcher`:

```csharp
CommandResult<long> result =
    await dispatcher.Send<CreateProduct, long>(new CreateProduct("Keyboard"));

if (result.Status == ApplicationServiceStatus.Ok)
    Console.WriteLine(result.Data);
```

The caller needs `DDD.Core.Contracts.ApplicationServices.Commands` and `DDD.Core.Contracts.ApplicationServices.Commons` imports for the result and status types.

## Domain model

### Entities and aggregate roots

`Entity<TPrimaryKey>` compares persisted entities by concrete type and ID. Separate entities with the default ID are transient and do not compare equal. Any value-type key, including `Guid`, can be used. `AggregateRoot<TPrimaryKey>` collects domain events; the non-generic `AggregateRoot` uses `long` IDs.

```csharp
using DDD.Core.Domain.Abstractions.Events;
using DDD.Core.Domain.Models.Entities;

var order = new Order(42);
order.MarkCreated();
IReadOnlyList<IDomainEvent> events = order.DomainEvents;
order.ClearEvents();

public sealed record OrderCreated(long OrderId) : IDomainEvent;

public sealed class Order : AggregateRoot
{
    public Order(long id) => Id = id;
    public void MarkCreated() => AddDomainEvent(new OrderCreated(Id));
}
```

The aggregate stores events in memory. Saving an EF Core context does **not** publish or clear them automatically. Use `IEventDispatcher.PublishDomainEventAsync<TEvent>` explicitly when your application needs handler delivery. `IDomainEventStore` is only a contract; provide an implementation if events must be persisted.

### Value objects and rules

Derive from `BaseValueObject<TSelf>` and return the components that define equality. The base class compares components and computes a matching hash code.

```csharp
using DDD.Core.Domain.Models.ValueObjects;

public sealed class Sku : BaseValueObject<Sku>
{
    public Sku(string value) => Value = value;
    public string Value { get; }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
```

`IBusinessRule` and the protected `CheckRule(rule)` helper let a value object run validation in its constructor. The toolkit includes rules for title, description, and Iranian phone numbers. Common toolkit value objects include `Title`, `Description`, `Email`, `PhoneNumber`, `IranianPhoneNumber`, `BusinessId`, `IranNationalCode`, `IranLegalNationalId`, `Locale`, and `Priority`.

```csharp
using DDD.Core.Domain.ToolKits.ValueObjects;

Title title = Title.FromString("Keyboard");
BusinessId businessId = BusinessId.FromGuid(Guid.NewGuid());
IranianPhoneNumber phone = IranianPhoneNumber.FromString("09123456789");
```

Validation failures from toolkit types may throw `InvalidValueObjectStateException` or `ArgumentException`, depending on the value object or rule.

### Auditing contracts

`DDD.Core.Domain.Abstractions.Audits` defines creation, modification, deletion, and soft-delete contracts. `DDD.Core.Domain.ToolKits.Entities` supplies matching audited entity and aggregate bases. For example, `FullAuditedAggregateRoot<TPrimaryKey, TUser, TUserKey>` has creator, modifier, and deleter IDs and UTC timestamps, plus `IsDeleted`.

## Contracts and application services

### Commands and queries

`DDD.Core.Contracts` defines `ICommand`, `ICommand<TData>`, `IQuery<TData>`, handlers, dispatchers, and result types. `CommandHandler<TCommand>`, `CommandHandler<TCommand, TData>`, and `QueryHandler<TQuery, TData>` provide helpers for setting result data, status, and messages.

The `ICommandDispatcher` routes a command to its handler. Its decorators validate commands with FluentValidation and convert `DomainStateException` failures into an `InvalidDomainState` result. `IQueryDispatcher` routes a query to its handler.

```csharp
using DDD.Core.ApplicationServices.Queries;
using DDD.Core.Contracts.ApplicationServices.Queries;

public sealed record GetProduct(long Id) : IQuery<ProductDto?>;

public interface IProductReader
{
    Task<ProductDto?> FindAsync(long id);
}

public sealed class GetProductHandler(IProductReader products)
    : QueryHandler<GetProduct, ProductDto?>
{
    public override async Task<QueryResult<ProductDto?>> Handle(GetProduct query)
        => await ResultAsync(await products.FindAsync(query.Id)); // Ok or NotFound
}

public sealed record ProductDto(long Id, string Title);
```

`ApplicationServiceStatus` includes `Ok`, `NotFound`, `ValidationError`, `InvalidDomainState`, `Forbiden`, and `Exception`. The spelling `Forbiden` is part of the current public API.

### Events and application exceptions

`IEventDispatcher` resolves registered `IDomainEventHandler<TEvent>` handlers and awaits them. Register the dispatcher itself explicitly, then publish an event:

```csharp
services.AddTransient<IEventDispatcher, EventDispatcher>();

await eventDispatcher.PublishDomainEventAsync(new OrderCreated(order.Id));
```

The application module also provides `ApplicationBadRequestException` (400), `ApplicationUnauthorizedException` (401), `ApplicationForbiddenException` (403), `ApplicationNotFoundException` (404), and `ApplicationConflictException` (409). They derive from `ApplicationServiceException`, which carries an HTTP status code for the Web API middleware.

### Dependency injection

`AddDependencies(...)` scans matching runtime assemblies for command, query, and event handlers; FluentValidation validators; command repositories, query repositories, units of work; and classes carrying the utility lifetime markers. It also registers the decorated `ICommandDispatcher`.

```csharp
using DDD.Core.ApplicationServices.Events;
using DDD.Core.ApplicationServices.Queries;
using DDD.Core.Contracts.ApplicationServices.Events;
using DDD.Core.Contracts.ApplicationServices.Queries;
using DDD.Endpoints.WebApi.Extensions.DependencyInjections;

builder.Services.AddDependencies("MyApp"); // assembly name fragment
builder.Services.AddTransient<IQueryDispatcher, QueryDispatcher>();
builder.Services.AddTransient<IEventDispatcher, EventDispatcher>();
```

Pass assembly name fragments that include your handlers and repositories. `AddDependencies` does not register `IQueryDispatcher` or `IEventDispatcher`, so register those explicitly. Alternatively, register each service with the standard `IServiceCollection` methods.

## Persistence

### Command-side EF Core

Derive from `BaseCommandDbContext` and configure the provider in your application. `BaseCommandRepository<TEntity, TDbContext, TId>` implements `ICommandRepository<TEntity, TId>` with insert, delete, get, graph loading, existence checks, save, and transaction methods. The two-argument repository base uses `long` IDs.

```csharp
using DDD.Core.Contracts.Data.Commands;
using DDD.Infra.Data.Sql.EntityFramework.Commands;
using DDD.Infra.Data.Sql.EntityFramework.Commands.Extensions;
using DDD.Infra.Data.Sql.EntityFramework.Commands.ValueConversions;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : BaseCommandDbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.Property(entity => entity.Name)
            .HasConversion(new TitleConversion());
        product.AddRowVersionShadowProperty();
    }
}

public interface IProductRepository : ICommandRepository<Product, long> { }

public sealed class ProductRepository(AppDbContext db)
    : BaseCommandRepository<Product, AppDbContext>(db), IProductRepository { }
```

Register `AppDbContext` with `AddDbContext` and your chosen provider. The command context has SQL Server support through its project dependency.

`BaseEntityFrameworkUnitOfWork<TDbContext>` is an alternative base for a dedicated unit-of-work class. `IUnitOfWork.Commit/CommitAsync` call `SaveChanges`; `BeginTransaction`, `CommitTransaction`, and `RollbackTransaction` control the database transaction separately.

### Audit fields and soft deletion

`BaseCommandDbContext.SaveChanges` and `SaveChangesAsync` fill `CreatedOnUtc` and `UpdatedOnUtc` on matching audited entities. Deleting an `ISoftDelete` entity changes it to a modification and sets `IsDeleted = true`; `DeletedOnUtc` is filled when the entity has that property. Pass a user ID when you also want creator, modifier, or deleter IDs set:

```csharp
await db.SaveChangesWithAuditAsync<int>(currentUserId);
```

There is no global query filter for soft-deleted rows. Add `Where(x => !x.IsDeleted)` in queries that should hide them. The command project also contains value converters for `Title`, `Description`, and `IranLegalNationalId`, plus `AddRowVersionShadowProperty` for EF concurrency mapping.

### Read-only queries and pagination

`BaseQueryDbContext` configures no-tracking queries and throws from `SaveChanges`. `BaseQueryRepository<TDbContext>` holds the read context for your own query methods:

```csharp
using DDD.Core.Contracts.Data.Queries;
using DDD.Infra.Sql.EntityFramework.Queries;
using Microsoft.EntityFrameworkCore;

public sealed class ProductReadModel
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
}

public sealed class ProductReadDbContext(DbContextOptions<ProductReadDbContext> options)
    : BaseQueryDbContext(options)
{
    public DbSet<ProductReadModel> Products => Set<ProductReadModel>();
}

public sealed class ProductQueries(ProductReadDbContext db)
    : BaseQueryRepository<ProductReadDbContext>(db), IQueryRepository
{
    public Task<List<ProductReadModel>> ListAsync() =>
        _dbContext.Products.ToListAsync();
}
```

`QueryRepositoryExtensions.ToPagedData` provides sorting and paging for a `PageQuery`. The framework also has standalone pagination request/response DTOs for APIs:

```csharp
using DDD.Core.Contracts.Paginations.Requests;
using DDD.Core.Contracts.Paginations.Responses;

var request = new PaginationRequest { Paging = new RequestPaging { Index = 0, Size = 20 } };
var items = new List<ProductDto> { new(1, "Keyboard") };
var response = new PaginationResponse<ProductDto>(
    items,
    new BasePaginationResult(total: items.Count, index: request.Paging.Index, size: request.Paging.Size));
```

`PaginationRequest<TFilter>` adds a typed filter; `Orders` maps field names to `RequestOrderType`. In MVC, bind nested values such as `paging.index`, `paging.size`, and `filter.search` with `[FromQuery]`. `PageQuery<TData>` and `PagedData<T>` are the older query-handler paging types and remain available.

## Web API

### Register services and middleware

A typical ASP.NET Core host can use the existing registration extensions and the response-envelope middleware:

```csharp
using DDD.Core.ApplicationServices.Events;
using DDD.Core.ApplicationServices.Queries;
using DDD.Core.Contracts.ApplicationServices.Events;
using DDD.Core.Contracts.ApplicationServices.Queries;
using DDD.Core.Contracts.Commons.ConfigurationModels;
using DDD.Endpoints.WebApi.Extensions.DependencyInjections;
using DDD.Endpoints.WebApi.Middlewares;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddZaminApiCore();
builder.Services.AddDependencies("MyApp");
builder.Services.AddTransient<IQueryDispatcher, QueryDispatcher>();
builder.Services.AddTransient<IEventDispatcher, EventDispatcher>();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.Configure<PresentationOptions>(options =>
{
    options.ShowExceptionDetail = builder.Environment.IsDevelopment();
    options.ActiveApiLog = true;
});

var app = builder.Build();
app.UseApiRequestMiddleware();
app.UseApiResponseMiddleware();
app.MapControllers();
app.Run();
```

`AddZaminApiCore` registers MVC controllers, JSON naming filters, and FluentValidation MVC integration. The `PresentationOptions` class also contains `CorsPolicies` and `SwaggerDocs` DTOs; this extension does not configure CORS policies or Swagger docs from those collections.

### Request and response format

`UseApiRequestMiddleware` copies the client IP, user agent, and referrer into request headers. It reads a GET `Context` query parameter or a JSON body shaped like `{"context":"web","data":{"name":"A"}}`, puts the context into `X-Api-Client-Context`, and passes the `data` value downstream as the request body.

For example, with `X-Api-Version: v1`, a client can send:

```json
{
  "context": "web",
  "data": { "title": "Keyboard" }
}
```

The controller receives `{"title":"Keyboard"}` as its JSON body. A successful response is wrapped in a shape like:

```json
{
  "requestId": "request-trace-id",
  "apiVersion": "v1",
  "context": "web",
  "data": { "id": 42 }
}
```

`UseApiResponseMiddleware` wraps ordinary responses in an envelope containing `requestId`, `apiVersion`, `context`, `messages`, `data`, `error`, and optional `exception`. It uses the request trace identifier and `X-Api-Version` header. Application exceptions become their declared HTTP status codes. Swagger, `/health`, `/ping`, and attachment responses bypass wrapping. Put `ApiMessage` values in `HttpContext.Items[ApiRequestKeys.Items.ApiMessages]` to include messages.

```csharp
using DDD.Endpoints.WebApi.ApiResponses;
using DDD.Endpoints.WebApi.Models;

HttpContext.Items[ApiRequestKeys.Items.ApiMessages] =
    new List<ApiMessage> { new(ApiMessageType.Success, "Product created") };
```

The older `UseApiExceptionHandler` produces the `DDD.Endpoints.WebApi.Middlewares.ApiError` shape instead. It requires an application implementation of `IJsonSerializer`. Choose the exception handler or response-envelope middleware for a given API pipeline so exceptions receive one response format.

`[CamelCaseJson]` and `[PascalCaseJson]` attributes select an MVC action's JSON property naming when the corresponding filters are registered.

## Utility abstractions

Implement `ITransientLifetime`, `IScopeLifetime`, or `ISingletoneLifetime` on a service to let `AddDependencies` register its implemented interfaces with that lifetime. These interfaces are markers; they contain no methods. Use the spelling `ISingletoneLifetime` shown here.

```csharp
using Extensions.Dependencyinjection.Abstractions;

public interface IEmailSender
{
    Task SendAsync(string address, string message);
}

public sealed class EmailSender : IEmailSender, IScopeLifetime
{
    public Task SendAsync(string address, string message) => Task.CompletedTask;
}
```

`IJsonSerializer` declares generic serialization and deserialization methods. This repository does not include a concrete serializer; register your own implementation if you use `UseApiExceptionHandler`.

```csharp
using System.Text.Json;
using Extensions.Serializers.Abstractions;

public sealed class SystemTextJsonSerializer : IJsonSerializer
{
    public string Serialize<TInput>(TInput input) => JsonSerializer.Serialize(input);
    public TOutput Deserialize<TOutput>(string input) =>
        JsonSerializer.Deserialize<TOutput>(input)!;
    public object Deserialize(string input, Type type) =>
        JsonSerializer.Deserialize(input, type)!;
}
```

Register it in your host:

```csharp
builder.Services.AddSingleton<IJsonSerializer, SystemTextJsonSerializer>();
```

## Build and test

```sh
dotnet build DDD.slnx
dotnet test DDD.slnx
```

The regression tests cover entity equality, `Guid` aggregate keys, domain-event null checks, value-object hashing, EF auditing and soft deletion, and API response handling.
