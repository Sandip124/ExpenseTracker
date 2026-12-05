using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Entities.Common;

namespace ExpenseTracker.UnitTests
{
    internal static class TestData
    {
        public static Workspace Workspace(string name = "Personal") =>
            ExpenseTracker.Core.Entities.Workspace.Create(WorkspaceType.Personal, User.Create("user@example.com", "hash"), name, "#000000");
    }
}
