using RNotes.Core.Models;

namespace RNotes.Core.Interfaces
{
    public interface ISessionService
    {
        User? CurrentUser { get; set; }
        int CurrentUserId { get; }
    }
}