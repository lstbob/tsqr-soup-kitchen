using Dapper;

namespace TSQR.SoupKitchen.WebApi.Queries;

internal sealed record QueryFilter(string Where, DynamicParameters Parameters);

internal sealed class QueryFilterBuilder
{
    private readonly List<string> _clauses = [];
    private readonly DynamicParameters _parameters = new();

    public QueryFilterBuilder AddRaw(string clause)
    {
        _clauses.Add(clause);
        return this;
    }

    public QueryFilterBuilder Add(string clause, string parameterName, object? value)
    {
        if (value is null)
            return this;

        _clauses.Add(clause);
        _parameters.Add(parameterName, value);
        return this;
    }

    public QueryFilter Build()
    {
        var where = _clauses.Count == 0
            ? string.Empty
            : $"WHERE {string.Join(" AND ", _clauses)}";

        return new QueryFilter(where, _parameters);
    }
}
