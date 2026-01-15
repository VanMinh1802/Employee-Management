using MongoDB.Driver;
using EmployeeManagementApi.Models; //Su dung cac model vua tao
using Microsoft.Extensions.Options;// doc cau hinh tu appsettings.json
using EmployeeManagementApi.Helpers;
using MongoDB.Bson;

namespace EmployeeManagementApi.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IMongoCollection<Employee> _employeesCollection;//dai dien cho bang chua nhan vien trong MongoDB

    //constructor
    public EmployeeService(IOptions<EmployeeDatabaseSettings> employeeDatabaseSettings)
    {
        //tao ket noi den MongoDB server
        var mongoClient = new MongoClient(employeeDatabaseSettings.Value.ConnectionString);

        //Lay database
        var mongoDatabase = mongoClient.GetDatabase(employeeDatabaseSettings.Value.DatabaseName);

        //Lay collection
        _employeesCollection = mongoDatabase.GetCollection<Employee>(employeeDatabaseSettings.Value.EmployeesCollectionName);
    }

    //get all employees
    public async Task<PagedList<Employee>> GetAsync(EmployeeParameters parameters)
    {
        //filtering
        var builder = Builders<Employee>.Filter;
        var filter = builder.Empty; //mac dinh la lay het

        //Neu nguoi dung co gutu khoa tim kiem
        if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
        {
            var searchRegex = new BsonRegularExpression(parameters.SearchTerm, "i"); // "i" de khong phan biet hoa thuong

            //tim ten, ho ten hoa ma nhan vien
            filter = builder.Or(
                builder.Regex(e => e.Name, searchRegex),
                builder.Regex(e => e.FullName, searchRegex),
                builder.Regex(e => e.Code, searchRegex)
                );
        }

        //Sap xep
        var sortBuilder = Builders<Employee>.Sort;
        SortDefinition<Employee> sort;

        if (string.IsNullOrEmpty(parameters.SortBy))
        {
            sort = sortBuilder.Ascending(x => x.Name); // Mặc định A-Z theo tên
        }
        else
        {
            // Nếu user gửi "Salary" và IsAscending = false -> Sắp xếp lương giảm dần
            sort = parameters.IsAscending
                ? sortBuilder.Ascending(parameters.SortBy)
                : sortBuilder.Descending(parameters.SortBy);
        }

        //Thuc thi truy van
        // 1. Đếm tổng số bản ghi thỏa mãn điều kiện Filter (để tính tổng số trang)
        // Ví dụ: Tìm "Hùng" có 50 người, dù ta chỉ lấy trang 1 (10 người) nhưng phải biết tổng là 50.
        var totalCount = await _employeesCollection.CountDocumentsAsync(filter);

        // 2. Lấy dữ liệu phân trang
        var employees = await _employeesCollection.Find(filter)
            .Sort(sort)
            .Skip((parameters.PageNumber - 1) * parameters.PageSize) // Công thức nhảy trang
            .Limit(parameters.PageSize) // Chỉ lấy đúng số dòng yêu cầu
            .ToListAsync();

        //ĐÓNG GÓI VÀ TRẢ VỀ
        return PagedList<Employee>.ToPagedList(employees, (int)totalCount, parameters.PageNumber, parameters.PageSize);

    }

    //get employee by id
    public async Task<Employee?> GetAsync(string id) => await _employeesCollection.Find(x => x.Id == id).FirstOrDefaultAsync();

    //create employee
    public async Task CreateAsync(Employee employee)
    {
        //Kiem tra ma nhan vien da ton tai chua
        var existingParams = await _employeesCollection.Find(x => x.Code == employee.Code).FirstOrDefaultAsync();
        if (existingParams != null)
        {
            throw new Exception($"Employee with code {employee.Code} already exists.");
        }
        await _employeesCollection.InsertOneAsync(employee);
    }

    //update employee
    public async Task UpdateAsync(string id, Employee updatedEmployee) => await _employeesCollection.ReplaceOneAsync(x => x.Id == id, updatedEmployee);

    //delete employee
    public async Task RemoveAsync(string id) => await _employeesCollection.DeleteOneAsync(x => x.Id == id);
}