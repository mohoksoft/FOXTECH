using Fox_API_MP_Local.Models;
using Microsoft.EntityFrameworkCore;


namespace Fox_API_MP_Local.Extensions
{
	public static class PaginationExtensions
	{
		public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
			this IQueryable<T> query,
			int pageNumber,
			int pageSize)
		{
			var count = await query.CountAsync();

			var items = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync();

			return new PagedResult<T>(items, count, pageNumber, pageSize);
		}
	}

}
