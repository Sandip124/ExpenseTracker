using System.Linq;
using System.Threading.Tasks;
using ExpenseTracker.Contracts.Dto.Response;
using ExpenseTracker.Core.Entities.Common;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Web.Controllers.Api.ControllerBase;
using ExpenseTracker.WebApi.Response;
using ExpenseTracker.Web.Providers.Interface;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class TransactionCategoryApiController : ApiControllerBase
    {
        private readonly ITransactionCategoryRepository _transactionCategoryRepository;
        private readonly IUserProvider _userProvider;

        public TransactionCategoryApiController(ITransactionCategoryRepository transactionCategoryRepository,
            IUserProvider userProvider)
        {
            _transactionCategoryRepository = transactionCategoryRepository;
            _userProvider = userProvider;
        }

        [HttpGet]
        public async Task<IActionResult> GetCategoriesByType(string type, string? workspaceToken = null)
        {
            if (!TransactionType.IsValidType(type))
            {
                return BadRequest("Transaction type not valid");
            }

            var workspace = string.IsNullOrWhiteSpace(workspaceToken)
                ? await _userProvider.GetActiveWorkspace()
                : await _userProvider.FindOwnWorkspace(workspaceToken);
            if (workspace == null) return NotFound("Workspace not found");

            var transactionCategories = await _transactionCategoryRepository.GetByType(workspace.Id, type);

            var transactionCategoryResponse = new TransactionCategoryResponse()
            {
                Categories = transactionCategories.Select(a => new TransactionCategoryResponseDto()
                {
                    Id = a.Id,
                    CategoryName = a.CategoryName,
                    Type = a.Type,
                    Icon = a.Icon,
                    Color = a.Color
                }).ToList()
            };
            
            return Ok(transactionCategoryResponse);
        }
    }
}