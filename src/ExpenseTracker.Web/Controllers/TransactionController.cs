using System;
using System.Linq;
using System.Threading.Tasks;
using AspNetCoreHero.ToastNotification.Abstractions;
using ExpenseTracker.Core.Dto.Transaction;
using ExpenseTracker.Core.Exceptions;
using ExpenseTracker.Core.Logging;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Core.Services.Interface;
using ExpenseTracker.Infrastructure.Extensions;
using ExpenseTracker.Web.Providers.Interface;
using ExpenseTracker.Web.ViewModels;
using ExpenseTracker.Web.ViewModels.Transaction;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Web.Controllers
{
    [Authorize]
    public class TransactionController : Controller
    {
        private readonly ITransactionService _transactionService;
        private readonly ITransactionCategoryRepository _transactionCategoryRepository;
        private readonly ITransactionRepository _transactionRepository;
        private readonly IApplicationLogger<TransactionController> _logger;
        private readonly IUserProvider _userProvider;
        private readonly INotyfService _notifyService;

        public TransactionController(ITransactionService transactionService,
            ITransactionCategoryRepository transactionCategoryRepository,
            ITransactionRepository transactionRepository,
            IApplicationLogger<TransactionController> logger, IUserProvider userProvider, INotyfService notifyService)
        {
            _transactionService = transactionService;
            _transactionCategoryRepository = transactionCategoryRepository;
            _transactionRepository = transactionRepository;
            _logger = logger;
            _userProvider = userProvider;
            _notifyService = notifyService;
        }

        public async Task<IActionResult> Index(TransactionIndexViewModel transactionIndexViewModel)
        {
            var activeWorkspaceToken = await _userProvider.GetActiveWorkspaceToken();
            var transactions = _transactionRepository
                .GetPredicatedQueryable(a => a.Workspace.Token == activeWorkspaceToken)
                .Include(a => a.TransactionCategory)
                .OrderByDescending(x => x.TransactionDate)
                .ToList();
            transactionIndexViewModel.Transactions = transactions;
            return View(transactionIndexViewModel);
        }

        public async Task<IActionResult> Create()
        {
            var user = await _userProvider.GetCurrentUser();
            var activeWorkspace = await _userProvider.GetActiveWorkspace();
            var transactionViewModel = new TransactionViewModel
            {
                TransactionCategories = await _transactionCategoryRepository.GetByWorkspace(activeWorkspace.Id),
                Workspaces = user.Workspaces.OrderBy(a => a.WorkSpaceName).ToList(),
                // Preselect the workspace you're in; can be changed per entry.
                WorkspaceToken = await _userProvider.GetActiveWorkspaceToken()
            };
            return View(transactionViewModel);
        }

        [HttpPost]
        public async Task<IActionResult> Create(TransactionViewModel transactionViewModel)
        {
            try
            {
                // if (!ModelState.IsValid)
                // {
                //     _notifyService.Error(this.SerializedValidationErrors(ModelState).Values.ToString());
                // }

                //TODO : need to use another vm

                // Save to the workspace picked on the form, without switching the active one.
                var activeWorkspace = await _userProvider.GetActiveWorkspace();
                var targetWorkspace = string.IsNullOrWhiteSpace(transactionViewModel.WorkspaceToken)
                    ? activeWorkspace
                    : await _userProvider.FindOwnWorkspace(transactionViewModel.WorkspaceToken)
                      ?? throw new WorkspaceNotFoundException();

                var category = await _transactionCategoryRepository.FindAsync(transactionViewModel.TransactionCategoryId);
                if (category == null || category.WorkspaceId != targetWorkspace.Id)
                    throw new TransactionCategoryNotFoundException();

                await _transactionService.Create(new TransactionCreateDto()
                {
                    UserId = _userProvider.GetCurrentUserId(),
                    Workspace = targetWorkspace,
                    TransactionDate = transactionViewModel.TransactionEntryDate,
                    Amount = transactionViewModel.Amount,
                    TransactionCategoryId = transactionViewModel.TransactionCategoryId,
                    Type = transactionViewModel.Type,
                    Description = transactionViewModel.Description
                });

                _notifyService.Success(targetWorkspace.Token == activeWorkspace.Token
                    ? "Transaction Created Successfully"
                    : $"Transaction saved to {targetWorkspace.WorkSpaceName}");
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message, e);
                _notifyService.Error(e.Message);
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var transaction = await _transactionRepository.FindForUserAsync(id, _userProvider.GetCurrentUserId())
                                  ?? throw new TransactionNotFoundException();

                var transactionViewModel = new TransactionViewModel()
                {
                    Id = transaction.Id,
                    Type = transaction.Type,
                    TransactionCategoryId = transaction.TransactionCategoryId,
                    TransactionCategory = transaction.TransactionCategory,
                    TransactionEntryDate = transaction.TransactionDate,
                    Amount = transaction.Amount
                };

                return View(transactionViewModel);
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message, e);
                _notifyService.Error(e.Message);
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Edit(TransactionViewModel transactionViewModel)
        {
            try
            {
                // Only the owner may edit; throws "not found" for anyone else's transaction.
                var transaction = await _transactionRepository.FindForUserAsync(transactionViewModel.Id, _userProvider.GetCurrentUserId())
                                  ?? throw new TransactionNotFoundException();

                // The edit form only posts the amount (other fields are read-only), so full-model
                // validation can't pass; the amount itself is validated by Transaction.UpdateAmount.
                await _transactionService.Update(new TransactionUpdateDto()
                {
                    Id = transaction.Id,
                    Amount = transactionViewModel.Amount,
                    TransactionDate = transaction.TransactionDate // keep the existing date
                });

                _notifyService.Success("Transaction Updated Successfully");
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message, e);
                _notifyService.Error(e.Message);
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var transaction = await _transactionRepository.FindForUserAsync(id, _userProvider.GetCurrentUserId())
                                  ?? throw new TransactionNotFoundException();

                await _transactionService.Delete(transaction.Id);

                _notifyService.Success("Transaction Deleted Successfully");
            }
            catch (Exception e)
            {
                _logger.LogError(e.Message, e);
                _notifyService.Error(e.Message);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}