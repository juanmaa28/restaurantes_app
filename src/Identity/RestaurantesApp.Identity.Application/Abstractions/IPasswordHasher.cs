using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Abstractions;

public interface IPasswordHasher
{
    PasswordHash Hash(string plaintext);
    bool Verify(string plaintext, PasswordHash hash);
}
