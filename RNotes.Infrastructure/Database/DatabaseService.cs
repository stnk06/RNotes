using Microsoft.Data.SqlClient;
using RNotes.Core.Interfaces;
using RNotes.Core.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using System.Linq;

namespace RNotes.Infrastructure.Database
{
    public class DatabaseService : IDatabaseService
    {
        private readonly string _connectionString;
        private readonly string _masterConnectionString;
        private readonly ISettingsService _settingsService;
        private readonly ISessionService _sessionService;

        public DatabaseService(ISettingsService settingsService, ISessionService sessionService)
        {
            _settingsService = settingsService;
            _sessionService = sessionService;
            _connectionString = _settingsService.GetConnectionString();
            _masterConnectionString = _settingsService.GetMasterConnectionString();
        }

        public async Task InitializeDatabaseAsync()
        {
            try
            {
                await using (var masterConnection = new SqlConnection(_masterConnectionString))
                {
                    await masterConnection.OpenAsync();
                    string dbName = new SqlConnectionStringBuilder(_connectionString).InitialCatalog;
                    string createDbQuery = $"IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = '{dbName}') CREATE DATABASE [{dbName}];";
                    await using (var command = new SqlCommand(createDbQuery, masterConnection))
                    {
                        await command.ExecuteNonQueryAsync();
                    }
                }

                await using (var connection = new SqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string createTablesQuery = SqlInitScript.InitScript;
                    await using (var command = new SqlCommand(createTablesQuery, connection))
                    {
                        await command.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Database initialization failed. Error: {ex.Message}", ex);
            }
        }

        public async Task<List<Note>> GetNotesAsync(int? categoryId, string? searchText = null)
        {
            var notes = new List<Note>();
            var queryBuilder = new StringBuilder("SELECT Id, Title, Content, CreatedDate, ModifiedDate, CategoryId FROM Notes");

            var conditions = new List<string> { "UserId = @UserId" };
            var parameters = new List<SqlParameter> { new SqlParameter("@UserId", _sessionService.CurrentUserId) };

            if (categoryId == 0)
            {
                conditions.Add("CategoryId IS NULL");
            }
            else if (categoryId.HasValue && categoryId > 0)
            {
                conditions.Add("CategoryId = @CategoryId");
                parameters.Add(new SqlParameter("@CategoryId", categoryId.Value));
            }

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                conditions.Add(@"(
                    Title LIKE @SearchText
                    OR EXISTS (
                        SELECT 1
                        FROM NoteTags NT
                        INNER JOIN Tags T ON NT.TagId = T.Id
                        WHERE NT.NoteId = Notes.Id AND T.Name LIKE @SearchText
                    )
                )");
                parameters.Add(new SqlParameter("@SearchText", $"%{searchText}%"));
            }

            queryBuilder.Append(" WHERE ").Append(string.Join(" AND ", conditions));
            queryBuilder.Append(" ORDER BY ModifiedDate DESC");

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(queryBuilder.ToString(), connection);
            command.Parameters.AddRange(parameters.ToArray());

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                notes.Add(NoteMapper(reader));
            }
            return notes;
        }

        public async Task<Note> CreateNoteAsync(Note note)
        {
            note.CreatedDate = DateTime.Now;
            note.ModifiedDate = DateTime.Now;

            string query = @"
                INSERT INTO Notes (Title, Content, CreatedDate, ModifiedDate, CategoryId, UserId)
                VALUES (@Title, @Content, @CreatedDate, @ModifiedDate, @CategoryId, @UserId);
                SELECT SCOPE_IDENTITY();";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@Title", note.Title);
            command.Parameters.AddWithValue("@Content", note.Content ?? string.Empty);
            command.Parameters.AddWithValue("@CreatedDate", note.CreatedDate);
            command.Parameters.AddWithValue("@ModifiedDate", note.ModifiedDate);
            command.Parameters.AddWithValue("@CategoryId", (object)note.CategoryId ?? DBNull.Value);
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            var newId = await command.ExecuteScalarAsync();
            note.Id = Convert.ToInt32(newId);
            return note;
        }

        public async Task UpdateNoteAsync(Note note)
        {
            note.ModifiedDate = DateTime.Now;

            string query = @"
                UPDATE Notes 
                SET Title = @Title, 
                    Content = @Content, 
                    ModifiedDate = @ModifiedDate,
                    CategoryId = @CategoryId
                WHERE Id = @Id AND UserId = @UserId";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@Title", note.Title);
            command.Parameters.AddWithValue("@Content", note.Content ?? string.Empty);
            command.Parameters.AddWithValue("@ModifiedDate", note.ModifiedDate);
            command.Parameters.AddWithValue("@CategoryId", (object)note.CategoryId ?? DBNull.Value);
            command.Parameters.AddWithValue("@Id", note.Id);
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteNoteAsync(int noteId)
        {
            string query = "DELETE FROM Notes WHERE Id = @Id AND UserId = @UserId";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@Id", noteId);
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            await command.ExecuteNonQueryAsync();
        }

        private Note NoteMapper(SqlDataReader reader)
        {
            return new Note
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                Content = reader.IsDBNull(reader.GetOrdinal("Content")) ? string.Empty : reader.GetString(reader.GetOrdinal("Content")),
                CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
                ModifiedDate = reader.GetDateTime(reader.GetOrdinal("ModifiedDate")),
                CategoryId = reader.IsDBNull(reader.GetOrdinal("CategoryId")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CategoryId"))
            };
        }

        public async Task<List<Category>> GetCategoriesAsync()
        {
            var categories = new List<Category>();
            string query = "SELECT Id, Name, Color, ParentId FROM Categories WHERE UserId = @UserId ORDER BY Name";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                categories.Add(CategoryMapper(reader));
            }
            return categories;
        }

        private Category CategoryMapper(SqlDataReader reader)
        {
            return new Category
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Color = reader.IsDBNull(reader.GetOrdinal("Color")) ? "#FFFFFF" : reader.GetString(reader.GetOrdinal("Color")),
                ParentId = reader.IsDBNull(reader.GetOrdinal("ParentId")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("ParentId"))
            };
        }

        public async Task<Category> CreateCategoryAsync(Category category)
        {
            string query = @"
                INSERT INTO Categories (Name, ParentId, Color, UserId)
                VALUES (@Name, @ParentId, @Color, @UserId);
                SELECT SCOPE_IDENTITY();";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@Name", category.Name);
            command.Parameters.AddWithValue("@ParentId", (object)category.ParentId ?? DBNull.Value);
            command.Parameters.AddWithValue("@Color", category.Color ?? "#FFFFFF");
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            var newId = await command.ExecuteScalarAsync();
            category.Id = Convert.ToInt32(newId);
            return category;
        }

        public async Task UpdateCategoryAsync(Category category)
        {
            string query = @"
                UPDATE Categories 
                SET Name = @Name, 
                    ParentId = @ParentId, 
                    Color = @Color
                WHERE Id = @Id AND UserId = @UserId";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@Name", category.Name);
            command.Parameters.AddWithValue("@ParentId", (object)category.ParentId ?? DBNull.Value);
            command.Parameters.AddWithValue("@Color", category.Color ?? "#FFFFFF");
            command.Parameters.AddWithValue("@Id", category.Id);
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteCategoryAsync(int categoryId)
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                string updateNotesQuery = "UPDATE Notes SET CategoryId = NULL WHERE CategoryId = @Id AND UserId = @UserId";
                await using (var cmd = new SqlCommand(updateNotesQuery, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", categoryId);
                    cmd.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);
                    await cmd.ExecuteNonQueryAsync();
                }

                string updateCategoriesQuery = "UPDATE Categories SET ParentId = NULL WHERE ParentId = @Id AND UserId = @UserId";
                await using (var cmd = new SqlCommand(updateCategoriesQuery, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", categoryId);
                    cmd.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);
                    await cmd.ExecuteNonQueryAsync();
                }

                string deleteQuery = "DELETE FROM Categories WHERE Id = @Id AND UserId = @UserId";
                await using (var cmd = new SqlCommand(deleteQuery, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", categoryId);
                    cmd.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);
                    await cmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<string>> GetTagsForNoteAsync(int noteId)
        {
            var tags = new List<string>();
            string query = @"
                SELECT T.Name 
                FROM Tags T
                INNER JOIN NoteTags NT ON T.Id = NT.TagId
                INNER JOIN Notes N ON NT.NoteId = N.Id
                WHERE NT.NoteId = @NoteId AND N.UserId = @UserId
                ORDER BY T.Name";

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@NoteId", noteId);
            command.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!await reader.IsDBNullAsync(0))
                {
                    tags.Add(reader.GetString(0));
                }
            }
            return tags;
        }

        public async Task UpdateTagsForNoteAsync(int noteId, List<string> tags)
        {
            string checkQuery = "SELECT COUNT(1) FROM Notes WHERE Id = @Id AND UserId = @UserId";
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using (var checkCmd = new SqlCommand(checkQuery, connection))
            {
                checkCmd.Parameters.AddWithValue("@Id", noteId);
                checkCmd.Parameters.AddWithValue("@UserId", _sessionService.CurrentUserId);
                int count = (int)await checkCmd.ExecuteScalarAsync();
                if (count == 0) throw new UnauthorizedAccessException("Заметка не найдена или доступ запрещен.");
            }

            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
            try
            {
                await using (var deleteCmd = new SqlCommand("DELETE FROM NoteTags WHERE NoteId = @NoteId", connection, transaction))
                {
                    deleteCmd.Parameters.AddWithValue("@NoteId", noteId);
                    await deleteCmd.ExecuteNonQueryAsync();
                }

                if (!tags.Any())
                {
                    await transaction.CommitAsync();
                    return;
                }

                var tagIds = new List<int>();

                foreach (var tagName in tags)
                {
                    string upsertQuery = @"
                        MERGE INTO Tags AS T
                        USING (SELECT @TagName AS Name) AS S
                        ON T.Name = S.Name
                        WHEN NOT MATCHED BY TARGET THEN
                            INSERT (Name) VALUES (S.Name);
                        SELECT Id FROM Tags WHERE Name = @TagName;";

                    await using var upsertCmd = new SqlCommand(upsertQuery, connection, transaction);
                    upsertCmd.Parameters.AddWithValue("@TagName", tagName);
                    var result = await upsertCmd.ExecuteScalarAsync();
                    tagIds.Add((int)result!);
                }

                var insertSql = new StringBuilder("INSERT INTO NoteTags (NoteId, TagId) VALUES ");
                var parameters = new List<SqlParameter>();
                for (int i = 0; i < tagIds.Count; i++)
                {
                    string noteIdParam = $"@NoteId{i}";
                    string tagIdParam = $"@TagId{i}";
                    insertSql.Append($"({noteIdParam}, {tagIdParam}),");
                    parameters.Add(new SqlParameter(noteIdParam, noteId));
                    parameters.Add(new SqlParameter(tagIdParam, tagIds[i]));
                }
                insertSql.Length--;

                await using (var insertCmd = new SqlCommand(insertSql.ToString(), connection, transaction))
                {
                    insertCmd.Parameters.AddRange(parameters.ToArray());
                    await insertCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}