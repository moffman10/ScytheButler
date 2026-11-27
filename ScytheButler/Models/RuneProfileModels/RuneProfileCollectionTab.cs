using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileCollectionTab
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("obtained")] public int Obtained { get; set; }
        [JsonPropertyName("total")] public int Total { get; set; }
        [JsonPropertyName("pages")] public List<RuneProfileCollectionPage> Pages { get; set; }
    }

}
