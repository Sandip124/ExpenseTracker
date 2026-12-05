using System.Threading.Tasks;
using ExpenseTracker.Contracts.Dto.Request;
using ExpenseTracker.Contracts.Dto.Response;
using ExpenseTracker.Core.Dto;

namespace ExpenseTracker.Core.Services.Interface
{
    public interface IUserService
    {
        AuthenticationResponseDto Authenticate(AuthenticationRequestDto authenticateRequestDto);

        Task CreateUser(UserDto userDto);
        Task SetPassword(string username, string newPassword);

        /// <summary>One-time upgrade: hashes any password still stored as plain text. Returns how many were converted.</summary>
        Task<int> HashPlainTextPasswords();
    }
}