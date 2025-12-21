using RNotes.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RNotes.Core.Interfaces
{
    public interface IDatabaseService
    {
        Task InitializeDatabaseAsync();

        Task<List<Note>> GetNotesAsync(int? categoryId, string? searchText = null);

        Task<Note> CreateNoteAsync(Note note);

        Task UpdateNoteAsync(Note note);

        Task DeleteNoteAsync(int noteId);

        Task<List<Category>> GetCategoriesAsync();

        Task<Category> CreateCategoryAsync(Category category);

        Task UpdateCategoryAsync(Category category);

        Task DeleteCategoryAsync(int categoryId);

        Task<List<string>> GetTagsForNoteAsync(int noteId);

        Task UpdateTagsForNoteAsync(int noteId, List<string> tags);
    }
}