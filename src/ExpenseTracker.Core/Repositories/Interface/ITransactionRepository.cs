using System.Threading.Tasks;
using ExpenseTracker.Common.Repositories.Interface;
using ExpenseTracker.Core.Entities;

namespace ExpenseTracker.Core.Repositories.Interface
{
   public interface ITransactionRepository: IGenericRepository<Transaction>
    {
        /// <summary>
        /// Finds a transaction only if it belongs to one of the user's workspaces;
        /// returns null otherwise, so callers can't tell "not yours" from "doesn't exist".
        /// </summary>
        Task<Transaction?> FindForUserAsync(int id, int userId);
    }
}
