using System.Threading.Tasks;
using ExpenseTracker.Common.Repositories.Interface;
using ExpenseTracker.Core.Entities;

namespace ExpenseTracker.Core.Repositories.Interface
{
    public interface IBudgetRepository : IGenericRepository<Budget>
    {
        /// <summary>Finds a budget only if it belongs to one of the user's workspaces; null otherwise.</summary>
        Task<Budget?> FindForUserAsync(long id, int userId);
    }
}
