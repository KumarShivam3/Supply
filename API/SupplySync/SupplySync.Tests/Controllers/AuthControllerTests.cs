// ============================================================
//  FILE 2 — AuthController
//  Method tested: Login(), Register(), VendorRegister()
//  Pattern: IAuthService mocked — clean and simple
// ============================================================

using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SupplySync.API.Controllers;
using SupplySync.API.DTOs.Auth;
using SupplySync.API.Interfaces;

namespace SupplySync.Tests.Controllers;

[TestFixture]
public class AuthControllerTests
{
    private Mock<IAuthService> _authServiceMock;
    private AuthController _controller;

    [SetUp]
    public void SetUp()
    {
        _authServiceMock = new Mock<IAuthService>();
        _controller = new AuthController(_authServiceMock.Object);
    }

    // ── Login Tests ───────────────────────────────────────────

    [Test]
    public async Task Login_WithValidCredentials_ReturnsOkWithToken()
    {
        // Arrange
        var dto = new LoginDto { Email = "alice@test.com", Password = "Pass@123" };

        var responseDto = new AuthResponseDto
        {
            Token = "fake-jwt-token",
            UserId = "user-1",
            FullName = "Alice",
            Email = "alice@test.com",
            Role = "ProcurementOfficer"
        };

        _authServiceMock
            .Setup(s => s.LoginAsync(dto))
            .ReturnsAsync((true, "Login successful.", responseDto));

        // Act
        var result = await _controller.Login(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var ok = (OkObjectResult)result;
        Assert.That(ok.Value, Is.InstanceOf<AuthResponseDto>());
        var response = (AuthResponseDto)ok.Value!;
        Assert.That(response.Token, Is.Not.Null.And.Not.Empty);
        Assert.That(response.Email, Is.EqualTo("alice@test.com"));
        Assert.That(response.Role, Is.EqualTo("ProcurementOfficer"));
    }

    [Test]
    public async Task Login_WithInactiveUser_ReturnsUnauthorized()
    {
        // Arrange
        var dto = new LoginDto { Email = "inactive@test.com", Password = "Pass@123" };

        _authServiceMock
            .Setup(s => s.LoginAsync(dto))
            .ReturnsAsync((false, "Invalid credentials or account inactive.", null));

        // Act
        var result = await _controller.Login(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<UnauthorizedObjectResult>());
    }

    [Test]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        // Arrange
        var dto = new LoginDto { Email = "alice@test.com", Password = "WrongPass" };

        _authServiceMock
            .Setup(s => s.LoginAsync(dto))
            .ReturnsAsync((false, "Invalid credentials.", null));

        // Act
        var result = await _controller.Login(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<UnauthorizedObjectResult>());
    }

    // ── Register Tests ────────────────────────────────────────

    [Test]
    public async Task Register_WithValidData_ReturnsOk()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "John Admin",
            Email = "john@test.com",
            Password = "Pass@123",
            Role = "ProcurementOfficer"
        };

        _authServiceMock
            .Setup(s => s.RegisterAsync(dto))
            .ReturnsAsync((true, "User created successfully", null));

        // Act
        var result = await _controller.Register(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Register_WithInvalidData_ReturnsBadRequest()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Bad User",
            Email = "bad@test.com",
            Password = "weak",
            Role = "ProcurementOfficer"
        };

        _authServiceMock
            .Setup(s => s.RegisterAsync(dto))
            .ReturnsAsync((false, "Registration failed.", new { code = "PasswordTooShort" }));

        // Act
        var result = await _controller.Register(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    // ── VendorRegister Tests ──────────────────────────────────

    [Test]
    public async Task VendorRegister_WithValidData_ReturnsOk()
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

        _authServiceMock
            .Setup(s => s.VendorRegisterAsync(dto))
            .ReturnsAsync((true, "Vendor registered successfully. Awaiting approval.", null));

        // Act
        var result = await _controller.VendorRegister(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task VendorRegister_WithInvalidData_ReturnsBadRequest()
    {
        // Arrange
        var dto = new VendorRegisterDto
        {
            FullName = "Bad Vendor",
            Email = "bad@test.com",
            Password = "weak"
        };

        _authServiceMock
            .Setup(s => s.VendorRegisterAsync(dto))
            .ReturnsAsync((false, "Registration failed.", new { code = "PasswordTooShort" }));

        // Act
        var result = await _controller.VendorRegister(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }
}
