using System.Threading.Tasks;
using ExpenseTracker.Core.Entities;

namespace ExpenseTracker.Web.Providers.Interface
{
    public interface IUserProvider
    {
        Task<User> GetCurrentUser();
        int GetCurrentUserId();

        /// <summary>
        /// The workspace the user is working in on this browser. Falls back to the
        /// user's default workspace when nothing (or something invalid) is selected.
        /// </summary>
        Task<Workspace> GetActiveWorkspace();
        Task<string> GetActiveWorkspaceToken();

        /// <summary>Switches the active workspace for this browser only (no database write).</summary>
        Task<Workspace> SetActiveWorkspace(string workspaceToken);

        /// <summary>Returns the current user's workspace with this token, or null if it isn't theirs.</summary>
        Task<Workspace?> FindOwnWorkspace(string? workspaceToken);
    }
}
