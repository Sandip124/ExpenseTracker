using System;
using ExpenseTracker.Core;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Data
{
    public class AppDbContext: DbContext, IDataProtectionKeyContext
    {
        static AppDbContext()
        {
            // Npgsql 6+ maps DateTime to timestamptz and requires UTC values.
            // Keep the pre-upgrade mapping (timestamp without time zone) so the existing schema and data stay valid.
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        }

        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }
        
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseLazyLoadingProxies();
            base.OnConfiguring(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.AddCore();
            base.OnModelCreating(modelBuilder);
        }
    }
}