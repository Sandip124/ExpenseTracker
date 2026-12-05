using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using ExpenseTracker.Common.Helpers;
using ExpenseTracker.Contracts.Dto.Request;
using ExpenseTracker.Contracts.Dto.Response;
using ExpenseTracker.Core.Dto;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Core.Services.Interface;
using ExpenseTracker.Infrastructure.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ExpenseTracker.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;

        public UserService(IConfiguration configuration,IUserRepository userRepository)
        {
            _configuration = configuration;
            _userRepository = userRepository;
        }

        private const string InvalidCredentials = "Username or password does not match.";

        // Hash compared against when the username doesn't exist, so a wrong username
        // takes as long as a wrong password (no user enumeration by timing).
        private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

        private readonly PasswordHasher<User> _passwordHasher = new();

        public AuthenticationResponseDto Authenticate(AuthenticationRequestDto model)
        {
            if (string.IsNullOrEmpty(model.Username) || string.IsNullOrEmpty(model.Password))
                throw new Exception(InvalidCredentials);

            var user = _userRepository.GetQueryable().SingleOrDefault(x => x.Username == model.Username);

            if (user == null)
            {
                _passwordHasher.VerifyHashedPassword(null!, DummyHash, model.Password);
                throw new Exception(InvalidCredentials);
            }

            if (!VerifyPassword(user, model.Password)) throw new Exception(InvalidCredentials);

            var token = GenerateJwtToken(user);

            return new AuthenticationResponseDto(user.UserId,user.Username, token)
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                RememberMe = model.RememberMe,
                ReturnUrl = model.ReturnUrl
            };
        }

        public async Task CreateUser(UserDto userDto)
        {
            using var tx = TransactionScopeHelper.GetInstance();
            if (string.IsNullOrWhiteSpace(userDto.Password)) throw new Exception("Password is required.");
            var user = User.Create(userDto.UserName, _passwordHasher.HashPassword(null!, userDto.Password));
            user.FirstName = userDto.FirstName;
            user.LastName = userDto.LastName;
            
            await _userRepository.InsertAsync(user);
            await _userRepository.CommitAsync();
            tx.Complete();
        }

        public async Task SetPassword(string username, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword)) throw new Exception("Password is required.");
            var user = _userRepository.GetQueryable().SingleOrDefault(x => x.Username == username)
                       ?? throw new Exception($"User '{username}' not found.");

            user.SetPassword(_passwordHasher.HashPassword(user, newPassword));
            await _userRepository.UpdateAsync(user);
            await _userRepository.CommitAsync();
        }

        public async Task<int> HashPlainTextPasswords()
        {
            using var tx = TransactionScopeHelper.GetInstance();

            var plainTextUsers = _userRepository.GetQueryable().ToList()
                .Where(a => !string.IsNullOrEmpty(a.Password) && !IsHashed(a.Password))
                .ToList();

            foreach (var user in plainTextUsers)
            {
                user.SetPassword(_passwordHasher.HashPassword(user, user.Password));
                await _userRepository.UpdateAsync(user);
            }

            if (plainTextUsers.Count > 0) await _userRepository.CommitAsync();
            tx.Complete();
            return plainTextUsers.Count;
        }

        private bool VerifyPassword(User user, string providedPassword)
        {
            if (string.IsNullOrEmpty(user.Password)) return false;

            // Plain-text passwords are never accepted; run the `hash-passwords` command to convert old rows.
            if (!IsHashed(user.Password)) return false;

            var result = _passwordHasher.VerifyHashedPassword(user, user.Password, providedPassword);
            if (result == PasswordVerificationResult.SuccessRehashNeeded) Rehash(user, providedPassword);
            return result != PasswordVerificationResult.Failed;
        }

        private void Rehash(User user, string password)
        {
            user.SetPassword(_passwordHasher.HashPassword(user, password));
            _userRepository.UpdateAsync(user).GetAwaiter().GetResult();
            _userRepository.CommitAsync().GetAwaiter().GetResult();
        }

        // ASP.NET Identity hashes are base64 with a format marker byte (0x00 = v2, 0x01 = v3).
        private static bool IsHashed(string stored)
        {
            var buffer = new byte[stored.Length];
            return Convert.TryFromBase64String(stored, buffer, out var length)
                   && length > 0 && (buffer[0] == 0x00 || buffer[0] == 0x01) && length >= 49;
        }

        private string GenerateJwtToken(User user)
        {
            var claims = new Claim[] {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(JwtRegisteredClaimNames.Nbf, new DateTimeOffset(DateTime.Now).ToUnixTimeSeconds().ToString()),
                new(JwtRegisteredClaimNames.Exp, new DateTimeOffset(DateTime.Now.AddDays(1)).ToUnixTimeSeconds().ToString()),
            };
            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration.GetSecret()));
            var signingCredential = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);
            var jwtHeader = new JwtHeader(signingCredential);
            var jwtPayload = new JwtPayload(claims);
            var token = new JwtSecurityToken(jwtHeader, jwtPayload);
            
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}