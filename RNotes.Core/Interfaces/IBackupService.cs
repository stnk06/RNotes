using System.Threading.Tasks;

namespace RNotes.Core.Interfaces
{
    /// <summary>
    /// Интерфейс для сервиса, управляющего резервным копированием.
    /// </summary>
    public interface IBackupService
    {
        /// <summary>
        /// Выполняет полное резервное копирование базы данных.
        /// </summary>
        Task PerformBackupAsync();
    }
}