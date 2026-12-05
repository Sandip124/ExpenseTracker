using System.Security.Claims;
using System.Threading.Tasks;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Entities.Common;
using ExpenseTracker.Core.Exceptions;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Web.Providers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Xunit;

namespace ExpenseTracker.UnitTests.Service
{
    public class ActiveWorkspaceTest
    {
        private readonly User _user;
        private readonly Workspace _personal;
        private readonly Workspace _shop;
        private readonly Workspace _someoneElses;

        public ActiveWorkspaceTest()
        {
            _user = User.Create("me@example.com", "hash");
            _user.UserId = 1;
            _personal = Workspace.Create(WorkspaceType.Personal, _user, "Personal", "#000000");
            _personal.SetDefault();
            _shop = Workspace.Create(WorkspaceType.Personal, _user, "Shop", "#ffffff");
            // Workspace.Create already attaches the workspace to its user.

            var other = User.Create("other@example.com", "hash");
            _someoneElses = Workspace.Create(WorkspaceType.Personal, other, "Not mine", "#123456");
        }

        private (UserProvider provider, DefaultHttpContext context) CreateProvider(string? cookieToken = null)
        {
            var context = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1") }, "test"))
            };
            if (cookieToken != null) context.Request.Headers.Cookie = $"ET.ActiveWorkspace={cookieToken}";

            var accessor = new Mock<IHttpContextAccessor>();
            accessor.Setup(a => a.HttpContext).Returns(context);
            var users = new Mock<IUserRepository>();
            users.Setup(r => r.FindAsync(1)).ReturnsAsync(_user);

            return (new UserProvider(accessor.Object, users.Object), context);
        }

        [Fact]
        public async Task No_selection_falls_back_to_default_workspace()
        {
            var (provider, _) = CreateProvider();

            (await provider.GetActiveWorkspace()).Should().BeSameAs(_personal);
        }

        [Fact]
        public async Task Selected_workspace_is_active_without_changing_default()
        {
            var (provider, _) = CreateProvider(_shop.Token);

            (await provider.GetActiveWorkspace()).Should().BeSameAs(_shop);
            _personal.IsDefault.Should().BeTrue();
            _shop.IsDefault.Should().BeFalse();
        }

        [Fact]
        public async Task Cookie_pointing_to_someone_elses_workspace_is_ignored()
        {
            var (provider, _) = CreateProvider(_someoneElses.Token);

            (await provider.GetActiveWorkspace()).Should().BeSameAs(_personal);
        }

        [Fact]
        public async Task Switching_sets_cookie_for_own_workspace()
        {
            var (provider, context) = CreateProvider();

            await provider.SetActiveWorkspace(_shop.Token);

            context.Response.Headers.SetCookie.ToString().Should().Contain($"ET.ActiveWorkspace={_shop.Token}");
        }

        [Fact]
        public async Task Switching_to_someone_elses_workspace_is_rejected()
        {
            var (provider, context) = CreateProvider();

            var switching = () => provider.SetActiveWorkspace(_someoneElses.Token);

            await switching.Should().ThrowAsync<WorkspaceNotFoundException>();
            context.Response.Headers.SetCookie.ToString().Should().BeEmpty();
        }
    }
}
