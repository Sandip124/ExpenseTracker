using System.Threading.Tasks;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Repositories
{
    public class BudgetRepository : GenericRepository<Budget>,IBudgetRepository
    {
        private readonly DbSet<Budget> _budgets;

        public BudgetRepository(DbContext context) : base(context)
        {
            _budgets = context.Set<Budget>();
        }

        public Task<Budget?> FindForUserAsync(long id, int userId)
        {
            return _budgets.SingleOrDefaultAsync(a => a.Id == id && a.Workspace.UserId == userId);
        }
    }
}
