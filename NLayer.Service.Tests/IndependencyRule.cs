namespace NLayer.Service.Tests
{
    public class SampleTests
    {
        private int _instanceField = 0;
        [Fact]
        public void UnitTest1()
        {
            _instanceField += 1;
            Assert.Equal(1, _instanceField);
        }
        [Fact]
        public void UnitTest2()
        {
            _instanceField += 5;
            Assert.Equal(5, _instanceField);
        }
    }


    public class SampleTestsStatic
    {
        private static int _staticField = 0;
        [Fact]
        public void UnitTest1()
        {
            _staticField += 1;
            Assert.Equal(1, _staticField);
        }
        [Fact]
        public void UnitTest2()
        {
            _staticField += 5;
            Assert.Equal(6, _staticField);
        }
    }
}
