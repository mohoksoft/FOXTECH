namespace Fox_API_MP_Local.AutoUpdate
{
	public class Manifest
	{
		public string? latestVersion { get; set; }
		public string? package { get; set; }
		public string? checksum { get; set; }
		public bool forceUpdate { get; set; }
	}
}
