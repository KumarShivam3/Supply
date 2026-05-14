// ============================================================
//  AdminServiceTests
//  Method tested: GetAllUsersAsync(), ToggleActiveAsync(),
//                 ResetPasswordAsync(), ChangeRoleAsync()
// ============================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SupplySync.API.Data;
using SupplySync.API.Models;
using SupplySync.API.Services;

namespace SupplySync.Tests.Services;

[TestFixture]
public class AdminServiceTests
{
    private AppDbContext _context;
    private UserManager<ApplicationUser> _userManager;
    private AdminService _service;

    [SetUp]
    public void SetUp()
    {
        // InMemory DB — needed because UserManager.Users requires IAsyncEnumerable
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        var userStore = new UserStore<ApplicationUser>(_context);
        var hasher = new PasswordHasher<ApplicationUser>();
        var validators = new List<IUserValidator<ApplicationUser>>
                           { new UserValidator<ApplicationUser>() };
        var pwValidators = new List<IPasswordValidator<ApplicationUser>>
                           { new PasswordValidator<ApplicationUser>() };

        _userManager = new UserManager<ApplicationUser>(
            userStore,
            null,
            hasher,
            validators,
            pwValidators,
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null,
            null
        );

        _service = new AdminService(_userManager);
    }

    [TearDown]
    public void TearDown()
    {
        _userManager.Dispose();
        _context.Dispose();
    }

    // ── GetAllUsersAsync Tests ────────────────────────────────

    [Test]
    public async Task GetAllUsersAsync_ReturnsAllUsers()
    {
        // Arrange
        await _userManager.CreateAsync(new ApplicationUser
        {
            Id = "user-1",
            FullName = "Alice Admin",
            Email = "alice@test.com",
            UserName = "alice@test.com",
            IsActive = true
        }, "Pass@1234");

        await _userManager.CreateAsync(new ApplicationUser
        {
            Id = "user-2",
            FullName = "Bob Officer",
            Email = "bob@test.com",
            UserName = "bob@test.com",
            IsActive = true
        }, "Pass@1234");

        // Act
        var result = await _service.GetAllUsersAsync();

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task GetAllUsersAsync_WhenNoUsers_ReturnsEmptyList()
    {
        // Act
        var result = await _service.GetAllUsersAsync();

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    // ── ToggleActiveAsync Tests ───────────────────────────────

    [Test]
    public async Task ToggleActiveAsync_WhenUserExists_TogglesStatus()
    {
        // Arrange
        await _userManager.CreateAsync(new ApplicationUser
        {
            Id = "user-1",
            FullName = "Alice",
            Email = "alice@test.com",
            UserName = "alice@test.com",
            IsActive = true
        }, "Pass@1234");

        // Act
        var (found, message, isActive) = await _service.ToggleActiveAsync("user-1");

        // Assert
        Assert.That(found, Is.True);
        Assert.That(isActive, Is.False); // was true, toggled to false
        Assert.That(message, Does.Contain("deactivated"));
    }

    [Test]
    public async Task ToggleActiveAsync_WhenUserNotFound_ReturnsNotFound()
    {
        // Act
        var (found, message, isActive) = await _service.ToggleActiveAsync("unknown-id");

        // Assert
        Assert.That(found, Is.False);
        Assert.That(message, Is.EqualTo("User not found."));
    }

    // ── ResetPasswordAsync Tests ──────────────────────────────

    //[Test]
    //public async Task ResetPasswordAsync_WhenUserExists_ResetsSuccessfully()
    //{
    //    // Arrange
    //    await _userManager.CreateAsync(new ApplicationUser
    //    {
    //        Id = "user-1",
    //        FullName = "Alice",
    //        Email = "alice@test.com",
    //        UserName = "alice@test.com",
    //        IsActive = true
    //    }, "Pass@1234");

    //    // Act
    //    var (found, success, message, errors) =
    //        await _service.ResetPasswordAsync("user-1", "NewPass@9999");

    //    // Assert
    //    Assert.That(found, Is.True);
    //    Assert.That(success, Is.True);
    //    Assert.That(message, Is.EqualTo("Password reset successfully."));
    //    Assert.That(errors, Is.Null);
    //}

    [Test]
    public async Task ResetPasswordAsync_WhenUserNotFound_ReturnsNotFound()
    {
        // Act
        var (found, success, message, errors) =
            await _service.ResetPasswordAsync("unknown-id", "NewPass@9999");

        // Assert
        Assert.That(found, Is.False);
        Assert.That(success, Is.False);
        Assert.That(message, Is.EqualTo("User not found."));
    }

    // ── ChangeRoleAsync Tests ─────────────────────────────────

    //[Test]
    //public async Task ChangeRoleAsync_WhenUserExists_ChangesRole()
    //{
    //    // Arrange
    //    await _userManager.CreateAsync(new ApplicationUser
    //    {
    //        Id = "user-1",
    //        FullName = "Alice",
    //        Email = "alice@test.com",
    //        UserName = "alice@test.com",
    //        IsActive = true
    //    }, "Pass@1234");

    //    // Act
    //    var (found, message) =
    //        await _service.ChangeRoleAsync("user-1", "FinanceOfficer");

    //    // Assert
    //    Assert.That(found, Is.True);
    //    Assert.That(message, Does.Contain("FinanceOfficer"));
    //}

    [Test]
    public async Task ChangeRoleAsync_WhenUserNotFound_ReturnsNotFound()
    {
        // Act
        var (found, message) =
            await _service.ChangeRoleAsync("unknown-id", "FinanceOfficer");

        // Assert
        Assert.That(found, Is.False);
        Assert.That(message, Is.EqualTo("User not found."));
    }
}
