namespace InventorySystem.Application.Common.Interfaces;

public interface IJwtService
{
    (string Token, DateTime ExpiresAt) GenerateToken(
        int userId,
        string username,
        IEnumerable<string> roles,
        IEnumerable<string> permissions);
}