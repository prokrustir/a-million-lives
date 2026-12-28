namespace Lives.Play;

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>
/// Lets a language model play by itself: asks it what to do, does it through the door, and tells it what came of it. It works with every
/// service that has the common "chat completions" interface with tools, on this computer (Ollama, LM Studio) or elsewhere.
/// </summary>
public sealed class Guest(Func<string, JsonObject, Task<Reply>> use, string address, string model, string key, int moves, Action<string> say)
{
    public static readonly (string Name, string Address)[] Places =
    [
        ("Ollama", "http://localhost:11434/v1"), ("LM Studio", "http://localhost:1234/v1"), ("OpenAI", "https://api.openai.com/v1"), ("Anthropic", "https://api.anthropic.com/v1"),
        ("Google Gemini", "https://generativelanguage.googleapis.com/v1beta/openai"), ("OpenRouter", "https://openrouter.ai/api/v1"),
    ];
    const int Fresh = 6, Kept = 60; // how many of the latest answers stay whole, and how many messages are remembered at all
    readonly List<JsonObject> talk = new(); readonly CancellationTokenSource stop = new();
    /// <summary>Whether others play in the same world.</summary>
    public bool AtTable;
    public int Done { get; private set; }
    public void Stop() => stop.Cancel();

    /// <summary>Play until stopped, until the moves are used up, or until the model gives up. Returns why it ended.</summary>
    public async Task<string> Play()
    {
        if (!Uri.TryCreate(address.Trim().TrimEnd('/'), UriKind.Absolute, out var to) || to.Scheme is not ("http" or "https")) return T("That is not a web address.");
        if (key != "" && to.Scheme == "http" && !to.IsLoopback) return T("A key is only sent over https, or to this computer.");
        var url = to.AbsoluteUri.EndsWith("/chat/completions") ? to.AbsoluteUri : to.AbsoluteUri.TrimEnd('/') + "/chat/completions"; using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) }; if (key != "") http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key.Trim());
        var rules = new JsonObject { ["role"] = "system", ["content"] = Door.Rules + (AtTable ? Door.TableRules : "") + (Speech.Polish ? " The game is in Polish. When you say something, say it in Polish." : "") + " Before you act, say in one short sentence what you want and why. Always use a tool." };
        try
        {
            talk.Add(new() { ["role"] = "user", ["content"] = "This is the screen now:\n\n" + (await use("look", new())).Text }); int silent = 0;
            while (moves <= 0 || Done < moves)
            {
                stop.Token.ThrowIfCancellationRequested(); Shorten();
                var ask = new JsonObject { ["model"] = model.Trim(), ["messages"] = new JsonArray([rules.DeepClone(), .. talk.Select(t => t.DeepClone())]), ["tools"] = new JsonArray(Door.Functions()) };
                var (answer, wrong) = await Ask(http, url, ask); if (answer == null) return wrong;
                var said = answer["content"] is JsonValue w && w.TryGetValue(out string? s) ? s : ""; var calls = answer["tool_calls"] as JsonArray; if (!string.IsNullOrWhiteSpace(said)) say(said.Trim());
                var keep = new JsonObject { ["role"] = "assistant", ["content"] = said }; if (calls is { Count: > 0 }) keep["tool_calls"] = calls.DeepClone(); talk.Add(keep);
                if (calls is not { Count: > 0 }) { if (++silent > 3) return T("The model talks but does not play. It may not be able to use tools."); talk.Add(new() { ["role"] = "user", ["content"] = "Use a tool to go on playing." }); continue; }
                silent = 0;
                foreach (var call in calls)
                {
                    stop.Token.ThrowIfCancellationRequested(); var f = call?["function"] as JsonObject; JsonObject? args = null; Reply r;
                    try { args = f?["arguments"] switch { JsonObject o => (JsonObject)o.DeepClone(), JsonValue v when v.TryGetValue(out string? t) => string.IsNullOrWhiteSpace(t) ? new() : JsonNode.Parse(t) as JsonObject, null => new(), _ => null }; } catch (JsonException) { }
                    var name = f?["name"]?.ToString() ?? ""; if (args == null) r = new("The arguments were not a JSON object.", null, true); else if (Door.Tools.All(t => (string)t["name"]! != name)) r = new("There is no such tool.", null, true); else r = await use(name, args);
                    Done++; talk.Add(new() { ["role"] = "tool", ["tool_call_id"] = call?["id"]?.ToString() ?? "", ["content"] = r.Text });
                }
            }
            return T($"The model has made its {Done} moves.");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return T("The model has stopped playing."); }
    }
    async Task<(JsonObject?, string)> Ask(HttpClient http, string url, JsonObject ask)
    {
        for (int again = 0; ; again++)
        {
            string wrong; bool worth;
            try
            {
                using var a = await http.PostAsync(url, new StringContent(ask.ToJsonString(), Encoding.UTF8, "application/json"), stop.Token); var text = await a.Content.ReadAsStringAsync(stop.Token);
                if (a.IsSuccessStatusCode)
                {
                    try { if (JsonNode.Parse(text)?["choices"] is JsonArray { Count: > 0 } l && l[0]?["message"] is JsonObject m) return (m, ""); } catch (Exception x) when (x is JsonException or InvalidOperationException) { }
                    return (null, T("The service answered, but not in the common way (chat completions)."));
                }
                worth = a.StatusCode == HttpStatusCode.TooManyRequests || (int)a.StatusCode >= 500; wrong = T($"The service refused ({(int)a.StatusCode}):") + " " + Reason(text);
            }
            catch (HttpRequestException x) { worth = again < 1; wrong = T("The service cannot be reached:") + " " + x.Message; }
            catch (TaskCanceledException) when (!stop.IsCancellationRequested) { worth = false; wrong = T("The model has not answered for ten minutes."); }
            if (!worth || again >= 4) return (null, wrong); await Task.Delay(TimeSpan.FromSeconds(2 << again), stop.Token);
        }
    }
    static string Reason(string text)
    {
        try { var n = JsonNode.Parse(text); if (n is JsonArray { Count: > 0 } l) n = l[0]; if (n is JsonObject o) text = (o["error"] is JsonObject e ? e["message"] : o["error"] ?? o["message"])?.ToString() ?? text; } catch (JsonException) { }
        return text.Length > 240 ? text[..240] + "…" : text;
    }
    /// <summary>Forget the oldest moves, and keep only the beginning of old screens. An answer never stays without its question.</summary>
    void Shorten()
    {
        if (talk.Count > Kept) { int cut = talk.Count - Kept * 2 / 3; while (cut < talk.Count && (string)talk[cut]["role"]! != "assistant") cut++; if (cut < talk.Count) { talk.RemoveRange(0, cut); talk.Insert(0, new() { ["role"] = "user", ["content"] = "Go on playing. What came before is left out." }); } }
        foreach (var t in talk.Where(t => (string)t["role"]! == "tool").SkipLast(Fresh)) { var s = (string)t["content"]!; if (s.Length > 700) t["content"] = s[..600] + "\n(the rest of this old screen is left out)"; }
    }
}
