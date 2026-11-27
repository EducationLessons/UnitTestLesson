using CsCheck;
using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 10 (devam) — Aynı fikir, ikinci kütüphaneyle: CsCheck.
///
/// CsCheck C# odaklıdır ve test framework'ünden BAĞIMSIZDIR: özel bir öznitelik yok,
/// sıradan bir [Fact] içinde Gen.X.Sample(...) çağrılır. Özellik bozulursa
/// Sample bir istisna fırlatır; mesajda küçültülmüş örnek ve bir SEED bulunur.
/// O seed'i Sample(..., seed: "...") ile verirseniz aynı koşu birebir tekrar eder.
///
/// FsCheck karşılığı için bkz. 11-FsCheckPropertyTests.cs; el yapımı hâli 10-PropertyBasedTests.cs.
/// </summary>
public class CsCheckPropertyTests
{
    [Fact]
    public void ToRomanThenParse_IsRoundTrip()
    {
        // Gen.Int[1, 3999]: kapalı aralıkta tamsayı üreticisi.
        Gen.Int[1, 3_999].Sample(
            n => RomanNumeral.Parse(RomanNumeral.ToRoman(n)) == n,
            iter: 500);
    }

    [Fact]
    public void ToRoman_PreservesOrdering()
    {
        // İki bağımsız üreticiyi birleştirip (a, b) ikilisi üretiyoruz.
        Gen.Select(Gen.Int[1, 3_999], Gen.Int[1, 3_999]).Sample(
            (a, b) => Math.Sign(a.CompareTo(b)) ==
                      Math.Sign(RomanNumeral.Parse(RomanNumeral.ToRoman(a))
                          .CompareTo(RomanNumeral.Parse(RomanNumeral.ToRoman(b)))),
            iter: 500);
    }
}
