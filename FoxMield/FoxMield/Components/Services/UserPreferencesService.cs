using System.Text.RegularExpressions;
using FoxMield.App_Data;
using FoxMield.Components.Models;
using MongoDB.Driver;

namespace FoxMield.Components.Services
{
    public class UserPreferencesService
    {
        private readonly MongoDbContext _database;

        public UserPreferencesService(MongoDbContext database)
        {
            _database = database;
        }

        public async Task<UserPreferences> GetPreferencesAsync(
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "You must be logged in.");
            }

            ApplicationUser? user = await _database.Users
                .Find(u => u.Id == userId)
                .FirstOrDefaultAsync();

            if (user == null)
            {
                throw new KeyNotFoundException(
                    "User account not found.");
            }

            return user.Preferences ?? new UserPreferences();
        }

        public async Task<bool> SavePreferencesAsync(
            string userId,
            UserPreferences preferences)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "You must be logged in.");
            }

            ArgumentNullException.ThrowIfNull(preferences);

            if (string.IsNullOrWhiteSpace(preferences.AccentColor) ||
                !Regex.IsMatch(
                    preferences.AccentColor,
                    "^#[0-9a-fA-F]{6}$"))
            {
                throw new ArgumentException(
                    "Accent color must be a valid hex color.");
            }

            string theme = preferences.Theme?.Trim().ToLowerInvariant()
                ?? "";

            string language = preferences.Language?
                .Trim()
                .ToLowerInvariant() 
                ?? "english";

            if (language != "english" && language != "galactic")
            {
                throw new ArgumentException(
                    "Invalid language setting.");
            }

            string deckView = preferences.DefaultDeckView?
                .Trim().ToLowerInvariant() ?? "";

            string popupPosition = preferences.HoverPopupPosition?
                .Trim().ToLowerInvariant() ?? "";

            if (theme != "dark" && theme != "light")
            {
                throw new ArgumentException(
                    "Invalid appearance setting.");
            }

            if (deckView != "list" && deckView != "image")
            {
                throw new ArgumentException(
                    "Invalid deck view setting.");
            }


            if (popupPosition != "right" &&
                popupPosition != "custom")
            {
                throw new ArgumentException(
                    "Invalid hover popup position.");
            }

            if (popupPosition == "custom")
            {
                double? x = preferences.HoverPopupXPercent;
                double? y = preferences.HoverPopupYPercent;

                if (!x.HasValue ||
                    !y.HasValue ||
                    !double.IsFinite(x.Value) ||
                    !double.IsFinite(y.Value) ||
                    x.Value < 0 ||
                    x.Value > 100 ||
                    y.Value < 0 ||
                    y.Value > 100)
                {
                    throw new ArgumentException(
                        "Invalid custom popup coordinates.");
                }
            }

            if (preferences.HoverPopupSize < 160 || preferences.HoverPopupSize > 480)
            {
                throw new ArgumentException(
                    "Hover popup size must be between 160 and 480 pixels.");
            }

            UserPreferences cleanedPreferences = new()
            {
                AccentColor = preferences.AccentColor.ToLowerInvariant(),
                Theme = theme,
                Language = language,
                DefaultDeckView = deckView,
                HoverPopupPosition = popupPosition,
                HoverPopupSize = preferences.HoverPopupSize,
                HoverPopupXPercent = popupPosition == "custom"
                    ? preferences.HoverPopupXPercent
                    : null,
                HoverPopupYPercent = popupPosition == "custom"
                    ? preferences.HoverPopupYPercent
                    : null
            };

            var update = Builders<ApplicationUser>.Update
                .Set(u => u.Preferences, cleanedPreferences);

            var result = await _database.Users.UpdateOneAsync(
                u => u.Id == userId,
                update);

            return result.MatchedCount == 1;
        }
    }
}