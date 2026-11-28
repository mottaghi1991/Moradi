using System.Net.Http.Headers;
using System.Text.Json;
using Application.Dr;
using Application.Legacy.Dto.ViewModel.WP;

namespace Infrastructure.Dr;

public sealed class WordPressPostProvider : IWordPressPostProvider
{
    private readonly HttpClient _client;
    public WordPressPostProvider(HttpClient client) => _client = client;

    public async Task<List<WordPressPost>> GetTopAsync(int count)
    {
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var json = await _client.GetStringAsync($"https://drmoradi-diet.com/blogs/wp-json/wp/v2/posts?per_page={count}");
        var posts = JsonSerializer.Deserialize<List<WordPressPost>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        foreach (var post in posts)
        {
            post.Image = post.FeaturedMedia > 0 ? await GetImageAsync(post.FeaturedMedia) ?? "/img/no-image.jpg" : "/img/no-image.jpg";
        }
        return posts;
    }

    private async Task<string?> GetImageAsync(int mediaId)
    {
        foreach (var url in new[] { $"https://drmoradi-diet.com/wp-json/wp/v2/media/{mediaId}", $"https://drmoradi-diet.com/blogs/wp-json/wp/v2/media/{mediaId}" })
        {
            try
            {
                using var document = JsonDocument.Parse(await _client.GetStringAsync(url));
                if (document.RootElement.TryGetProperty("source_url", out var source)) return source.GetString();
                if (document.RootElement.TryGetProperty("guid", out var guid) && guid.TryGetProperty("rendered", out var rendered)) return rendered.GetString();
            }
            catch (HttpRequestException) { }
            catch (JsonException) { }
        }
        return null;
    }
}
