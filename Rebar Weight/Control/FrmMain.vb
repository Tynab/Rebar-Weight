Imports System.AppDomain
Imports System.Drawing.Text
Imports System.IO
Imports System.Windows.Forms.Application
Imports System.Windows.Forms.Keys
Imports YANF.Control
Imports YANF.Script
Imports YANF.Script.YANEvent

Public Class FrmMain
#Region "Fields"
    Private _lock As Boolean = False
    Private _bending As Boolean = False
    Private _l As Integer = 0
    Private _sL As String = ""
    ' Last computed total, so changing D keeps the bending state of that total
    Private _lastL As Integer = -1
    Private _lastBending As Boolean = False
    ' Kept alive for the whole run: the labels use its font family
    Private _digiFonts As PrivateFontCollection
#End Region

#Region "Events"
    ' Load frm (the license is checked before this, in ApplicationEvents.vb)
    Private Sub FrmMain_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' event handle
        For Each pnl In GetAllObjs(GetType(Panel))
            AddHandler pnl.MouseDown, AddressOf MoveFrm_MouseDown
            AddHandler pnl.MouseMove, AddressOf MoveFrm_MouseMove
            AddHandler pnl.MouseUp, AddressOf MoveFrm_MouseUp
        Next
        For Each grp In GetAllObjs(GetType(GroupBox))
            AddHandler grp.MouseDown, AddressOf MoveFrm_MouseDown
            AddHandler grp.MouseMove, AddressOf MoveFrm_MouseMove
            AddHandler grp.MouseUp, AddressOf MoveFrm_MouseUp
        Next
        For Each lbl In GetAllObjs(GetType(Label))
            AddHandler lbl.MouseDown, AddressOf MoveFrm_MouseDown
            AddHandler lbl.MouseMove, AddressOf MoveFrm_MouseMove
            AddHandler lbl.MouseUp, AddressOf MoveFrm_MouseUp
        Next
        For Each nud In GetAllObjs(GetType(NumericUpDown))
            AddHandler nud.KeyDown, AddressOf Ctrl_KeyDown
            AddHandler nud.Enter, AddressOf Nud_Enter
            AddHandler nud.Leave, AddressOf Nud_Leave
        Next
        For Each tg In GetAllObjs(GetType(YANTg))
            AddHandler tg.KeyDown, AddressOf Ctrl_KeyDown
        Next
        AddHandler nudH.KeyDown, AddressOf NudHaunch_KeyDown
        AddHandler nudDeg.KeyDown, AddressOf NudHaunch_KeyDown
    End Sub

    ' Shown frm: show the form first, then look for an update in the background
    Private Async Sub FrmMain_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        Dim waitScrServ = New Service.YANWaitScrService With {
            .IsTop = True
        }
        waitScrServ.OnLoader(Me)
        Opacity = 1
        DigiFont()
        nudL.ResetText()
        nudL.Select()
        waitScrServ.OffLoader()
        Try
            Dim current = My.Application.Info.Version
            Dim upd = Await Task.Run(Function() CheckForUpdate(current))
            If upd IsNot Nothing Then
                OfferUpdate(upd)
            End If
        Catch ex As Exception
            ' an update problem must never stop the tool
        End Try
    End Sub

    ' Closing frm
    Private Sub FrmMain_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        FadeOut()
    End Sub

    ' On/Off TopMost
    Private Sub TgPin_CheckedChanged(sender As Object, e As EventArgs) Handles tgPin.CheckedChanged
        TopMost = tgPin.Checked
    End Sub

    ' Exit
    Private Sub TgClose_CheckedChanged(sender As Object, e As EventArgs) Handles tgClose.CheckedChanged
        If Not tgClose.Checked Then
            [Exit]()
        End If
    End Sub

    ' Nud keydown
    Private Sub Ctrl_KeyDown(sender As Object, e As KeyEventArgs)
        Select Case e.KeyCode
            Case H
                e.SuppressKeyPress = True
                nudH.Select()
            Case R
                e.SuppressKeyPress = True
                nudDeg.Select()
            Case D
                e.SuppressKeyPress = True
                nudD.Select()
            Case L
                e.SuppressKeyPress = True
                nudL.Select()
        End Select
    End Sub

    ' Nud haunch keydown
    Private Sub NudHaunch_KeyDown(sender As Object, e As KeyEventArgs)
        Dim nud = CType(sender, NumericUpDown)
        Select Case e.KeyCode
            Case Keys.Enter
                e.SuppressKeyPress = True
                Dim h = CInt(nudH.Value)
                Dim deg = CInt(nudDeg.Value)
                lblHaunchL.Text = $"L = {LHaunch(h, deg)}"
                lblHaunchW.Text = $"W = {WHaunch(h, deg)}"
            Case Space
                e.SuppressKeyPress = True
                nud.ResetText()
        End Select
    End Sub

    ' Nud D keydown
    Private Sub NudD_KeyDown(sender As Object, e As KeyEventArgs) Handles nudD.KeyDown
        Select Case e.KeyCode
            Case Space
                e.SuppressKeyPress = True
                nudD.ResetText()
            Case Keys.Enter
                e.SuppressKeyPress = True
                Dim d = CInt(nudD.Value)
                Dim l = CInt(nudL.Value)
                ' Same total as last time: keep whether it was bent
                Dim bending = l = _lastL AndAlso _lastBending
                lblRsltL.Text = String.Format("{0:n0}", l)
                lblRsltM.Text = "m = " + String.Format("{0:n1}", MRebar(d, l, bending))
                lblRsltY.Text = $"￥ = {RebarPr(d, l, bending)}"
        End Select
    End Sub

    ' Nud L keydown
    Private Sub NudL_KeyDown(sender As Object, e As KeyEventArgs) Handles nudL.KeyDown
        ' reset lock
        Select Case e.KeyCode
            Case Space
                e.SuppressKeyPress = True
                RstL()
            Case D0 To D9, NumPad0 To NumPad9
                _lock = False
        End Select
        ' check lock
        If Not _lock Then
            ' incremental
            If e.KeyCode = Keys.Add AndAlso _l < L_MAX Then
                Dim l As Integer
                If Not TryParseL(nudL.Text, l) Then
                    ' empty, negative or not a number: ignore the key
                    e.SuppressKeyPress = True
                Else
                    _bending = True
                    _l += l
                    If _l > L_MAX Then
                        LmtL()
                    Else
                        e.SuppressKeyPress = True
                        DispRsltL(l)
                        nudL.Select(0, nudL.Text.Length)
                    End If
                End If
            End If
            ' process
            If e.KeyCode = Keys.Enter Then
                _lock = True
                Dim l = CInt(nudL.Value)
                _l += l
                If _l > L_MAX Then
                    LmtL()
                Else
                    e.SuppressKeyPress = True
                    DispRsltL(l)
                    Dim d = CInt(nudD.Value)
                    lblRsltM.Text = "m = " + String.Format("{0:n1}", MRebar(d, _l, _bending))
                    lblRsltY.Text = $"￥ = {RebarPr(d, _l, _bending)}"
                    nudL.Value = _l
                    nudL.Text = String.Format("{0:n0}", _l)
                    nudL.Select(0, nudL.Text.Length)
                    _lastL = _l
                    _lastBending = _bending
                    SemiRstL()
                End If
            End If
        End If
    End Sub

    ' Nud enter
    Private Sub Nud_Enter(sender As Object, e As EventArgs)
        Dim nud = CType(sender, NumericUpDown)
        nud.Select(0, nud.Text.Length)
    End Sub

    ' Nud leave
    Private Sub Nud_Leave(sender As Object, e As EventArgs)
        Dim nud = CType(sender, NumericUpDown)
        nud.Text = nud.Value.ToString()
    End Sub
#End Region

#Region "Methods"
    ' Tell the user about a new version and install it when it can be verified
    Private Sub OfferUpdate(upd As UpdateInfo)
        If upd.Sha256 Is Nothing Then
            ' No trusted hash: never run the installer automatically, offer the release page instead
            Dim ans = MsgBox($"「{My.Resources.app_true_name}」新しいバージョン {upd.NewVersion} があります。ダウンロードページを開きますか？",
                             MsgBoxStyle.MsgBoxSetForeground Or MsgBoxStyle.YesNo Or MsgBoxStyle.Question, Title:="更新")
            If ans = MsgBoxResult.Yes Then
                Process.Start(upd.PageUrl.AbsoluteUri)
            End If
            Return
        End If
        MsgBox($"「{My.Resources.app_true_name}」新しいバージョンが利用可能！", MsgBoxStyle.MsgBoxSetForeground, Title:="更新")
        Using frmUpd As New FrmUpdate With {.Pending = upd}
            frmUpd.ShowDialog(Me)
            If frmUpd.InstallerStarted Then
                ' Close normally (settings are saved) so the installer can replace the files
                [Exit]()
            End If
        End Using
    End Sub

    ' Display font digital. Uses the copy installed next to the exe, or writes one to the user's AppData,
    ' never to the install folder (Program Files is read-only for normal users).
    Private Sub DigiFont()
        Try
            Dim path = IO.Path.Combine(CurrentDomain.BaseDirectory, "DS_DIGI.ttf")
            If Not File.Exists(path) Then
                CrtDirAdv(FRNT_PATH)
                path = IO.Path.Combine(FRNT_PATH, "DS_DIGI.ttf")
                If Not File.Exists(path) Then
                    File.WriteAllBytes(path, My.Resources.DS_DIGI)
                End If
            End If
            _digiFonts = New PrivateFontCollection
            _digiFonts.AddFontFile(path)
            Dim family = _digiFonts.Families(0)
            For Each lbl In {lblRsltL, lblRsltM, lblRsltY, lblHaunchL, lblHaunchW}
                lbl.Font = New Font(family, 15)
            Next
        Catch ex As Exception
            ' keep the default font
        End Try
    End Sub

    ' Display result L
    Private Sub DispRsltL(l As Integer)
        If String.IsNullOrWhiteSpace(_sL) Then
            _sL += String.Format("{0:n0}", l)
        Else
            _sL += " + " + String.Format("{0:n0}", l)
        End If
        lblRsltL.Text = _sL
    End Sub

    ' Semi reset L
    Private Sub SemiRstL()
        _bending = False
        _l = 0
        _sL = ""
    End Sub

    ' Reset L
    Private Sub RstL()
        _lock = False
        _lastL = -1
        _lastBending = False
        SemiRstL()
        nudL.ResetText()
    End Sub

    ' Limit L
    Private Sub LmtL()
        lblRsltL.Text = "LIMIT"
        lblRsltM.Text = "-----"
        lblRsltY.Text = "-----"
        RstL()
    End Sub
#End Region
End Class
