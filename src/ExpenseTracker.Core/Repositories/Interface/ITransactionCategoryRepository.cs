using System.Collections.Generic;
using System.Threading.Tasks;
using ExpenseTracker.Common.Repositories.Interface;
using ExpenseTracker.Core.Entities;

namespace ExpenseTracker.Core.Repositories.Interface
{
    public interface ITransactionCategoryRepository : IGenericRepository<TransactionCategory>
    {
        Task<IList<TransactionCategory>> GetByWorkspace(int workspaceId);
        Task<IList<TransactionCategory>> GetByType(int workspaceId, string type);

        /// <summary>Finds a category only if it belongs to one of the user's workspaces; null otherwise.</summary>
        Task<TransactionCategory?> FindForUserAsync(int id, int userId);
    }
}
