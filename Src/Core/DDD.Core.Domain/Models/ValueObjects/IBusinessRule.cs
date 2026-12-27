namespace DDD.Core.Domain.Models.ValueObjects;

public interface IBusinessRule
{
    void IsBroken();
    List<string> Messages { get; set; }
}
