# Test Doubles Examples - README

This project contains 4 test classes demonstrating the different types of test doubles used in unit testing:

## 1. Dummy Objects (`DummyObjectExampleTests.cs`)

**Definition**: Objects that are passed around but never actually used. They are just used to fill parameter lists.

**Key Characteristics**:
- Not used in the actual test execution
- Required by method signatures but not relevant to the test
- Should never be called or verified

**Example**:
```csharp
// Dummy - UnitOfWork is not used in GetByIdAsync, but required by constructor
var dummyUnitOfWork = new Mock<IUnitOfWork>();

var service = new Service<Product>(mockRepository.Object, dummyUnitOfWork.Object);
```

**When to Use**:
- When a dependency is required by constructor but not needed for the specific test
- To satisfy interface contracts without providing actual behavior

---

## 2. Stubs (`StubExampleTests.cs`)

**Definition**: Provides canned answers to calls made during the test. Stubs don't respond to anything outside what's programmed for the test.

**Key Characteristics**:
- Provides indirect input to the system under test
- Returns predefined data
- No behavior verification
- Focus is on state verification

**Example**:
```csharp
// Stub: Returns predefined data
stubRepository.Setup(x => x.GetByIdAsync(1))
    .ReturnsAsync(stubProduct);

// Stub: Always returns true
stubRepository.Setup(x => x.AnyAsync(It.IsAny<Expression<Func<Product, bool>>>()))
    .ReturnsAsync(true);
```

**When to Use**:
- When you need to provide specific data to test logic
- To simulate different scenarios (success, empty results, etc.)
- When the test focuses on the output rather than how it was obtained

---

## 3. Spies (`SpyExampleTests.cs`)

**Definition**: Records information about how it was called (number of calls, parameters). Can verify indirect outputs.

**Key Characteristics**:
- Captures method calls and parameters
- Records call sequences
- Verifies behavior after the fact
- Can track state changes

**Example**:
```csharp
// Spy captures the call sequence
spyRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
    .Callback(() => callSequence.Add("AddAsync"))
    .Returns(Task.CompletedTask);

// Verify the method was called
spyRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
```

**When to Use**:
- When you need to verify a method was called
- To verify the order of method calls
- To capture parameters passed to methods
- When testing side effects

---

## 4. Mocks (`MockExampleTests.cs`)

**Definition**: Pre-programmed with expectations about calls it will receive. Can throw exceptions if it receives unexpected calls.

**Key Characteristics**:
- Strict behavior expectations
- Verifies both what was called and how it was called
- Can enforce call sequences
- Fails fast on unexpected behavior
- Most sophisticated test double

**Example**:
```csharp
// Mock with strict behavior
var mockRepository = new Mock<IGenericRepository<Product>>(MockBehavior.Strict);

// Set up expected behavior
mockRepository.Setup(x => x.AddAsync(product))
    .Returns(Task.CompletedTask);

// Verify expectations were met
mockRepository.Verify(x => x.AddAsync(product), Times.Once);
mockRepository.VerifyNoOtherCalls();
```

**When to Use**:
- When you want to ensure specific methods are called with specific parameters
- To verify complex interactions between objects
- When call order matters
- To ensure no unexpected method calls occur

---

## Key Differences Summary

| Test Double | Purpose | Verification | Complexity |
|------------|---------|--------------|------------|
| **Dummy** | Fill parameter lists | None | Lowest |
| **Stub** | Provide data | State-based | Low |
| **Spy** | Record calls | Behavior-based (after) | Medium |
| **Mock** | Enforce expectations | Behavior-based (before) | Highest |

---

## Running the Tests

```bash
# Run all test double examples
dotnet test --filter "FullyQualifiedName~DummyObjectExampleTests|FullyQualifiedName~StubExampleTests|FullyQualifiedName~SpyExampleTests|FullyQualifiedName~MockExampleTests"

# Run specific test class
dotnet test --filter "FullyQualifiedName~DummyObjectExampleTests"
dotnet test --filter "FullyQualifiedName~StubExampleTests"
dotnet test --filter "FullyQualifiedName~SpyExampleTests"
dotnet test --filter "FullyQualifiedName~MockExampleTests"
```

---

## Technologies Used

- **xUnit** - Testing framework
- **Moq** - Mocking library
- **FluentAssertions** - Assertion library (available in project)
- **.NET 10** - Target framework

---

## Best Practices

1. **Choose the simplest test double** that meets your needs
2. **Use Dummies** when dependencies are required but not used
3. **Use Stubs** when you need to control indirect inputs
4. **Use Spies** when you need to verify interactions happened
5. **Use Mocks** when you need strict verification of behavior
6. **Don't over-mock** - test real objects when possible
7. **Keep tests simple** - if a mock becomes too complex, consider refactoring

---

## Additional Notes

- All examples use the `Service<Product>` class from the NLayer architecture
- Tests demonstrate real-world scenarios from the application domain
- Each test class is well-commented with explanations
- Tests follow the Arrange-Act-Assert pattern
