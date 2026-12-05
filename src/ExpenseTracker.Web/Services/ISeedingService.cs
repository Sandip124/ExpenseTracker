using System;
using System.Threading.Tasks;
using System.Transactions;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Entities.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Web.Services
{
    public interface ISeedingService
    {
        Task<bool> InitialSeed(DbContext context, string username, string password);
    }

    public class SeedingService : ISeedingService
    {
        public async Task<bool> InitialSeed(DbContext context, string username, string password)
        {
            if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("A password is required to seed the admin user.");

            using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            var user = User.Create(username, new PasswordHasher<User>().HashPassword(null!, password));
            user.FirstName = "Admin";
            user.LastName = "Admin";
            user.Email = username;

            await context.Set<User>().AddAsync(user);

            var defaultWorkspace = Workspace.Create(WorkspaceType.Personal, user, "Personal Workspace", "#00ff0000");
            defaultWorkspace.SetDefault();
            await context.Set<Workspace>().AddAsync(defaultWorkspace);

            await context.SaveChangesAsync();
            scope.Complete();
            return true;
        }
    }
}
