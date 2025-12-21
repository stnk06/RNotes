using RNotes.Core.Models;
using System.Threading.Tasks;

namespace RNotes.Core.Interfaces
{
    public interface IUserService
    {
        Task<bool> RegisterAsync(string username, string password);
        Task<User?> AuthenticateAsync(string username, string password);
        Task<bool> UserExistsAsync(string username);

        Task<string> GenerateRememberTokenAsync(int userId);
        Task<User?> AuthenticateByTokenAsync(string token);
        Task LogoutAsync(int userId);
    }
}