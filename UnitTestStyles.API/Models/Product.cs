namespace UnitTestStyles.API.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public decimal Price { get; set; }


    public decimal CalculateDiscount(decimal discountRate)
    {
        if (discountRate is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(discountRate), "Discount rate must be between 0 and 1");
        }

        return Price * discountRate;
    }
}