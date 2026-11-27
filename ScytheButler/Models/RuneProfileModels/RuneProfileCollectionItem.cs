using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfileCollectionItem
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("quantity")] public int Quantity { get; set; }
    }
}

