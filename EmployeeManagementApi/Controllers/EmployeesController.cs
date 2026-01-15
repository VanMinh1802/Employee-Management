using EmployeeManagementApi.Models;
using EmployeeManagementApi.Services;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using EmployeeManagementApi.Dtos;
using System.Text.Json; // Để chuyển đổi metadata thành chuỗi JSON
using EmployeeManagementApi.Helpers; // Để dùng PagedList và Parameters
using Microsoft.AspNetCore.Authorization;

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
        return Ok(listDto);
    }

    //GET: api/employees/{id}
    [HttpGet("{id:length(24)}")]
    public async Task<ActionResult<EmployeeDto>> Get(string id)
    {
        var employee = await _employeesService.GetAsync(id);
        if (employee is null)
        {
            return NotFound();
        }
        return Ok(_mapper.Map<EmployeeDto>(employee));
    }

    //POST: api/employees
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Post(CreateUpdateEmployeeDto newEmployeeDto)
    {
        var employeeEntity = _mapper.Map<Employee>(newEmployeeDto);
        try
        {
            await _employeesService.CreateAsync(employeeEntity);
        }
        catch(Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        var resultDto = _mapper.Map<EmployeeDto>(employeeEntity);
        return CreatedAtAction(nameof(Get), new { id = resultDto.Id }, resultDto);
    }

    //PUT: api/employees/{id}
    [HttpPut("{id:length(24)}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(string id, CreateUpdateEmployeeDto updatedEmployeeDto)
    {
        var employee = await _employeesService.GetAsync(id);
        if (employee is null)
        {
            return NotFound();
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
            return NotFound();
        }
        await _employeesService.RemoveAsync(id);
        return NoContent();
    }
}