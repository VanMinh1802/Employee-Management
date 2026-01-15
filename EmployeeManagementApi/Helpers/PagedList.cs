namespace EmployeeManagementApi.Helpers;

public class PagedList<T>
{
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    public List<T> Items { get; private set; }

    //co tran truoc hay trang sau hay khoong
    public bool HasPrevious => CurrentPage > 1;
    public bool HasNext => CurrentPage < TotalPages;

    //khoi tao
    public PagedList(List<T> items, int count, int pageNumber, int pageSize)
    {
        TotalCount = count;
        PageSize = pageSize;
        CurrentPage = pageNumber;
        // Ví dụ: Có 15 người, mỗi trang 10 người -> Cần 2 trang (Math.Ceiling làm tròn lên)
        TotalPages = (int)Math.Ceiling(count / (double)pageSize);
        Items = items;
    }

    //ham tao nhanh PagedList
    public static PagedList<T> ToPagedList(List<T> source, int count, int pageNumber, int pageSize)
    {
        return new PagedList<T>(source, count, pageNumber, pageSize);
    }
}