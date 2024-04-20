namespace UnitTestStyles.API.Models.Stocks
{
    public class Stock
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }


        //check stock

        public bool Check(int quantity)
        {
            return Quantity >= quantity;
        }
    }
}