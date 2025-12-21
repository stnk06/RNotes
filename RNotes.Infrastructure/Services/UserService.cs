using Microsoft.Data.SqlClient;
using RNotes.Core.Interfaces;
using RNotes.Core.Models;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace RNotes.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly ISettingsService _settingsService;

        public UserService(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        public async Task<bool> RegisterAsync(string username, string password)
        {
            if (await UserExistsAsync(username)) return false;

            string passwordHash = HashPassword(password);
            string query = "INSERT INTO Users (Username, PasswordHash) VALUES (@Username, @PasswordHash)";

            await using var connection = new SqlConnection(_settingsService.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Username", username);
            command.Parameters.AddWithValue("@PasswordHash", passwordHash);

            await command.ExecuteNonQueryAsync();
            return true;
        }

        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            string query = "SELECT Id, Username, PasswordHash FROM Users WHERE Username = @Username";

            await using var connection = new SqlConnection(_settingsService.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Username", username);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var storedHash = reader.GetString(2);
                if (VerifyPassword(password, storedHash))
                {
                    return new User
                    {
                        Id = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        PasswordHash = storedHash
                    };
                }
            }
            return null;
        }

        public async Task<bool> UserExistsAsync(string username)
        {
            string query = "SELECT COUNT(1) FROM Users WHERE Username = @Username";

            await using var connection = new SqlConnection(_settingsService.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Username", username);

            var count = (int)await command.ExecuteScalarAsync();
            return count > 0;
        }


        public async Task<string> GenerateRememberTokenAsync(int userId)
        {
            string token = Convert.ToBase64String(Guid.NewGuid().ToByteArray());

            string query = "UPDATE Users SET RememberToken = @Token WHERE Id = @Id";

            await using var connection = new SqlConnection(_settingsService.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Token", token);
            command.Parameters.AddWithValue("@Id", userId);

            await command.ExecuteNonQueryAsync();
            return token;
        }

        public async Task<User?> AuthenticateByTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;

            string query = "SELECT Id, Username, PasswordHash FROM Users WHERE RememberToken = @Token";

            await using var connection = new SqlConnection(_settingsService.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Token", token);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    PasswordHash = reader.GetString(2)
                };
            }
            return null;
        }

        public async Task LogoutAsync(int userId)
        {
            string query = "UPDATE Users SET RememberToken = NULL WHERE Id = @Id";

            await using var connection = new SqlConnection(_settingsService.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Id", userId);

            await command.ExecuteNonQueryAsync();
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        private bool VerifyPassword(string password, string storedHash)
        {
            var hash = HashPassword(password);
            return hash == storedHash;
        }
    }
}