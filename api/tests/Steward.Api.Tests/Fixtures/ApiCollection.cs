namespace Steward.Api.Tests.Fixtures;

[CollectionDefinition(Name)]
public sealed class ApiCollection
    : ICollectionFixture<ApiFixture>
{
    public const string Name = "API";
}
