Imports PdfSharp.Fonts
Imports System.IO

Public Class CustomFontResolver
    Implements IFontResolver

    ' Default font family to use when requested font is not available
    Private Const DefaultFontFamily As String = "Arial"

    Public Function ResolveTypeface(familyName As String, isBold As Boolean, isItalic As Boolean) As FontResolverInfo Implements IFontResolver.ResolveTypeface
        ' Map common font names to actual files
        Dim fontFileName As String = String.Empty

        Select Case familyName.ToLower()
            Case "arial"
                If isBold AndAlso isItalic Then
                    fontFileName = "arialbi.ttf"
                ElseIf isBold Then
                    fontFileName = "arialbd.ttf"
                ElseIf isItalic Then
                    fontFileName = "ariali.ttf"
                Else
                    fontFileName = "arial.ttf"
                End If
            Case "times new roman"
                If isBold AndAlso isItalic Then
                    fontFileName = "timesbi.ttf"
                ElseIf isBold Then
                    fontFileName = "timesbd.ttf"
                ElseIf isItalic Then
                    fontFileName = "timesi.ttf"
                Else
                    fontFileName = "times.ttf"
                End If
            Case Else
                ' Default to Arial
                fontFileName = "arial.ttf"
        End Select

        ' Get font from Windows Fonts folder
        Dim fontPath As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), fontFileName)

        ' Simulate the typeface using font path hash
        Return New FontResolverInfo(fontPath)
    End Function

    Public Function GetFont(familyName As String) As Byte() Implements IFontResolver.GetFont
        ' Get font from Windows Fonts folder
        Dim fontPath As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf")

        ' Try to find the correct font file
        If familyName.ToLower().Contains("times") Then
            fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "times.ttf")
        End If

        ' Read and return font bytes
        Using fs As New FileStream(fontPath, FileMode.Open, FileAccess.Read)
            Dim fontData(fs.Length - 1) As Byte
            fs.Read(fontData, 0, CInt(fs.Length))
            Return fontData
        End Using
    End Function

    ' Implement IFontResolver interface explicitly
    'Private Function IFontResolver_ResolveTypeface(familyName As String, isBold As Boolean, isItalic As Boolean) As FontResolverInfo Implements IFontResolver.ResolveTypeface
    '    Return ResolveTypeface(familyName, isBold, isItalic)
    'End Function

    'Private Function IFontResolver_GetFont(familyName As String) As Byte() Implements IFontResolver.GetFont
    '    Return GetFont(familyName)
    'End Function
End Class