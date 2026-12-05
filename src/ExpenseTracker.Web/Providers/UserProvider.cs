using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Exceptions;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Web.Providers.Interface;
using Microsoft.AspNetCore.Http;

namespace ExpenseTracker.Web.Providers
{
    public class UserProvider : IUserProvider
    {
        // Per-browser "active workspace" selection. Stored client-side so it works
        // across multiple app instances; ownership is re-checked on every request.
        private const string ActiveWorkspaceCookie = "ET.ActiveWorkspace";

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IUserRepository _userRepository;

        public UserProvider(IHttpContextAccessor httpContextAccessor, IUserRepository userRepository)
        {
            _httpContextAccessor = httpContextAccessor;
            _userRepository = userRepository;
        }

        public async Task<User> GetCurrentUser()
        {
            return await _userRepository.FindAsync(GetCurrentUserId()) ?? throw new Exception("User Not Found.");
        }

        public int GetCurrentUserId()
            => Convert.ToInt32(_httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

        public async Task<Workspace> GetActiveWorkspace()
        {
            var selectedToken = _httpContextAccessor.HttpContext?.Request.Cookies[ActiveWorkspaceCookie];
            return await FindOwnWorkspace(selectedToken) ?? (await GetCurrentUser()).DefaultWorkspace;
        }

        public async Task<string> GetActiveWorkspaceToken()
        {
            return (await GetActiveWorkspace()).Token;
        }

        public async Task<Workspace> SetActiveWorkspace(string workspaceToken)
        {
            var workspace = await FindOwnWorkspace(workspaceToken) ?? throw new WorkspaceNotFoundException();

            var httpContext = _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No HTTP context.");
            httpContext.Response.Cookies.Append(ActiveWorkspaceCookie, workspace.Token, new CookieOptions
            {
                HttpOnly = true,
                Secure = httpContext.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true, // functional cookie, must survive the consent check
                Expires = DateTimeOffset.UtcNow.AddYears(1)
            });

            return workspace;
        }

        public async Task<Workspace?> FindOwnWorkspace(string? workspaceToken)
        {
            if (string.IsNullOrWhiteSpace(workspaceToken)) return null;
            var user = await GetCurrentUser();
            return user.Workspaces.FirstOrDefault(a => a.Token == workspaceToken);
        }
    }
}
