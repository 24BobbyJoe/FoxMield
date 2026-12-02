namespace FoxMield.Components.Models
{
    public static class CardImages
    {
        public static string? GetFullImage(Card? card)
        {
            if (card == null)
            {
                return null;
            }

            string[] preferredSizes =
            {
                "large",
                "normal",
                "png",
                "border_crop",
                "small"
            };

            foreach (string size in preferredSizes)
            {
                if (card.ImageUris.TryGetValue(
                    size, out var image))
                {
                    return image.ToString();
                }
            }

            if (card.Faces.Count > 0)
            {
                foreach (string size in preferredSizes)
                {
                    if (card.Faces[0].ImageUris.TryGetValue(
                        size, out var image))
                    {
                        return image.ToString();
                    }
                }
            }

            return null;
        }
    }
}