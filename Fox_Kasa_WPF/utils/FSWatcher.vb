Imports System.IO
Imports System.Threading

Module FSWatcher
    Public Class FileWatcherReader
        Private Shared ReadOnly EndMarker As String = "*END RECEIPT*"
        Private Const MaxRetries As Integer = 10
        Private Const RetryDelayMs As Integer = 500

        Public Shared Async Function WaitForCompleteFileAsync(
        filePath As String,
        Optional timeoutSeconds As Integer = 30) As Task(Of String)

            If File.Exists(filePath) Then
                ' Prvo proveri da li je već kompletan
                Dim content = Await TryReadFileWithRetryAsync(filePath)
                If content IsNot Nothing AndAlso content.TrimEnd().EndsWith(EndMarker) Then
                    Return content
                End If
            End If

            Dim tcs = New TaskCompletionSource(Of String)()
            Dim directory = Path.GetDirectoryName(filePath)
            Dim filename = Path.GetFileName(filePath)

            ' Osiguraj da direktorijum postoji
            'If Not directory.Exists(directory) Then
            '    directory.CreateDirectory(directory)
            'End If

            Using watcher = New FileSystemWatcher(directory, filename)
                watcher.NotifyFilter = NotifyFilters.LastWrite Or NotifyFilters.Size Or NotifyFilters.FileName
                watcher.EnableRaisingEvents = True

                Dim cts = New CancellationTokenSource()

                ' Timer za timeout
                If timeoutSeconds > 0 Then
                    cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds))
                End If

                ' Handler za promene u fajlu
                Dim lastReadTime = DateTime.MinValue

                AddHandler watcher.Changed, Async Sub(s, e)
                                                ' Spreči procesiranje sopstvenih događaja
                                                If (DateTime.Now - lastReadTime).TotalMilliseconds < 500 Then Return
                                                lastReadTime = DateTime.Now

                                                Await ProcessFileChange(filePath, tcs)
                                            End Sub

                ' Handler za kreiranje fajla
                AddHandler watcher.Created, Async Sub(s, e)
                                                Await Task.Delay(300) ' Kratka pauza za inicijalno pisanje
                                                Await ProcessFileChange(filePath, tcs)
                                            End Sub

                ' Handler za rename (neki programi prvo pišu u temp pa rename-uju)
                AddHandler watcher.Renamed, Async Sub(s, e)
                                                If e.Name = filename Then
                                                    Await Task.Delay(300)
                                                    Await ProcessFileChange(filePath, tcs)
                                                End If
                                            End Sub

                ' Čekaj na rezultat ili timeout
                Using cts.Token.Register(Sub() tcs.TrySetCanceled())
                    Try
                        Return Await tcs.Task
                    Catch ex As OperationCanceledException
                        'Throw New TimeoutException(
                        '$"Isteklo vreme čekanja ({timeoutSeconds}s) za kompletiranje fajla: {filePath}")
                        MsgBox("Greška pri fiskalizaciji!", MsgBoxStyle.Critical, "Greška")
                    End Try
                End Using
            End Using
        End Function

        Private Shared Async Function ProcessFileChange(filePath As String, tcs As TaskCompletionSource(Of String)) As Task
            Try
                Dim content = Await TryReadFileWithRetryAsync(filePath)
                If content IsNot Nothing AndAlso content.TrimEnd().EndsWith(EndMarker) Then
                    tcs.TrySetResult(content)
                End If
            Catch ex As Exception
                ' Ignoriši greške pri čitanju - fajl možda još nije spreman
                Debug.WriteLine($"Greška pri čitanju fajla: {ex.Message}")
            End Try
        End Function

        Private Shared Async Function TryReadFileWithRetryAsync(filePath As String) As Task(Of String)
            For i As Integer = 0 To MaxRetries - 1
                'Try
                '    Koristi FileShare.ReadWrite da možeš da čitaš dok drugi pišu
                Using fs = New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Using reader = New StreamReader(fs)
                        Return Await reader.ReadToEndAsync()
                    End Using
                End Using
                'Catch ex As IOException When i < MaxRetries - 1
                '    Sačekaj i pokušaj ponovo
                '    Await Task.Delay(RetryDelayMs)
                'Catch ex As FileNotFoundException When i < MaxRetries - 1
                '    Fajl možda još nije kreiran
                '    Await Task.Delay(RetryDelayMs)
                'End Try
            Next

            Return Nothing
        End Function
    End Class
End Module
