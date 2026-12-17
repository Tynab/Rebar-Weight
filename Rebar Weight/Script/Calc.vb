Imports System.Math

''' <summary>
''' Rebar calculations. No UI and no settings here, so the unit tests can compile this file on its own.
''' </summary>
Public Module Calc
    ''' <summary>
    ''' Mass rate for bent or cut rebar.
    ''' </summary>
    Public Const M_BNDG_RATE As Decimal = 1.03D

    ''' <summary>
    ''' Density of steel bar (g/cm³), as used by JIS G 3112. Only used for diameters missing from the table.
    ''' </summary>
    Public Const DEN_STEEL As Double = 7.85

    ''' <summary>
    ''' Longest rebar the tool accepts (mm).
    ''' </summary>
    Public Const L_MAX As Integer = 5500

    ''' <summary>
    ''' Stock lengths sold as whole bars (mm).
    ''' </summary>
    Public ReadOnly ARR_RAW_WOOD As Integer() = {3500, 4000, 4500, 5000, 5500}

    ''' <summary>
    ''' Unit mass of standard deformed bars (kg/m).
    ''' Values follow JIS G 3112, except D13: JIS gives 0.995, this tool has always used 1.
    ''' </summary>
    Public ReadOnly M_SFC_D_LOCK As New Dictionary(Of Integer, Decimal) From
        {{10, 0.56D},
        {13, 1D},
        {16, 1.56D},
        {19, 2.25D},
        {22, 3.04D},
        {25, 3.98D},
        {29, 5.04D},
        {32, 6.23D},
        {35, 7.51D},
        {38, 8.95D},
        {41, 10.5D},
        {51, 15.9D}}

    ''' <summary>
    ''' Round up to the next multiple of 5.
    ''' </summary>
    ''' <param name="num">Number.</param>
    ''' <returns>Rounded number.</returns>
    Private Function Rnd5(num As Double) As Integer
        ' Round away tiny floating-point noise first, so 100.00000000001 stays 100
        Return CInt(Ceiling(Round(num, 6) / 5) * 5)
    End Function

    ''' <summary>
    ''' Raw wood check.
    ''' </summary>
    ''' <param name="l">Rebar length (mm).</param>
    ''' <returns>Is a whole stock bar.</returns>
    Public Function IsRawWood(l As Integer) As Boolean
        Return ARR_RAW_WOOD.Contains(l)
    End Function

    ''' <summary>
    ''' D lock check.
    ''' </summary>
    ''' <param name="d">Rebar diameter.</param>
    ''' <returns>Is a standard diameter.</returns>
    Public Function IsDLock(d As Integer) As Boolean
        Return M_SFC_D_LOCK.ContainsKey(d)
    End Function

    ''' <summary>
    ''' Rate change mass.
    ''' </summary>
    ''' <param name="d">Rebar diameter (mm).</param>
    ''' <param name="l">Rebar length (mm).</param>
    ''' <param name="bending">Is bending.</param>
    ''' <returns>Rate.</returns>
    Private Function MRateChg(d As Integer, l As Integer, bending As Boolean) As Decimal
        If IsDLock(d) Then
            Return If(IsRawWood(l) AndAlso Not bending, 1D, M_BNDG_RATE)
        End If
        Return CDec(1 + d * (5 * PI / 4 - 1) / l)
    End Function

    ''' <summary>
    ''' Surface mass.
    ''' </summary>
    ''' <param name="d">Rebar diameter (mm).</param>
    ''' <returns>Mass (kg/m).</returns>
    Private Function MSfc(d As Integer) As Decimal
        If IsDLock(d) Then
            Return M_SFC_D_LOCK(d)
        End If
        Return CDec((d / 2) ^ 2 * PI * DEN_STEEL / 10 ^ 3)
    End Function

    ''' <summary>
    ''' Rebar mass, rounded up to 0.1 kg. Uses Decimal so that, for example, D10 × 5000 mm gives exactly 2.8.
    ''' </summary>
    ''' <param name="d">Rebar diameter (mm).</param>
    ''' <param name="l">Rebar length (mm).</param>
    ''' <param name="bending">Is bending.</param>
    ''' <returns>Mass (kg).</returns>
    Public Function MRebar(d As Integer, l As Integer, bending As Boolean) As Decimal
        Dim tenths = l * MSfc(d) * MRateChg(d, l, bending) / 100D
        Return Ceiling(Round(tenths, 6)) / 10D
    End Function

    ''' <summary>
    ''' L haunch.
    ''' </summary>
    ''' <param name="h">Haunch height (mm).</param>
    ''' <param name="deg">Haunch degree (°).</param>
    ''' <returns>Length (mm).</returns>
    Public Function LHaunch(h As Integer, deg As Integer) As Integer
        Return Rnd5(h / Sin(deg * PI / 180))
    End Function

    ''' <summary>
    ''' W haunch.
    ''' </summary>
    ''' <param name="h">Haunch height (mm).</param>
    ''' <param name="deg">Haunch degree (°).</param>
    ''' <returns>Width (mm).</returns>
    Public Function WHaunch(h As Integer, deg As Integer) As Integer
        Return Rnd5(h / Tan(deg * PI / 180))
    End Function

    ''' <summary>
    ''' Parse a length typed in the L box ("1,234" or "1234"). Rejects anything that is not a whole number from 1 to L_MAX.
    ''' </summary>
    ''' <param name="text">Text of the box.</param>
    ''' <param name="l">Parsed length.</param>
    ''' <returns>True when the text is a valid length.</returns>
    Public Function TryParseL(text As String, ByRef l As Integer) As Boolean
        l = 0
        If String.IsNullOrWhiteSpace(text) Then
            Return False
        End If
        Dim digits = text.Trim().Replace(",", String.Empty)
        Dim v As Integer
        If Not Integer.TryParse(digits, Globalization.NumberStyles.None, Globalization.CultureInfo.InvariantCulture, v) Then
            Return False
        End If
        If v < 1 OrElse v > L_MAX Then
            Return False
        End If
        l = v
        Return True
    End Function
End Module
