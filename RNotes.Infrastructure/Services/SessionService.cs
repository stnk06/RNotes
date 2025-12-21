using RNotes.Core.Interfaces;
using RNotes.Core.Models;

namespace RNotes.Infrastructure.Services
{
    public class SessionService : ISessionService
    {
        public User? CurrentUser { get; set; }

        public int CurrentUserId => CurrentUser?.Id ?? 0;
    }
}