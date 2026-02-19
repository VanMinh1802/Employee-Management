using Employee.Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Employee.Infrastructure.Services
{
  public class FileService : IFileService
  {
    private readonly IWebHostEnvironment _environment;

    public FileService(IWebHostEnvironment environment)
    {
      _environment = environment;
    }

    public async Task<string> UploadFileAsync(IFormFile file, string folderName)
    {
      if (file == null || file.Length == 0)
        return string.Empty;

      // 1. Path: wwwroot/uploads/{folderName}
      var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", folderName);
      if (!Directory.Exists(uploadsFolder))
      {
        Directory.CreateDirectory(uploadsFolder);
      }

      // 2. Filename: unique_{original_name}
      var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
      var filePath = Path.Combine(uploadsFolder, fileName);

      // 3. Save
      using (var stream = new FileStream(filePath, FileMode.Create))
      {
        await file.CopyToAsync(stream);
      }

      // 4. Return Relative Path for Frontend (URL)
      // Example: /uploads/avatars/uuid_name.png
      return $"/uploads/{folderName}/{fileName}";
    }
  }
}
