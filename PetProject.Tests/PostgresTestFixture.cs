using PetProject.Tests.Infrastructure;

namespace PetProject.Tests;

[SetUpFixture]
public sealed class PostgresTestFixture
{
    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await PostgresTestEnvironment.DisposeAsync();
    }
}
