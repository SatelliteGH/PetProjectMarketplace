using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Products;

namespace PetProject.API.Domain.Users;

public class SellerProfile
{
    public int UserId { get; set; }

    public string StoreName { get; set; } = string.Empty;

    public User User { get; set; } = null!;

    public ICollection<Product> Products { get; set; } = new List<Product>();

    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}