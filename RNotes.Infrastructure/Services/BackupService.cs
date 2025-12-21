using Microsoft.Data.SqlClient;
using RNotes.Core.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RNotes.Infrastructure.Services
{

    public class BackupService : IBackupService
    {
        private readonly ISettingsService _settingsService;
        private readonly string _backupDirectory;

        private const int BackupsToKeep = 7;

        public BackupService(ISettingsService settingsService)
        {
            _settingsService = settingsService;

            _backupDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RNotes", "Backups");

            Directory.CreateDirectory(_backupDirectory);
        }

        public async Task PerformBackupAsync()
        {
            try
            {
                string connectionString = _settingsService.GetConnectionString();
                var dbName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;

                string masterConnStr = _settingsService.GetMasterConnectionString();

                string backupFileName = $"{dbName}_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                string backupFilePath = Path.Combine(_backupDirectory, backupFileName);

                string backupQuery = $"BACKUP DATABASE [{dbName}] TO DISK = @BackupPath WITH FORMAT, NAME = N'RNotes-Full Database Backup';";

                await using (var connection = new SqlConnection(masterConnStr))
                {
                    await connection.OpenAsync();
                    await using (var command = new SqlCommand(backupQuery, connection))
                    {
                        command.Parameters.AddWithValue("@BackupPath", backupFilePath);
                        command.CommandTimeout = 120;

                        await command.ExecuteNonQueryAsync();
                    }
                }

                CleanupOldBackups();
            }
            catch (Exception)
            {

            }
        }

        private void CleanupOldBackups()
        {
            try
            {
                var backupFiles = new DirectoryInfo(_backupDirectory)
                    .GetFiles("*.bak")
                    .OrderByDescending(f => f.CreationTime) 
                    .Skip(BackupsToKeep)
                    .ToList();

                foreach (var file in backupFiles)
                {
                    file.Delete();
                }
            }
            catch (Exception)
            {
            }
        }
    }
}