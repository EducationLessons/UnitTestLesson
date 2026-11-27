namespace M04.TestDoubles.Ports;

/// <summary>Sipariş numarası üretici (gerçekte sayaç/veritabanı sekansı).</summary>
public interface IOrderNumberGenerator
{
    string Next();
}
