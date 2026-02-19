using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Bson.Serialization.Serializers;
using Employee.Domain.Entities.Common;

namespace Employee.Infrastructure.data.Configurations
{
    public static class MongoClassMapConfig
    {
        public static void Configure()
        {
            // 1. Cấu hình chung cho BaseEntity (Áp dụng cho TOÀN BỘ các bảng)
            if (!BsonClassMap.IsClassMapRegistered(typeof(BaseEntity)))
            {
                BsonClassMap.RegisterClassMap<BaseEntity>(cm =>
                {
                    cm.AutoMap();
                    cm.SetIgnoreExtraElements(true); // Quan trọng: Bỏ qua trường thừa để không lỗi khi update DB

                    // Map Id string sang ObjectId cho TẤT CẢ các bảng con
                    cm.MapIdMember(c => c.Id)
                      .SetIdGenerator(StringObjectIdGenerator.Instance)
                      .SetSerializer(new StringSerializer(BsonType.ObjectId));
                });
            }

            // 2. Cấu hình Global cho kiểu Decimal (Tiền tệ/Lương)
            // Mặc định Mongo lưu decimal là String, ta ép nó lưu là Decimal128 để tính toán được
            try
            {
                BsonSerializer.RegisterSerializer(typeof(decimal), new DecimalSerializer(BsonType.Decimal128));
                BsonSerializer.RegisterSerializer(typeof(decimal?), new NullableSerializer<decimal>(new DecimalSerializer(BsonType.Decimal128)));
            }
            catch
            {
                // Bỏ qua nếu đã đăng ký rồi
            }
        }
    }
}