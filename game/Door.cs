namespace Lives.Play;

using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>What the game answers to one use of a tool: words, perhaps a picture (PNG), and whether it could not be done.</summary>
public sealed record Reply(string Text, byte[]? Picture = null, bool Failed = false);

/// <summary>
/// The door through which a language model plays: a small web server that only this computer can reach. It speaks the Model Context
/// Protocol at /mcp (both the older kind with a handshake and the one of 2026-07-28 without), and plain JSON at /tools and /call/name.
/// Where several play, each has a seat, and its number stands before the rest of the address, as in /2/mcp. What the tools do is told by `use`, which the window supplies.
/// </summary>
public sealed class Door(Func<int, string, JsonObject, Task<Reply>> use) : IDisposable
{
    public const int Port = 7707; public static string Address => $"http://127.0.0.1:{Port}";
    const string Name = "a-million-lives", Newest = "2026-07-28"; static readonly string[] Older = ["2025-11-25", "2025-06-18", "2025-03-26"];
    /// <summary>What a player should know who shares the world with others.</summary>
    public const string TableRules = " Other players live in the same world at the same time: a human, and perhaps other models. They stand on your page `life`, where you can also write to them. Be good company: answer when they speak to you, and make friends, bargains, quarrels or marriages that fit your person. " +
        "A month passes only when everybody is ready, so do not keep the others waiting: a few moves a month are enough, then use `wait`.";
    public const string Rules =
        "A Million Lives is a medieval world of about a million simulated people. You live the life of one of them, month by month, with the same screens and choices as a human player. " +
        "Every answer describes the screen in words. A thing that can be used has a number in square brackets, such as [12]. Use `press` for buttons and choices, and `set` for lists and text fields. " +
        "Numbers belong to the latest answer only, so take them from there. A percentage beside a choice is its chance of success. " +
        "In each month there is time for two deeds; then let time pass with `wait`. When something happens it must be answered, on the page `life`, before time goes on. " +
        "After death you go on as an heir. Have a goal of your own, look at the pages (deeds, people, family, market, realm, world, find, map) to learn what is possible, and play the person, not the numbers.";

    static JsonObject Tool(string name, string title, string what, bool looks, params (string Name, string Type, string What, bool Must)[] fields)
    {
        var props = new JsonObject(); var must = new JsonArray(); foreach (var f in fields) { props[f.Name] = new JsonObject { ["type"] = f.Type, ["description"] = f.What }; if (f.Must) must.Add(f.Name); }
        var schema = new JsonObject { ["type"] = "object", ["properties"] = props, ["additionalProperties"] = false }; if (must.Count > 0) schema["required"] = must;
        return new JsonObject { ["name"] = name, ["title"] = title, ["description"] = what, ["inputSchema"] = schema, ["annotations"] = new JsonObject { ["readOnlyHint"] = looks, ["openWorldHint"] = false } };
    }
    public static readonly JsonObject[] Tools =
    [
        Tool("look", "Look at the screen", "Read the page that is open now. Long pages come in parts: give `from` to read on from a line.", true, ("from", "integer", "First line to read; 0 is the top.", false)),
        Tool("open", "Open a page", "Open a page and read it. Pages: life, deeds, people, family, market, realm, world, find (search for anybody), menu, back (one step back); person, town, province, realm or faith together with `name`, for a particular one; and god, if the player allows it.", true,
            ("page", "string", "Which page.", true), ("name", "string", "Whose or which one, for person, town, province, realm and faith.", false)),
        Tool("press", "Press a button", "Press the button, choice or link with this number, and read what came of it. Some choices ask for words, such as a name: give them as `text`.", false,
            ("control", "integer", "The number in square brackets.", true), ("text", "string", "Words, for a choice that asks for them.", false)),
        Tool("set", "Set a list or a field", "Choose an entry of a list, tick a box, or write into a text field.", false, ("control", "integer", "The number in square brackets.", true), ("value", "string", "For a list, the entry as it is written there; for a box, yes or no; for a field, the text.", true)),
        Tool("wait", "Let time pass", "Let months pass. It stops early when something needs an answer or something important happens.", false, ("months", "integer", "How many months, 1 to 12; up to 120 while nobody's life is being lived.", false)),
        Tool("map", "Read the map", "The map in words: where you are, what lies near and in which direction, the realms, the armies in the field and the beasts.", true),
        Tool("screenshot", "See the screen", "A picture of the whole window as the player sees it, map included. Only useful to models that can see pictures.", true),
    ];

    HttpListener? ear; readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim> turns = new();
    public bool Open => ear is { IsListening: true };
    /// <summary>Start to listen. Throws HttpListenerException when something else has the port.</summary>
    public void Start() { var l = new HttpListener(); l.Prefixes.Add(Address + "/"); l.Prefixes.Add($"http://localhost:{Port}/"); l.Start(); ear = l; _ = Listen(l); }
    public void Dispose() { var l = ear; ear = null; l?.Close(); }
    async Task Listen(HttpListener l)
    {
        while (l.IsListening)
        {
            HttpListenerContext c; try { c = await l.GetContextAsync().ConfigureAwait(false); } catch (Exception x) when (x is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
            _ = Task.Run(async () => { try { await Serve(c); } catch (Exception x) when (x is HttpListenerException or IOException or ObjectDisposedException) { } catch (Exception x) { try { await Send(c, 500, Wrong(null, -32603, x.Message)); } catch { } } });
        }
    }
    static async Task Send(HttpListenerContext c, int code, JsonNode? body, string kind = "application/json")
    {
        c.Response.StatusCode = code; c.Response.Headers["Cache-Control"] = "no-store"; c.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (body != null) { var b = Encoding.UTF8.GetBytes(kind == "application/json" ? body.ToJsonString(Plain) : body.GetValue<string>()); c.Response.ContentType = kind + (kind == "application/json" ? "" : "; charset=utf-8"); c.Response.ContentLength64 = b.Length; await c.Response.OutputStream.WriteAsync(b); }
        c.Response.Close();
    }
    static readonly JsonSerializerOptions Plain = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static bool Home(string host) => host is "localhost" or "127.0.0.1" or "[::1]";
    /// <summary>No web page from elsewhere may reach in through a browser on this computer.</summary>
    static bool Friendly(HttpListenerRequest q)
    {
        if (!q.IsLocal || !Uri.TryCreate("http://" + q.UserHostName, UriKind.Absolute, out var host) || !Home(host.Host)) return false;
        var from = q.Headers["Origin"]; return from == null || Uri.TryCreate(from, UriKind.Absolute, out var o) && Home(o.Host);
    }
    async Task Serve(HttpListenerContext c)
    {
        var q = c.Request; var path = q.Url!.AbsolutePath.TrimEnd('/'); if (!Friendly(q)) { await Send(c, 403, Wrong(null, -32000, "Only programs on this computer may play.")); return; }
        bool post = q.HttpMethod == "POST"; string body = "";
        if (post)
        {
            if (!(q.ContentType ?? "").StartsWith("application/json", StringComparison.OrdinalIgnoreCase)) { await Send(c, 415, Wrong(null, -32000, "Send application/json.")); return; }
            if (q.ContentLength64 > 1 << 20) { await Send(c, 413, Wrong(null, -32000, "Too long.")); return; }
            using var r = new StreamReader(q.InputStream, Encoding.UTF8); var room = new char[(1 << 20) + 1]; int n = await r.ReadBlockAsync(room); if (n > 1 << 20) { await Send(c, 413, Wrong(null, -32000, "Too long.")); return; } body = new string(room, 0, n);
        }
        int seat = 0; if (System.Text.RegularExpressions.Regex.Match(path, @"^/(\d{1,6})(?=/|$)") is { Success: true } m) { seat = int.Parse(m.Groups[1].Value); path = path[m.Length..]; }
        if (path == "/mcp") { if (post) await Mcp(c, seat, body); else { c.Response.Headers["Allow"] = "POST"; await Send(c, 405, null); } return; }
        if (!post && path == "") { await Send(c, 200, Help(seat), "text/plain"); return; }
        if (!post && path == "/tools") { await Send(c, 200, new JsonArray(Functions())); return; }
        if (post && path.StartsWith("/call/"))
        {
            JsonObject? args; try { args = body.Trim() == "" ? new() : JsonNode.Parse(body) as JsonObject; } catch (JsonException) { args = null; }
            var name = path[6..]; if (args == null) { await Send(c, 400, new JsonObject { ["error"] = "The body must be a JSON object." }); return; } if (Tools.All(t => (string)t["name"]! != name)) { await Send(c, 404, new JsonObject { ["error"] = "There is no such tool. See /tools." }); return; }
            var a = await Call(seat, name, args); var o = new JsonObject { ["ok"] = !a.Failed, ["text"] = a.Text }; if (a.Picture != null) o["png"] = Convert.ToBase64String(a.Picture); await Send(c, 200, o); return;
        }
        await Send(c, 404, new JsonObject { ["error"] = "Nothing here. See /." });
    }
    static string Help(int seat) { var at = seat == 0 ? Address : $"{Address}/{seat}"; return string.Join("\n", seat == 0 ? Rules : Rules + TableRules, "", $"Model Context Protocol:  {at}/mcp  (Streamable HTTP)", $"Plain HTTP:  GET {at}/tools  gives the tools as function definitions.", $"             POST {at}/call/look  uses one. The body is a JSON object with its fields; the answer has \"ok\" and \"text\".", "",
        $"curl -s {at}/call/open -H 'Content-Type: application/json' -d '{{\"page\":\"life\"}}'", ""); }
    /// <summary>The tools as most makers of models want them.</summary>
    public static JsonNode[] Functions() => Tools.Select(t => (JsonNode)new JsonObject { ["type"] = "function", ["function"] = new JsonObject { ["name"] = (string)t["name"]!, ["description"] = (string)t["description"]!, ["parameters"] = t["inputSchema"]!.DeepClone() } }).ToArray();

    /// <summary>Use a tool. One thing is done at a time in each seat, whoever asks.</summary>
    public async Task<Reply> Call(int seat, string name, JsonObject args)
    {
        var turn = turns.GetOrAdd(seat, _ => new(1, 1)); await turn.WaitAsync().ConfigureAwait(false);
        try { return await use(seat, name, args).ConfigureAwait(false); }
        catch (Exception x) { return new("That went wrong inside the game: " + x.Message, null, true); }
        finally { turn.Release(); }
    }

    // ---- the Model Context Protocol
    static JsonObject Wrong(JsonNode? id, int code, string what, JsonNode? data = null)
    {
        var e = new JsonObject { ["code"] = code, ["message"] = what }; if (data != null) e["data"] = data; var o = new JsonObject { ["jsonrpc"] = "2.0" }; if (id != null) o["id"] = id.DeepClone(); o["error"] = e; return o;
    }
    static JsonObject Self() => new() { ["name"] = Name, ["title"] = "A Million Lives", ["version"] = "1.0" };
    static string? Text(JsonNode? n) => n is JsonValue v && v.TryGetValue(out string? s) ? s : null;
    static string? Header(HttpListenerRequest q, string name)
    {
        var s = q.Headers[name]; if (s == null || !s.StartsWith("=?base64?") || !s.EndsWith("?=") || s.Length < 11) return s;
        try { return Encoding.UTF8.GetString(Convert.FromBase64String(s[9..^2])); } catch (FormatException) { return null; }
    }
    async Task Mcp(HttpListenerContext c, int seat, string body)
    {
        JsonObject? m; try { m = JsonNode.Parse(body) as JsonObject; } catch (JsonException) { await Send(c, 400, Wrong(null, -32700, "This is not JSON.")); return; }
        if (m == null || Text(m["method"]) is not { } method) { await Send(c, 400, Wrong(m?["id"], -32600, "One request at a time, please.")); return; }
        var id = m["id"]; if (id == null) { await Send(c, 202, null); return; }
        var with = m["params"] as JsonObject ?? new(); var version = c.Request.Headers["MCP-Protocol-Version"]; var meant = Text((with["_meta"] as JsonObject)?["io.modelcontextprotocol/protocolVersion"]);
        bool modern = version == Newest || meant == Newest || method == "server/discover";
        if (method != "initialize" && (version ?? meant) is { } asked && asked != Newest && !Older.Contains(asked)) { await Send(c, 400, Wrong(id, -32022, "Unsupported protocol version", new JsonObject { ["supported"] = new JsonArray([Newest, .. Older.Select(v => (JsonNode)v)]), ["requested"] = asked })); return; }
        if (modern)
        {
            var tool = Text(with["name"]); string? bad = version != meant ? "MCP-Protocol-Version" : Header(c.Request, "Mcp-Method") != method ? "Mcp-Method" : method == "tools/call" && Header(c.Request, "Mcp-Name") != tool ? "Mcp-Name" : null;
            if (bad != null) { await Send(c, 400, Wrong(id, -32020, $"Header mismatch: {bad} is missing or differs from the body")); return; }
        }
        JsonObject? result = method switch
        {
            "initialize" => new() { ["protocolVersion"] = Text(with["protocolVersion"]) is { } v && Older.Contains(v) ? v : Older[0], ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() }, ["serverInfo"] = Self(), ["instructions"] = seat == 0 ? Rules : Rules + TableRules },
            "server/discover" => new() { ["supportedVersions"] = new JsonArray(Newest), ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() }, ["instructions"] = seat == 0 ? Rules : Rules + TableRules, ["ttlMs"] = 3600000, ["cacheScope"] = "private" },
            "ping" when !modern => new(),
            "tools/list" => new() { ["tools"] = new JsonArray(Tools.Select(t => t.DeepClone()).ToArray()), ["ttlMs"] = 3600000, ["cacheScope"] = "private" },
            _ => null,
        };
        if (method == "tools/call")
        {
            var name = Text(with["name"]); if (Tools.All(t => (string)t["name"]! != name)) { await Send(c, modern ? 400 : 200, Wrong(id, -32602, "There is no such tool.")); return; }
            var a = await Call(seat, name!, with["arguments"] as JsonObject ?? new()); var content = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = a.Text }); if (a.Picture != null) content.Add(new JsonObject { ["type"] = "image", ["data"] = Convert.ToBase64String(a.Picture), ["mimeType"] = "image/png" });
            result = new() { ["content"] = content, ["isError"] = a.Failed };
        }
        if (result == null) { await Send(c, modern ? 404 : 200, Wrong(id, -32601, "Method not found")); return; }
        if (modern) { result["resultType"] = "complete"; result["_meta"] = new JsonObject { ["io.modelcontextprotocol/serverInfo"] = Self() }; }
        await Send(c, 200, new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result });
    }
}
