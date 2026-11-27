using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileCollectionPage
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("obtained")] public int Obtained { get; set; }
        [JsonPropertyName("total")] public int Total { get; set; }
        [JsonPropertyName("items")] public List<RuneProfileCollectionItem> Items { get; set; }
    }
}
