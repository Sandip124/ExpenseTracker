using ExpenseTracker.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Core
{
    public static class EntityRegisterer
    {
        public static ModelBuilder AddCore(this ModelBuilder builder)
        {
            builder.Entity<Transaction>();
            builder.Entity<TransactionCategory>();
            builder.Entity<User>();
            builder.Entity<Workspace>();
            builder.Entity<Budget>();

            // EF Core 6+ treats non-nullable reference navigations as required.
            // Keep these relationships optional to match the existing schema.
            builder.Entity<Budget>().Property<int?>("RecByUserId");
            builder.Entity<Budget>().Property<int?>("WorkspaceId1");
            builder.Entity<Budget>().HasOne(b => b.RecBy).WithMany().HasForeignKey("RecByUserId").IsRequired(false);
            builder.Entity<Budget>().HasOne(b => b.Workspace).WithMany().HasForeignKey("WorkspaceId1").IsRequired(false);
            return builder;
        }
    }
}