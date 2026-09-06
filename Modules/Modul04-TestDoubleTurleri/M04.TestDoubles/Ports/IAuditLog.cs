namespace M04.TestDoubles.Ports;

/// <summary>
/// Denetim kaydı. Bu senaryoda İŞ SONUCU açısından önemsizdir.
/// Bazı testlerde yalnızca "parametreyi doldurmak" için geçilir → DUMMY.
/// </summary>
public interface IAuditLog
{
    void Write(string message);
}
