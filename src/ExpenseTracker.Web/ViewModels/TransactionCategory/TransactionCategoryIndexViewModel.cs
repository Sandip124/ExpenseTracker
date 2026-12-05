using System.Collections.Generic;
using System.Linq;

namespace ExpenseTracker.Web.ViewModels.TransactionCategory
{
    public class TransactionCategoryIndexViewModel
    {
        public IEnumerable<Core.Entities.TransactionCategory> TransactionCategories { get; set; } = new List<Core.Entities.TransactionCategory>();
    }
}