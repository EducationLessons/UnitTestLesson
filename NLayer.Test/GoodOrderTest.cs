using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnitTestStyles.API.Models.Orders;

namespace NLayer.Test
{
    /*
    public class GoodOrderTests
    {
        [Fact]
        public void CreateOrder_ValidRequest_NoExceptionThrown()
        {
            // Arrange
            var request = new OrderCreateRequestDto
            {
                OrderItem =
                [
                    new OrderItemRequestDto { ProductId = 1, Quantity = 1, Price = 10 },
                    new OrderItemRequestDto { ProductId = 2, Quantity = 2, Price = 20 }
                ],
                DiscountRate = 10
            };

            // Act
            var exception = Record.Exception(() => new GoodOrder(request));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void CreateOrder_InvalidOrderItemCount_ExceptionThrown()
        {
            // Arrange
            var request = new OrderCreateRequestDto
            {
                OrderItem = new List<OrderItemDto>
                {
                    new OrderItemDto { ProductId = 1, Quantity = 5, Price = 10 },
                    new OrderItemDto { ProductId = 2, Quantity = 6, Price = 20 }
                },
                DiscountRate = 10
            };

            // Act
            var exception = Record.Exception(() => new GoodOrder(request));

            // Assert
            Assert.NotNull(exception);
            Assert.IsType<Exception>(exception);
            Assert.Equal("Order item count should be less than 10", exception.Message);
        }

        [Fact]
        public void CreateOrder_InvalidOrderItemQuantity_ExceptionThrown()
        {
            // Arrange
            var request = new OrderCreateRequestDto
            {
                OrderItem = new List<OrderItemDto>
                {
                    new OrderItemDto { ProductId = 1, Quantity = 1, Price = 10 },
                    new OrderItemDto { ProductId = 2, Quantity = 3, Price = 20 }
                },
                DiscountRate = 10
            };

            // Act
            var exception = Record.Exception(() => new GoodOrder(request));

            // Assert
            Assert.NotNull(exception);
            Assert.IsType<Exception>(exception);
            Assert.Equal("Order item quantity should be less than 2", exception.Message);
        }

        [Fact]
        public void CreateOrder_InvalidDiscountRate_ExceptionThrown()
        {
            // Arrange
            var request = new OrderCreateRequestDto
            {
                OrderItem = new List<OrderItemDto>
                {
                    new OrderItemDto { ProductId = 1, Quantity = 1, Price = 10 },
                    new OrderItemDto { ProductId = 2, Quantity = 2, Price = 20 }
                },
                DiscountRate = 25
            };

            // Act
            var exception = Record.Exception(() => new GoodOrder(request));

            // Assert
            Assert.NotNull(exception);
            Assert.IsType<Exception>(exception);
            Assert.Equal("Discount rate should be less than 20", exception.Message);
        }

        [Fact]
        public void CreateOrder_InvalidTotalPrice_ExceptionThrown()
        {
            // Arrange
            var request = new OrderCreateRequestDto
            {
                OrderItem = new List<OrderItemDto>
                {
                    new OrderItemDto { ProductId = 1, Quantity = 1, Price = 1000 },
                    new OrderItemDto { ProductId = 2, Quantity = 2, Price = 2000 }
                },
                DiscountRate = 10
            };

            // Act
            var exception = Record.Exception(() => new GoodOrder(request));

            // Assert
            Assert.NotNull(exception);
            Assert.IsType<Exception>(exception);
            Assert.Equal("Total price should be less than 5000", exception.Message);
        }
    }

    */
}