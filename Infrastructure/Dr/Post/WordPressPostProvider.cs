using System.Net.Http.Headers;
using System.Text.Json;
using Application.Dr;
using Application.Legacy.Dto.ViewModel.WP;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Dr;

public sealed class WordPressPostProvider : IWordPressPostProvider
{
    private readonly HttpClient _client;
    private readonly IMemoryCache _cache;

    public WordPressPostProvider(HttpClient client, IMemoryCache cache)
    {
        _client = client;
        _cache = cache;
    }

    public async Task<List<WordPressPost>> GetTopAsync(int count)
    {
        var cacheKey = $"wordpress-top-posts-{count}";
        var staleCacheKey = $"{cacheKey}-stale";
        var failedCacheKey = $"{cacheKey}-failed";
        if (_cache.TryGetValue(cacheKey, out List<WordPressPost>? cachedPosts))
            return cachedPosts ?? new List<WordPressPost>();
        if (_cache.TryGetValue(failedCacheKey, out _))
            return _cache.Get<List<WordPressPost>>(staleCacheKey) ?? new List<WordPressPost>();

        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        string json;
        try
        {
            json = await _client.GetStringAsync(
                $"https://drmoradi-diet.com/blogs/wp-json/wp/v2/posts?per_page={count}&_embed=wp:featuredmedia",
                timeout.Token);
        }
        catch (HttpRequestException)
        {
            return GetStalePosts(staleCacheKey, failedCacheKey);
        }
        catch (OperationCanceledException)
        {
            return GetStalePosts(staleCacheKey, failedCacheKey);
        }

        List<WordPressPost> posts;
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
            posts = JsonSerializer.Deserialize<List<WordPressPost>>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        }
        catch (JsonException)
        {
            return GetStalePosts(staleCacheKey, failedCacheKey);
        }

        using (document)
        {
            var index = 0;
            foreach (var item in document.RootElement.EnumerateArray())
            {
                var post = posts[index++];
                post.Image = "/Img/404.png";
                if (item.TryGetProperty("_embedded", out var embedded) &&
                    embedded.TryGetProperty("wp:featuredmedia", out var media) &&
                    media.ValueKind == JsonValueKind.Array && media.GetArrayLength() > 0 &&
                    media[0].TryGetProperty("source_url", out var source))
                    post.Image = source.GetString() ?? post.Image;
            }
        }
        _cache.Set(cacheKey, posts, TimeSpan.FromMinutes(10));
        _cache.Set(staleCacheKey, posts, TimeSpan.FromDays(1));
        return posts;
    }

    private List<WordPressPost> GetStalePosts(string staleCacheKey, string failedCacheKey)
    {
        _cache.Set(failedCacheKey, true, TimeSpan.FromSeconds(30));
        return _cache.Get<List<WordPressPost>>(staleCacheKey) ?? new List<WordPressPost>();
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
