

Imports System.IO
Imports DataGridExtensions
Imports DotNetDBF
Imports ZXing.OneD
Public Class PrometFront
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property grdSrednji As Grid
    Public Property mainPanel As Grid
    Public Property borderPreview As Border
    Public Property contentPreview As ContentControl
    Public Property Stavke As List(Of Promet)
    Public Property prometzaperiod As New List(Of PrometPeriod)
    Public Property pProdavnica As Integer
    Public Property pKasa As Integer
    Public Property prozor As Window

    Public GrdStavke As New DataGrid()
    Private datumOD As String = Now.ToString("yyyy-MM-dd")
    Private datumDO As String
    Public DatDatumOd As New DatePicker
    Public DatDatumDo As New DatePicker


    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdSrednji.Children.Clear()
        sPanel.Background = Brushes.White
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Promet", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        GrdStavke = New DataGrid With {
            .Name = "GrdStavke",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Extended,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }

        mainPanel.Children.Add(GrdStavke)

        DatDatumOd = New DatePicker With {
            .Name = "DtpDatumOd",
            .Margin = New Thickness(170, 50, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 200,
            .SelectedDate = DateTime.Now,
            .SelectedDateFormat = DatePickerFormat.Short
        }
        AddHandler DatDatumOd.SelectedDateChanged, AddressOf DatumOdPromenjen
        grdSrednji.Children.Add(DatDatumOd)

        DatDatumDo = New DatePicker With {
            .Name = "DtpDatumDo",
            .Margin = New Thickness(400, 50, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 200,
            .SelectedDate = DateTime.Now,
            .SelectedDateFormat = DatePickerFormat.Short
        }
        AddHandler DatDatumDo.SelectedDateChanged, AddressOf DatumDoPromenjen
        grdSrednji.Children.Add(DatDatumDo)

        DBGridKolonePrometZaDan()

        Dim cmdPregledZaDan As Button = (New Taster()).DajTasterVeci("cmdPregledZaDan", Recnik.DajRec("Za dan", Kineski), Recnik.DajRec("Pregled prometa za dan", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdPregledZaDan_Click, 200)
        modulGrid.Children.Add(cmdPregledZaDan)

        Dim cmdPregledZaPeriod As Button = (New Taster()).DajTasterVeci("cmdPregledZaPeriod", Recnik.DajRec("Za period", Kineski), Recnik.DajRec("Pregled prometa za period", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdPregledZaPeriod_Click, 270)
        modulGrid.Children.Add(cmdPregledZaPeriod)

        Dim cmdProdajaDBF As Button = (New Taster()).DajTasterVeci("cmdProdajaDBF", Recnik.DajRec("Prodaja DBF", Kineski), Recnik.DajRec("Pregled prodaje DBF", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdProdajaDBF_Click, 340)
        modulGrid.Children.Add(cmdProdajaDBF)

    End Sub

    Private Sub DBGridKolonePrometZaDan()

        GrdStavke.Columns.Clear()
        GrdStavke.Visibility = Visibility.Visible
        GrdStavke.AutoGenerateColumns = False
        GrdStavke.RowHeight = 20


        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Kasa", Kineski),
            .Binding = New Binding("Kasa"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumn)


        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim znfBinding As New Binding("ZbirNeFiskalizovano") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim znfColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("- fiskalizovano", Kineski),
            .Binding = znfBinding,
            .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(znfColumn)


        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim zfBinding As New Binding("ZbirFiskalizovano") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim zfColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Fiskalizovano", Kineski),
            .Binding = zfBinding,
            .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(zfColumn)

        Dim uzkBinding As New Binding("UkupnoZaKasu") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim uzkColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Ukupno po kasi", Kineski),
            .Binding = uzkBinding,
            .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(uzkColumn)

    End Sub

    Private Sub DBGridKolonePrometZaPeriod()

        GrdStavke.Columns.Clear()
        GrdStavke.Visibility = Visibility.Visible
        GrdStavke.AutoGenerateColumns = False
        GrdStavke.RowHeight = 20


        Dim idColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Sifra", Kineski),
         .Binding = New Binding("Sifra"),
         .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
     }
        GrdStavke.Columns.Add(idColumn)

        Dim idColumnNS As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Naziv srpski", Kineski),
         .Binding = New Binding("NazivSrpski"),
         .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
     }
        GrdStavke.Columns.Add(idColumnNS)

        Dim idColumnNK As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Naziv kineski", Kineski),
         .Binding = New Binding("NazivKineski"),
         .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel)
     }
        GrdStavke.Columns.Add(idColumnNK)


        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim znfBinding As New Binding("UlazPrePerioda") With {
         .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
     }

        Dim znfColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Predhodno stanje", Kineski),
         .Binding = znfBinding,
         .Width = New DataGridLength(120, DataGridLengthUnitType.Pixel),
         .ElementStyle = rightAlignStyle
     }

        GrdStavke.Columns.Add(znfColumn)

        Dim lokacijaPredhodnogStanjaColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Lokacija PS", Kineski),
         .Binding = New Binding("LokacijaPrePerioda"),
         .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
     }

        GrdStavke.Columns.Add(lokacijaPredhodnogStanjaColumn)

        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim prBinding As New Binding("ProdajaPrePerioda") With {
         .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
     }

        Dim prColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Predhodna prodaja", Kineski),
         .Binding = prBinding,
         .Width = New DataGridLength(120, DataGridLengthUnitType.Pixel),
         .ElementStyle = rightAlignStyle
     }

        GrdStavke.Columns.Add(prColumn)

        Dim zfBinding As New Binding("UlazUPeriodu") With {
         .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
     }

        Dim zfColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Suma ulaza", Kineski),
         .Binding = zfBinding,
         .Width = New DataGridLength(120, DataGridLengthUnitType.Pixel),
         .ElementStyle = rightAlignStyle
     }

        GrdStavke.Columns.Add(zfColumn)

        Dim lokacijaStanjaUPerioduColumn As New DataGridTextColumn With {
             .Header = Recnik.DajRec("Lokacija ulaza", Kineski),
             .Binding = New Binding("LokacijaUPeriodu"),
             .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
     }

        GrdStavke.Columns.Add(lokacijaStanjaUPerioduColumn)

        Dim uzkBinding As New Binding("ProdajaUPeriodu") With {
         .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
     }

        Dim uzkColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Prodaja", Kineski),
         .Binding = uzkBinding,
         .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
         .ElementStyle = rightAlignStyle
     }

        GrdStavke.Columns.Add(uzkColumn)

        Dim uzkBindingIznos As New Binding("IznosUPeriodu") With {
         .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
     }

        Dim uzkIznosColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Prodaja iznos", Kineski),
         .Binding = uzkBindingIznos,
         .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
         .ElementStyle = rightAlignStyle
     }

        GrdStavke.Columns.Add(uzkIznosColumn)

        Dim uzpBinding As New Binding("Stanje") With {
         .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
     }

        Dim uzpColumn As New DataGridTextColumn With {
         .Header = Recnik.DajRec("Stanje", Kineski),
         .Binding = uzpBinding,
         .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
         .ElementStyle = rightAlignStyle
     }

        GrdStavke.Columns.Add(uzpColumn)

    End Sub

    Private Sub DBGridKoloneProdajaZaPeriod()

        GrdStavke.Columns.Clear()
        GrdStavke.Visibility = Visibility.Visible
        GrdStavke.AutoGenerateColumns = False
        GrdStavke.RowHeight = 20

        Dim idColumnSifra As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Sifra", Kineski),
            .Binding = New Binding("Sifra"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumnSifra)

        Dim idColumnNazivSrpski As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv srpski", Kineski),
            .Binding = New Binding("NazivSrpski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumnNazivSrpski)

        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim uzkBinding As New Binding("ProdajaKolicina") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim uzkColumnProdaja As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Kolicina", Kineski),
            .Binding = uzkBinding,
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(uzkColumnProdaja)

        Dim uzkBindingIznos As New Binding("ProdajaIznos") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim uzkIznosColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Iznos", Kineski),
            .Binding = uzkBindingIznos,
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(uzkIznosColumn)

    End Sub

    Private Sub DBGridKoloneLager()

        GrdStavke.Columns.Clear()
        GrdStavke.Visibility = Visibility.Visible
        GrdStavke.AutoGenerateColumns = False
        GrdStavke.RowHeight = 20

        Dim idColumnSifra As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Sifra", Kineski),
            .Binding = New Binding("Sifra"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumnSifra)

        Dim idColumnNazivSrpski As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv srpski", Kineski),
            .Binding = New Binding("NazivSrpski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumnNazivSrpski)

        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim zfBinding As New Binding("SumaUlaza") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim zfColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Suma ulaza", Kineski),
            .Binding = zfBinding,
            .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(zfColumn)

        Dim uzkBinding As New Binding("ProdajaKolicina") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim uzkColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Prodaja", Kineski),
            .Binding = uzkBinding,
            .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(uzkColumn)

        Dim uzpBinding As New Binding("Stanje") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim uzpColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Stanje", Kineski),
            .Binding = uzpBinding,
            .Width = New DataGridLength(150, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(uzpColumn)
    End Sub

    Public Sub DatumOdPromenjen(sender As Object, e As SelectionChangedEventArgs)

        Dim selectedDate As DateTime? = DatDatumOd.SelectedDate
        If selectedDate.HasValue Then
            datumOD = selectedDate.Value.ToString("yyyy-MM-dd")
        Else
            datumOD = DateTime.Now.ToString("yyyy-MM-dd")
        End If
        'PrometZaDatum(If(selectedDate.HasValue, selectedDate.Value, DateTime.Now))
    End Sub

    Public Sub DatumDoPromenjen(sender As Object, e As SelectionChangedEventArgs)

        Dim selectedDate As DateTime? = DatDatumDo.SelectedDate
        If selectedDate.HasValue Then
            datumDO = selectedDate.Value.ToString("yyyy-MM-dd")
        Else
            datumDO = DateTime.Now.ToString("yyyy-MM-dd")
        End If
        'PrometZaDatum(If(selectedDate.HasValue, selectedDate.Value, DateTime.Now))
    End Sub

    Public Async Sub PrometZaDatum(datum As DateTime)
        Dim prometzaperiod As New List(Of Promet)

        prometzaperiod = Await DajDnevniPromet(pProdavnica, datum.ToString("yyyy-MM-dd"))

        DBGridKolonePrometZaDan()

        datumDO = DateTime.Now.ToString("yyyy-MM-dd")

        GrdStavke.ItemsSource = prometzaperiod
    End Sub

    Public Sub cmdPregledZaDan_Click(sender As Object, e As RoutedEventArgs)

        PrometZaDatum(datumOD)
    End Sub

    Public Async Sub cmdPregledZaPeriod_Click(sender As Object, e As RoutedEventArgs)
        prozor.Cursor = Cursors.Wait
        prometzaperiod = Await DajPeriodicniPromet(pProdavnica, datumOD, DateAdd("d", 1, CDate(datumDO)).ToString("yyyy-MM-dd"))

        DBGridKolonePrometZaPeriod()

        GrdStavke.ItemsSource = prometzaperiod

        prozor.Cursor = Cursors.Arrow
    End Sub

    Public Async Sub cmdProdajaDBF_Click(sender As Object, e As RoutedEventArgs)
        prozor.Cursor = Cursors.Wait
        Dim prometDBF As New List(Of PrometDBF)

        prometDBF = Await DajProdajuDBF(pProdavnica, datumOD, DateAdd("d", 1, CDate(datumDO)).ToString("yyyy-MM-dd"))

        ExportPrometDBF(prometDBF)

        prozor.Cursor = Cursors.Arrow

        MsgBox(Recnik.DajRec("DBF fajl je uspešno kreiran.", Kineski), MsgBoxStyle.Information, Recnik.DajRec("Informacija", Kineski))
    End Sub

    Public Sub ExportPrometDBF(promet As List(Of PrometDBF))

        If String.IsNullOrWhiteSpace(LokacijaProdajaDBF) Then
            Throw New ArgumentException("Lokacija DBF fajla nije definisana.")
        End If

        ' Lokacija može biti putanja do foldera ili do fajla.
        Dim folder As String = LokacijaProdajaDBF
        Dim fajl As String

        If Path.HasExtension(LokacijaProdajaDBF) Then
            folder = Path.GetDirectoryName(LokacijaProdajaDBF)
            fajl = LokacijaProdajaDBF
        Else
            fajl = Path.Combine(folder, "Promet" & Now.ToString("yyyyMMddHHmmss") & ".dbf")
        End If

        If String.IsNullOrWhiteSpace(folder) Then
            folder = AppDomain.CurrentDomain.BaseDirectory
        End If

        Directory.CreateDirectory(folder)

        Using fs As New FileStream(fajl, FileMode.Create, FileAccess.Write)
            Dim writer As New DBFWriter(fs)

            writer.Fields = {
                New DBFField("PRODAVNICA", NativeDbType.Numeric, 6, 0),
                New DBFField("KASA", NativeDbType.Numeric, 6, 0),
                New DBFField("BROJ", NativeDbType.Numeric, 10, 0),
                New DBFField("DATUM", NativeDbType.Date),
                New DBFField("SIFRAART", NativeDbType.Numeric, 10, 0),
                New DBFField("NAZIVART", NativeDbType.Char, 100),
                New DBFField("KOLICINA", NativeDbType.Numeric, 14, 3),
                New DBFField("CENA", NativeDbType.Numeric, 14, 2),
                New DBFField("RABAT", NativeDbType.Numeric, 8, 2),
                New DBFField("PRODCENA", NativeDbType.Numeric, 14, 2),
                New DBFField("IZNOS", NativeDbType.Numeric, 14, 2),
                New DBFField("FISKALIZ", NativeDbType.Logical)
            }

            For Each p As PrometDBF In promet
                writer.WriteRecord(
                    p.Prodavnica,
                    p.Kasa,
                    p.Broj,
                    p.Datum,
                    p.SifraArtikla,
                    If(p.NazivArtikla, String.Empty),
                    p.Kolicina,
                    p.Cena,
                    p.Rabat,
                    p.ProdajnaCena,
                    p.Iznos,
                    p.Fiskalizovano
                )
            Next

            writer.Write(fs)
        End Using

    End Sub
End Class
