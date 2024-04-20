namespace UnitTestStyles.API.Models.Stocks
{
    public interface StockRepository
    {
        bool CheckStock(int productId, int quantity);

        List<Stock> GetStocks(List<int> productIds);
    }
}