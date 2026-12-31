namespace Steward.Infrastructure.Tests.Fixtures;

[CollectionDefinition(Name)]
public sealed class PostgreSqlCollection
    : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "PostgreSQL";
}
