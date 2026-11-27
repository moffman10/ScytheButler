using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ScytheButler.Models.RuneProfileModels
{
    public class RuneProfile
    {
        [JsonPropertyName("username")] public string Username { get; set; }
        [JsonPropertyName("accountType")] public RuneProfileAccountType AccountType { get; set; }
        [JsonPropertyName("clan")] public RuneProfileClan Clan { get; set; }
        [JsonPropertyName("groupName")] public string GroupName { get; set; }
        [JsonPropertyName("skills")] public List<RuneProfileSkill> Skills { get; set; }
        [JsonPropertyName("quests")] public List<RuneProfileQuest> Quests { get; set; }
        [JsonPropertyName("collectionLog")] public RuneProfileCollectionLog CollectionLog { get; set; }
        [JsonPropertyName("combatAchievements")] public List<RuneProfileProgress> CombatAchievements { get; set; }
        [JsonPropertyName("achievementDiaries")] public List<RuneProfileDiaryArea> AchievementDiaries { get; set; }

        [JsonPropertyName("createdAt")]
        [JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? CreatedAt { get; set; }

        [JsonPropertyName("updatedAt")]
        [JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? UpdatedAt { get; set; }
    }

}
