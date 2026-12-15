using Microsoft.Data.SqlClient;

namespace Fox_API_MP_Local.Utils
{
	public static class SqlExtensions
	{
		public static decimal GetDecimalSafe(this SqlDataReader r, string col)
			=> r[col] == DBNull.Value ? 0 : Convert.ToDecimal(r[col]);

		public static int GetIntSafe(this SqlDataReader r, string col)
			=> r[col] == DBNull.Value ? 0 : Convert.ToInt32(r[col]);

		public static bool GetBoolSafe(this SqlDataReader r, string col)
			=> r[col] != DBNull.Value && Convert.ToBoolean(r[col]);

		public static string GetStringSafe(this SqlDataReader r, string col)
			=> r[col] == DBNull.Value ? "" : r[col].ToString()!;
	}
}
