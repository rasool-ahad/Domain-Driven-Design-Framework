# Domain-Driven-Design-Framework

Reusable .NET 10 DDD projects under `Src`. The existing `DDD.Core.*`, `DDD.Infra.*`, and `DDD.Endpoints.*` project names and namespaces remain the public API.

## Changes ported from DocumentViewer

- Entity equality compares persisted IDs and entity types, while distinct transient entities remain distinct. Generic aggregate keys now support any value type, including `Guid`.
- Aggregate roots reject null domain events. Value objects support safe structural hashing, including an empty component list, and can evaluate business rules.
- The SQL command context applies creation, modification, and soft-deletion timestamps during saves. `SaveChangesWithAuditAsync<TUserKey>(userId)` also sets audit user IDs.
- Application exceptions carry HTTP status codes. The existing exception middleware maps them to HTTP responses.
- Optional `UseApiRequestMiddleware` and `UseApiResponseMiddleware` extensions provide DocumentViewer-style request context extraction and response envelopes. Configure `PresentationOptions` to control response details.
- Pagination request and response types, `BusinessId`, and `IranianPhoneNumber` are available in the existing contracts and toolkit projects.

## Verify

```sh
dotnet test DDD.slnx
```
