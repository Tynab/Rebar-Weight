Imports Microsoft.VisualBasic.ApplicationServices

Namespace My
    ' Application events: the license is checked here, before the main form exists,
    ' so a wrong key ends the app cleanly instead of closing it from inside Form Load.
    Partial Friend Class MyApplication
        Private Sub MyApplication_Startup(sender As Object, e As StartupEventArgs) Handles Me.Startup
            If Not ChkLic() Then
                e.Cancel = True
            End If
        End Sub
    End Class
End Namespace
