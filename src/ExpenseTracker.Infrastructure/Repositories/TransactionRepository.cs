using System.Threading.Tasks;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Repositories
{
    internal class TransactionRepository : GenericRepository<Transaction>,ITransactionRepository
    {
        private readonly DbSet<Transaction> _transactions;

        public TransactionRepository(DbContext context) : base(context)
        {
            _transactions = context.Set<Transaction>();
        }

        public Task<Transaction?> FindForUserAsync(int id, int userId)
        {
            return _transactions.SingleOrDefaultAsync(a => a.Id == id && a.Workspace.UserId == userId);
        }
    }
}
