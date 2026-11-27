using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileQuest
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("points")] public int Points { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; }
        [JsonPropertyName("state")] public string State { get; set; }
    }
}
