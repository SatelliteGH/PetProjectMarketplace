namespace PetProject.API.Domain.Users;

public enum UserType
{
    Buyer,
    Seller,
    Admin
}

public class User
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserType Type { get; set; }

    public SellerProfile? SellerProfile { get; set; }
}