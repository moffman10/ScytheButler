using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileDiaryArea
    {
        [JsonPropertyName("areaId")] public int AreaId { get; set; }
        [JsonPropertyName("area")] public string Area { get; set; }
        [JsonPropertyName("tiers")] public List<RuneProfileDiaryTier> Tiers { get; set; }
    }
}
