namespace Fox_API_MP_Local.Models
{
	public class ColumnDefinition
	{
		public string? Name { get; set; }
		public string? DataType { get; set; }
		public bool IsNullable { get; set; } = true;
		public string? DefaultValue { get; set; } // npr "0", "'test'", "GETDATE()"
	}
}
