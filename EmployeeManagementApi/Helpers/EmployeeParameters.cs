namespace EmployeeManagementApi.Helpers;

public class EmployeeParameters
{
    //cau hinh mac dinh cho phan trang
    const int maxPageSize = 50;

    public int PageNumber { get; set; } = 1;

    private int _pageSize = 10;

    public int PageSize
    {
        get { return _pageSize; }
        set { _pageSize = (value > maxPageSize) ? maxPageSize : value; }//neu  qua 50 thi chi dua 50
    }

    public string? SearchTerm { get; set; }

    public string? SortBy { get; set; }

    public bool IsAscending { get; set; } = true;

}