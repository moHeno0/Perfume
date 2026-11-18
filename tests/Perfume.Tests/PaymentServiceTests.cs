using Moq;
using Perfume.Application.Abstractions;
using Perfume.Application.Orders;
using Perfume.Application.Payments;
using Perfume.Domain.Entities;
using Perfume.Domain.Enums;
using Perfume.Domain.ValueObjects;
using Xunit;

namespace Perfume.Tests;

public class PaymentServiceTests
{
    private readonly Mock<IOrderRepository> _mockOrderRepo = new();
    private readonly Mock<IPaymentGateway> _mockGateway = new();
    private readonly Mock<IUnitOfWork> _mockUnitOfWork = new();
    private readonly PaymentService _sut;

    public PaymentServiceTests()
    {
        _sut = new PaymentService(_mockOrderRepo.Object, _mockGateway.Object, _mockUnitOfWork.Object);
    }

    [Fact]
    public async Task StartAsync_ShouldReturnDisabled_WhenGatewayIsDisabled()
    {
        _mockGateway.Setup(g => g.IsEnabled).Returns(false);

        var result = await _sut.StartAsync("ORD-1", Guid.NewGuid(), new StartPaymentContext("test@test.com", "http://return", null));

        Assert.Equal(StartPaymentOutcome.Disabled, result.Outcome);
    }

    [Fact]
    public async Task ApplyCallbackAsync_ShouldReturnApplied_WhenPaymentSucceeds()
    {
        // Arrange
        var order = Order.Place(
            Guid.NewGuid(),
            new ShippingAddress("Test User", "01012345678", "Cairo", "Cairo", "Street 1"),
            PaymentMethod.Online,
            new List<OrderLine> { new OrderLine(Guid.NewGuid(), "Perfume A (ar)", "Perfume A (en)", "Brand A (ar)", "Brand A (en)", 100, 100m, 1) },
            10m,
            "EGP"
        );

        _mockOrderRepo.Setup(r => r.GetByPaymentProviderOrderIdAsync("123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var callback = new PaymentCallbackResult("123", "ORD-1", "TRANS-1", 11000, "EGP", true, false, false, false);

        // Act
        var result = await _sut.ApplyCallbackAsync(callback);

        // Assert
        Assert.Equal(PaymentOutcome.Applied, result.Outcome);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
