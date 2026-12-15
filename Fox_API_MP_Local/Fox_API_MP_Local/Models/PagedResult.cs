namespace Fox_API_MP_Local.Models
{
	public class PagedResult<T>
	{
		public IEnumerable<T> Items { get; set; }

		public int PageNumber { get; set; }
		public int PageSize { get; set; }

		public int TotalCount { get; set; }
		public int TotalPages { get; set; }

		public bool HasPrevious => PageNumber > 1;
		public bool HasNext => PageNumber < TotalPages;

		public PagedResult(IEnumerable<T> items, int count, int pageNumber, int pageSize)
		{
			Items = items;
			TotalCount = count;
			PageNumber = pageNumber;
			PageSize = pageSize;
			TotalPages = (int)Math.Ceiling(count / (double)pageSize);
		}
	}

}
