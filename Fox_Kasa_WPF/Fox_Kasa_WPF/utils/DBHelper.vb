Imports System.Data
Imports System.Data.SqlClient

Public Class DatabaseHelper
    Private Shared ReadOnly connectionString As String = "Server=(localdb)\MSSQLLocalDB;Database=FOXTECH_MP;Integrated Security=True;MultipleActiveResultSets=True"

    ' 🔹 Vraća DataTable (za SELECT upite)
    Public Shared Function ExecuteQuery(query As String, Optional parameters As Dictionary(Of String, Object) = Nothing) As DataTable
        Dim dt As New DataTable()

        Using conn As New SqlConnection(connectionString)
            Using cmd As New SqlCommand(query, conn)
                If parameters IsNot Nothing Then
                    For Each kvp In parameters
                        cmd.Parameters.AddWithValue(kvp.Key, kvp.Value)
                    Next
                End If

                conn.Open()
                Using reader As SqlDataReader = cmd.ExecuteReader()
                    dt.Load(reader)
                End Using
            End Using
        End Using

        Return dt
    End Function

    ' 🔹 Izvršava INSERT, UPDATE, DELETE (ne vraća podatke)
    Public Shared Function ExecuteNonQuery(query As String, Optional parameters As Dictionary(Of String, Object) = Nothing) As Integer
        Using conn As New SqlConnection(connectionString)
            Using cmd As New SqlCommand(query, conn)
                If parameters IsNot Nothing Then
                    For Each kvp In parameters
                        cmd.Parameters.AddWithValue(kvp.Key, kvp.Value)
                    Next
                End If

                conn.Open()
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    ' 🔹 Vraća jednu vrednost (npr. COUNT(*), MAX(...), ID...)
    Public Shared Function ExecuteScalar(query As String, Optional parameters As Dictionary(Of String, Object) = Nothing) As Object
        Using conn As New SqlConnection(connectionString)
            Using cmd As New SqlCommand(query, conn)
                If parameters IsNot Nothing Then
                    For Each kvp In parameters
                        cmd.Parameters.AddWithValue(kvp.Key, kvp.Value)
                    Next
                End If

                conn.Open()
                Return cmd.ExecuteScalar()
            End Using
        End Using
    End Function
End Class
