using System.Text.Json.Serialization;
namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileClan
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("rank")] public int Rank { get; set; }
        [JsonPropertyName("icon")] public int Icon { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; }
    }
}