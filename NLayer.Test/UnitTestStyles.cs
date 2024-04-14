using FluentAssertions;
using Moq;
using UnitTestStyles.API.Models;

namespace NLayer.Test
{
    public class OutputStyle
    {
        [Theory]
        [InlineData(0.1)]
        public void CalculateDiscount_ValidDiscountRate_CorrectReturn(decimal discountRate)
        {
            //Arrange
            var sut = new Product()
            {
                Id = 1,
                Name = "Pen 1",
                Price = 100
            };

            //Act
            var result = sut.CalculateDiscount(discountRate);

            //Assert
            result.Should().Be(10);
        }


        [Theory]
        [InlineData(2)]
        public void CalculateDiscount_InvalidDiscountRate_ThrowException(decimal discountRate)
        {
            //Arrange
            var sut = new Product()
            {
                Id = 1,
                Name = "Pen 1",
                Price = 100
            };

            //Act
            Action result = () => sut.CalculateDiscount(discountRate);

            //Assert

            Assert.Throws<ArgumentOutOfRangeException>(result);

            result.Should().Throw<ArgumentOutOfRangeException>();
        }
    }

    public class StateStyle
    {
        // write AddOrderItem method
        [Fact]
        public void AddOrderItem_ValidOrderItem_CheckOrderItemState()
        {
            //Arrange
            var sut = new Order();
            var orderItem = new OrderItem() { Count = 1, Id = 1, Name = "Pen 1", OrderId = 123, Price = 100 };

            //Act
            sut.AddOrderItem(orderItem);
            //sut.AddOrderItem(orderItem);
            //Assert
            sut.OrderItems.Should().HaveCount(1);
            sut.OrderItems.Should().Contain(orderItem);
            sut.OrderItems.Should().Contain(x => x.Name == "Pen 1");
            sut.OrderItems.Should().Contain(x => x.Price == 100);


            // check equivalent
            sut.OrderItems.Should().BeEquivalentTo(sut.OrderItems);
        }
    }

    public class CommunicationStyle
    {
        // write unit test for PlaceOrder Method
        [Fact]
        public void PlaceOrder_ValidOrder_CheckCommunication()
        {
            //Arrange
            var order = new Order();
            var orderItem = new OrderItem() { Count = 1, Id = 1, Name = "Pen 1", OrderId = 123, Price = 100 };
            order.AddOrderItem(orderItem);
            var emailMock = new Mock<IOrderEmailService>();
            var sut = new OrderService(emailMock.Object);

            //Act
            sut.PlaceOrder(order);

            //Assert
            emailMock.Verify(x => x.SendEmail(), Times.Once);
        }
    }
}