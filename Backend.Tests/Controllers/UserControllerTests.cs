using Backend.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Tests.Controllers;

public class UserControllerTests
{
    [Fact]
    public void GetCurrentProfile_WithValidNameIdentifierAndEmail_ReturnsOk()
    {
        // Arrange
        var controller = new UserController();
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(controller, userId, email: "citizen@example.com");

        // Act
        var result = controller.GetCurrentProfile();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
        var userIdProp = ok.Value!.GetType().GetProperty("UserId")?.GetValue(ok.Value);
        var emailProp = ok.Value!.GetType().GetProperty("Email")?.GetValue(ok.Value);
        Assert.Equal(userId.ToString(), userIdProp);
        Assert.Equal("citizen@example.com", emailProp);
    }

    [Fact]
    public void GetCurrentProfile_WithCustomEmailClaim_FallsBackToEmailClaim()
    {
        // Arrange
        var controller = new UserController();
        var userId = Guid.NewGuid();
        ControllerTestHelper.AttachUser(controller, userId, customEmailClaim: "jwt@example.com");

        // Act
        var result = controller.GetCurrentProfile();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var emailProp = ok.Value!.GetType().GetProperty("Email")?.GetValue(ok.Value);
        Assert.Equal("jwt@example.com", emailProp);
    }

    [Fact]
    public void GetCurrentProfile_WithoutNameIdentifierClaim_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new UserController();
        ControllerTestHelper.AttachUser(controller, null);

        // Act
        var result = controller.GetCurrentProfile();

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result);
    }
}
