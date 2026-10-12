Imports System.Net.Http
Imports System.Text
Imports DataGridExtensions

Public Class ReportsFront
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
    Public Property txtSearch As TextBox

    Public GrdStavke As New DataGrid()
    Public txtSQL As New TextBlock

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdSrednji.Children.Clear()
        sPanel.Background = Brushes.White
        modulGrid.Children.Clear()
        txtSearch.Width = 900

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Izveštaji", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        GrdStavke = New DataGrid With {
            .Name = "GrdStavke",
            .AutoGenerateColumns = True,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Extended,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 140, 1, 1),
            .RowHeight = 20
        }
        DataGridFilter.SetIsAutoFilterEnabled(GrdStavke, True)

        mainPanel.Children.Add(GrdStavke)

        txtSQL = New TextBlock With {
            .FontSize = 12,
            .Margin = New Thickness(1, 1, 1, 1),
            .VerticalAlignment = VerticalAlignment.Top,
            .Visibility = Visibility.Visible,
            .Background = Brushes.White,
            .Height = 130,
            .TextWrapping = TextWrapping.Wrap
            }
        mainPanel.Children.Add(txtSQL)
    End Sub


End Class
