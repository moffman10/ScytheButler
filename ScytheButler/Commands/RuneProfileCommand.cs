using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using ScytheButler.Models.RuneProfileModels;
using ScytheButler.Services;

namespace ScytheButler.Commands
{
    public class RuneProfileCommand : InteractionModuleBase<SocketInteractionContext>
    {
        private const string CustomIdPrefix = "rp_page";
        private readonly RuneProfileService _runeProfileService;

        public RuneProfileCommand(RuneProfileService runeProfileService)
        {
            _runeProfileService = runeProfileService;
        }

        [SlashCommand("profile", "View an Old School RuneScape player's full RuneProfile.")]
        public async Task ProfileAsync(
            [Summary("username", "The RuneScape username to look up (1–12 characters).")]
            string username)
        {
            username = (username ?? string.Empty).Trim();
            if (username.Length == 0 || username.Length > 12)
            {
                await RespondAsync("Please enter a RuneScape username between 1 and 12 characters long.", ephemeral: true);
                return;
            }

            await DeferAsync(ephemeral: false);

            try
            {
                var profile = await _runeProfileService.GetFullProfileAsync(username);
                var embed = BuildPageEmbed(profile, "overview");
                var components = BuildPageButtons(profile.Username ?? username, "overview");
                await FollowupAsync(embed: embed, components: components);
            }
            catch (Exception ex)
            {
                await FollowupAsync(GetFriendlyError(username, ex), ephemeral: true);
            }
        }

        [ComponentInteraction($"{CustomIdPrefix}:*:*", true)]
        public async Task OnPageButtonClicked(string page, string encodedUsername)
        {
            var username = Uri.UnescapeDataString(encodedUsername);
            var component = Context.Interaction as SocketMessageComponent;

            if (component == null)
                return;

            await component.DeferAsync();

            try
            {
                var profile = await _runeProfileService.GetFullProfileAsync(username);
                var normalizedPage = NormalizePage(page);
                var embed = BuildPageEmbed(profile, normalizedPage);
                var components = BuildPageButtons(profile.Username ?? username, normalizedPage);

                await component.ModifyOriginalResponseAsync(msg =>
                {
                    msg.Embed = embed;
                    msg.Components = components;
                });
            }
            catch (Exception ex)
            {
                await FollowupAsync(GetFriendlyError(username, ex), ephemeral: true);
            }
        }

        private static MessageComponent BuildPageButtons(string username, string activePage)
        {
            var encoded = Uri.EscapeDataString(username);
            var pages = new[]
            {
                (Key: "overview", Label: "Overview", Emote: "📜"),
                (Key: "skills",   Label: "Skills",   Emote: "⚔️"),
                (Key: "quests",   Label: "Quests",   Emote: "📖"),
                (Key: "clogs",    Label: "Clogs",    Emote: "📚"),
                (Key: "achievs",  Label: "Achievs",  Emote: "🏅")
            };

            var row = new ActionRowBuilder();
            foreach (var p in pages)
            {
                var isCurrent = string.Equals(p.Key, activePage, StringComparison.OrdinalIgnoreCase);
                row.WithButton(
                    label: p.Label,
                    customId: $"{CustomIdPrefix}:{p.Key}:{encoded}",
                    style: isCurrent ? ButtonStyle.Primary : ButtonStyle.Secondary,
                    emote: new Emoji(p.Emote),
                    disabled: isCurrent);
            }

            return new ComponentBuilder().AddRow(row).Build();
        }

        private static Embed BuildPageEmbed(RuneProfile profile, string page)
        {
            return NormalizePage(page) switch
            {
                "skills" => BuildSkillsEmbed(profile),
                "quests" => BuildQuestsEmbed(profile),
                "clogs" => BuildClogsEmbed(profile),
                "achievs" => BuildAchievementsEmbed(profile),
                _ => BuildOverviewEmbed(profile)
            };
        }

        private static Embed BuildOverviewEmbed(RuneProfile profile)
        {
            var skills = profile.Skills ?? new List<RuneProfileSkill>();
            var quests = profile.Quests ?? new List<RuneProfileQuest>();
            var collection = profile.CollectionLog;
            var combat = profile.CombatAchievements ?? new List<RuneProfileProgress>();
            var diaries = profile.AchievementDiaries ?? new List<RuneProfileDiaryArea>();

            var totalLevel = skills.Sum(x => x.Level);
            var totalXp = skills.Sum(x => x.Xp);

            var completedQuests = quests.Count(x => IsState(x.State, "finished", "completed"));
            var startedQuests = quests.Count(x => IsState(x.State, "started", "in_progress"));
            var notStartedQuests = quests.Count(x => IsState(x.State, "not_started"));
            var questPoints = quests.Where(x => IsState(x.State, "finished", "completed")).Sum(x => x.Points);

            var allDiaryTiers = diaries.SelectMany(a => a.Tiers ?? new List<RuneProfileDiaryTier>()).ToList();
            var diaryCompleted = allDiaryTiers.Sum(t => t.Completed);
            var diaryTotal = allDiaryTiers.Sum(t => t.Total);

            var embed = new EmbedBuilder()
                .WithColor(new Color(139, 110, 65))
                .WithTitle("📜 " + Safe(profile.Username, "Unknown player") + " — RuneProfile")
                .WithUrl("https://runeprofile.com/" + Uri.EscapeDataString(profile.Username ?? string.Empty))
                .WithFooter("Full profile data provided by RuneProfile • Use buttons below to switch pages")
                .WithTimestamp(profile.UpdatedAt ?? DateTime.UtcNow);

            var account = new List<string>();
            if (!string.IsNullOrWhiteSpace(profile.AccountType?.Name)) account.Add("**Account:** " + Safe(profile.AccountType.Name, "Unknown"));
            if (!string.IsNullOrWhiteSpace(profile.Clan?.Name)) account.Add("**Clan:** " + Safe(profile.Clan.Name, "Unknown"));
            if (!string.IsNullOrWhiteSpace(profile.GroupName)) account.Add("**Group:** " + Safe(profile.GroupName, "Unknown"));
            if (account.Count > 0) embed.Description = string.Join("  •  ", account);

            embed.AddField("⚔️ Skills", string.Format(CultureInfo.InvariantCulture,
                "**Total level:** {0:N0}\n**Total XP:** {1:N0}\n**Skills tracked:** {2}/24",
                totalLevel, totalXp, skills.Count), true);

            embed.AddField("📖 Quests", string.Format(CultureInfo.InvariantCulture,
                "**Completed:** {0}/{1}\n**Started:** {2}\n**Not started:** {3}\n**Quest points:** {4:N0}",
                completedQuests, quests.Count, startedQuests, notStartedQuests, questPoints), true);

            embed.AddField("📚 Collection log", string.Format(CultureInfo.InvariantCulture,
                "**Obtained:** {0:N0}/{1:N0} ({2:P1})",
                collection?.Obtained ?? 0, collection?.Total ?? 0,
                Percentage(collection?.Obtained ?? 0, collection?.Total ?? 0)), true);

            embed.AddField("🏅 Combat achievements", ProgressSummary(combat));

            embed.AddField("🗺️ Achievement diaries", string.Format(CultureInfo.InvariantCulture,
                "**Completed:** {0:N0}/{1:N0} ({2:P1})\n**Areas:** {3}",
                diaryCompleted, diaryTotal, Percentage(diaryCompleted, diaryTotal), diaries.Count), true);

            if (profile.UpdatedAt.HasValue)
            {
                var unixSeconds = new DateTimeOffset(DateTime.SpecifyKind(profile.UpdatedAt.Value, DateTimeKind.Utc)).ToUnixTimeSeconds();
                embed.AddField("Last updated", "<t:" + unixSeconds + ":R>", true);
            }

            return embed.Build();
        }

        private static Embed BuildSkillsEmbed(RuneProfile profile)
        {
            var skills = profile.Skills ?? new List<RuneProfileSkill>();
            var embed = new EmbedBuilder()
                .WithColor(new Color(139, 110, 65))
                .WithTitle("⚔️ " + Safe(profile.Username, "Player") + " — Skills")
                .WithFooter("RuneProfile • Skills");

            var skillLines = skills.OrderBy(x => x.Name).Select(x =>
                "**" + Safe(x.Name, "Unknown") + ":** " + x.Level.ToString("N0", CultureInfo.InvariantCulture) +
                (x.VirtualLevel > x.Level ? " *(" + x.VirtualLevel.ToString("N0", CultureInfo.InvariantCulture) + " virtual)*" : "") +
                " — " + x.Xp.ToString("N0", CultureInfo.InvariantCulture) + " XP").ToList();

            AddChunkedFields(embed, "Skills", skillLines, 15);
            return embed.Build();
        }

        private static Embed BuildQuestsEmbed(RuneProfile profile)
        {
            var quests = profile.Quests ?? new List<RuneProfileQuest>();
            var completedCount = quests.Count(x => IsState(x.State, "finished", "completed"));
            var questPoints = quests.Where(x => IsState(x.State, "finished", "completed")).Sum(x => x.Points);

            var embed = new EmbedBuilder()
                .WithColor(new Color(139, 110, 65))
                .WithTitle("📖 " + Safe(profile.Username, "Player") + " — Quests")
                .WithDescription(string.Format(CultureInfo.InvariantCulture,
                    "**Completed:** {0}/{1}  •  **Quest points:** {2:N0}",
                    completedCount, quests.Count, questPoints))
                .WithFooter("RuneProfile • Started & unstarted quests");

            var questGroups = new[]
            {
                new { Title = "🟡 Started quests", States = new[] { "started", "in_progress" } },
                new { Title = "⚪ Not started quests", States = new[] { "not_started" } }
            };

            foreach (var group in questGroups)
            {
                var names = quests
                    .Where(x => IsState(x.State, group.States))
                    .Select(x => Safe(x.Name, "Unnamed quest"))
                    .OrderBy(x => x)
                    .ToList();

                if (names.Count > 0)
                    AddChunkedFields(embed, group.Title, names, 30);
            }

            return embed.Build();
        }

        private static Embed BuildClogsEmbed(RuneProfile profile)
        {
            var collection = profile.CollectionLog;
            var embed = new EmbedBuilder()
                .WithColor(new Color(139, 110, 65))
                .WithTitle("📚 " + Safe(profile.Username, "Player") + " — Collection Log")
                .WithDescription(string.Format(CultureInfo.InvariantCulture,
                    "**Total obtained:** {0:N0}/{1:N0} ({2:P1})",
                    collection?.Obtained ?? 0, collection?.Total ?? 0,
                    Percentage(collection?.Obtained ?? 0, collection?.Total ?? 0)))
                .WithFooter("RuneProfile • Collection log by tab");

            var tabLines = (collection?.Tabs ?? new List<RuneProfileCollectionTab>())
                .Select(x => "**" + Safe(x.Name, "Unknown tab") + ":** " +
                    x.Obtained.ToString("N0", CultureInfo.InvariantCulture) + "/" +
                    x.Total.ToString("N0", CultureInfo.InvariantCulture) +
                    " (" + Percentage(x.Obtained, x.Total).ToString("P1", CultureInfo.InvariantCulture) + ")")
                .ToList();

            AddChunkedFields(embed, "Collection log by tab", tabLines, 15);
            return embed.Build();
        }

        private static Embed BuildAchievementsEmbed(RuneProfile profile)
        {
            var combat = profile.CombatAchievements ?? new List<RuneProfileProgress>();
            var diaries = profile.AchievementDiaries ?? new List<RuneProfileDiaryArea>();
            var allDiaryTiers = diaries.SelectMany(a => a.Tiers ?? new List<RuneProfileDiaryTier>()).ToList();

            var embed = new EmbedBuilder()
                .WithColor(new Color(139, 110, 65))
                .WithTitle("🏅 " + Safe(profile.Username, "Player") + " — Combat Achievements & Diaries")
                .WithFooter("RuneProfile • Combat achievements and achievement diaries");

            var combatLines = combat.Select(x =>
                "**" + Safe(x.Name, "Unknown tier") + ":** " +
                x.Completed.ToString("N0", CultureInfo.InvariantCulture) + "/" +
                x.Total.ToString("N0", CultureInfo.InvariantCulture) +
                " (" + Percentage(x.Completed, x.Total).ToString("P1", CultureInfo.InvariantCulture) + ")")
                .ToList();

            AddChunkedFields(embed, "Combat achievements by tier", combatLines, 15);

            var diaryTiers = new[] { "Easy", "Medium", "Hard", "Elite" };
            var diaryLines = diaryTiers.Select(tierName =>
            {
                var matching = allDiaryTiers.Where(t => string.Equals(t.Tier, tierName, StringComparison.OrdinalIgnoreCase)).ToList();
                var completed = matching.Sum(t => t.Completed);
                var total = matching.Sum(t => t.Total);
                return "**" + tierName + ":** " +
                    completed.ToString("N0", CultureInfo.InvariantCulture) + "/" +
                    total.ToString("N0", CultureInfo.InvariantCulture) +
                    " (" + Percentage(completed, total).ToString("P1", CultureInfo.InvariantCulture) + ")";
            }).ToList();

            AddChunkedFields(embed, "Achievement diaries by tier", diaryLines, 15);
            return embed.Build();
        }

        private static string NormalizePage(string page)
        {
            return (page ?? "overview").ToLowerInvariant() switch
            {
                "skills" => "skills",
                "quests" => "quests",
                "clogs" => "clogs",
                "achievs" => "achievs",
                _ => "overview"
            };
        }

        private static string GetFriendlyError(string username, Exception ex)
        {
            return ex switch
            {
                RuneProfileApiException apiEx when apiEx.StatusCode == HttpStatusCode.NotFound
                    => "I couldn't find a RuneProfile for **" + EscapeMarkdown(username) + "**.",
                RuneProfileApiException apiEx when apiEx.StatusCode == (HttpStatusCode)429
                    => "RuneProfile is rate-limiting requests. Please try again in a minute.",
                RuneProfileApiException apiEx when apiEx.StatusCode == HttpStatusCode.BadRequest
                    => "RuneProfile rejected that username. Please check the spelling and try again.",
                RuneProfileApiException
                    => "RuneProfile returned an error. Please try again later.",
                HttpRequestException
                    => "I couldn't connect to RuneProfile. Please try again shortly.",
                TaskCanceledException
                    => "The RuneProfile request timed out. Please try again.",
                JsonException
                    => "RuneProfile returned data I couldn't read. Please try again later.",
                _
                    => "Something went wrong while loading that RuneProfile."
            };
        }

        private static void AddChunkedFields(EmbedBuilder builder, string title, List<string> lines, int maxLines)
        {
            if (lines == null || lines.Count == 0)
            {
                builder.AddField(title, "No data available.");
                return;
            }

            var chunkNumber = 1;
            for (var i = 0; i < lines.Count; i += maxLines)
            {
                var chunk = lines.Skip(i).Take(maxLines).ToList();
                var fieldTitle = lines.Count > maxLines ? title + " (" + chunkNumber + ")" : title;
                var value = string.Join("\n", chunk);
                builder.AddField(fieldTitle, LimitField(value));
                chunkNumber++;
            }
        }

        private static string ProgressSummary(List<RuneProfileProgress> progress)
        {
            if (progress.Count == 0) return "No combat achievement data available.";
            return string.Join("\n", progress.Select(x =>
                "**" + Safe(x.Name, "Unknown tier") + ":** " +
                x.Completed.ToString("N0", CultureInfo.InvariantCulture) + "/" +
                x.Total.ToString("N0", CultureInfo.InvariantCulture)));
        }

        private static bool IsState(string state, params string[] values)
        {
            return values.Any(x => string.Equals(state, x, StringComparison.OrdinalIgnoreCase));
        }

        private static double Percentage(int value, int total)
        {
            return total <= 0 ? 0 : (double)value / total;
        }

        private static string Safe(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Replace("*", "\\*").Replace("_", "\\_").Replace("`", "\\`");
        }

        private static string EscapeMarkdown(string value)
        {
            return Safe(value, "Unknown");
        }

        private static string LimitField(string value)
        {
            return value.Length <= 1024 ? value : value.Substring(0, 1021) + "…";
        }
    }
}