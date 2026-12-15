Imports System.Data
Imports System.Reflection
Imports System.Runtime.CompilerServices

Public Module DataExtensions

    <Extension()>
    Public Function ToDataTable(Of T)(ByVal list As List(Of T)) As DataTable
        Dim table As New DataTable()

        ' 1. Use reflection to get all public instance properties of the class
        Dim properties As PropertyInfo() = GetType(T).GetProperties(BindingFlags.Public Or BindingFlags.Instance)

        ' 2. Create columns in the DataTable based on properties
        For Each prop As PropertyInfo In properties
            ' Handle nullable types to avoid errors with empty data
            Dim columnType As Type = prop.PropertyType
            If Nullable.GetUnderlyingType(columnType) IsNot Nothing Then
                columnType = Nullable.GetUnderlyingType(columnType)
            End If

            table.Columns.Add(prop.Name, columnType)
        Next

        ' 3. Populate rows
        For Each item As T In list
            Dim row As DataRow = table.NewRow()
            For Each prop As PropertyInfo In properties
                ' Assign value, or DBNull if the property value is missing
                Dim value As Object = prop.GetValue(item, Nothing)
                row(prop.Name) = If(value, DBNull.Value)
            Next
            table.Rows.Add(row)
        Next

        Return table
    End Function

End Module
