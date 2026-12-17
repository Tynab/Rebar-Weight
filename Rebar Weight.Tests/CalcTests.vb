Imports Microsoft.VisualStudio.TestTools.UnitTesting

<TestClass>
Public Class CalcTests
    ' Unit mass ×100 for each standard diameter, to build exact expected values with integers only
    Private Shared ReadOnly M100 As New Dictionary(Of Integer, Integer) From
        {{10, 56}, {13, 100}, {16, 156}, {19, 225}, {22, 304}, {25, 398},
         {29, 504}, {32, 623}, {35, 751}, {38, 895}, {41, 1050}, {51, 1590}}

    <TestMethod>
    Public Sub D10_5000_Straight_Is_2_8()
        ' Used to show 2.9 because of Double rounding
        Assert.AreEqual(2.8D, MRebar(10, 5000, False))
    End Sub

    <TestMethod>
    Public Sub Known_Values()
        Assert.AreEqual(2.9D, MRebar(10, 5000, True))   ' 28.84 tenths -> 2.9
        Assert.AreEqual(1.1D, MRebar(13, 1000, False))  ' cut length: rate 1.03 -> 10.3 tenths -> 1.1
        Assert.AreEqual(8.6D, MRebar(16, 5500, False))  ' 85.8 tenths -> 8.6
        Assert.AreEqual(5D, MRebar(13, 5000, False))
    End Sub

    <TestMethod>
    Public Sub Every_Standard_Bar_Matches_Exact_Integer_Math()
        For Each kv In M100
            For l = 1 To L_MAX
                For Each bending In {False, True}
                    Dim r100 = If(IsRawWood(l) AndAlso Not bending, 100, 103)
                    ' tenths = l * (m100/100) * (r100/100) / 100, rounded up
                    Dim num = CLng(l) * kv.Value * r100
                    Dim tenths = (num + 999999L) \ 1000000L
                    Assert.AreEqual(tenths / 10D, MRebar(kv.Key, l, bending), $"D{kv.Key} L={l} bending={bending}")
                Next
            Next
        Next
    End Sub

    <TestMethod>
    Public Sub Haunch_45_And_30_Degrees_Are_Not_Rounded_Up_Too_Far()
        ' 100 / tan(45°) is 100.00000000000001 in Double: it used to give 105
        Assert.AreEqual(100, WHaunch(100, 45))
        ' 100 / sin(30°) is 200.00000000000003 in Double: it used to give 205
        Assert.AreEqual(200, LHaunch(100, 30))
        Assert.AreEqual(145, LHaunch(100, 45))   ' 141.42 -> 145
        Assert.AreEqual(175, WHaunch(100, 30))   ' 173.2 -> 175
    End Sub

    <TestMethod>
    Public Sub TryParseL_Accepts_Only_Whole_Lengths_In_Range()
        Dim l As Integer
        Assert.IsTrue(TryParseL("1,234", l)) : Assert.AreEqual(1234, l)
        Assert.IsTrue(TryParseL(" 5500 ", l)) : Assert.AreEqual(5500, l)
        For Each bad In {Nothing, "", " ", "-", "-500", "0", "5501", "12.5", "abc", "99999999999999"}
            Assert.IsFalse(TryParseL(bad, l), $"'{bad}'")
        Next
    End Sub

    <TestMethod>
    Public Sub Non_Standard_Diameter_Uses_Steel_Density()
        Assert.IsFalse(IsDLock(11))
        Assert.IsTrue(MRebar(11, 1000, False) > 0D)
    End Sub
End Class
