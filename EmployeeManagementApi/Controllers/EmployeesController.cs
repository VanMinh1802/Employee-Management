using EmployeeManagementApi.Models;
using EmployeeManagementApi.Services;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using EmployeeManagementApi.Dtos;
using System.Text.Json; // Để chuyển đổi metadata thành chuỗi JSON
using EmployeeManagementApi.Helpers; // Để dùng PagedList và Parameters
using Microsoft.AspNetCore.Authorization;
using EmployeeManagementApi.Wrappers;


namespace EmployeeManagementApi.Controllers;

[Authorize]
[ApiController]//api controller
[Route("api/[controller]")]//duong dan API

public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeesService;//dai dien cho EmployeeService

    private readonly IMapper _mapper;

    public EmployeesController(IEmployeeService employeesService, IMapper mapper)
    {
        _employeesService = employeesService;
        _mapper = mapper;
    }

    //GET: api/employees
    [HttpGet]
    // [FromQuery] nghĩa là lấy tham số từ dấu ? trên URL
    public async Task<ActionResult<List<EmployeeDto>>> Get([FromQuery] EmployeeParameters parameters)
    {
        // 1. Gọi Service để lấy dữ liệu đã phân trang
        var pagedList = await _employeesService.GetAsync(parameters);

        // 2. Chuyển đổi Entity sang DTO (như bài trước)
        var listDto = _mapper.Map<List<EmployeeDto>>(pagedList.Items);

        // 3. Tạo một cái nhãn ghi thông tin trang (Metadata)
        var paginationMetadata = new
        {
            pagedList.TotalCount,
            pagedList.PageSize,
            pagedList.CurrentPage,
            pagedList.TotalPages,
            pagedList.HasNext,
            pagedList.HasPrevious
        };

        // 4. Gắn cái nhãn này vào HEADER của phản hồi (Response Header)
        // Frontend sẽ đọc Header này để biết cần vẽ bao nhiêu trang
        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(paginationMetadata, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));

        // 5. Trả về danh sách nhân viên (Body chỉ chứa data, Header chứa thông tin trang)
        return Ok(new ApiResponse<List<EmployeeDto>>(listDto, "Thay thong tin thanh cong", 200));
    }

    //GET: api/employees/{id}
    [HttpGet("{id:length(24)}")]
    public async Task<ActionResult<EmployeeDto>> Get(string id)
    {
        var employee = await _employeesService.GetAsync(id);
        if (employee is null)
        {
            return NotFound(new ApiResponse<EmployeeDto>("Khong tim thay nhan vien nao", 404));
        }
        var data = _mapper.Map<EmployeeDto>(employee);
        return Ok(new ApiResponse<EmployeeDto>(data, "Thay thong tin thanh cong", 200));
    }

    //POST: api/employees
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Post(CreateUpdateEmployeeDto newEmployeeDto)
    {
        //Map du lieu tu DTO sang Entity
        var employeeEntity = _mapper.Map<Employee>(newEmployeeDto);

        //goi service de them moi, neu co loi middleware se tu bat loi
        await _employeesService.CreateAsync(employeeEntity);


        var resultDto = _mapper.Map<EmployeeDto>(employeeEntity);
        return CreatedAtAction(nameof(Get), new { id = resultDto.Id }, new ApiResponse<EmployeeDto>(resultDto, "Tao moi nhan vien thanh cong", 201));
    }

    //PUT: api/employees/{id}
    [HttpPut("{id:length(24)}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(string id, CreateUpdateEmployeeDto updatedEmployeeDto)
    {
        var employee = await _employeesService.GetAsync(id);
        if (employee is null)
        {
            return NotFound(new ApiResponse<EmployeeDto>("Khong tim thay nhan vien nao", 404));
        }

        _mapper.Map(updatedEmployeeDto, employee);

        await _employeesService.UpdateAsync(id, employee);
        return NoContent();
    }

    //DELETE: api/employees/{id}
    [HttpDelete("{id:length(24)}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string id)
    {
        var employee = await _employeesService.GetAsync(id);
        if (employee is null)
        {
            return NotFound(new ApiResponse<EmployeeDto>("Khong tim thay nhan vien nao", 404));
        }
        await _employeesService.RemoveAsync(id);
        return NoContent();
    }

    //update avatar
    [HttpPost("upload-avatar")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UploadAvatar(IFormFile file)
    {
        //kiem tra xem nguoi dung co gui file khong hay co gui 1 file rong khong, tranh xu ly thua thai hoac gay loi neu khong co gia tri
        if (file == null || file.Length == 0)
        {
            return BadRequest(new ApiResponse<string>("Vui lòng chọn file", 400));
        }

        // Kiểm tra kích thước file (giới hạn 5MB)
        const long maxFileSize = 5 * 1024 * 1024; // 5MB
        if (file.Length > maxFileSize)
        {
            return BadRequest(new ApiResponse<string>("File size cannot exceed 5MB", 403));
        }

        //tao danh sach duoi file
        var allowedExtensions = new List<string> { ".jpg", ".jpeg", ".png", ".gif" };
        //lay duoi file cua nguoi dung gui len
        var fileExtension = Path.GetExtension(file.FileName).ToLower();
        //kiem tra duoi file co nam trong danh sach, chan cac file khong phai hinh anh hay co chua ma doc
        if (!allowedExtensions.Contains(fileExtension))
        {
            return BadRequest(new ApiResponse<string>("cac file nay khong phai hinh anh", 403));
        }


        //dat ten file, dat chuoi duy nhat de tranh trung ten file
        var fileName = $"{Guid.NewGuid()}{fileExtension}";

        //xac dinh duong dan luu file
        var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "avatar");

        //kiem tra thu muc co ton tai khong, neu khong thi tao moi
        if (!Directory.Exists(uploadFolder))
        {
            Directory.CreateDirectory(uploadFolder);
        }


        //Luu file
        var filePath = Path.Combine(uploadFolder, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        //cap nhat AvatarUrl cua Employee
        var urlPath = $"/images/avatar/{fileName}";
        //tra ve ket qua
        return Ok(new ApiResponse<object>(new { path = urlPath }, "Upload ảnh thành công", 200));
    }
}