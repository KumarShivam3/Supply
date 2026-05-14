// ============================================================
//  FILE 3 — ComplianceController
//  Method tested: PerformCheck()
// ============================================================

using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SupplySync.API.Controllers;
using SupplySync.API.DTOs.Compliance;
using SupplySync.API.Interfaces;

namespace SupplySync.Tests.Controllers;

[TestFixture]
public class ComplianceControllerTests
{
    private Mock<IComplianceService> _serviceMock;
    private ComplianceController _controller;

    [SetUp]
    public void SetUp()
    {
        _serviceMock = new Mock<IComplianceService>();
        _controller = new ComplianceController(_serviceMock.Object);

        // Inject a fake authenticated user into HttpContext
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, "user-co-1") };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    [Test]
    public async Task PerformCheck_WhenSuccess_ReturnsOk()
    {
        // Arrange
        var dto = new CreateComplianceCheckDto
        {
            EntityType = "Vendor",
            EntityId = 5,
            Status = "Pass",
            Remarks = "All documents verified."
        };

        var resultDto = new ComplianceCheckDto
        {
            Id = 1,
            EntityType = "Vendor",
            EntityId = 5,
            Status = "Pass",
            Remarks = "All documents verified."
        };

        _serviceMock
            .Setup(s => s.PerformCheckAsync(dto, "user-co-1"))
            .ReturnsAsync((true, "Compliance check recorded.", resultDto));

        // Act
        var result = await _controller.PerformCheck(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var ok = (OkObjectResult)result;
        Assert.That(ok.Value, Is.Not.Null);
    }

    [Test]
    public async Task PerformCheck_WhenInvalidStatus_ReturnsBadRequest()
    {
        // Arrange
        var dto = new CreateComplianceCheckDto
        {
            EntityType = "Vendor",
            EntityId = 5,
            Status = "Unknown"
        };

        _serviceMock
            .Setup(s => s.PerformCheckAsync(dto, "user-co-1"))
            .ReturnsAsync((false, "Invalid status. Use Pass or Fail.", null));

        // Act
        var result = await _controller.PerformCheck(dto);

        // Assert
        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }
}
