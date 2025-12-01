namespace NLayer.API.Tests;

/// <summary>
/// Demonstrates the basics of xUnit testing framework
/// This class showcases Fact, Theory, Assert methods, and Record class usage
/// </summary>
public class XUnitBasicsExamples
{
    #region Fact Examples
    
    [Fact]
    public void Fact_SimpleAssertion_ShouldPass()
    {
        // Arrange
        int expected = 5;
        
        // Act
        int actual = 2 + 3;
        
        // Assert
        Assert.Equal(expected, actual);
    }
    
    [Fact]
    public void Fact_StringComparison_ShouldPass()
    {
        // Arrange
        string expected = "Hello World";
        
        // Act
        string actual = "Hello" + " " + "World";
        
        // Assert
        Assert.Equal(expected, actual);
    }
    
    #endregion
    
    #region Theory Examples
    
    [Theory]
    [InlineData(2, 3, 5)]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 1, 0)]
    [InlineData(10, 20, 30)]
    public void Theory_Addition_ShouldReturnCorrectSum(int a, int b, int expected)
    {
        // Act
        int actual = a + b;
        
        // Assert
        Assert.Equal(expected, actual);
    }
    
    [Theory]
    [InlineData("test", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Theory_StringValidation_ShouldValidateCorrectly(string? input, bool expectedIsValid)
    {
        // Act
        bool actualIsValid = !string.IsNullOrEmpty(input);
        
        // Assert
        Assert.Equal(expectedIsValid, actualIsValid);
    }
    
    [Theory]
    [InlineData(5, true)]
    [InlineData(0, false)]
    [InlineData(-5, false)]
    [InlineData(100, true)]
    public void Theory_IsPositive_ShouldReturnCorrectResult(int number, bool expected)
    {
        // Act
        bool actual = number > 0;
        
        // Assert
        // You can use Equal with boolean
        Assert.Equal(expected, actual);
        
        // Or use True/False for better readability
        if (expected)
        {
            Assert.True(actual);
        }
        else
        {
            Assert.False(actual);
        }
    }
    
    #endregion
    
    #region Assert.True and Assert.False Examples
    
    [Fact]
    public void Assert_True_ShouldValidatePositiveNumber()
    {
        // Arrange
        int number = 10;
        
        // Act
        bool isPositive = number > 0;
        
        // Assert - using Assert.True for better readability
        Assert.True(isPositive);
    }
    
    [Fact]
    public void Assert_False_ShouldValidateNegativeNumber()
    {
        // Arrange
        int number = -10;
        
        // Act
        bool isPositive = number > 0;
        
        // Assert - using Assert.False for better readability
        Assert.False(isPositive);
    }
    
    #endregion
    
    #region Assert.Contains and Assert.DoesNotContain Examples
    
    [Fact]
    public void Assert_Contains_ShouldFindElementInCollection()
    {
        // Arrange
        var numbers = new List<int> { 1, 2, 3, 4, 5 };
        
        // Assert
        Assert.Contains(3, numbers);
    }
    
    [Fact]
    public void Assert_Contains_ShouldFindStringInCollection()
    {
        // Arrange
        var fruits = new List<string> { "Apple", "Banana", "Orange" };
        
        // Assert
        Assert.Contains("Banana", fruits);
    }
    
    [Fact]
    public void Assert_DoesNotContain_ShouldNotFindElementInCollection()
    {
        // Arrange
        var numbers = new List<int> { 1, 2, 3, 4, 5 };
        
        // Assert
        Assert.DoesNotContain(10, numbers);
    }
    
    [Fact]
    public void Assert_DoesNotContain_ShouldNotFindStringInCollection()
    {
        // Arrange
        var fruits = new List<string> { "Apple", "Banana", "Orange" };
        
        // Assert
        Assert.DoesNotContain("Grape", fruits);
    }
    
    #endregion
    
    #region Assert.Empty Examples
    
    [Fact]
    public void Assert_Empty_ShouldValidateEmptyCollection()
    {
        // Arrange
        var emptyList = new List<int>();
        
        // Assert
        Assert.Empty(emptyList);
    }
    
    [Fact]
    public void Assert_NotEmpty_ShouldValidateNonEmptyCollection()
    {
        // Arrange
        var numbers = new List<int> { 1, 2, 3 };
        
        // Assert
        Assert.NotEmpty(numbers);
    }
    
    #endregion
    
    #region Assert.IsType Examples
    
    [Fact]
    public void Assert_IsType_ShouldValidateObjectType()
    {
        // Arrange
        object value = "Hello World";
        
        // Assert
        Assert.IsType<string>(value);
    }
    
    [Fact]
    public void Assert_IsType_ShouldValidateListType()
    {
        // Arrange
        object collection = new List<int> { 1, 2, 3 };
        
        // Assert
        Assert.IsType<List<int>>(collection);
    }
    
    [Fact]
    public void Assert_IsAssignableFrom_ShouldValidateInheritance()
    {
        // Arrange
        object exception = new ArgumentNullException("param");
        
        // Assert - ArgumentNullException inherits from ArgumentException
        Assert.IsAssignableFrom<ArgumentException>(exception);
    }
    
    #endregion
    
    #region Record.Exception Examples
    
    [Fact]
    public void Record_Exception_ShouldCaptureArgumentNullException()
    {
        // Arrange
        string? input = null;
        
        // Act
        var exception = Record.Exception(() => 
            ArgumentNullException.ThrowIfNull(input));
        
        // Assert
        Assert.NotNull(exception);
        Assert.IsType<ArgumentNullException>(exception);
    }
    
    [Fact]
    public void Record_Exception_ShouldCaptureArgumentException()
    {
        // Act
        var exception = Record.Exception(() => 
            throw new ArgumentException("Invalid argument"));
        
        // Assert
        Assert.NotNull(exception);
        Assert.IsType<ArgumentException>(exception);
        Assert.Equal("Invalid argument", exception.Message);
    }
    
    [Fact]
    public void Record_Exception_ShouldReturnNullWhenNoExceptionThrown()
    {
        // Act
        var exception = Record.Exception(() =>
        {
            // No exception thrown here
            int result = 2 + 2;
        });
        
        // Assert
        Assert.Null(exception);
    }
    
    [Fact]
    public void Record_Exception_DivideByZero_ShouldThrowDivideByZeroException()
    {
        // Act
        var exception = Record.Exception(() =>
        {
            int numerator = 10;
            int denominator = 0;
            int result = numerator / denominator;
        });
        
        // Assert
        Assert.NotNull(exception);
        Assert.IsType<DivideByZeroException>(exception);
    }
    
    #endregion
    
    #region Test Independence Examples
    
    private int _instanceField = 0;
    private static int _staticField = 0;
    
    [Fact]
    public void TestIndependence_FirstTest_InstanceFieldShouldBeOne()
    {
        // Act
        _instanceField++;
        _staticField++;
        
        // Assert
        Assert.Equal(1, _instanceField);
        Assert.Equal(1, _staticField);
    }
    
    [Fact]
    public void TestIndependence_SecondTest_InstanceFieldShouldBeOneButStaticShouldBeTwo()
    {
        // Act
        _instanceField++;
        _staticField++;
        
        // Assert
        // Instance field is reset to 0 before each test
        Assert.Equal(1, _instanceField);
        
        // Static field persists across tests (anti-pattern - avoid this!)
        Assert.Equal(2, _staticField);
    }
    
    #endregion
    
    #region Multiple Assertions Example
    
    [Fact]
    public void MultipleAssertions_ShouldValidateMultipleConditions()
    {
        // Arrange
        var person = new PersonDto
        {
            Name = "John Doe",
            Age = 30,
            Email = "john@example.com"
        };
        
        // Assert - Multiple assertions on the same object
        Assert.NotNull(person);
        Assert.Equal("John Doe", person.Name);
        Assert.Equal(30, person.Age);
        Assert.Equal("john@example.com", person.Email);
        Assert.True(person.Age > 18);
    }
    
    #endregion
    
    #region Collection Assertions
    
    [Fact]
    public void Assert_Collection_ShouldValidateEachElement()
    {
        // Arrange
        var numbers = new List<int> { 2, 4, 6 };
        
        // Assert - Verify each element meets specific criteria
        Assert.Collection(numbers,
            item => Assert.Equal(2, item),
            item => Assert.Equal(4, item),
            item => Assert.Equal(6, item)
        );
    }
    
    [Fact]
    public void Assert_All_ShouldValidateAllElements()
    {
        // Arrange
        var numbers = new List<int> { 2, 4, 6, 8, 10 };
        
        // Assert - All elements should be even
        Assert.All(numbers, n => Assert.True(n % 2 == 0));
    }
    
    #endregion
    
    #region Null Assertions
    
    [Fact]
    public void Assert_Null_ShouldValidateNullValue()
    {
        // Arrange
        string? value = null;
        
        // Assert
        Assert.Null(value);
    }
    
    [Fact]
    public void Assert_NotNull_ShouldValidateNonNullValue()
    {
        // Arrange
        string value = "Not null";
        
        // Assert
        Assert.NotNull(value);
    }
    
    #endregion
    
    #region Range Assertions
    
    [Fact]
    public void Assert_InRange_ShouldValidateNumberInRange()
    {
        // Arrange
        int age = 25;
        
        // Assert
        Assert.InRange(age, 18, 65);
    }
    
    [Fact]
    public void Assert_NotInRange_ShouldValidateNumberOutsideRange()
    {
        // Arrange
        int age = 10;
        
        // Assert
        Assert.NotInRange(age, 18, 65);
    }
    
    #endregion
}

// Helper class for demonstration
public class PersonDto
{
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Email { get; set; } = string.Empty;
}
