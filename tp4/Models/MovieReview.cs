using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace tp2.Models;

[BsonIgnoreExtraElements]
public class MovieReview
{
    [BsonId]
    public ObjectId Id { get; set; }
    public int MovieId { get; set; }
    public int Rating { get; set; }
    [BsonIgnoreIfNull] public string? Comment { get; set; }
    [BsonIgnoreIfNull] public string[]? Tags { get; set; }
    [BsonIgnoreIfNull] public bool? Spoiler { get; set; }
    [BsonIgnoreIfNull] public string? Language { get; set; }
}
