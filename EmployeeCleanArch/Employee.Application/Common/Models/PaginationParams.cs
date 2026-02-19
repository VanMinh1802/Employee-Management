namespace Employee.Application.Common.Models;

public class PaginationParams
{
  public int? PageNumber { get; set; } = 1;
  public int? PageSize { get; set; } = 20;
  public string? SortBy { get; set; }
  public bool? IsDescending { get; set; } = false;
  public string? SearchTerm { get; set; }
}

