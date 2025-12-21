using System.Threading.Tasks;

namespace RNotes.Core.Interfaces
{
    public interface ISettingsService
    {
        string GetConnectionString();

        string GetMasterConnectionString();

        Task SaveConnectionStringAsync(string connectionString);

        string GetSettingsFilePath();

        string GetTheme();

        Task SaveThemeAsync(string themeName);
    }
}