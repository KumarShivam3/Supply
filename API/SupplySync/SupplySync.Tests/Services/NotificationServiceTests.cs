// ============================================================
//  FILE 16 — NotificationService
//  Method tested: MarkAsReadAsync()
// ============================================================

using System.Threading.Tasks;
using AutoMapper;
using Moq;
using NUnit.Framework;
using SupplySync.API.Interfaces;
using SupplySync.API.Models;
using SupplySync.API.Services;

namespace SupplySync.Tests.Services;

[TestFixture]
public class NotificationServiceTests
{
    private Mock<IGenericRepository<Notification>> _notificationRepoMock;
    private Mock<IMapper> _mapperMock;
    private NotificationService _service;

    [SetUp]
    public void SetUp()
    {
        _notificationRepoMock = new Mock<IGenericRepository<Notification>>();
        _mapperMock = new Mock<IMapper>();

        _service = new NotificationService(
            _notificationRepoMock.Object,
            _mapperMock.Object);
    }

    [Test]
    public async Task MarkAsReadAsync_WhenNotificationNotFound_ReturnsFailure()
    {
        // Arrange
        _notificationRepoMock.Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Notification?)null);

        // Act
        var (success, message) = await _service.MarkAsReadAsync(99, "user-1");

        // Assert
        Assert.That(success, Is.False);
        Assert.That(message, Is.EqualTo("Notification not found."));
    }

    [Test]
    public async Task MarkAsReadAsync_WhenWrongUser_ReturnsUnauthorized()
    {
        // Arrange
        var notification = new Notification
        {
            Id = 5,
            UserId = "user-2",   // different user
            IsRead = false
        };

        _notificationRepoMock.Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(notification);

        // Act
        var (success, message) = await _service.MarkAsReadAsync(5, "user-1");

        // Assert
        Assert.That(success, Is.False);
        Assert.That(message, Is.EqualTo("Unauthorized."));
    }

    [Test]
    public async Task MarkAsReadAsync_WhenValidUser_MarksAndSaves()
    {
        // Arrange
        var notification = new Notification
        {
            Id = 5,
            UserId = "user-1",
            IsRead = false
        };

        _notificationRepoMock.Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(notification);
        _notificationRepoMock.Setup(r => r.Update(It.IsAny<Notification>()));
        _notificationRepoMock.Setup(r => r.SaveAsync()).Returns(Task.CompletedTask);

        // Act
        var (success, message) = await _service.MarkAsReadAsync(5, "user-1");

        // Assert
        Assert.That(success, Is.True);
        Assert.That(message, Is.EqualTo("Notification marked as read."));
        Assert.That(notification.IsRead, Is.True);

        _notificationRepoMock.Verify(
            r => r.Update(It.Is<Notification>(n => n.IsRead)), Times.Once);
        _notificationRepoMock.Verify(r => r.SaveAsync(), Times.Once);
    }
}
