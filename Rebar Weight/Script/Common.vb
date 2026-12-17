Imports System.IO
Imports System.IO.Directory
Imports System.Runtime.CompilerServices
Imports System.Security.Cryptography
Imports System.Text
Imports System.Windows.Forms.DialogResult
Imports System.Windows.Forms.MessageBox
Imports System.Windows.Forms.MessageBoxButtons
Imports System.Windows.Forms.MessageBoxIcon

Friend Module Common
#Region "Helper"
    ''' <summary>
    ''' SHA-256 of a text, as lower-case hex.
    ''' </summary>
    ''' <param name="text">Text.</param>
    ''' <returns>Hex digest.</returns>
    Friend Function Sha256Hex(text As String) As String
        Using hasher = SHA256.Create()
            Dim hash = hasher.ComputeHash(Encoding.UTF8.GetBytes(text))
            Return BitConverter.ToString(hash).Replace("-", String.Empty).ToLowerInvariant()
        End Using
    End Function
#End Region

#Region "Main"
    ''' <summary>
    ''' Create directory advanced.
    ''' </summary>
    ''' <param name="path">Folder path.</param>
    Friend Sub CrtDirAdv(path As String)
        If Not Exists(path) Then
            CreateDirectory(path)
        End If
    End Sub

    ''' <summary>
    ''' Delete file advanced.
    ''' </summary>
    ''' <param name="path">File path.</param>
    Friend Sub DelFileAdv(path As String)
        If File.Exists(path) Then
            File.Delete(path)
        End If
    End Sub
#End Region

#Region "Timer"
    ''' <summary>
    ''' Start timer advanced.
    ''' </summary>
    <Extension()>
    Friend Sub StrtAdv(tmr As Timer)
        If Not tmr.Enabled Then
            tmr.Start()
        End If
    End Sub

    ''' <summary>
    ''' Stop timer advanced.
    ''' </summary>
    <Extension()>
    Friend Sub StopAdv(tmr As Timer)
        If tmr.Enabled Then
            tmr.Stop()
        End If
    End Sub
#End Region

#Region "Actor"
    ''' <summary>
    ''' Check license. Only a SHA-256 of the key is kept in the app.
    ''' </summary>
    ''' <returns>True when the license is valid and the app may start.</returns>
    Friend Function ChkLic() As Boolean
        If My.Settings.Chk_Key Then
            Return True
        End If
        Do
            Dim input = InputBox("シリアルを入力", "ライセンスキー")
            If Not String.IsNullOrEmpty(input) AndAlso Sha256Hex(input.Trim()) = My.Resources.key_hash Then
                My.Settings.Chk_Key = True
                My.Settings.Save()
                Return True
            End If
            If Show("ライセンスが間違っています！", "エラー", RetryCancel, [Error]) <> Retry Then
                Return False
            End If
        Loop
    End Function

    ''' <summary>
    ''' Rebar price.
    ''' </summary>
    ''' <param name="d">Rebar diameter (mm).</param>
    ''' <param name="l">Rebar length (mm).</param>
    ''' <param name="bending">Is bending.</param>
    ''' <returns>Price (Yen).</returns>
    Friend Function RebarPr(d As Integer, l As Integer, bending As Boolean) As Double
        If bending OrElse Not IsRawWood(l) Then
            Return My.Settings.Pr_Proc
        End If
        Select Case d
            Case 10
                Return My.Settings.Pr_D10
            Case 13
                Return My.Settings.Pr_D13
            Case 16
                Return My.Settings.Pr_D16
            Case 19
                Return My.Settings.Pr_D19
            Case 22
                Return My.Settings.Pr_D22
            Case Else
                Return My.Settings.Pr_Proc
        End Select
    End Function
#End Region
End Module
