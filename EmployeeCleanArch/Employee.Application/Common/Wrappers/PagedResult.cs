namespace Employee.Application.Common.Wrappers
{
    public class PagedResult<T>
    {
        public List<T> Data { get; set; }      // Dữ liệu chính (VD: Danh sách 10 nhân viên)
        public long TotalRecords { get; set; } // Tổng số bản ghi trong DB (để tính số trang)
        public int PageIndex { get; set; }     // Trang hiện tại
        public int PageSize { get; set; }      // Kích thước trang

        public PagedResult(List<T> data, long totalRecords, int pageIndex, int pageSize)
        {
            Data = data;
            TotalRecords = totalRecords;
            PageIndex = pageIndex;
            PageSize = pageSize;
        }
    }
}
