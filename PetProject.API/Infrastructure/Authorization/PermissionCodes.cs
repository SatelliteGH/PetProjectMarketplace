namespace PetProject.API.Infrastructure.Authorization;

public static class PermissionCodes
{
    // TODO: Integrated test to check if permissions exist
    public const string ProductsCreate = "products.create";
    public const string ProductsEditOwn = "products.edit.own";
    public const string ProductsEditAny = "products.edit.any";
}