using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;//thu vien de lam viec voi MongoDB

namespace EmployeeManagementApi.Models
{
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]//dinh danh trong mongoDB

        public string Id { get; set; } = null!;

        [BsonElement("username")]
        public string Username { get; set; } = null!;

        [BsonElement("passwordHash")]
        public byte[] PasswordHash { get; set; } = null!;

        [BsonElement("password_salt")]
        public byte[] PasswordSalt { get; set; } = null!;//chuoi ngau nhien sinh ra cho tung mat khau de tang cuong bao mat

        [BsonElement("role")]
        public string Role { get; set; } = "User";//mac dinh la User, co the thay doi thanh Admin de phan quyen
    }
}
