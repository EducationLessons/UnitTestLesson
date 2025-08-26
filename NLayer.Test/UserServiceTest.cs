using AutoMapper;
using FluentAssertions;
using Moq;
using NLayer.Core;
using NLayer.Core.DTOs;
using NLayer.Core.Repositories;
using NLayer.Service.Mapping;
using NLayer.Service.Services;
using NLayer.Service.User;

namespace NLayer.Test
{
    public class UserServiceTest
    {
        [Fact]
        public async Task SignUp_MockExample()
        {
            // MOCK Example


            //Arrange
            var mock = new Mock<ISmsService>();
            var userService = new UserService(mock.Object);
            // var request = new UserSignupRequestDto("ahmet@outlook.com", "555 555 55 55", "Password12*");


            var request = new UserSignupRequestDto()
            {
                Email = "ahmet@outlook.com",
                Password = "Password12*",
                Phone = "555 555 55 55"
            };

            //Act
            var result = await userService.Signup(request);
            //Assert
            mock.Verify(x => x.SendSms(request.Phone, "welcome to website"), Times.Once);

            result.Should().BeTrue();
        }


        // test GetProductsWitCategory method

        [Fact]
        public async Task GetProductsWitCategory_StubExample()
        {
            // Stub Example


            //Arrange
            var configuration = new MapperConfiguration(cfg => cfg.AddProfile(new MapProfile()));
            IMapper mapper = new Mapper(configuration);

            var mockProductRepository = new Mock<IProductRepository>();


            mockProductRepository.Setup(x => x.GetProductsWitCategory()).ReturnsAsync(
            [
                new()
                {
                    Id = 1,
                    Name = "Pen 1",
                    Price = 100,
                    Stock = 100,
                    Category = new Category() { Id = 1, Name = "Pens" }
                }
            ]);

            //Act
            var productService = new ProductServiceWithNoCaching(null, null, mapper, mockProductRepository.Object);

            var result = await productService.GetProductsWitCategory();

            //Assert
            result.Data.Should().NotBeNull();
            result.Data.Count.Should().Be(1);
            result.Data.Should().BeOfType<List<ProductWithCategoryDto>>();

            //anti pattern
            mockProductRepository.Verify(x => x.GetProductsWitCategory(), Times.Once);
        }
    }
}