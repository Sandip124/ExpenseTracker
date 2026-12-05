using System;
using System.Threading.Tasks;
using AspNetCoreHero.ToastNotification.Abstractions;
using ExpenseTracker.Core.Dto.Workspace;
using ExpenseTracker.Core.Entities.Common;
using ExpenseTracker.Core.Exceptions;
using ExpenseTracker.Core.Logging;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Core.Services.Interface;
using ExpenseTracker.Infrastructure.Extensions;
using ExpenseTracker.Web.Providers.Interface;
using ExpenseTracker.Web.ViewModels.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Web.Controllers
{
    public class WorkspaceController : Controller
    {
        private readonly IWorkspaceService _workspaceService;
        private readonly IWorkspaceRepository _workspaceRepository;
        private readonly IUserProvider _userProvider;
        private readonly INotyfService _notifyService;
        private readonly IApplicationLogger<WorkspaceController> _logger;

        public WorkspaceController(IWorkspaceService workspaceService,
            IWorkspaceRepository workspaceRepository,
            IUserProvider userProvider,INotyfService notifyService,
            IApplicationLogger<WorkspaceController> logger)
        {
            _workspaceService = workspaceService;
            _workspaceRepository = workspaceRepository;
            _userProvider = userProvider;
            _notifyService = notifyService;
            _logger = logger;
        }
        // GET
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userProvider.GetCurrentUser();
            var workspaceViewModel = new WorkspaceIndexViewModel
            {
                Workspaces = await _workspaceRepository.GetActiveWorkspaces(currentUser.UserId),
                ActiveWorkspaceToken = await _userProvider.GetActiveWorkspaceToken()
            };
            return View(workspaceViewModel);
        }

        public IActionResult Create()
        {
            var workspaceViewModel = new WorkspaceViewModel();
            return View(workspaceViewModel);
        }

        [HttpPost]
        public async Task<IActionResult> Create(WorkspaceViewModel workspaceViewModel)
        {
            try
            {
                if (!ModelState.IsValid) return View(workspaceViewModel);

                var currentUser = await _userProvider.GetCurrentUser();
                var workspaceDto = new WorkspaceCreateDto()
                {
                    UserId = currentUser.UserId,
                    Color = workspaceViewModel.Color,
                    Name = workspaceViewModel.WorkspaceName,
                    Description = workspaceViewModel.Description,
                    WorkspaceType = WorkspaceType.Personal
                };
                
                await _workspaceService.Create(workspaceDto);
                
                _notifyService.Success("Workspace Created Successfully.");
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message,e);
                _notifyService.Error(e.Message);
            }
            
            return RedirectToAction(nameof(Index),"Home");
        }

        // Quick switch: changes the workspace for this browser only, nothing is saved to the database.
        public async Task<IActionResult> Switch(string workspaceToken, string redirectUrl = "/")
        {
            try
            {
                var workspace = await _userProvider.SetActiveWorkspace(workspaceToken);
                _notifyService.Success($"Switched to {workspace.WorkSpaceName}.");
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message, e);
                _notifyService.Error(e.Message);
            }

            return LocalRedirect(Url.IsLocalUrl(redirectUrl) ? redirectUrl : "/");
        }

        // Sets the user's default (home) workspace, used when a browser has no workspace selected.
        public async Task<IActionResult> ChangeDefault(string workspaceToken,string redirectUrl="/")
        {
            try
            {
                // Only allow changing the default to one of the current user's own workspaces.
                var workspace = await _userProvider.FindOwnWorkspace(workspaceToken)
                                ?? throw new WorkspaceNotFoundException();

                await _workspaceService.ChangeDefault(workspace.Token);
                await _userProvider.SetActiveWorkspace(workspace.Token);
            
                _notifyService.Success($"{workspace.WorkSpaceName} is now your default workspace.");
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message,e);
                _notifyService.Error(e.Message);
            }

            return LocalRedirect(Url.IsLocalUrl(redirectUrl) ? redirectUrl : "/");
        }
        
    }
}