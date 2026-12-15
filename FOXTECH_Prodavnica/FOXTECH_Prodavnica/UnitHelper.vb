Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Runtime.CompilerServices

Module UnitHelper
    Public Function MmToDip(mm As Double) As Double
        'Return (mm / 25.4) * 96
        ' 96 DPI = 3.7795275591 DIP per mm
        Return mm * 96.0 / 25.4
    End Function

    <Extension()>
    Public Function ToBitmapImage(bitmap As Bitmap) As BitmapImage
        Using memory = New MemoryStream()
            bitmap.Save(memory, ImageFormat.Png)
            memory.Position = 0

            Dim bitmapImage = New BitmapImage()
            bitmapImage.BeginInit()
            bitmapImage.StreamSource = memory
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad
            bitmapImage.EndInit()
            bitmapImage.Freeze()

            Return bitmapImage
        End Using
    End Function
End Module
