'Imports System.Collections.ObjectModel
'Imports System.Reflection

'Public Class Lista(Of T)
'    Inherits List(Of T)

'    Public Property IzbaciPasivne As Boolean = False
'    Public Property BojenjeRedova As Boolean
'    Public Property CrveniRed As String = ""
'    Public Property HighLightRed As String = ""
'    Public Property VrednostHighLightReda As String = ""
'    Public Property BojaCrvenogReda As Color
'    Public Property PrvaBoja As Color
'    Public Property DrugaBoja As Color
'    Public Property HighLight As Color
'    Public Property KolikoVidljivihRedova As Integer = 5
'    Public Property DinamickaVisina As Boolean = False
'    Public Property FreezIndex As Boolean = True
'    Public Property VrednostCrvenogReda As Boolean = True
'    Public Property KolonaPotrazuje As String = "Potrazuje"
'    Public Property KolonaDuguje As String = "Duguje"
'    Public Property KolonaSaldo As String = "Saldo"
'    Public Property RacunanjeSalda As Boolean = False

'    'Private mGrid As DataGridView
'    'Public Property Grid() As DataGridView
'    '    Get
'    '        Return mGrid
'    '    End Get
'    '    Set(ByVal value As DataGridView)
'    '        mGrid = value
'    '        GridKolone.Clear()
'    '    End Set
'    'End Property

'    'Public Sub New()
'    '    MyBase.New()
'    '    BojaCrvenogReda = Color.FromArgb(255, 192, 192)
'    '    PrvaBoja = Color.FromArgb(255, 255, 224)
'    '    DrugaBoja = Color.FromArgb(224, 224, 224)
'    '    HighLight = Color.FromArgb(255, 255, 128)
'    'End Sub

'    'Private Napunjen As Boolean = False
'    'Private Filterisan As Boolean = False
'    'Private GridKolone As New Collection(Of DataGridViewColumn)
'    'Private Boja As Boolean
'    'Private rsListaFilter As Lista(Of T)

'    Public Function Trazi(Sta As String) As Lista(Of T)
'        Dim kolone = GetPropertyInfoList()
'        Dim Redovi As New List(Of T)
'        For n = 0 To kolone.Count - 1
'            If IsNumeric(Sta) And (kolone(n).Type = Type.GetType("System.Int32")) Then
'                Dim i = n
'                Redovi = Me.Where(Function(x) x.GetType().GetProperty(kolone(i).Name).GetValue(x, Nothing) = Sta).ToList()
'                If Redovi.Count > 0 Then
'                    Exit For
'                End If
'            End If
'            If kolone(n).Type = Type.GetType("System.String") Then
'                Dim i = n
'                Redovi = Me.Where(Function(x) x.GetType().GetProperty(kolone(i).Name).GetValue(x, Nothing).ToString().ToLowerInvariant.Contains(Sta)).ToList()
'                If Redovi.Count > 0 Then
'                    Exit For
'                End If
'            End If
'        Next

'        If Redovi.Count > 0 Then
'            Dim result As New Lista(Of T)
'            For n = 0 To Redovi.Count - 1
'                result.Add(Redovi(n))
'            Next
'            Return result
'        Else
'            Return Nothing
'        End If

'    End Function

'    Public Function Trazi(Sta As String, UGrid As Boolean, Optional Kolona As String = "", Optional Redosled As Collection(Of String) = Nothing, Optional SaLeveStrane As Boolean = False) As Lista(Of T)
'        Dim Redovi As New List(Of T)
'        If Napunjen = True And Filterisan = False Then
'            Filterisan = True
'            If IzbaciPasivne Then
'                Redovi = Me.Where(Function(x) Not x.GetType().GetProperty("Pasivan").GetValue(x, Nothing)).ToList()
'            Else
'                Redovi = Me.ToList()
'            End If
'        End If

'        If Kolona = "" Then
'            If Redosled Is Nothing Then
'                For n = 0 To GetPropertyInfoList().Count - 1
'                    Dim propInfo = GetPropertyInfoList()(n)
'                    If IsNumeric(Sta) And (propInfo.Type = Type.GetType("System.Int32")) And Not Sta.EndsWith("-") Then
'                        Redovi = Me.Where(Function(x) x.GetType().GetProperty(propInfo.Name).GetValue(x, Nothing).ToString() = Sta).ToList()
'                        If Redovi.Count > 0 Then Exit For
'                    End If
'                    If propInfo.Type = Type.GetType("System.String") Then
'                        Dim i = n
'                        If SaLeveStrane Then
'                            Redovi = Me.Where(Function(x) x.GetType().GetProperty(propInfo.Name).GetValue(x, Nothing).ToString().ToLowerInvariant.StartsWith(Sta)).ToList()
'                        Else
'                            Redovi = Me.Where(Function(x) x.GetType().GetProperty(propInfo.Name).GetValue(x, Nothing).ToString().ToLowerInvariant.Contains(Sta)).ToList()
'                        End If
'                        If Redovi.Count > 0 Then Exit For
'                    End If
'                    If propInfo.Type = Type.GetType("System.DateTime") Then
'                        If IsDate(Sta) Then
'                            Dim i = n
'                            Redovi = Me.Where(Function(x) CDate(x.GetType().GetProperty(propInfo.Name).GetValue(x, Nothing)) = CDate(Sta)).ToList()
'                            If Redovi.Count > 0 Then Exit For
'                        End If
'                    End If
'                Next
'            Else
'                Dim SveKolone As String = ""
'                For r = 0 To Redosled.Count - 1
'                    Select Case DajVrstuKolone(Redosled(r))
'                        Case "Numerik"
'                            If (IsNumeric(Sta) And Not Sta.StartsWith("0")) And Not Sta Then
'                                If IzbaciPasivne Then

'                                End If
'                                If Not Filterisan Then
'                                    Filterisan = True
'                                    Me.RemoveAll(Function(x) x.GetType().GetProperty("Pasivan").GetValue(x, Nothing) = True)
'                                End If

'                            End If
'                    End Select
'                Next
'            End If
'        End If

'        If UGrid Then
'            Dim rsResp As Lista(Of T)
'            If Redovi.Count = 0 Then
'                rsResp = New Lista(Of T)
'            Else
'                rsResp = New Lista(Of T)
'                For n = 0 To Redovi.Count - 1
'                    rsResp.Add(Redovi(n))
'                Next
'            End If
'            If RacunanjeSalda Then
'                Dim MedjuSaldo As Double = 0

'                For n = 0 To rsResp.Count - 1
'                    'rsResp(n).Item(KolonaSaldo) = (rsResp(n).Item(KolonaDuguje) - rsResp(n).Item(KolonaPotrazuje)) + MedjuSaldo
'                    'MedjuSaldo += (rsResp(n).Item(KolonaDuguje) - rsResp(n).Item(KolonaPotrazuje))
'                Next
'            End If
'            GridLista(rsResp)
'        End If

'        If Redovi.Count > 0 Then
'            Dim result As New Lista(Of T)
'            For n = 0 To Redovi.Count - 1
'                result.Add(Redovi(n))
'            Next
'            Return result
'        Else
'            Return Nothing
'        End If
'    End Function

'    Public Function GetPropertyInfoList() As List(Of (Name As String, Type As Type))
'        Dim props = GetType(T).GetProperties(BindingFlags.Public Or BindingFlags.Instance)
'        Dim result As New List(Of (String, Type))

'        For Each prop As PropertyInfo In props
'            result.Add((prop.Name, If(Nullable.GetUnderlyingType(prop.PropertyType), prop.PropertyType)))
'        Next

'        Return result
'    End Function

'    Function DajVrstuKolone(Kolona As String) As String
'        Dim Resp As String = ""

'        Dim kolone = GetPropertyInfoList()
'        Dim Redovi As New List(Of T)
'        For n = 0 To kolone.Count - 1
'            If kolone(n).Name = Kolona Then
'                If kolone(n).Type = Type.GetType("System.String") Then
'                    Resp = "Tekst"
'                End If
'                If kolone(n).Type = Type.GetType("System.Int32") Then
'                    Resp = "Numerik"
'                End If
'                If kolone(n).Type = Type.GetType("System.Int64") Then
'                    Resp = "Numerik"
'                End If
'                If kolone(n).Type = Type.GetType("System.DateTime") Then
'                    Resp = "DatumVreme"
'                End If
'            End If
'        Next
'        Return Resp
'    End Function

'    Sub GridLista(rsGrid As Lista(Of T))
'        Dim Sirina As Integer

'        If IsNothing(mGrid.DataSource) = False Then mGrid.DataSource = Nothing

'        If rsGrid.Count = 0 Then
'            Exit Sub
'        End If

'        If KolikoVidljivihRedova > 0 Then Grid.RowCount = KolikoVidljivihRedova
'        mGrid.DataSource = rsGrid

'        For n = 0 To Grid.Columns.Count - 1
'            mGrid.Columns(n).Visible = False
'        Next

'        For n = 0 To GridKolone.Count - 1
'            mGrid.Columns(GridKolone(n).Name).HeaderText = GridKolone(n).HeaderText
'            mGrid.Columns(GridKolone(n).Name).DefaultCellStyle = GridKolone(n).DefaultCellStyle
'            mGrid.Columns(GridKolone(n).Name).Width = GridKolone(n).Width
'            mGrid.Columns(GridKolone(n).Name).Visible = GridKolone(n).Visible
'            mGrid.Columns(GridKolone(n).Name).DisplayIndex = GridKolone(n).DisplayIndex
'            Sirina += mGrid.Columns(GridKolone(n).Name).Width
'        Next

'        If KolikoVidljivihRedova > 0 Then mGrid.Width = Sirina + 60
'        If DinamickaVisina Then
'            If rsGrid.Count < KolikoVidljivihRedova Then
'                mGrid.Height = mGrid.RowTemplate.Height * (rsGrid.Count + 1)
'            Else
'                mGrid.Height = mGrid.RowTemplate.Height * (KolikoVidljivihRedova + 1)
'            End If

'        Else
'            If KolikoVidljivihRedova > 0 Then
'                mGrid.Height = mGrid.RowTemplate.Height * (KolikoVidljivihRedova + 1)
'            End If

'        End If

'        ObojRedove()
'    End Sub

'    Public Sub ObojRedove()
'        For n = 0 To mGrid.RowCount - 1
'            If BojenjeRedova Then
'                If Boja = False Then
'                    mGrid.Rows(n).DefaultCellStyle.BackColor = PrvaBoja
'                    Boja = True
'                Else
'                    mGrid.Rows(n).DefaultCellStyle.BackColor = DrugaBoja
'                    Boja = False
'                End If
'            End If

'            If CrveniRed <> "" Then
'                If mGrid.Rows(n).Cells(CrveniRed).Value = VrednostCrvenogReda Then
'                    mGrid.Rows(n).DefaultCellStyle.BackColor = BojaCrvenogReda
'                End If
'            End If

'            If HighLightRed <> "" Then
'                If mGrid.Rows(n).Cells(HighLightRed).Value.ToString = VrednostHighLightReda Then
'                    mGrid.Rows(n).DefaultCellStyle.BackColor = HighLight
'                End If
'            End If
'        Next
'    End Sub

'    Public Sub DodajKolonuZaGrid(Kolona As DataGridViewColumn)
'        GridKolone.Add(Kolona)
'    End Sub

'End Class
