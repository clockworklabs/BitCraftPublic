
using System.Collections.Generic;

namespace BitCraft
{
    public class DiscordWebhookBody
    {
        public string username;
        public string avatar_url;
        public string content;
        public List<Embed> embeds;
    }

	// DiscordWebhookBody myDeserializedClass = JsonConvert.DeserializeObject<DiscordWebhookBody>(myJsonResponse);
    public class Author
    {
        public string name;
        public string url;
        public string icon_url;
    }

    public class Embed
    {
        public Author author;
        public string title;
        public string url;
        public string description;
        public int color;
        public List<Field> fields;
        public Thumbnail thumbnail;
        public Image image;
        public Footer footer;
    }

    public class Field
    {
        public string name;
        public string value;
        public bool inline;
    }

    public class Footer
    {
        public string text;
        public string icon_url;
    }

    public class Image
    {
        public string url;
    }

    public class Thumbnail
    {
        public string url;
    }
}