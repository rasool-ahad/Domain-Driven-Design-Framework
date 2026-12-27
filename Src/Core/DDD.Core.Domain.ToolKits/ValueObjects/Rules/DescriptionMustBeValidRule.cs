using DDD.Core.Domain.Models.ValueObjects;

namespace DDD.Core.Domain.ToolKits.ValueObjects.Rules;

public class DescriptionMustBeValidRule : IBusinessRule
{
    private readonly string? _value;
    public List<string> Messages { get; set; } = [];

    public DescriptionMustBeValidRule(string? value) => _value = value;

    public void IsBroken()
    {
        if (!string.IsNullOrWhiteSpace(_value) && _value.Length > 500)
        {
            Messages.Add("Description must not exceed 500 characters.");
            throw new ArgumentException(string.Join(", ", Messages));
        }
    }
}
