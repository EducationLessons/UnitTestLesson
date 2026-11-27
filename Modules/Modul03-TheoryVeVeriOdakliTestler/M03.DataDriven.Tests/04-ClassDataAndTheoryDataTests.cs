using System.Collections;
using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 04 — "ClassData ve TheoryData veri kümelerini ölçeklendirir"
///
///   ClassData   : IEnumerable&lt;object[]&gt; uygulayan ayrı bir sınıf. Tip güvenliği YOK.
///   TheoryData&lt;T…&gt; : güçlü tipli satırlar. Derleyici yanlış tipi anında yakalar.
///
/// Tercih: mümkün olduğunca TheoryData. ClassData'yı ise veri kümesi
/// gerçekten ayrı bir sınıf olmayı hak edecek kadar büyük/karmaşık olduğunda kullanın.
/// </summary>
public class ClassDataAndTheoryDataTests
{
    [Theory]
    [ClassData(typeof(PasswordScenarios))]
    public void Evaluate_WithClassData_ReturnsExpectedStrength(
        string password, PasswordStrength expected)
    {
        Assert.Equal(expected, PasswordPolicy.Evaluate(password));
    }

    [Theory]
    [ClassData(typeof(TypedPasswordScenarios))]
    public void Evaluate_WithTypedClassData_ReturnsExpectedStrength(
        string password, PasswordStrength expected)
    {
        Assert.Equal(expected, PasswordPolicy.Evaluate(password));
    }
}

/// <summary>
/// Klasik ClassData: object[] döndürür. Esnek ama tip güvenliği yoktur —
/// yanlış sıradaki parametreyi ancak ÇALIŞMA ZAMANINDA fark edersiniz.
/// </summary>
public sealed class PasswordScenarios : IEnumerable<object[]>
{
    public IEnumerator<object[]> GetEnumerator()
    {
        // Açıklayıcı senaryolar yazın; anlamsız veri yığını değil.
        yield return ["parolaparola", PasswordStrength.Weak];      // sadece küçük harf
        yield return ["Parola12", PasswordStrength.Medium];        // büyük+küçük+rakam
        yield return ["Parola12!Uzun", PasswordStrength.Strong];   // hepsi + uzunluk
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Tercih edilen yol: TheoryData'dan türetilen ClassData.
/// Hem ayrı bir sınıfın düzenini hem de tip güvenliğini birlikte verir.
/// </summary>
public sealed class TypedPasswordScenarios : TheoryData<string, PasswordStrength>
{
    public TypedPasswordScenarios()
    {
        Add("abc", PasswordStrength.Weak);
        Add("Abcdefg1", PasswordStrength.Medium);
        Add("Abcdefg1!xyz", PasswordStrength.Strong);
    }
}
