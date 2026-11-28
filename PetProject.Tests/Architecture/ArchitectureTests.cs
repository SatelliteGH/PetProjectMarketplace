using System.Reflection;
using NetArchTest.Rules;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Architecture;

[TestFixture]
public sealed class ArchitectureTests
{
    private const string DomainNamespace = "PetProject.API.Domain";
    private const string FeaturesNamespace = "PetProject.API.Features";
    private const string InfrastructureNamespace = "PetProject.API.Infrastructure";
    private const string BootstrapNamespace = "PetProject.API.Bootstrap";

    private static readonly Assembly ApiAssembly = typeof(AppDbContext).Assembly;

    private static readonly string[] ModuleNamespaces =
    [
        $"{FeaturesNamespace}.Carts",
        $"{FeaturesNamespace}.Categories",
        $"{FeaturesNamespace}.Orders",
        $"{FeaturesNamespace}.Products",
        $"{FeaturesNamespace}.Users",
    ];


    [TestCaseSource(nameof(ModuleNamespaces))]
    public void Module_WhenReferencingAnotherModule_IsNotAllowed(string module)
    {
        string[] otherModules = ModuleNamespaces.Where(candidate => candidate != module).ToArray();

        AssertNoDependencies(module, otherModules);
    }


    [Test]
    public void Domain_WhenReferencingOuterLayers_IsNotAllowed()
    {
        AssertNoDependencies(DomainNamespace, FeaturesNamespace, InfrastructureNamespace, BootstrapNamespace);
    }


    [Test]
    public void Features_WhenReferencingBootstrap_AreNotAllowed()
    {
        AssertNoDependencies(FeaturesNamespace, BootstrapNamespace);
    }


    [Test]
    public void Infrastructure_WhenReferencingFeatures_IsNotAllowed()
    {
        AssertNoDependencies(InfrastructureNamespace, FeaturesNamespace);
    }


    private static void AssertNoDependencies(string namespacePrefix, params string[] forbiddenDependencies)
    {
        TestResult result = Types.InAssembly(ApiAssembly)
                                 .That()
                                 .ResideInNamespaceStartingWith(namespacePrefix)
                                 .ShouldNot()
                                 .HaveDependencyOnAny(forbiddenDependencies)
                                 .GetResult();

        string failingTypes = string.Join(", ", result.FailingTypeNames ?? []);

        Assert.That(result.IsSuccessful,
                    Is.True,
                    $"{namespacePrefix} must not depend on {string.Join(", ", forbiddenDependencies)}. " +
                    $"Failing types: {failingTypes}");
    }
}
