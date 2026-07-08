Imports System.IO
Imports System.Threading

Public Module SufFajl
    Public Async Function DajPodatkeIzFajlaAsync(Fajl As String) As Task(Of Suf)
        Dim sf As New Suf
        Dim fileContent As String = ""
        Dim _cancellationTokenSource As New CancellationTokenSource
        'Dim _watcherTask As Task(Of String)

        'If File.Exists(Fajl) = False Then
        '    sf.Status = "Error: Fajl ne postoji"
        '    Return sf
        'End If
        Try
            'timeout 3 sekunde
            '_watcherTask = Task.Run(Function()
            '                            Return FileWatcherReader.WaitForCompleteFileAsync(Fajl, SufTimOut).GetAwaiter().GetResult()
            '                        End Function, _cancellationTokenSource.Token)

            'fileContent = Await _watcherTask
            fileContent = Await FileWatcherReader.WaitForCompleteFileAsync(Fajl, SufTimOut)

            If fileContent Is Nothing Then
                sf.Status = "Error: Fajl nije kompletan ili nije pronadjen"
                Return sf
            End If
        Catch ex As TimeoutException
            sf.Status = "Error: Fajl nije kompletan ili nije pronadjen"
            Return sf
        End Try


        Dim linesList As List(Of String) = fileContent.Split(New String() {Environment.NewLine}, StringSplitOptions.None).ToList()

        Dim fild = linesList.Where(Function(x) x.Contains("field=")).FirstOrDefault
        sf.field = fild.Split("=")(1)

        Dim feror = linesList.Where(Function(x) x.Contains("error=")).FirstOrDefault
        sf.ferror = feror.Split("=")(1)

        Dim inum = linesList.Where(Function(x) x.Contains("InvoiceNumber=")).FirstOrDefault
        sf.InvoiceNumber = inum.Split("=")(1)

        Dim sdcdate = linesList.Where(Function(x) x.Contains("sdcDateTime=")).FirstOrDefault
        sf.sdcDateTime = sdcdate.Split("=")(1)

        Dim icntr = linesList.Where(Function(x) x.Contains("invoiceCounter=")).FirstOrDefault
        sf.invoiceCounter = icntr.Split("=")(1)

        Dim vurl = linesList.Where(Function(x) x.Contains("verificationUrl=")).FirstOrDefault
        sf.verificationUrl = Mid(vurl, 17)

        Dim endfile = linesList.Where(Function(x) x.Contains("*END RECEIPT*")).FirstOrDefault
        If endfile <> "" Then
            sf.Status = "OK"
        Else
            sf.Status = "Fajl ostecen"
        End If
        Return sf

    End Function

    Public Class Suf
        Implements IApiMessage
        Public Property Status As String
        Public Property Prodavnica As Integer
        Public Property Kasa As Integer
        Public Property Broj As Integer
        Public Property field As String
        Public Property ferror As String
        Public Property InvoiceNumber As String
        Public Property sdcDateTime As String
        Public Property invoiceCounter As String
        Public Property verificationUrl As String
        Public Property Iznos As Decimal
        Public Property Bekap As Boolean
        Public Property Refundacija As Boolean
    End Class

End Module
