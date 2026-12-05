namespace AroConnex.Adapter.Abstractions;

public enum DateSearchOperator
{
    Equal,
    NotEqual,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    StartsAfter,
    EndsBefore
}

public sealed record DateSearchCriteria(
    DateTimeOffset Start,
    DateTimeOffset? EndExclusive,
    DateSearchOperator Operator)
{
    public long? StartUtcTicks { get; init; }
    public long? EndExclusiveUtcTicks { get; init; }
}
