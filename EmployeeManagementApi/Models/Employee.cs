using MongoDB.Bson; // for ObjectId
using MongoDB.Bson.Serialization.Attributes;

namespace EmployeeManagementApi.Models;

public class Employee
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    [BsonElement("name")]
    public string Name { get; set; } = null!;
    [BsonElement("full_name")]
    public string FullName { get; set; } = null!;
    [BsonElement("code")]
    public string Code { get; set; } = null!;
    [BsonElement("department")]
    public string Department { get; set; } = null!;
    [BsonElement("salary")]
    public decimal Salary { get; set; }

    [BsonElement("avatar_url")]
    public string? AvatarUrl { get; set; }
}