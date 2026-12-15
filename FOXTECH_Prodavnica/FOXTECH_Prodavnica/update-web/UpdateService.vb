Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports Newtonsoft.Json

Module UpdateApp
    Public Class UpdateService
        Private ReadOnly _apiBaseUrl As String
        Private ReadOnly _appName As String
        Private ReadOnly _httpClient As HttpClient

        Public Sub New(apiBaseUrl As String, appName As String)
            _apiBaseUrl = apiBaseUrl
            _appName = appName
            _httpClient = New HttpClient()
            _httpClient.DefaultRequestHeaders.Add("User-Agent", $"{_appName} Update Checker")
        End Sub

        Public Async Function CheckForUpdatesAsync(currentVersion As Version) As Task(Of UpdateInfo)
            Try
                Dim apiUrl = $"{_apiBaseUrl}/check?currentVersion={currentVersion}&appName={_appName}"

                Using response = Await _httpClient.GetAsync(apiUrl)
                    response.EnsureSuccessStatusCode()
                    Dim content = Await response.Content.ReadAsStringAsync()
                    Return JsonConvert.DeserializeObject(Of UpdateInfo)(content)
                End Using
            Catch ex As Exception
                Debug.WriteLine($"Update check failed: {ex.Message}")
                Return New UpdateInfo With {
                .UpdateAvailable = False
            }
            End Try
        End Function


        '"/download?version=1.1.5&appName=FOXTECH_Prodavnica"
        Public Async Function DownloadAndApplyUpdateAsync(updateInfo As UpdateInfo, Optional progress As IProgress(Of Double) = Nothing) As Task(Of Boolean)
            Try
                Dim tempDir = Path.Combine(Path.GetTempPath(), $"{_appName}_Update")
                Directory.CreateDirectory(tempDir)
                Dim tempFile = Path.Combine(tempDir, $"{_appName}.exe")

                Using response = Await _httpClient.GetAsync(_apiBaseUrl & updateInfo.DownloadUrl, HttpCompletionOption.ResponseHeadersRead)
                    Using stream = Await response.Content.ReadAsStreamAsync()
                        Using fileStream = New FileStream(tempFile, FileMode.Create)
                            Dim totalBytes = If(response.Content.Headers.ContentLength, -1L)
                            Dim bytesRead = 0L
                            Dim buffer = New Byte(8191) {}
                            Dim isMoreToRead = True

                            Do
                                Dim read = Await stream.ReadAsync(buffer, 0, buffer.Length)
                                If read = 0 Then
                                    isMoreToRead = False
                                Else
                                    Await fileStream.WriteAsync(buffer, 0, read)
                                    bytesRead += read

                                    If totalBytes > 0 AndAlso progress IsNot Nothing Then
                                        progress.Report(bytesRead / totalBytes * 100)
                                    End If
                                End If
                            Loop While isMoreToRead
                        End Using
                    End Using
                End Using

                'if (!string.IsNullOrEmpty(updateInfo.Checksum))
                '{
                '	var actualChecksum = CalculateFileChecksum(tempFile);
                '	if (!string.Equals(actualChecksum, updateInfo.Checksum, StringComparison.OrdinalIgnoreCase))
                '		throw new Exception("Checksum verification failed. File may be corrupted.");
                '}

                ApplicationUpdater.ApplyUpdate(tempFile)

                Return True
            Catch
                ' Clean up if something went wrong
                Directory.Delete(Path.Combine(Path.GetTempPath(), $"{_appName}_Update"), True)
                Throw
            End Try
        End Function

        Public Async Function DownloadReleaseNotes(updateInfo As UpdateInfo, Optional progress As IProgress(Of Double) = Nothing) As Task(Of Boolean)
            Try
                Dim tempFile = Path.Combine(My.Application.Info.DirectoryPath, $"ReleaseNotes.txt")

                Using response = Await _httpClient.GetAsync(_apiBaseUrl & updateInfo.DownloadUrl, HttpCompletionOption.ResponseHeadersRead)
                    Using stream = Await response.Content.ReadAsStreamAsync()
                        Using fileStream = New FileStream(tempFile, FileMode.Create)
                            Dim totalBytes = If(response.Content.Headers.ContentLength, -1L)
                            Dim bytesRead = 0L
                            Dim buffer = New Byte(8191) {}
                            Dim isMoreToRead = True

                            Do
                                Dim read = Await stream.ReadAsync(buffer, 0, buffer.Length)
                                If read = 0 Then
                                    isMoreToRead = False
                                Else
                                    Await fileStream.WriteAsync(buffer, 0, read)
                                    bytesRead += read

                                    If totalBytes > 0 AndAlso progress IsNot Nothing Then
                                        progress.Report(bytesRead / totalBytes * 100)
                                    End If
                                End If
                            Loop While isMoreToRead
                        End Using
                    End Using
                End Using

                Return True
            Catch
                ' Clean up if something went wrong
                Directory.Delete(Path.Combine(Path.GetTempPath(), $"{_appName}_Update"), True)
                Throw
            End Try
        End Function

        ' Novosti (ReleaseNotes.txt) sa FTP-a, u pozadini, da program ne zastane.
        ' Prvo pasivni rezim (radi iza rutera / zastitnog zida), pa aktivni; svaki pokusaj najvise 15 s.
        ' Vraca Nothing ako je uspelo, inace opis greske (ne baca izuzetak).
        Public Async Function DownloadReleaseNotesAsync(Username As String, Password As String, appName As String) As Task(Of String)
            Dim greska As String = Nothing
            For Each pasivno In {True, False}
                greska = Await Task.Run(Function() PreuzmiReleaseNotes(Username, Password, appName, pasivno))
                If greska Is Nothing Then Return Nothing
            Next
            Return greska
        End Function

        Private Function PreuzmiReleaseNotes(Username As String, Password As String, appName As String, pasivno As Boolean) As String
            Dim privremeni As String = Nothing
            Try
                Dim cilj = Path.Combine(My.Application.Info.DirectoryPath, "ReleaseNotes.txt")
                privremeni = cilj & ".preuzimanje"
                Dim request = CType(WebRequest.Create("ftp://185.190.153.249:21/" & appName & "/ReleaseNotes.txt"), FtpWebRequest)
                request.Method = WebRequestMethods.Ftp.DownloadFile
                request.Credentials = New NetworkCredential(Username, Password)
                request.UsePassive = pasivno
                request.UseBinary = True
                request.EnableSsl = False
                request.Timeout = 15000
                request.ReadWriteTimeout = 15000

                Using response = CType(request.GetResponse(), FtpWebResponse)
                    Using responseStream = response.GetResponseStream()
                        Using fileStream As New FileStream(privremeni, FileMode.Create)
                            responseStream.CopyTo(fileStream)
                        End Using
                    End Using
                End Using
                ' stari fajl se menja tek kad je novi ceo preuzet
                If File.Exists(cilj) Then File.Delete(cilj)
                File.Move(privremeni, cilj)
                Return Nothing
            Catch ex As WebException
                Dim ftpOdgovor = TryCast(ex.Response, FtpWebResponse)
                Return If(ftpOdgovor IsNot Nothing, ftpOdgovor.StatusDescription, ex.Message)
            Catch ex As Exception
                Return ex.Message
            Finally
                Try
                    If privremeni IsNot Nothing AndAlso File.Exists(privremeni) Then File.Delete(privremeni)
                Catch
                End Try
            End Try
        End Function

        Public Sub DownloadReleaseNotes(Username As String, Password As String, appName As String)
            Dim fileName = "ReleaseNotes.txt"
            Dim ftp = "ftp://185.190.153.249:21"
            Dim ftpFolder = "/" & appName & "/"
            Try
                Dim request As FtpWebRequest = CType(WebRequest.Create(ftp & ftpFolder & fileName), FtpWebRequest)
                request.Method = WebRequestMethods.Ftp.DownloadFile

                request.Credentials = New NetworkCredential(Username, Password)
                request.UsePassive = False
                request.UseBinary = True
                request.EnableSsl = False

                If File.Exists(My.Application.Info.DirectoryPath & "\ReleaseNotes.txt") Then File.Delete(My.Application.Info.DirectoryPath & "\ReleaseNotes.txt")

                Dim response As FtpWebResponse = CType(request.GetResponse(), FtpWebResponse)
                Using responseStream As Stream = response.GetResponseStream()
                    Using fileStream As Stream = New FileStream(My.Application.Info.DirectoryPath & "\ReleaseNotes.txt", FileMode.CreateNew)
                        responseStream.CopyTo(fileStream)
                    End Using
                End Using
            Catch ex As WebException
                Throw New Exception(TryCast(ex.Response, FtpWebResponse).StatusDescription)
            End Try
        End Sub


        'Private Function CalculateFileChecksum(filePath As String) As String
        '    Using sha256 = sha256.Create()
        '        Using stream = File.OpenRead(filePath)
        '            ' Replace ComputeHashAsync with ComputeHash as SHA256 does not have an async method.  
        '            Dim hashBytes = sha256.ComputeHash(stream)
        '            Return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant()
        '        End Using
        '    End Using
        'End Function
    End Class

    ' Update to match the API response:
    Public Class UpdateInfo
        Public Property UpdateAvailable As Boolean
        Public Property CurrentVersion As String
        Public Property LatestVersion As String
        Public Property IsMandatory As Boolean
        Public Property ReleaseNotes As String
        Public Property DownloadUrl As String
        Public Property PublishedDate As Date
        Public Property FileSize As Long
        Public Property Checksum As String
    End Class

    Public Class UpdateCheckResult
        Public Property UpdateAvailable As Boolean
        Public Property UpdateInfo As UpdateInfo
        Public Property ErrorMessage As String
    End Class

    Public Class ApplicationUpdater
        Public Shared Sub ApplyUpdate(newVersionPath As String)
            Try
                Dim currentExePath = Process.GetCurrentProcess().MainModule.FileName
                Dim currentDir = Path.GetDirectoryName(currentExePath)
                Dim currentExeName = Path.GetFileName(currentExePath)
                Dim backupExePath = Path.Combine(currentDir, $"{currentExeName}.bak")

                ' Step 1: Rename current executable to .bak
                If File.Exists(backupExePath) Then File.Delete(backupExePath)

                File.Move(currentExePath, backupExePath)

                ' Step 2: Copy new version
                File.Copy(newVersionPath, currentExePath, True)

                ' Step 3: Prepare restart command
                Dim startInfo = New ProcessStartInfo With {
    .FileName = currentExePath,
    .UseShellExecute = True,
    .Arguments = "--updated" ' Optional flag to handle post-update
}

                ' Step 4: Start new version and exit current
                Process.Start(startInfo)
                End
            Catch ex As Exception
                MessageBox.Show($"Update failed: {ex.Message}")
                ' Here you could attempt to restore from backup
            End Try
        End Sub
    End Class

End Module
