using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ExpenseTracker.Contracts.Dto.Request;
using ExpenseTracker.Core.Dto;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Repositories.Interface;
using ExpenseTracker.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace ExpenseTracker.UnitTests.Service
{
    public class UserServiceAuthenticationTest
    {
        private readonly List<User> _users = new();
        private readonly Mock<IUserRepository> _repository = new();
        private readonly UserService _service;

        public UserServiceAuthenticationTest()
        {
            _repository.Setup(r => r.GetQueryable()).Returns(() => _users.AsQueryable());
            _repository.Setup(r => r.InsertAsync(It.IsAny<User>(), default))
                .Callback<User, System.Threading.CancellationToken>((u, _) => _users.Add(u))
                .Returns(Task.CompletedTask);

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppSettings:Secret"] = "unit-test-secret-that-is-long-enough-for-hmac-sha256"
                })
                .Build();

            _service = new UserService(configuration, _repository.Object);
        }

        private static AuthenticationRequestDto Request(string username, string password) =>
            new() { Username = username, Password = password };

        [Fact]
        public async Task Created_user_password_is_hashed_and_correct_password_logs_in()
        {
            await _service.CreateUser(new UserDto { UserName = "sam", Password = "Correct#Pass1", FirstName = "S", LastName = "C" });

            _users.Single().Password.Should().NotBe("Correct#Pass1");
            _service.Authenticate(Request("sam", "Correct#Pass1")).Username.Should().Be("sam");
        }

        [Fact]
        public async Task Wrong_password_is_rejected()
        {
            await _service.CreateUser(new UserDto { UserName = "sam", Password = "Correct#Pass1", FirstName = "S", LastName = "C" });

            var login = () => _service.Authenticate(Request("sam", "whatever"));

            login.Should().Throw<Exception>().WithMessage("Username or password does not match.");
        }

        [Fact]
        public void Unknown_user_gets_the_same_error_as_wrong_password()
        {
            var login = () => _service.Authenticate(Request("nobody", "whatever"));

            login.Should().Throw<Exception>().WithMessage("Username or password does not match.");
        }

        [Fact]
        public void Empty_password_is_rejected()
        {
            _users.Add(User.Create("sam", new PasswordHasher<User>().HashPassword(null!, "Correct#Pass1")));

            var login = () => _service.Authenticate(Request("sam", ""));

            login.Should().Throw<Exception>();
        }

        [Fact]
        public void Plain_text_stored_password_never_logs_in()
        {
            _users.Add(User.Create("old", "plain-text-pass"));

            var login = () => _service.Authenticate(Request("old", "plain-text-pass"));

            login.Should().Throw<Exception>().WithMessage("Username or password does not match.");
        }

        [Fact]
        public async Task Hash_plain_text_passwords_converts_only_plain_text_rows()
        {
            var legacy = User.Create("old", "plain-text-pass");
            var hashedValue = new PasswordHasher<User>().HashPassword(null!, "Already#Hashed1");
            var modern = User.Create("new", hashedValue);
            _users.AddRange(new[] { legacy, modern });

            var converted = await _service.HashPlainTextPasswords();

            converted.Should().Be(1);
            modern.Password.Should().Be(hashedValue);
            legacy.Password.Should().NotBe("plain-text-pass");
            _service.Authenticate(Request("old", "plain-text-pass")).Username.Should().Be("old");
            _service.Authenticate(Request("new", "Already#Hashed1")).Username.Should().Be("new");
        }

        [Fact]
        public async Task Hash_plain_text_passwords_is_safe_to_run_twice()
        {
            _users.Add(User.Create("old", "plain-text-pass"));

            (await _service.HashPlainTextPasswords()).Should().Be(1);
            (await _service.HashPlainTextPasswords()).Should().Be(0);
        }
    }
}
