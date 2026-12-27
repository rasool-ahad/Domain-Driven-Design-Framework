using DDD.Core.Contracts.Paginations.Enums;

namespace DDD.Core.Contracts.Paginations.Requests;

public interface IPaginationRequest
{
    RequestPaging Paging { get; set; }
    Dictionary<string, RequestOrderType> Orders { get; set; }
}

public interface IPaginationRequest<TFilter> : IPaginationRequest where TFilter : new()
{
    TFilter Filter { get; set; }
}
