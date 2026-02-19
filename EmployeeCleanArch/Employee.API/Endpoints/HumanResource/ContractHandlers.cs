using Employee.API.Common; // ResultUtils
using Employee.Domain.Constants; // ErrorCodes
using Employee.Application.Features.HumanResource.Dtos;
using Employee.Application.Common.Interfaces.Organization.IService; // IContractService
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace Employee.API.Endpoints.HumanResource
{
  public static class ContractHandlers
  {
    // 1. GET PAGED
    public static async Task<IResult> GetPaged(
        [AsParameters] PaginationParams pagination,
        IContractService service)
    {
      var result = await service.GetPagedAsync(pagination);
      return ResultUtils.Success(result, "Retrieved contract list successfully.");
    }

    // 2. GET BY ID
    public static async Task<IResult> GetById(string id, IContractService service)
    {
      var contract = await service.GetByIdAsync(id);
      return ResultUtils.Success(contract);
    }

    // 3. CREATE
    public static async Task<IResult> Create([FromBody] CreateContractDto dto, IContractService service)
    {
      // ℹ️ GHI CHÚ QUAN TRỌNG VỀ LOGIC BA:
      // Handler KHÔNG check logic "Khoảng trống hợp đồng" hay "Ngày hiệu lực".
      // Việc đó Service sẽ làm. Nếu sai logic, Service ném Exception, Middleware sẽ bắt.

      var id = await service.CreateAsync(dto);

      // Trả về 201 Created
      return ResultUtils.Created(id, "Contract created successfully.");
    }

    // 4. UPDATE
    public static async Task<IResult> Update(string id, [FromBody] UpdateContractDto dto, IContractService service)
    {
      // 1. Validate ID khớp (Filter không làm được việc này vì ID nằm trên URL)
      if (id != dto.Id)
      {
        return ResultUtils.Fail(ErrorCodes.InvalidData, "DevLog: URL ID does not match Body ID.");
      }

      // 2. Gọi Service
      await service.UpdateAsync(id, dto);

      return ResultUtils.Success("Contract updated successfully.");
    }

    // 5. DELETE
    public static async Task<IResult> Delete(string id, IContractService service)
    {
      await service.DeleteAsync(id);
      return ResultUtils.Success("Contract deleted successfully.");
    }

    // 6. GET BY EMPLOYEE (Optimized)
    public static async Task<IResult> GetByEmployee(
        string employeeId,
        IContractService service,
        ICurrentUser currentUser)
    {
      Console.WriteLine($"[ContractHandlers] Getting contracts for EmployeeID: {employeeId}");
      try
      {
        // Nếu không phải Admin/HR/Manager, mà lại xem của người khác -> Chặn
        // (Lưu ý: Role check đã làm ở Module, nhưng đây là layer phòng thủ thứ 2 hoặc xử lý logic "self")
        // (Lưu ý: Role check đã làm ở Module, nhưng đây là layer phòng thủ thứ 2 hoặc xử lý logic "self")
        var allowedRoles = new[] { "Admin", "HR", "Manager" };
        var hasRole = allowedRoles.Any(role => currentUser.IsInRole(role));
        var isOwner = currentUser.EmployeeId == employeeId;

        // Nếu không có role quản lý VÀ không phải chính chủ -> Chặn
        if (!hasRole && !isOwner)
        {
          Console.WriteLine($"[ContractHandlers] Access Denied. User {currentUser.UserId} (Emp: {currentUser.EmployeeId}) tried to access contracts of {employeeId}");
          return ResultUtils.Fail(ErrorCodes.Forbidden, "You do not have permission to view these contracts.");
        }

        var result = await service.GetByEmployeeIdAsync(employeeId);
        var list = result.ToList();
        Console.WriteLine($"[ContractHandlers] Found {list.Count} contracts for {employeeId}");

        return ResultUtils.Success(list, "Retrieved employee contracts successfully.");
      }
      catch (Exception ex)
      {
        Console.WriteLine($"[ContractHandlers] ERROR: {ex.Message}");
        Console.WriteLine(ex.StackTrace);
        return ResultUtils.Fail(ErrorCodes.InternalError, $"Internal Error: {ex.Message}");
      }
    }

    // 7. GET MY CONTRACTS (Self-service)
    public static async Task<IResult> GetMyContracts(
        IContractService service,
        ICurrentUser currentUser)
    {
      if (string.IsNullOrEmpty(currentUser.EmployeeId))
      {
        return ResultUtils.Fail("AUTH_UNLINKED", "Tài khoản chưa liên kết nhân viên.");
      }

      var result = await service.GetByEmployeeIdAsync(currentUser.EmployeeId);
      return ResultUtils.Success(result, "Retrieved your contracts successfully.");
    }
  }
}