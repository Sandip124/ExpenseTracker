using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Repositories
{
    internal class TransactionCategoryRepository : GenericRepository<TransactionCategory>,ITransactionCategoryRepository
    {
        private readonly DbSet<TransactionCategory> _categories;

        public TransactionCategoryRepository(DbContext context) : base(context)
        {
            _categories = context.Set<TransactionCategory>();
        }

        public async Task<IList<TransactionCategory>> GetByWorkspace(int workspaceId)
        {
            return await GetPredicatedQueryable(a => a.WorkspaceId == workspaceId).OrderBy(a => a.Id).ToListAsync();
        }

        public async Task<IList<TransactionCategory>> GetByType(int workspaceId, string type)
        {
            return await GetPredicatedQueryable(a => a.WorkspaceId == workspaceId && a.Type == type).ToListAsync();
        }

        public Task<TransactionCategory?> FindForUserAsync(int id, int userId)
        {
            return _categories.SingleOrDefaultAsync(a => a.Id == id && a.Workspace.UserId == userId);
        }
    }
}
