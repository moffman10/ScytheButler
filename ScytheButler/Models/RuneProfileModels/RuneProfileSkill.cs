using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileSkill
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("xp")] public long Xp { get; set; }
        [JsonPropertyName("level")] public int Level { get; set; }
        [JsonPropertyName("virtualLevel")] public int VirtualLevel { get; set; }
        [JsonPropertyName("xpToNextLevel")] public long XpToNextLevel { get; set; }
    }
}
