// ============================================================
//  FILE 1 — AdminController
//  Method tested: GetAllUsers(), ToggleActive(),
//                 ResetPassword(), ChangeRole()
//  Pattern: IAdminService mocked — no InMemory DB needed
// ============================================================

using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SupplySync.API.Controllers;
using SupplySync.API.Interfaces;

namespace SupplySync.Tests.Controllers;

[TestFixture]
public class AdminControllerTests
{
    private Mock<IAdminService> _adminServiceMock;
    private AdminController _controller;

    [SetUp]
    public void SetUp()
    {
        _adminServiceMock = new Mock<IAdminService>();
        _controller = new AdminController(_adminServiceMock.Object);
    }

    // ── GetAllUsers Tests ─────────────────────────────────────

    [Test]
    public async Task GetAllUsers_ReturnsOkWithUserList()
    {
        // Arrange
        var users = new List<object>
        {
            new { Id = "user-1", FullName = "Alice Admin", Email = "alice@test.com", IsActive = true },
            new { Id = "user-2", FullName = "Bob Officer", Email = "bob@test.com",   IsActive = true }
        };

        _adminServiceMock
            .Setup(s => s.GetAllUsersAsync())
            .ReturnsAsync(users);

        // Act
        var result = await _controller.GetAllUsers();

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var ok = (OkObjectResult)result;
        Assert.That(ok.Value, Is.InstanceOf<List<object>>());
        var list = (List<object>)ok.Value!;
        Assert.That(list.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task GetAllUsers_WhenNoUsers_ReturnsEmptyList()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.GetAllUsersAsync())
            .ReturnsAsync(new List<object>());

        // Act
        var result = await _controller.GetAllUsers();

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var ok = (OkObjectResult)result;
        var list = (List<object>)ok.Value!;
        Assert.That(list, Is.Empty);
    }

    // ── ToggleActive Tests ────────────────────────────────────

    [Test]
    public async Task ToggleActive_WhenUserExists_ReturnsOkWithStatus()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ToggleActiveAsync("user-1"))
            .ReturnsAsync((true, "User activated successfully.", true));

        // Act
        var result = await _controller.ToggleActive("user-1");

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task ToggleActive_WhenUserNotFound_ReturnsNotFound()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ToggleActiveAsync("unknown-id"))
            .ReturnsAsync((false, "User not found.", false));

        // Act
        var result = await _controller.ToggleActive("unknown-id");

        // Assert
        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    // ── ResetPassword Tests ───────────────────────────────────

    [Test]
    public async Task ResetPassword_WhenUserExists_ReturnsOk()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ResetPasswordAsync("user-1", "NewPass@123"))
            .ReturnsAsync((true, true, "Password reset successfully.", null));

        // Act
        var result = await _controller.ResetPassword("user-1", "NewPass@123");

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task ResetPassword_WhenUserNotFound_ReturnsNotFound()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ResetPasswordAsync("unknown-id", "NewPass@123"))
            .ReturnsAsync((false, false, "User not found.", null));

        // Act
        var result = await _controller.ResetPassword("unknown-id", "NewPass@123");

        // Assert
        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task ResetPassword_WhenPasswordInvalid_ReturnsBadRequest()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ResetPasswordAsync("user-1", "weak"))
            .ReturnsAsync((true, false, "Password reset failed.",
                new { code = "PasswordTooShort" }));

        // Act
        var result = await _controller.ResetPassword("user-1", "weak");

        // Assert
        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    // ── ChangeRole Tests ──────────────────────────────────────

    [Test]
    public async Task ChangeRole_WhenUserExists_ReturnsOk()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ChangeRoleAsync("user-1", "FinanceOfficer"))
            .ReturnsAsync((true, "Role changed to FinanceOfficer successfully."));

        // Act
        var result = await _controller.ChangeRole("user-1", "FinanceOfficer");

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task ChangeRole_WhenUserNotFound_ReturnsNotFound()
    {
        // Arrange
        _adminServiceMock
            .Setup(s => s.ChangeRoleAsync("unknown-id", "FinanceOfficer"))
            .ReturnsAsync((false, "User not found."));

        // Act
        var result = await _controller.ChangeRole("unknown-id", "FinanceOfficer");

        // Assert
        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }
}
