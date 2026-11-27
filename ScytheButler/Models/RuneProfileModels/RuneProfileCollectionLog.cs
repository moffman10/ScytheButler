using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileCollectionLog
    {
        [JsonPropertyName("obtained")] public int Obtained { get; set; }
        [JsonPropertyName("total")] public int Total { get; set; }
        [JsonPropertyName("tabs")] public List<RuneProfileCollectionTab> Tabs { get; set; }
    }
}
