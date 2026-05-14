// ============================================================
//  AuthServiceTests
//  Method tested: LoginAsync(), RegisterAsync(),
//                 VendorRegisterAsync()
// ============================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;
using SupplySync.API.Data;
using SupplySync.API.DTOs.Auth;
using SupplySync.API.Helpers;
using SupplySync.API.Models;
using SupplySync.API.Services;

namespace SupplySync.Tests.Services;

[TestFixture]
public class AuthServiceTests
{
    private Mock<UserManager<ApplicationUser>> _userManagerMock;
    private Mock<SignInManager<ApplicationUser>> _signInManagerMock;
    private JwtHelper _jwtHelper;
    private AppDbContext _context;
    private AuthService _service;

    [SetUp]
    public void SetUp()
    {
        // InMemory DB
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new AppDbContext(options);

        // Mocked UserManager
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null, null, null, null, null, null, null, null);

        // Mocked SignInManager
        var contextAccessor = new Mock<IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        _signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
            _userManagerMock.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            null, null, null, null);

        // Real JwtHelper with fake config
        var inMemoryConfig = new Dictionary<string, string?>
        {
            { "Jwt:Key",      "supersecrettestkey1234567890abcd" },
            { "Jwt:Issuer",   "TestIssuer"                       },
            { "Jwt:Audience", "TestAudience"                     }
        };

        IConfiguration config = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemoryConfig)
            .Build();

        _jwtHelper = new JwtHelper(config);

        _service = new AuthService(
            _userManagerMock.Object,
            _signInManagerMock.Object,
            _jwtHelper,
            _context);
    }

    [TearDown]
    public void TearDown() => _context.Dispose();

    // ── LoginAsync Tests ──────────────────────────────────────

    [Test]
    public async Task LoginAsync_WithValidCredentials_ReturnsSuccessWithToken()
    {
        // Arrange
        var dto = new LoginDto { Email = "alice@test.com", Password = "Pass@123" };
        var user = new ApplicationUser
        {
            Id = "user-1",
            FullName = "Alice",
            Email = "alice@test.com",
            IsActive = true
        };

        _userManagerMock.Setup(u => u.FindByEmailAsync(dto.Email))
            .ReturnsAsync(user);

        _signInManagerMock
            .Setup(s => s.CheckPasswordSignInAsync(user, dto.Password, false))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);

        _userManagerMock.Setup(u => u.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "ProcurementOfficer" });

        // Act
        var (success, message, data) = await _service.LoginAsync(dto);

        // Assert
        Assert.That(success, Is.True);
        Assert.That(data, Is.Not.Null);
        Assert.That(data!.Token, Is.Not.Null.And.Not.Empty);
        Assert.That(data.Email, Is.EqualTo("alice@test.com"));
        Assert.That(data.Role, Is.EqualTo("ProcurementOfficer"));
    }

    [Test]
    public async Task LoginAsync_WithInactiveUser_ReturnsFailure()
    {
        // Arrange
        var dto = new LoginDto { Email = "inactive@test.com", Password = "Pass@123" };
        var user = new ApplicationUser { IsActive = false };

        _userManagerMock.Setup(u => u.FindByEmailAsync(dto.Email))
            .ReturnsAsync(user);

        // Act
        var (success, message, data) = await _service.LoginAsync(dto);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(message, Is.EqualTo("Invalid credentials or account inactive."));
        Assert.That(data, Is.Null);
    }

    [Test]
    public async Task LoginAsync_WhenUserNotFound_ReturnsFailure()
    {
        // Arrange
        var dto = new LoginDto { Email = "nobody@test.com", Password = "Pass@123" };

        _userManagerMock.Setup(u => u.FindByEmailAsync(dto.Email))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var (success, message, data) = await _service.LoginAsync(dto);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(data, Is.Null);
    }

    [Test]
    public async Task LoginAsync_WithWrongPassword_ReturnsFailure()
    {
        // Arrange
        var dto = new LoginDto { Email = "alice@test.com", Password = "WrongPass" };
        var user = new ApplicationUser { IsActive = true, Email = dto.Email };

        _userManagerMock.Setup(u => u.FindByEmailAsync(dto.Email))
            .ReturnsAsync(user);

        _signInManagerMock
            .Setup(s => s.CheckPasswordSignInAsync(user, dto.Password, false))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);

        // Act
        var (success, message, data) = await _service.LoginAsync(dto);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(message, Is.EqualTo("Invalid credentials."));
        Assert.That(data, Is.Null);
    }

    // ── RegisterAsync Tests ───────────────────────────────────

    [Test]
    public async Task RegisterAsync_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "John Officer",
            Email = "john@test.com",
            Password = "Pass@123",
            Role = "ProcurementOfficer"
        };

        _userManagerMock
            .Setup(u => u.CreateAsync(It.IsAny<ApplicationUser>(), dto.Password))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock
            .Setup(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), dto.Role))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var (success, message, errors) = await _service.RegisterAsync(dto);

        // Assert
        Assert.That(success, Is.True);
        Assert.That(message, Is.EqualTo("User created successfully"));
        Assert.That(errors, Is.Null);
    }

    [Test]
    public async Task RegisterAsync_WhenCreateFails_ReturnsFailure()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Bad User",
            Email = "bad@test.com",
            Password = "weak",
            Role = "ProcurementOfficer"
        };

        var identityErrors = new[]
        {
            new IdentityError { Code = "PasswordTooShort", Description = "Password too short." }
        };

        _userManagerMock
            .Setup(u => u.CreateAsync(It.IsAny<ApplicationUser>(), dto.Password))
            .ReturnsAsync(IdentityResult.Failed(identityErrors));

        // Act
        var (success, message, errors) = await _service.RegisterAsync(dto);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(errors, Is.Not.Null);
    }

    // ── VendorRegisterAsync Tests ─────────────────────────────

    [Test]
    public async Task VendorRegisterAsync_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var dto = new VendorRegisterDto
        {
            FullName = "Vendor User",
            Email = "vendor@test.com",
            Password = "Pass@123",
            CompanyName = "Acme Corp",
            ContactPhone = "1234567890",
            Address = "123 Street",
            TaxNumber = "TAX001",
            LicenseNumber = "LIC001",
            DocumentPath = "/docs/doc.pdf"
        };

        _userManagerMock
            .Setup(u => u.CreateAsync(It.IsAny<ApplicationUser>(), dto.Password))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock
            .Setup(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), "Vendor"))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock
            .Setup(u => u.GetUsersInRoleAsync("ProcurementOfficer"))
            .ReturnsAsync(new List<ApplicationUser>());

        // Act
        var (success, message, errors) = await _service.VendorRegisterAsync(dto);

        // Assert
        Assert.That(success, Is.True);
        Assert.That(message, Is.EqualTo("Vendor registered successfully. Awaiting approval."));
        Assert.That(errors, Is.Null);
    }

    [Test]
    public async Task VendorRegisterAsync_WhenCreateFails_ReturnsFailure()
    {
        // Arrange
        var dto = new VendorRegisterDto
        {
            FullName = "Bad Vendor",
            Email = "bad@test.com",
            Password = "weak"
        };

        var identityErrors = new[]
        {
            new IdentityError { Code = "PasswordTooShort", Description = "Password too short." }
        };

        _userManagerMock
            .Setup(u => u.CreateAsync(It.IsAny<ApplicationUser>(), dto.Password))
            .ReturnsAsync(IdentityResult.Failed(identityErrors));

        // Act
        var (success, message, errors) = await _service.VendorRegisterAsync(dto);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(errors, Is.Not.Null);
    }
}
