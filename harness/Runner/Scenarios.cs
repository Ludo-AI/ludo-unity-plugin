using System.Collections;
using System.Text.Json.Nodes;
using UnityStubs;

namespace LudoHarness;

public class ScenarioFailed : Exception
{
    public ScenarioFailed(string message) : base(message) { }
}

public class Ctx
{
    public FakeLudoApi Api;          // null in live mode
    public Contract Contract;
    public string ApiUrl, ApiKey;
    public string OutDir;
    public bool Live => Api == null;
    public readonly List<string> Failures = new();
    public readonly List<string> Notes = new();

    public PluginDriver NewPlugin(FakeLudoApi.Behavior behavior = null)
    {
        Api?.Reset(behavior);
        Directory.CreateDirectory(OutDir);
        // Save dialogs answer with a fresh path in the output folder, named as the plugin
        // proposed (so the extension the plugin chose is what lands on disk).
        Harness.SaveFilePanel = (title, name, ext) => Path.Combine(OutDir, name);
        Harness.SaveFolderPanel = title => { var d = Path.Combine(OutDir, "folder-" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(d); return d; };
        Harness.DataPath = Path.Combine(OutDir, "Assets");
        Directory.CreateDirectory(Harness.DataPath);
        return new PluginDriver(ApiUrl, ApiKey);
    }

    public void Check(bool ok, string message) { if (!ok) Failures.Add(message); }
    public void Require(bool ok, string message) { if (!ok) throw new ScenarioFailed(message); }
    public void Note(string message) => Notes.Add(message);

    // No contract violations, no dropped/deprecated fields, no error dialogs.
    public void CheckClean(PluginDriver p, string path = null)
    {
        foreach (var d in p.ErrorDialogs) Failures.Add("error dialog: " + d);
        if (Api == null) return;
        lock (Api.Violations) foreach (var v in Api.Violations) Failures.Add("contract: " + v);
        foreach (var r in Api.Posts(path == null ? null : "/api" + path))
        {
            if (r.Findings == null) continue;
            foreach (var e in r.Findings.Errors) Failures.Add($"{r.Path}: {e}");
            foreach (var d in r.Findings.Dropped) Failures.Add($"{r.Path}: sends '{d}', which the API silently ignores");
            foreach (var d in r.Findings.Deprecated) Failures.Add($"{r.Path}: sends deprecated field '{d}'");
        }
    }
}

public record Scenario(string Group, string Name, Action<Ctx> Run, bool LiveToo = false);

public static class Scenarios
{
    static string FakeFile(Ctx c, string name) => c.Api == null ? null : $"{c.Api.Root}/files/{name}";

    // Magic bytes vs file extension: a mismatch is a file Unity will import wrongly or not at all.
    static string Sniff(byte[] b)
    {
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "webp";
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'A' && b[10] == 'V' && b[11] == 'E') return "wav";
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G') return "png";
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8) return "jpg";
        if (b.Length >= 3 && b[0] == 'I' && b[1] == 'D' && b[2] == '3') return "mp3";
        if (b.Length >= 2 && b[0] == 0xFF && (b[1] & 0xE0) == 0xE0) return "mp3";
        if (b.Length >= 4 && b[0] == 'g' && b[1] == 'l' && b[2] == 'T' && b[3] == 'F') return "glb";
        if (b.Length >= 3 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F') return "gif";
        if (b.Length >= 8 && b[4] == 'f' && b[5] == 't' && b[6] == 'y' && b[7] == 'p') return "mp4";
        if (b.Length >= 4 && b[0] == 'O' && b[1] == 'g' && b[2] == 'g' && b[3] == 'S') return "ogg";
        if (b.Length >= 4 && b[0] == 0x1A && b[1] == 0x45 && b[2] == 0xDF && b[3] == 0xA3) return "webm";
        if (b.Length >= 4 && b[0] == 'P' && b[1] == 'K' && b[2] == 3 && b[3] == 4) return "zip";
        if (b.Length >= 1 && b[0] == '{') return "json";
        if (b.Length >= 4 && b[0] == '<' && (b[1] == 's' || b[1] == '?')) return "svg";
        if (b.Length >= 5 && b[0] == 's' && b[1] == 'o' && b[2] == 'l' && b[3] == 'i' && b[4] == 'd') return "stl";
        return "unknown";
    }

    static readonly Dictionary<string, string[]> Aliases = new()
    {
        ["jpg"] = new[] { "jpg", "jpeg" },
    };

    // Clicks a save button and checks exactly one new file landed, non-empty, with an
    // extension that matches its content.
    static string ClickSave(Ctx c, PluginDriver p, string label, string expectKind)
    {
        // New files, or files rewritten (two saves in the same second share a name).
        var before = Directory.GetFiles(c.OutDir, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);
        int dialogsBefore = Harness.Dialogs.Count;
        p.Click(label);
        c.Require(p.RunUntilIdle(60), $"'{label}' never finished");
        var added = Directory.GetFiles(c.OutDir, "*", SearchOption.AllDirectories).Where(f => !before.TryGetValue(f, out var t) || File.GetLastWriteTimeUtc(f) != t).ToList();
        var dialogs = Harness.Dialogs.Skip(dialogsBefore).ToList();
        foreach (var d in dialogs.Where(d => d.Title.Contains("Error") || d.Title.Contains("Failed"))) c.Failures.Add($"'{label}': dialog {d}");
        if (added.Count == 0) { c.Failures.Add($"'{label}' saved no file (dialogs: {string.Join(" / ", dialogs)})"); return null; }
        string file = added[0];
        var bytes = File.ReadAllBytes(file);
        string ext = Path.GetExtension(file).TrimStart('.').ToLowerInvariant();
        string kind = Sniff(bytes);
        c.Check(bytes.Length > 0, $"'{label}' wrote an empty file");
        bool extOk = ext == kind || (Aliases.TryGetValue(kind, out var al) && al.Contains(ext));
        c.Check(extOk, $"'{label}' saved {kind} bytes as .{ext} ({Path.GetFileName(file)})");
        if (expectKind != null) c.Check(kind == expectKind || (expectKind == "image" && (kind == "png" || kind == "jpg")), $"'{label}' saved {kind}, expected {expectKind}");
        return file;
    }

    static void Tab(PluginDriver p, string tab, string subField = null, string sub = null)
    {
        p.Set("currentTab", tab);
        if (subField != null) p.Set(subField, sub);
        p.Gui();
    }

    static JsonObject LastBody(Ctx c, string path) => c.Api?.Posts("/api" + path).LastOrDefault()?.Body;

    // ---------------------------------------------------------------- generators

    static void Images(Ctx c)
    {
        var p = c.NewPlugin();
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a knight with a blue shield, side view");
        p.Set("imageCount", 2);
        p.Set("imageType", "sprite");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(c.Live ? 300 : 30), "image generation never finished: " + p.Status);
        var images = p.Get("generatedImages");
        c.Require(PluginDriver.Count(images) == 2, $"expected 2 images, got {PluginDriver.Count(images)}; status: {p.Status}; dialogs: {string.Join(" / ", p.Dialogs)}");
        foreach (var img in (IEnumerable)images)
            c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(img, "Url")), "image without url");
        if (c.Live) LiveState.ImageUrl = (string)PluginDriver.Prop(((IList)images)[0], "Url");
        if (c.Live) LiveState.ImageUrl2 = (string)PluginDriver.Prop(((IList)images)[1], "Url");
        c.Check(PluginDriver.Count(p.Get("imagePreviewCache")) == 2, $"previews loaded: {PluginDriver.Count(p.Get("imagePreviewCache"))}/2");
        c.CheckClean(p, "/assets/image");
        ClickSave(c, p, "Save to File", "image");
        p.Click("Select");
        c.Check(p.Get("selectedSprite") != null, "'Select' did not select the image for animation");
    }

    static void AnimateSprite(Ctx c)
    {
        var p = c.NewPlugin();
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", c.Live ? LiveState.ImageUrl : FakeFile(c, "input-knight.webp"));
        c.Require(!string.IsNullOrEmpty(p.Get<string>("spritesheetInitialImageUrl")), "no input image (live: run images first)");
        p.Set("spritesheetMotionHint", "walking");
        bool gif = p.Has("spritesheetGif");
        if (gif) p.Set("spritesheetGif", true);
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(c.Live ? 900 : 30), "animation never finished: " + p.Status);
        var sheet = p.Get("currentSpritesheet");
        c.Require(sheet != null, $"no spritesheet; status: {p.Status}; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(sheet, "SpriteSheetB64")), $"spritesheet has no url; status: {p.Status}");
        c.Check(p.Get("spritesheetPreviewTexture") != null, "spritesheet preview not loaded");
        var body = LastBody(c, "/assets/sprite/animate");
        if (body != null)
        {
            var legacy = c.Contract.LegacyModels();
            string model = (string)body["model"];
            c.Check(model != null && !legacy.Contains(model), $"animates with legacy model '{model}'");
        }
        c.CheckClean(p, "/assets/sprite/animate");
        ClickSave(c, p, "Save Spritesheet", "image");
        if (gif || ButtonShown(p, "Save GIF Preview")) ClickSave(c, p, "Save GIF Preview", "gif");
        bool hydra2 = (string)body?["model"] is null or "hydra-2";
        if (!c.Live && hydra2) c.Check(ButtonShown(p, "Save Sound Effect"), "hydra-2 returned a sound effect but there is no button to save it");
        if (ButtonShown(p, "Save Sound Effect")) ClickSave(c, p, "Save Sound Effect", "mp3");
    }

    static void AnimateMargins(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        c.Require(p.Has("spritesheetMarginHorizontal"), "no per-axis margins (field spritesheetMarginHorizontal)");
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", FakeFile(c, "input.webp"));
        foreach (var mode in new[] { "auto", "none", "manual" })
        {
            p.Set("spritesheetMarginMode", mode);
            p.Set("spritesheetMarginHorizontal", 0.25f);
            p.Set("spritesheetMarginVertical", 0.05f);
            p.Click("Animate Sprite");
            c.Require(p.RunUntilIdle(20), $"margin mode {mode} never finished");
            var body = LastBody(c, "/assets/sprite/animate");
            c.Check((string)body["margin_ratio_mode"] == mode, $"mode {mode}: sent margin_ratio_mode {body["margin_ratio_mode"]}");
            if (mode == "manual")
                c.Check(body["margin_ratio_horizontal"]?.GetValue<double>() is > 0.24 and < 0.26 && body["margin_ratio_vertical"]?.GetValue<double>() is > 0.04 and < 0.06,
                    $"manual margins not sent per axis: {body.ToJsonString()}");
        }
        c.CheckClean(p, "/assets/sprite/animate");
    }

    static bool ButtonShown(PluginDriver p, string label) { p.Gui(); return Harness.Buttons.Contains(label); }

    static void Model3DChain(Ctx c)
    {
        var p = c.NewPlugin();
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", c.Live ? LiveState.ImageUrl : FakeFile(c, "input-crate.png"));
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(c.Live ? 1200 : 30), "3D creation never finished: " + p.Status);
        var model = p.Get("current3DModel");
        c.Require(model != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(model, "ModelUrl")), $"no 3D model; status: {p.Status}; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.Check(PluginDriver.Count(p.Get("model3DSnapshotTextures")) >= 1, "3D snapshots not loaded");
        c.CheckClean(p, "/assets/3d-model");
        ClickSave(c, p, "Download 3D Model", "glb");

        p.Click("Use for Rigging");
        c.Require(p.Get("currentModelTab").ToString() == "Rig", "'Use for Rigging' did not switch to the Rig tab");
        p.Click("Rig Model");
        c.Require(p.RunUntilIdle(c.Live ? 1200 : 30), "rigging never finished: " + p.Status);
        var rigged = p.Get("currentRigged3DModel");
        c.Require(rigged != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(rigged, "ModelUrl")), $"no rigged model; status: {p.Status}; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.CheckClean(p, "/assets/3d-model/rig");
        ClickSave(c, p, "Download Rigged Model", "glb");

        p.Click("Use for Animation");
        c.Require(p.Get("currentModelTab").ToString() == "Animate", "'Use for Animation' did not switch to the Animate tab");
        p.Set("model3DAnimateNumVariants", 2);
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(c.Live ? 1200 : 30), "3D animation never finished: " + p.Status);
        var anims = p.Get("current3DAnimations");
        c.Require(PluginDriver.Count(anims) == 2, $"expected 2 animation candidates, got {PluginDriver.Count(anims)}; status: {p.Status}");
        c.CheckClean(p, "/assets/3d-model/animate");
        ClickSave(c, p, "Download Animation GLB", "glb");
        var folderFiles = Directory.GetDirectories(c.OutDir, "folder-*").SelectMany(d => Directory.GetFiles(d)).Count();
        p.Click("Download All Animation GLBs");
        c.Require(p.RunUntilIdle(60), "download-all never finished");
        var after = Directory.GetDirectories(c.OutDir, "folder-*").SelectMany(d => Directory.GetFiles(d)).ToList();
        c.Check(after.Count - folderFiles == 2, $"'Download All Animation GLBs' saved {after.Count - folderFiles} files, expected 2");
        foreach (var f in after) c.Check(Sniff(File.ReadAllBytes(f)) == "glb", $"{Path.GetFileName(f)} is not a GLB");
    }

    // Back view: pasted URL, or picked from the project (normalised like the front image).
    static void Model3DBackView(Ctx c)
    {
        var p = c.NewPlugin();
        c.Require(p.Has("model3DBackImageUrl"), "no back view input (field model3DBackImageUrl)");
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", FakeFile(c, "front.png"));

        // 1. no back view: the field is not sent at all
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "3D creation never finished: " + p.Status);
        c.Check(LastBody(c, "/assets/3d-model")?["back_image"] == null, "back_image sent although none was chosen");

        // 2. a pasted URL goes through as-is
        p.Set("model3DBackImageUrl", FakeFile(c, "back.png"));
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "3D creation with back view never finished: " + p.Status);
        c.Check((string)LastBody(c, "/assets/3d-model")?["back_image"] == FakeFile(c, "back.png"), "pasted back view URL not sent as back_image");

        // 3. picked from the project: becomes a PNG data URI
        string file = Path.Combine(c.OutDir, "back-view.png");
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(512, 512));
        Harness.OpenFilePanel = (title, ext) => title.Contains("Back") ? file : "";
        p.Click("Select Back View");
        c.Check(p.Get<string>("model3DBackImageUrl").StartsWith("data:image/png;base64,"), $"picked back view not loaded as a data URI: {p.Get<string>("model3DBackImageUrl")?.Substring(0, Math.Min(40, p.Get<string>("model3DBackImageUrl")?.Length ?? 0))}");
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "3D creation with picked back view never finished: " + p.Status);
        c.Check(((string)LastBody(c, "/assets/3d-model")?["back_image"] ?? "").StartsWith("data:image/png;base64,"), "picked back view not sent as a PNG data URI");
        c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(p.Get("current3DModel"), "ModelUrl")), "no model with a back view");

        // 4. Clear removes it
        p.Click("Clear");
        c.Check(string.IsNullOrEmpty(p.Get<string>("model3DBackImageUrl")), "'Clear' left the back view set");
        c.CheckClean(p, "/assets/3d-model");
    }

    // Live only: the API accepts back_image and the job completes. (Whether the model's back
    // follows the image needs eyes on the GLB.)
    static void Model3DBackViewLive(Ctx c)
    {
        c.Require(c.Live, "live-only scenario");
        c.Require(LiveState.ImageUrl != null && LiveState.ImageUrl2 != null, "run the images scenario first");
        var p = c.NewPlugin();
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", LiveState.ImageUrl);
        p.Set("model3DBackImageUrl", LiveState.ImageUrl2);
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(1200), "3D creation with back view never finished: " + p.Status);
        var model = p.Get("current3DModel");
        c.Require(model != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(model, "ModelUrl")), $"no model; status: {p.Status}; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.CheckClean(p);
        ClickSave(c, p, "Download 3D Model", "glb");
        c.Note("model url: " + PluginDriver.Prop(model, "ModelUrl"));
    }

    static void Audio(Ctx c, string sub, string path, Action<PluginDriver> fill, string generate, string resultField, string save)
    {
        var p = c.NewPlugin();
        Tab(p, "Audio", "currentAudioTab", sub);
        fill(p);
        p.Click(generate);
        c.Require(p.RunUntilIdle(c.Live ? 600 : 30), $"{sub} never finished: {p.Status}");
        var audio = p.Get(resultField);
        string url = (string)PluginDriver.Prop(audio, "Url");
        c.Require(!string.IsNullOrEmpty(url), $"{sub}: no audio url; status: '{p.Status}'; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.CheckClean(p, path);
        ClickSave(c, p, save, "mp3");
    }

    // Audio round: descriptive preset voices take emotion (never delivery); first-name voices take
    // delivery (never a non-Default emotion). Voice design takes an optional image; clone takes delivery.
    static void SpeechPresetFamilies(Ctx c)
    {
        Audio(c, "SpeechPreset", "/audio/speech-preset", p => { p.Set("speechPresetText", "Welcome, traveler"); p.Set("speechPresetVoiceId", "Serious woman"); p.Set("speechPresetEmotion", "Happy"); p.Set("speechPresetDelivery", "ignored"); }, "Generate Speech", "currentSpeechPreset", "Save Speech");
        var body = LastBody(c, "/audio/speech-preset");
        c.Require(body != null, "no preset request recorded");
        c.Check((string)body["emotion"] == "Happy", $"descriptive voice: emotion not sent ({body})");
        c.Check(body["delivery"] == null, $"descriptive voice: delivery must not be sent ({body})");

        Audio(c, "SpeechPreset", "/audio/speech-preset", p => { p.Set("speechPresetText", "Welcome, traveler"); p.Set("speechPresetVoiceId", "Rachel"); p.Set("speechPresetEmotion", "Happy"); p.Set("speechPresetDelivery", "whispering, out of breath"); }, "Generate Speech", "currentSpeechPreset", "Save Speech");
        body = LastBody(c, "/audio/speech-preset");
        c.Check(body["emotion"] == null, $"first-name voice: emotion must not be sent ({body})");
        c.Check((string)body["delivery"] == "whispering, out of breath", $"first-name voice: delivery not sent ({body})");
    }

    static void VoiceFromImage(Ctx c)
    {
        Audio(c, "Voice", "/audio/voice", p => { p.Set("voiceImage", FakeFile(c, "input-knight.webp")); p.Set("voiceText", "You shall not pass"); }, "Generate Voice", "currentVoice", "Save Voice");
        var body = LastBody(c, "/audio/voice");
        c.Require(body != null, "no voice request recorded");
        c.Check(!string.IsNullOrEmpty((string)body["image"]), $"image not sent ({body})");
        c.Check(body["voice_description"] == null, $"empty description must be omitted ({body})");
    }

    static void SpeechCloneDelivery(Ctx c)
    {
        Audio(c, "Speech", "/audio/speech", p => { p.Set("speechText", "Welcome, traveler"); p.Set("speechSample", FakeFile(c, "sample.mp3")); p.Set("speechDelivery", "angry, shouting"); }, "Generate Speech", "currentSpeech", "Save Speech");
        var body = LastBody(c, "/audio/speech");
        c.Check((string)body?["delivery"] == "angry, shouting", $"delivery not sent ({body})");
    }


    // ---------------------------------------------------------------- 3D: hero / rig in one call

    static void Model3DHeroRig(Ctx c)
    {
        var p = c.NewPlugin();
        c.Require(p.Has("model3DModel") && p.Has("model3DRig"), "no model choice / rig option on Create 3D (fields model3DModel, model3DRig)");
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", FakeFile(c, "front.png"));
        p.Set("model3DBackImageUrl", FakeFile(c, "back.png"));

        // prop: the back view goes; no rig fields unless asked
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "prop creation never finished: " + p.Status);
        var body = LastBody(c, "/assets/3d-model");
        c.Check((string)body?["model"] == "prop", $"model not sent as prop ({body})");
        c.Check(body?["back_image"] != null, "prop: back view not sent");
        c.Check(body?["rig"] == null && body?["rig_type"] == null, $"rig fields sent without Also Rig ({body})");

        // hero: takes the back view too (every model does since Nov 25 2026)
        p.Set("model3DModel", "hero");
        p.Set("model3DRig", true);
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "hero creation never finished: " + p.Status);
        body = LastBody(c, "/assets/3d-model");
        c.Check((string)body?["model"] == "hero", $"model not sent as hero ({body})");
        c.Check(body?["back_image"] != null, "hero: back view not sent (every model takes it)");
        c.Check(body?["rig"]?.GetValue<bool>() == true && (string)body?["joint_naming"] == "mixamo", $"rig fields not sent ({body})");
        // Create rigs with the general rig: the API takes no rig type there.
        c.Check(body?["rig_type"] == null, $"rig_type sent on create, which takes none ({body})");

        // a rigged result is ready for the next steps without the Rig tab
        var rigged = p.Get("currentRigged3DModel");
        c.Check(rigged != null && (string)PluginDriver.Prop(rigged, "ModelUrl") == (string)PluginDriver.Prop(p.Get("current3DModel"), "ModelUrl"), "a model rigged on create did not become the rigged model");
        c.Check(ButtonShown(p, "Use for Animation") && !Harness.Buttons.Contains("Use for Rigging"), "rigged on create still offers Rigging instead of Animation");
        p.Click("Use for Directional Sprites");
        c.Check(p.Get("currentModelTab").ToString() == "Directional", "'Use for Directional Sprites' did not switch tabs");
        c.Check(p.Get<string>("directionalModelInput") == (string)PluginDriver.Prop(p.Get("current3DModel"), "ModelUrl"), "the created model did not reach Directional Sprites");
        c.CheckClean(p, "/assets/3d-model");
    }

    // ---------------------------------------------------------------- Directional Sprites

    static object JVal(object v) => Activator.CreateInstance(Type.GetType("Newtonsoft.Json.Linq.JValue, Newtonsoft.Json", true)!, v);

    static PluginDriver DirectionalPlugin(Ctx c, FakeLudoApi.Behavior b = null)
    {
        var p = c.NewPlugin(b);
        c.Require(p.Has("directionalModelInput"), "no Directional Sprites tab in this build");
        Tab(p, "Models", "currentModelTab", "Directional");
        c.Require(p.RunUntilIdle(20), "styles never loaded");
        p.Gui();
        return p;
    }

    static void Directional(Ctx c)
    {
        var p = DirectionalPlugin(c);
        var styles = p.Get("directionalStyles");
        c.Require(styles != null, $"styles not loaded: {p.Get("directionalStylesError")}");
        c.Check(PluginDriver.Count(PluginDriver.Prop(styles, "Styles")) >= 10, "fewer styles than the API lists");

        p.Set("directionalModelInput", FakeFile(c, "rigged.glb"));
        p.Set("directionalAnimationSource", "preset");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "presets never loaded");
        p.Gui();
        c.Require(PluginDriver.Count(p.Get("animationPresets")) == 3, $"presets: {PluginDriver.Count(p.Get("animationPresets"))}/3");
        c.Check(p.Get<string>("directionalPresetId") == "walk_relaxed", $"first preset not picked: {p.Get<string>("directionalPresetId")}");
        p.Set("directionalPresetCategory", "Poses: Idles & Fidgets");
        p.Gui();
        c.Check(p.Get<string>("directionalPresetId") == "idle_breathing", $"category change did not pick its preset: {p.Get<string>("directionalPresetId")}");

        // a pixel style, with a numeric choice, a custom colour and an advanced bool changed
        p.Set("directionalStyleId", "pixel_art");
        p.Gui();
        var prm = (IDictionary)p.Get("directionalStyleParams");
        prm["resolution"] = JVal(96L);
        prm["outline"] = JVal("#ff0000");
        prm["palette"] = JVal("standard"); // the default: must not be sent
        p.Set("directionalShowAdvanced", true);
        prm["highlights"] = JVal(false);
        p.Gui();
        p.Set("directionalDirections", new List<string> { "S", "SW", "N" });

        p.Click("Preview (free)");
        c.Require(p.RunUntilIdle(30), "preview never finished: " + p.Status);
        c.Check(PluginDriver.Count(p.Get("directionalPreviews")) == 3, $"previews: {PluginDriver.Count(p.Get("directionalPreviews"))}/3; status {p.Status}");
        var frames = (IDictionary)p.Get("directionalPreviewFrames");
        foreach (var d in new[] { "S", "SW", "N" })
        {
            var list = frames.Contains(d) ? (IList)frames[d]! : null;
            c.Check(list != null && list.Count == 3 && list.Cast<object>().All(t => t != null), $"preview {d}: frames not loaded");
        }
        var body = LastBody(c, "/assets/sprite/directional-preview");
        c.Require(body != null, "no preview request recorded");
        c.Check(body["directions"]!.ToJsonString() == "[\"S\",\"SW\",\"N\"]", $"directions {body["directions"]!.ToJsonString()}");
        c.Check(body["style_params"]?["resolution"]?.GetValueKind() == System.Text.Json.JsonValueKind.Number && body["style_params"]!["resolution"]!.GetValue<double>() == 96, $"resolution not sent as the number 96: {body["style_params"]?.ToJsonString()}");
        c.Check((string)body["style_params"]?["outline"] == "#ff0000", $"custom colour not sent: {body["style_params"]?.ToJsonString()}");
        c.Check(body["style_params"]?["palette"] == null, $"a default setting was sent: {body["style_params"]?.ToJsonString()}");
        c.Check(body["style_params"]?["highlights"]?.GetValueKind() == System.Text.Json.JsonValueKind.False, $"advanced bool not sent: {body["style_params"]?.ToJsonString()}");
        c.Check((string)body["preset_id"] == "idle_breathing", $"preset not sent ({body})");
        c.Check(body["crop_loop"] == null, $"crop_loop sent: the API no longer takes it ({body})");
        c.Check(body["num_frames"] == null && body["target_frame_size"] == null, "preview sent sheet-only fields");

        p.Click("Render Spritesheets (3 credits)");
        c.Require(p.RunUntilIdle(30), "spritesheets never finished: " + p.Status);
        c.Require(PluginDriver.Count(p.Get("directionalSheets")) == 3, $"sheets: {PluginDriver.Count(p.Get("directionalSheets"))}/3; status {p.Status}; dialogs {string.Join(" / ", p.Dialogs)}");
        body = LastBody(c, "/assets/sprite/directional");
        c.Check(body?["target_frame_size"]?.GetValue<double>() == 640 && body?["num_frames"]?.GetValue<double>() == 36, $"sheet size/frames ({body})");
        c.Check(body?["loop"] == null, "loop sent while left at the animation's default");
        ClickSave(c, p, "Save Spritesheet", "png");
        p.Click("Save All Spritesheets");
        c.Require(p.RunUntilIdle(30), "save-all never finished");
        var folder = Directory.GetDirectories(c.OutDir, "folder-*").OrderBy(Directory.GetCreationTimeUtc).Last();
        var saved = Directory.GetFiles(folder);
        c.Check(saved.Length == 3 && saved.All(f => f.EndsWith(".png")), $"save-all wrote {saved.Length} files: {string.Join(", ", saved.Select(Path.GetFileName))}");

        p.Click("Render Stills (1.5 credits)");
        c.Require(p.RunUntilIdle(30), "stills never finished: " + p.Status);
        c.Require(PluginDriver.Count(p.Get("directionalStills")) == 3, $"stills: {PluginDriver.Count(p.Get("directionalStills"))}/3");
        ClickSave(c, p, "Save Still", "png");
        p.Click("Animate This Still");
        c.Check(p.Get("currentTab").ToString() == "Sprites" && p.Get("currentSpriteTab").ToString() == "ImageToSpritesheet", "'Animate This Still' did not open Animate Sprite");
        c.Check((p.Get<string>("spritesheetInitialImageUrl") ?? "").Contains("still-S"), "the still did not reach Animate Sprite");

        // every request: contract, dropped fields (stills take no animation), style params
        c.CheckClean(p);
    }

    static void DirectionalSources(Ctx c)
    {
        var p = DirectionalPlugin(c, new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        p.Set("directionalModelInput", FakeFile(c, "rigged.glb"));

        // none: a still pose, no animation or travel fields, no frame count
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "still-pose sheet never finished");
        var body = LastBody(c, "/assets/sprite/directional");
        foreach (var f in new[] { "animation_url", "preset_id", "model_animation", "keep_horizontal_travel", "num_frames" })
            c.Check(body?[f] == null, $"no animation: '{f}' sent ({body})");

        // an animation inside the GLB
        p.Set("directionalAnimationSource", "model_animation");
        p.Gui();
        c.Check(!ButtonEnabled(p, "Render Spritesheets (1 credit)"), "can render with an empty animation name");
        p.Set("directionalModelAnimation", "Walk");
        p.Set("directionalLoop", "off");
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "model_animation sheet never finished");
        body = LastBody(c, "/assets/sprite/directional");
        c.Check((string)body?["model_animation"] == "Walk" && body?["loop"]?.GetValue<bool>() == false, $"model_animation / loop not sent ({body})");

        // from Animate 3D: model and its clip arrive together
        Tab(p, "Models", "currentModelTab", "Animate");
        p.Set("model3DAnimateModelInput", FakeFile(c, "rigged-hero.glb"));
        p.Set("model3DAnimateNumVariants", 2);
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(20), "3D animation never finished");
        p.Click("Use for Directional Sprites");
        c.Check(p.Get("currentModelTab").ToString() == "Directional", "Animate's 'Use for Directional Sprites' did not switch tabs");
        c.Check(p.Get<string>("directionalModelInput") == FakeFile(c, "rigged-hero.glb"), "the animated model did not come along");
        string clip = (string)PluginDriver.Prop(((IList)p.Get("current3DAnimations"))[0], "GlbUrl");
        c.Check(p.Get<string>("directionalAnimationSource") == "animation" && p.Get<string>("directionalAnimationUrl") == clip, "the clip did not come along");
        p.Set("directionalGif", true);
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "animation_url sheet never finished");
        body = LastBody(c, "/assets/sprite/directional");
        c.Check((string)body?["animation_url"] == clip && body?["gif"]?.GetValue<bool>() == true, $"animation_url / gif not sent ({body})");
        c.Check(ButtonShown(p, "Save GIF"), "gif returned but no Save GIF button");
        ClickSave(c, p, "Save GIF", "gif");

        // directions: none chosen means nothing to render
        p.Set("directionalDirections", new List<string>());
        c.Check(!ButtonEnabled(p, "Preview (free)"), "can preview with no direction");
        p.Click("All 8");
        c.Check(PluginDriver.Count(p.Get("directionalDirections")) == 8, "'All 8' did not pick every direction");
        c.CheckClean(p);
    }

    static void DirectionalPreviewSuperseded(Ctx c)
    {
        var p = DirectionalPlugin(c, new FakeLudoApi.Behavior { PreviewSuperseded = true });
        p.Set("directionalModelInput", FakeFile(c, "model.glb"));
        p.Click("Preview (free)");
        c.Require(p.RunUntilIdle(20), "stuck after a superseded preview");
        c.Check(p.ErrorDialogs.Count == 0, $"a replaced preview is not an error: {string.Join(" / ", p.Dialogs)}");
        c.Check(p.Status.Contains("replaced"), $"status does not say the preview was replaced: '{p.Status}'");
    }

    static void DirectionalStylesUnavailable(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { StylesStatus = 503 });
        Tab(p, "Models", "currentModelTab", "Directional");
        c.Require(p.RunUntilIdle(20), "styles request never finished");
        p.Gui();
        c.Check(p.Get("directionalStylesError") != null && ButtonShown(p, "Retry Loading Styles"), "no message / retry when styles fail");
        c.Api.B.StylesStatus = 200;
        p.Click("Retry Loading Styles");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "styles retry never finished");
        c.Check(p.Get("directionalStyles") != null, "retry did not load the styles");
    }

    static bool ButtonEnabled(PluginDriver p, string label)
    {
        try { Harness.ClickButton = label; p.Gui(); bool clicked = Harness.ClickButton == null; Harness.ClickButton = null; return clicked; }
        finally { Harness.ClickButton = null; }
    }

    // Live only (~2 credits): real styles/presets/preview/sheet/still/upscale responses parse.
    // LUDO_LIVE_MODEL is a rigged GLB, LUDO_LIVE_ANIMATION a clip for it.
    static void DirectionalLive(Ctx c)
    {
        c.Require(c.Live, "live-only scenario");
        string model = Environment.GetEnvironmentVariable("LUDO_LIVE_MODEL");
        string anim = Environment.GetEnvironmentVariable("LUDO_LIVE_ANIMATION");
        c.Require(!string.IsNullOrEmpty(model) && !string.IsNullOrEmpty(anim), "set LUDO_LIVE_MODEL and LUDO_LIVE_ANIMATION");
        var p = DirectionalPlugin(c);
        c.Require(p.Get("directionalStyles") != null, $"styles: {p.Get("directionalStylesError")}");
        p.Set("directionalModelInput", model);
        p.Set("directionalAnimationSource", "preset");
        p.Gui();
        c.Require(p.RunUntilIdle(60), "presets never loaded");
        p.Gui();
        c.Require(PluginDriver.Count(p.Get("animationPresets")) > 100, $"presets: {PluginDriver.Count(p.Get("animationPresets"))}");
        p.Set("directionalPresetCategory", "Movement: Walking");
        p.Gui();
        p.Set("directionalStyleId", "pixel_art");
        p.Gui();
        ((IDictionary)p.Get("directionalStyleParams"))["resolution"] = JVal(96L);
        p.Click("Preview (free)");
        c.Require(p.RunUntilIdle(600), "preview never finished: " + p.Status);
        var previews = p.Get("directionalPreviews");
        c.Require(PluginDriver.Count(previews) == 1, $"previews: {PluginDriver.Count(previews)}; status {p.Status}; dialogs {string.Join(" / ", p.Dialogs)}");
        var frameUrls = PluginDriver.Prop(((IList)previews!)[0], "FrameUrls");
        c.Note($"preview: {PluginDriver.Count(frameUrls)} frames, preset {p.Get<string>("directionalPresetId")}");
        c.Check(PluginDriver.Count(frameUrls) > 1, "an animated preview came back with one frame");

        p.Set("directionalAnimationSource", "animation");
        p.Set("directionalAnimationUrl", anim);
        p.Set("directionalFrameSize", 256);
        p.Set("directionalNumFrames", 16);
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(1200), "sheet never finished: " + p.Status);
        var sheets = p.Get("directionalSheets");
        c.Require(PluginDriver.Count(sheets) == 1, $"sheets: {PluginDriver.Count(sheets)}; status {p.Status}; dialogs {string.Join(" / ", p.Dialogs)}");
        var sheet = ((IList)sheets!)[0];
        c.Note($"sheet: {PluginDriver.Prop(sheet, "NumFrames")} frames, {PluginDriver.Prop(sheet, "NumCols")}x{PluginDriver.Prop(sheet, "NumRows")}, {PluginDriver.Prop(sheet, "Fps")} fps");
        c.Check((int)PluginDriver.Prop(sheet, "NumCols")! > 0 && (float)PluginDriver.Prop(sheet, "Fps")! > 0, "sheet grid / fps not read");
        ClickSave(c, p, "Save Spritesheet", null);

        p.Click("Render Stills (0.5 credits)");
        c.Require(p.RunUntilIdle(1200), "still never finished: " + p.Status);
        var stills = p.Get("directionalStills");
        c.Require(PluginDriver.Count(stills) == 1, $"stills: {PluginDriver.Count(stills)}; status {p.Status}; dialogs {string.Join(" / ", p.Dialogs)}");
        var still = ((IList)stills!)[0];
        c.Note($"still: {PluginDriver.Prop(still, "Width")}x{PluginDriver.Prop(still, "Height")}");

        // Upscale the still (under 2048px): a new image comes back.
        p.Set("upscaleImageInput", (string)PluginDriver.Prop(still, "Url"));
        Tab(p, "Sprites", "currentSpriteTab", "Upscale");
        p.Click("Upscale Image (0.5 credits)");
        c.Require(p.RunUntilIdle(600), "upscale never finished: " + p.Status);
        var up = p.Get("currentUpscaledImage");
        c.Require(up != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(up, "Url")), $"no upscaled image; status {p.Status}; dialogs {string.Join(" / ", p.Dialogs)}");
        c.Check((string)PluginDriver.Prop(up, "Url") != (string)PluginDriver.Prop(still, "Url"), "upscale returned the source url");
        c.Note("upscaled: " + PluginDriver.Prop(up, "Url"));
        c.CheckClean(p);
    }

    // ---------------------------------------------------------------- My Animations, Mirror

    static JsonObject Animation(string id, string name, string prompt) => new()
    {
        ["id"] = id, ["name"] = name, ["prompt"] = prompt, ["duration"] = 3.0, ["loop"] = true,
        ["preview_url"] = $"http://127.0.0.1/files/{id}.mp4", ["created_at"] = 1762800000,
    };

    // Generate Animation from the My Animation source, then the new animation is picked and
    // goes out as animation_id; Mirror goes with it (and with a clip) but never elsewhere.
    static void MyAnimationsDirectional(Ctx c)
    {
        var p = DirectionalPlugin(c, new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1, MyAnimations = new() { Animation("6a1f00000000000000000000old1", "zombie-walk", "zombie walk") } });
        p.Set("directionalModelInput", FakeFile(c, "rigged.glb"));
        p.Set("directionalAnimationSource", "my_animation");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "My Animations never loaded");
        p.Gui();
        c.Check(PluginDriver.Count(p.Get("myAnimations")) == 1 && p.Get<string>("directionalMyAnimationId") == "6a1f00000000000000000000old1", $"the account's animation is not listed and picked ({p.Get<string>("directionalMyAnimationId")})");
        c.Check(c.Api.Requests.Any(r => r.Method == "GET" && r.Path == "/api/assets/animations"), "My Animations not read from GET /assets/animations");

        // an empty description cannot be sent
        c.Check(!ButtonEnabled(p, "Generate Animation (0.5 credits)"), "Generate Animation is enabled with no description");
        p.Set("newAnimationPrompt", "overhead sword slash");
        p.Set("newAnimationVariants", 2);
        p.Click("Generate Animations (1 credit)");
        c.Require(p.RunUntilIdle(20), "Generate Animation never finished: " + p.Status);
        var gen = LastBody(c, "/assets/animation");
        c.Check((string)gen?["prompt"] == "overhead sword slash" && gen?["num_variants"]?.GetValue<double>() == 2, $"createAnimation body ({gen})");
        var mine = (IList)p.Get("myAnimations");
        c.Require(mine.Count == 3, $"My Animations has {mine.Count}, expected the old one plus 2 new");
        string made = (string)PluginDriver.Prop(mine[0], "Id");
        c.Check(made != "6a1f00000000000000000000old1" && p.Get<string>("directionalMyAnimationId") == made, "the generated animation was not picked");
        c.Check(p.Status.Contains("My Animations"), $"status does not say where it went: '{p.Status}'");

        // without Mirror
        p.Click("Preview (free)");
        c.Require(p.RunUntilIdle(20), "preview never finished: " + p.Status);
        var body = LastBody(c, "/assets/sprite/directional-preview");
        c.Check((string)body?["animation_id"] == made && body?["preset_id"] == null && body?["mirror"] == null, $"preview: animation_id / no mirror ({body})");
        // with Mirror, on the preview and the sheets
        p.Set("directionalMirror", true);
        p.Click("Preview (free)");
        c.Require(p.RunUntilIdle(20), "mirrored preview never finished");
        c.Check(LastBody(c, "/assets/sprite/directional-preview")?["mirror"]?.GetValue<bool>() == true, "preview: mirror not sent");
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "mirrored sheet never finished");
        body = LastBody(c, "/assets/sprite/directional");
        c.Check((string)body?["animation_id"] == made && body?["mirror"]?.GetValue<bool>() == true && body?["num_frames"] != null, $"sheets: animation_id + mirror ({body})");

        // an Animation Clip takes Mirror too, and only one animation goes out
        p.Set("directionalAnimationSource", "preset");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "Animation Clips never loaded");
        p.Gui();
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "mirrored clip sheet never finished");
        body = LastBody(c, "/assets/sprite/directional");
        c.Check(body?["preset_id"] != null && body?["animation_id"] == null && body?["mirror"]?.GetValue<bool>() == true, $"clip: preset_id + mirror only ({body})");
        p.Set("directionalMirror", false);
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "clip sheet never finished");
        c.Check(LastBody(c, "/assets/sprite/directional")?["mirror"] == null, "clip without Mirror still sends mirror");

        // Mirror left on, then a source that cannot take it: not sent (the API answers 400)
        p.Set("directionalMirror", true);
        p.Set("directionalAnimationSource", "model_animation");
        p.Set("directionalModelAnimation", "Walk");
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "model_animation sheet never finished");
        body = LastBody(c, "/assets/sprite/directional");
        c.Check(body?["mirror"] == null && body?["preset_id"] == null && body?["animation_id"] == null, $"model_animation sent mirror or a second animation ({body})");
        // stills take no animation at all
        p.Click("Render Stills (0.5 credits)");
        c.Require(p.RunUntilIdle(20), "stills never finished");
        body = LastBody(c, "/assets/sprite/directional-stills");
        c.Check(body?["mirror"] == null && body?["animation_id"] == null, $"stills sent an animation ({body})");
        c.CheckClean(p);
    }

    // Animate 3D retargets an Animation Clip or one of My Animations (animate-preset).
    static void AnimationClips3D(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1, MyAnimations = new() { Animation("6a1f00000000000000000000mine", "victory-dance", "victory dance") } });
        Tab(p, "Models", "currentModelTab", "Animate");
        p.Set("model3DAnimateModelInput", FakeFile(c, "rigged-hero.glb"));
        p.Set("model3DAnimateSource", "preset");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "Animation Clips never loaded");
        p.Gui();
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(20), "clip retarget never finished: " + p.Status);
        var body = LastBody(c, "/assets/3d-model/animate-preset");
        c.Check((string)body?["preset_id"] == "walk_relaxed" && body?["animation_id"] == null && body?["mirror"] == null, $"clip retarget body ({body})");
        foreach (var f in new[] { "prompt", "num_variants", "mode", "loop", "augment_prompt" }) c.Check(body?[f] == null, $"clip retarget sent '{f}'");
        c.Check(c.Api.Posts("/api/assets/3d-model/animate").Count == 0, "a clip went to the text animation endpoint");
        c.Require(PluginDriver.Count(p.Get("current3DAnimations")) == 1, $"retarget results: {PluginDriver.Count(p.Get("current3DAnimations"))}");
        ClickSave(c, p, "Download Animation GLB", "glb");

        p.Set("model3DAnimateMirror", true);
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(20), "mirrored clip retarget never finished");
        c.Check(LastBody(c, "/assets/3d-model/animate-preset")?["mirror"]?.GetValue<bool>() == true, "clip retarget: mirror not sent");
        c.Check(ButtonShown(p, "Download Animation GLB") && (bool)PluginDriver.Prop(((IList)p.Get("current3DAnimations"))[0], "Mirror")!, "a mirrored result is not read as mirrored");

        p.Set("model3DAnimateSource", "my_animation");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "My Animations never loaded");
        p.Gui();
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(20), "My Animation retarget never finished");
        body = LastBody(c, "/assets/3d-model/animate-preset");
        c.Check((string)body?["animation_id"] == "6a1f00000000000000000000mine" && body?["preset_id"] == null && body?["mirror"]?.GetValue<bool>() == true, $"My Animation retarget body ({body})");
        p.Set("model3DAnimateMirror", false);
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(20), "unmirrored My Animation retarget never finished");
        c.Check(LastBody(c, "/assets/3d-model/animate-preset")?["mirror"] == null, "mirror sent while off");

        // the result goes on to Directional Sprites like any other clip
        p.Click("Use for Directional Sprites");
        c.Check(p.Get<string>("directionalAnimationSource") == "animation" && (p.Get<string>("directionalAnimationUrl") ?? "").EndsWith("-retarget.glb"), "the retargeted GLB did not reach Directional Sprites");

        // the text description path is unchanged
        Tab(p, "Models", "currentModelTab", "Animate");
        p.Set("model3DAnimateSource", "prompt");
        p.Set("model3DAnimateNumVariants", 1);
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(20), "text animation never finished");
        c.Check(LastBody(c, "/assets/3d-model/animate")?["prompt"] != null, "text animation no longer reaches /assets/3d-model/animate");
        c.CheckClean(p);
    }

    // Animate Sprite from an Animation Clip or one of My Animations (transfer-motion).
    static void AnimateSpriteFromClip(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", FakeFile(c, "input-knight.webp"));
        p.Set("spritesheetSource", "preset");
        p.Set("spritesheetFrameSize", -9); // "Match input frame" is not offered from a clip
        p.Set("spritesheetMarginMode", "auto");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "Animation Clips never loaded");
        p.Gui();
        p.Set("spritesheetClipPerspective", "isometric");
        p.Set("spritesheetClipDirection", "SW");
        p.Set("spritesheetClipPrompt", "keep the cape still");
        p.Set("spritesheetGif", true);
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "clip animation never finished: " + p.Status);
        var body = LastBody(c, "/assets/sprite/transfer-motion");
        c.Require(body != null, "Animate Sprite from a clip did not call transfer-motion");
        c.Check((string)body["preset_id"] == "walk_relaxed" && (string)body["perspective"] == "isometric" && (string)body["direction"] == "SW", $"clip / view not sent ({body})");
        c.Check((string)body["image"] == FakeFile(c, "input-knight.webp") && (string)body["prompt"] == "keep the cape still", $"image / extra instructions ({body})");
        c.Check((string)body["margin_ratio_mode"] == "manual" && body["frame_size"]!.GetValue<double>() == 256, $"clip margins / frame size ({body})");
        c.Check(body["mirror"] == null && body["animation_id"] == null, $"clip: mirror or animation_id sent ({body})");
        c.Check(c.Api.Posts("/api/assets/sprite/animate").Count == 0, "a clip went to the text animation endpoint");
        c.Require(p.Get("currentSpritesheet") != null, "no spritesheet from a clip");
        ClickSave(c, p, "Save Spritesheet", "image");
        ClickSave(c, p, "Save GIF Preview", "gif");

        p.Set("spritesheetMirror", true);
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "mirrored clip animation never finished");
        c.Check(LastBody(c, "/assets/sprite/transfer-motion")?["mirror"]?.GetValue<bool>() == true, "clip: mirror not sent");

        // My Animation: generated here, then played on the sprite
        p.Set("spritesheetSource", "my_animation");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "My Animations never loaded");
        p.Gui();
        c.Check(!ButtonEnabled(p, "Animate Sprite"), "Animate Sprite enabled with no animation of my own");
        p.Set("newAnimationPrompt", "jumps and lands in a crouch");
        p.Click("Generate Animation (0.5 credits)");
        c.Require(p.RunUntilIdle(20), "Generate Animation never finished");
        string made = p.Get<string>("spritesheetMyAnimationId");
        c.Require(!string.IsNullOrEmpty(made), "the generated animation was not picked");
        p.Set("transferModel", "ignis");
        p.Set("transferDuration", 1.5f);
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "My Animation sprite never finished");
        body = LastBody(c, "/assets/sprite/transfer-motion");
        c.Check((string)body?["animation_id"] == made && body?["preset_id"] == null && body?["mirror"]?.GetValue<bool>() == true && (string)body?["model"] == "ignis", $"My Animation body ({body})");
        p.Set("spritesheetMirror", false);
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "unmirrored My Animation sprite never finished");
        c.Check(LastBody(c, "/assets/sprite/transfer-motion")?["mirror"] == null, "mirror sent while off");

        // and the text description path is unchanged (its own model, frame size and margins)
        p.Set("spritesheetSource", "prompt");
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "text animation never finished");
        body = LastBody(c, "/assets/sprite/animate");
        c.Check(body != null && (string)body["margin_ratio_mode"] == "auto" && body["mirror"] == null, $"text animation changed by the clip settings ({body})");
        c.CheckClean(p);
    }

    // The validation paths: an animation deleted in the web app (404), the rules the fake
    // holds the plugin to, and My Animations that cannot be read.
    static void AnimationValidation(Ctx c)
    {
        var p = DirectionalPlugin(c, new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1, MyAnimations = new() { Animation("6a1f00000000000000000000gone", "spin", "spin") } });
        p.Set("directionalModelInput", FakeFile(c, "rigged.glb"));
        p.Set("directionalAnimationSource", "my_animation");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "My Animations never loaded");
        p.Gui();
        // both ids in the plugin's state: only the chosen source's goes out
        p.Set("directionalPresetId", "walk_relaxed");
        lock (c.Api.Animations) c.Api.Animations.Clear(); // deleted in the web app since the list loaded
        p.Click("Render Spritesheets (1 credit)");
        c.Require(p.RunUntilIdle(20), "stuck after a 404");
        var body = LastBody(c, "/assets/sprite/directional");
        c.Check(body?["preset_id"] == null && (string)body?["animation_id"] == "6a1f00000000000000000000gone", $"sent more than the chosen animation ({body})");
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("Animation not found") && d.Message.Contains("404")), $"404 not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.Check(p.Get("directionalSheets") == null, "a failed render left sheets behind");
        p.Click("Refresh My Animations");
        c.Require(p.RunUntilIdle(20), "refresh never finished");
        p.Gui();
        c.Check(PluginDriver.Count(p.Get("myAnimations")) == 0 && !ButtonEnabled(p, "Render Spritesheets (1 credit)"), "after a refresh the deleted animation can still be rendered");

        // the fake answers what the backend answers (so the scenarios above mean something)
        using (var http = new HttpClient())
        {
            int Post(string path, string json)
            {
                var req = new HttpRequestMessage(HttpMethod.Post, c.ApiUrl + path) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
                req.Headers.TryAddWithoutValidation("Authorization", "ApiKey " + c.ApiKey);
                req.Headers.TryAddWithoutValidation("x-ludo-tool", "unity");
                return (int)http.Send(req).StatusCode;
            }
            lock (c.Api.Animations) c.Api.Animations.Add(Animation("6a1f00000000000000000000real", "spin", "spin"));
            c.Check(Post("/assets/sprite/directional-preview", "{\"model\":\"m.glb\",\"preset_id\":\"walk_relaxed\",\"animation_id\":\"6a1f00000000000000000000real\"}") == 400, "fake: preset_id + animation_id is not a 400");
            c.Check(Post("/assets/sprite/directional", "{\"model\":\"m.glb\",\"model_animation\":\"Walk\",\"mirror\":true}") == 400, "fake: mirror without a clip or animation is not a 400");
            c.Check(Post("/assets/3d-model/animate-preset", "{\"model\":\"m.glb\"}") == 400, "fake: animate-preset with neither id is not a 400");
            c.Check(Post("/assets/3d-model/animate-preset", "{\"model\":\"m.glb\",\"preset_id\":\"a\",\"animation_id\":\"6a1f00000000000000000000real\"}") == 400, "fake: animate-preset with both ids is not a 400");
            c.Check(Post("/assets/sprite/transfer-motion", "{\"image\":\"i.png\",\"preset_id\":\"walk_relaxed\"}") == 400, "fake: a clip without a view is not a 400");
            c.Check(Post("/assets/sprite/transfer-motion", "{\"image\":\"i.png\",\"animation_id\":\"6a1f00000000000000000000nope\",\"perspective\":\"low\",\"direction\":\"S\"}") == 404, "fake: someone else's animation is not a 404");
            c.Check(Post("/assets/animation", "{\"prompt\":\"spin\",\"augment_prompt\":false}") == 400, "fake: augment_prompt false without duration is not a 400");
        }

        // My Animations cannot be read: a message and a retry
        var q = DirectionalPlugin(c, new FakeLudoApi.Behavior { AnimationsStatus = 503, PollsUntilDone = 1, PollAfterMs = 1, MyAnimations = new() { Animation("6a1f00000000000000000000older", "spin", "spin") } });
        q.Set("directionalAnimationSource", "my_animation");
        q.Gui();
        c.Require(q.RunUntilIdle(20), "My Animations request never finished");
        q.Gui();
        c.Check(q.Get("myAnimationsError") != null && ButtonShown(q, "Retry Loading My Animations"), "no message / retry when My Animations fail");
        c.Api.B.AnimationsStatus = 200;
        q.Click("Retry Loading My Animations");
        q.Gui();
        c.Require(q.RunUntilIdle(20), "My Animations retry never finished");
        c.Check(PluginDriver.Count(q.Get("myAnimations")) == 1, "retry did not load My Animations");

        // generating while the list never loaded: the whole list is read, the older ones too
        var r = DirectionalPlugin(c, new FakeLudoApi.Behavior { AnimationsStatus = 503, PollsUntilDone = 1, PollAfterMs = 1, MyAnimations = new() { Animation("6a1f00000000000000000000older", "spin", "spin") } });
        r.Set("directionalAnimationSource", "my_animation");
        r.Gui();
        c.Require(r.RunUntilIdle(20), "My Animations request never finished");
        c.Api.B.AnimationsStatus = 200;
        r.Set("newAnimationPrompt", "a cartwheel");
        r.Click("Generate Animation (0.5 credits)");
        c.Require(r.RunUntilIdle(20), "Generate Animation never finished");
        c.Check(PluginDriver.Count(r.Get("myAnimations")) == 2 && !string.IsNullOrEmpty(r.Get<string>("directionalMyAnimationId")) && r.Get<string>("directionalMyAnimationId") != "6a1f00000000000000000000older",
            $"after generating with no list, My Animations has {PluginDriver.Count(r.Get("myAnimations"))} (expected the older one and the new one, the new one picked)");
    }

    // ---------------------------------------------------------------- optional fields

    // Clicks a save button that should write a file and its normal map next to it.
    static void SaveWithNormal(Ctx c, PluginDriver p, string label)
    {
        var before = Directory.GetFiles(c.OutDir, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);
        int dialogsBefore = Harness.Dialogs.Count;
        p.Click(label);
        c.Require(p.RunUntilIdle(60), $"'{label}' never finished");
        foreach (var d in Harness.Dialogs.Skip(dialogsBefore).Where(d => d.Title.Contains("Error"))) c.Failures.Add($"'{label}': dialog {d}");
        var added = Directory.GetFiles(c.OutDir, "*", SearchOption.AllDirectories).Where(f => !before.TryGetValue(f, out var t) || File.GetLastWriteTimeUtc(f) != t).ToList();
        var mains = added.Where(f => !Path.GetFileNameWithoutExtension(f).EndsWith("_normal")).ToList();
        c.Require(mains.Count >= 1, $"'{label}' saved nothing");
        foreach (var main in mains)
        {
            string normal = Path.Combine(Path.GetDirectoryName(main)!, Path.GetFileNameWithoutExtension(main) + "_normal.png");
            c.Check(added.Contains(normal), $"'{label}': no normal map next to {Path.GetFileName(main)} (new files: {string.Join(", ", added.Select(Path.GetFileName))})");
            if (File.Exists(normal)) c.Check(Sniff(File.ReadAllBytes(normal)) == "png", $"{Path.GetFileName(normal)} is not a PNG");
        }
    }

    static void NormalMapsAndOptions(Ctx c)
    {
        // Generate Sprite: free normal maps, saved next to each image
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a stone wall tile");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(20), "image never finished");
        c.Check(LastBody(c, "/assets/image")?["save_normals"] == null, "save_normals sent while off");
        p.Set("generatedImages", Activator.CreateInstance(p.Get("generatedImages").GetType()));
        p.Set("imageSaveNormals", true);
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(20), "image with normal map never finished");
        c.Check(LastBody(c, "/assets/image")?["save_normals"]?.GetValue<bool>() == true, "save_normals not sent");
        c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(((IList)p.Get("generatedImages"))[0], "NormalMapUrl")), "normal_map_url not read");
        SaveWithNormal(c, p, "Save to File");
        c.CheckClean(p, "/assets/image");

        // Animate Sprite: normal map (both sources) and Use Pixel Grid
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", FakeFile(c, "input.webp"));
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "animation never finished");
        var body = LastBody(c, "/assets/sprite/animate");
        c.Check(body?["use_pixel_grid"]?.GetValue<bool>() == true && body?["save_normals"] == null, $"defaults: use_pixel_grid true, no save_normals ({body})");
        p.Set("spritesheetUsePixelGrid", false);
        p.Set("spritesheetSaveNormals", true);
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "animation with normal map never finished");
        body = LastBody(c, "/assets/sprite/animate");
        c.Check(body?["use_pixel_grid"]?.GetValue<bool>() == false && body?["save_normals"]?.GetValue<bool>() == true, $"use_pixel_grid false / save_normals ({body})");
        SaveWithNormal(c, p, "Save Spritesheet");
        p.Set("spritesheetSource", "preset");
        p.Gui();
        c.Require(p.RunUntilIdle(20), "clips never loaded");
        p.Gui();
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "clip animation with normal map never finished");
        body = LastBody(c, "/assets/sprite/transfer-motion");
        c.Check(body?["use_pixel_grid"]?.GetValue<bool>() == false && body?["save_normals"]?.GetValue<bool>() == true, $"transfer: use_pixel_grid / save_normals ({body})");
        SaveWithNormal(c, p, "Save Spritesheet");
        c.CheckClean(p);

        // Directional Sprites: 0.5 credits more per sheet, free with stills
        var d = DirectionalPlugin(c, new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        d.Set("directionalModelInput", FakeFile(c, "rigged.glb"));
        d.Set("directionalDirections", new List<string> { "S", "SW" });
        d.Set("directionalSaveNormals", true);
        d.Click("Preview (free)");
        c.Require(d.RunUntilIdle(20), "preview never finished");
        c.Check(LastBody(c, "/assets/sprite/directional-preview")?["save_normals"] == null, "preview sent save_normals, which it does not take");
        d.Click("Render Spritesheets (3 credits)");
        c.Require(d.RunUntilIdle(20), "sheets with normal maps never finished");
        c.Check(LastBody(c, "/assets/sprite/directional")?["save_normals"]?.GetValue<bool>() == true, "sheets: save_normals not sent");
        SaveWithNormal(c, d, "Save Spritesheet");
        SaveWithNormal(c, d, "Save All Spritesheets");
        d.Click("Render Stills (1 credit)");
        c.Require(d.RunUntilIdle(20), "stills with normal maps never finished");
        c.Check(LastBody(c, "/assets/sprite/directional-stills")?["save_normals"]?.GetValue<bool>() == true, "stills: save_normals not sent");
        SaveWithNormal(c, d, "Save All Stills");
        c.CheckClean(d);

        // Audio: Loop on sound effects and music
        Audio(c, "SoundEffect", "/audio/sound-effect", a => { a.Set("soundEffectDescription", "rain on a tin roof"); a.Set("soundEffectLoop", true); }, "Generate Sound Effect", "currentSoundEffect", "Save Sound Effect");
        c.Check(LastBody(c, "/audio/sound-effect")?["loop"]?.GetValue<bool>() == true, "sound effect: loop not sent");
        Audio(c, "Music", "/audio/music", a => { a.Set("musicDescription", "tavern theme"); a.Set("musicLoop", true); }, "Generate Music", "currentMusic", "Save Music");
        c.Check(LastBody(c, "/audio/music")?["loop"]?.GetValue<bool>() == true, "music: loop not sent");
    }

    // ---------------------------------------------------------------- Edit Image

    static void EditImageModes(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        c.Require(p.Has("editImageInput"), "no Edit Image in this build");
        // from a generated image's card
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a knight");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(20), "image generation never finished");
        string url = (string)PluginDriver.Prop(((IList)p.Get("generatedImages"))[0], "Url");
        p.Click("Edit");
        c.Check(p.Get("currentSpriteTab").ToString() == "Edit" && p.Get<string>("editImageInput") == url, "the card's Edit did not open Edit Image with the image");
        c.Check(!ButtonEnabled(p, "Edit Image (0.5 credits)"), "Edit Image enabled without a description of the change");
        p.Set("editPrompt", "give the knight a red cape");
        p.Click("Edit Image (0.5 credits)");
        c.Require(p.RunUntilIdle(20), "edit never finished: " + p.Status);
        var body = LastBody(c, "/assets/image/edit");
        c.Check((string)body?["image"] == url && (string)body?["prompt"] == "give the knight a red cape" && body?["n"]?.GetValue<double>() == 1, $"edit body ({body})");
        foreach (var f in new[] { "mask", "mask_mode", "image_type", "augment_prompt", "reference_image" }) c.Check(body?[f] == null, $"edit sent '{f}'");
        c.Require(PluginDriver.Count(p.Get("editResults")) == 1, "no edited image");
        ClickSave(c, p, "Save Edited Image", "png");
        c.CheckClean(p, "/assets/image/edit");

        // Edit with Mask: image and mask from the project, same size; a type and normal maps
        string imageFile = Path.Combine(c.OutDir, "edit-source.png"), maskFile = Path.Combine(c.OutDir, "edit-mask.png");
        File.WriteAllBytes(imageFile, UnityEngine.FakeImage.Png(512, 384));
        File.WriteAllBytes(maskFile, UnityEngine.FakeImage.Png(512, 384));
        Harness.OpenFilePanel = (title, ext) => title.Contains("Mask") ? maskFile : imageFile;
        p.Click("Select from Project");
        p.Set("editMode", "mask_replace");
        p.Gui();
        c.Check(!ButtonEnabled(p, "Edit with Mask (1 credit)"), "Edit with Mask enabled without a mask");
        p.Click("Select Mask");
        p.Set("editImageType", "sprite");
        p.Set("editSaveNormals", true);
        p.Set("editPrompt", "a wooden shield");
        p.Click("Edit with Mask (1 credit)");
        c.Require(p.RunUntilIdle(20), "masked edit never finished: " + p.Status);
        body = LastBody(c, "/assets/image/edit");
        c.Check(((string)body?["mask"] ?? "").StartsWith("data:image/png;base64,") && (string)body?["mask_mode"] == "replace" && (string)body?["prompt"] == "a wooden shield", $"mask edit body (mask_mode {body?["mask_mode"]}, prompt {body?["prompt"]})");
        c.Check((string)body?["image_type"] == "sprite" && body?["save_normals"]?.GetValue<bool>() == true, "image_type / save_normals not sent");
        SaveWithNormal(c, p, "Save Edited Image");

        // Erase with Mask: no prompt and no reference go out, 1 credit each
        p.Set("editMode", "mask_erase");
        p.Set("editReferenceImage", FakeFile(c, "ref.png"));
        p.Set("editCount", 2);
        p.Click("Erase with Mask (2 credits)");
        c.Require(p.RunUntilIdle(20), "erase never finished: " + p.Status);
        body = LastBody(c, "/assets/image/edit");
        c.Check((string)body?["mask_mode"] == "erase" && body?["prompt"] == null && body?["reference_image"] == null && body?["n"]?.GetValue<double>() == 2, $"erase body ({body?["mask_mode"]}, prompt {body?["prompt"]}, ref {body?["reference_image"]})");
        c.Check(PluginDriver.Count(p.Get("editResults")) == 2, "erase results");
        c.CheckClean(p, "/assets/image/edit");

        // a mask of another size: refused before any request when both sizes are known...
        File.WriteAllBytes(maskFile, UnityEngine.FakeImage.Png(256, 256));
        p.Click("Select Mask");
        int posts = c.Api.Posts("/api/assets/image/edit").Count;
        c.Check(!ButtonEnabled(p, "Erase with Mask (2 credits)"), "a mask of the wrong size can be sent");
        c.Check(c.Api.Posts("/api/assets/image/edit").Count == posts, "a mismatched mask was sent");
        // ...and the API's 400 is shown when the image's size is not known here (a pasted image)
        p.Set("editImageInput", "data:image/png;base64," + Convert.ToBase64String(UnityEngine.FakeImage.Png(512, 384)));
        p.Set("editSourceWidth", 0);
        p.Click("Erase with Mask (2 credits)");
        c.Require(p.RunUntilIdle(20), "stuck after a 400");
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("same size")), $"mask size 400 not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
    }

    static void PixelArtMode(Ctx c)
    {
        var p = c.NewPlugin();
        Tab(p, "Sprites", "currentSpriteTab", "Edit");
        string file = Path.Combine(c.OutDir, "to-pixelate.png");
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(512, 384));
        Harness.OpenFilePanel = (title, ext) => file;
        p.Click("Select from Project");
        p.Set("editMode", "pixel_art");
        p.Set("pixelArtPixelSize", 8f);
        p.Set("pixelArtKeepColors", false);
        p.Set("pixelArtPaletteSize", 16);
        p.Click("Convert to Pixel Art (free)");
        c.Require(p.RunUntilIdle(20), "pixel art never finished: " + p.Status);
        var body = LastBody(c, "/assets/image/pixel-art");
        c.Check(body?["pixel_size"]?.GetValue<double>() == 8 && body?["palette_size"]?.GetValue<double>() == 16 && ((string)body?["image"] ?? "").StartsWith("data:image/png"), $"pixel art body ({body?["pixel_size"]}, {body?["palette_size"]})");
        c.Check(c.Api.JobsCreated == 0 && c.Api.Polls().Count == 0, "pixel art is synchronous, but a job was polled");
        var art = p.Get("currentPixelArt");
        c.Require(art != null && (int)PluginDriver.Prop(art, "Columns")! == 64, $"pixel art result not read; status {p.Status}");
        c.Check(p.Status.Contains("64x48"), $"status does not give the art's size: '{p.Status}'");
        ClickSave(c, p, "Save Pixel Art", "png");
        c.CheckClean(p, "/assets/image/pixel-art");

        // all colours kept: no palette_size; Detect: no pixel_size, and the API's 400 is shown
        p.Set("pixelArtKeepColors", true);
        p.Set("pixelArtDetectSize", true);
        p.Click("Convert to Pixel Art (free)");
        c.Require(p.RunUntilIdle(20), "stuck after a 400");
        body = LastBody(c, "/assets/image/pixel-art");
        c.Check(body?["pixel_size"] == null && body?["palette_size"] == null, $"Detect / Keep All Colors still sent sizes ({body?["pixel_size"]}, {body?["palette_size"]})");
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("pixel_size")), $"no-grid 400 not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
    }

    static void NormalMapMode(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a brick wall tile");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(20), "image generation never finished");
        string url = (string)PluginDriver.Prop(((IList)p.Get("generatedImages"))[0], "Url");
        p.Click("Edit");
        p.Set("editMode", "normal_map");
        p.Click("Generate Normal Map (free)");
        c.Require(p.RunUntilIdle(20), "normal map never finished: " + p.Status);
        var body = LastBody(c, "/assets/image/normal-map");
        c.Check((string)body?["image"] == url && body?.Count == 2, $"normal map body: image (and request_id) only ({body})");
        var made = p.Get("currentNormalMap");
        c.Require(made != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(made, "NormalMapUrl")), "no normal map");
        c.Check(PluginDriver.Count(p.Get("editResults")) == 0, "a normal map showed up as an edited image");
        string saved = ClickSave(c, p, "Save Normal Map", "png");
        c.Check(saved != null && Path.GetFileNameWithoutExtension(saved).EndsWith("_normal"), $"the normal map is not named <name>_normal: {Path.GetFileName(saved)}");
        SaveWithNormal(c, p, "Save Image and Normal Map");
        c.CheckClean(p, "/assets/image/normal-map");

        // over the rate limit: the API's reason is shown
        var q = c.NewPlugin(new FakeLudoApi.Behavior { SubmitStatus = 429, SubmitMessage = "Too many requests, please try again later." });
        Tab(q, "Sprites", "currentSpriteTab", "Edit");
        q.Set("editImageInput", FakeFile(c, "wall.png"));
        q.Set("editMode", "normal_map");
        q.Click("Generate Normal Map (free)");
        c.Require(q.RunUntilIdle(20), "stuck after a 429");
        c.Check(q.ErrorDialogs.Any(d => d.Message.Contains("Too many requests")), $"429 not shown; dialogs: {string.Join(" / ", q.Dialogs)}");
        c.Check(q.Get("currentNormalMap") == null, "a failed map left a result");
    }

    // ---------------------------------------------------------------- Create 3D: starting image

    static void StartingImage(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Models", "currentModelTab", "Create");
        c.Check(!ButtonShown(p, "Generate Starting Image (0.5 credits)"), "the starting image section is open before it is asked for");
        p.Set("model3DShowStartImage", true);
        c.Check(!ButtonEnabled(p, "Generate Starting Image (0.5 credits)"), "can generate with neither a description nor an image");
        // from a description
        p.Set("model3DStartPrompt", "a knight in green armour, full body, standing");
        p.Click("Generate Starting Image (0.5 credits)");
        c.Require(p.RunUntilIdle(20), "starting image never finished: " + p.Status);
        var body = LastBody(c, "/assets/3d-model/image");
        c.Check((string)body?["prompt"] == "a knight in green armour, full body, standing" && body?["image"] == null, $"description-only body ({body})");
        string url = (string)PluginDriver.Prop(p.Get("model3DStartImage"), "Url");
        c.Require(!string.IsNullOrEmpty(url), "no starting image");
        c.Check(p.Get<string>("model3DImageUrl") == url, "the starting image did not go into the image field");
        ClickSave(c, p, "Save Starting Image", "image");
        // and on to the model
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(20), "3D creation never finished");
        c.Check((string)LastBody(c, "/assets/3d-model")?["image"] == url, "Create 3D did not use the starting image");

        // a redraw of a project image, with changes
        string file = Path.Combine(c.OutDir, "concept.png");
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(800, 800));
        Harness.OpenFilePanel = (title, ext) => title.Contains("Starting") ? file : "";
        p.Set("model3DStartPrompt", "add a red cape");
        p.Click("Pick Starting Model Image");
        p.Click("Generate Starting Image (0.5 credits)");
        c.Require(p.RunUntilIdle(20), "redraw never finished");
        body = LastBody(c, "/assets/3d-model/image");
        c.Check(((string)body?["image"] ?? "").StartsWith("data:image/") && (string)body?["prompt"] == "add a red cape", $"redraw body (image {((string)body?["image"])?.Substring(0, 20)}, prompt {body?["prompt"]})");
        c.CheckClean(p);

        // the API's own check: neither prompt nor image is a 400 (the button prevents it)
        using var http = new HttpClient();
        var req = new HttpRequestMessage(HttpMethod.Post, c.ApiUrl + "/assets/3d-model/image") { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        req.Headers.TryAddWithoutValidation("Authorization", "ApiKey " + c.ApiKey);
        req.Headers.TryAddWithoutValidation("x-ludo-tool", "unity");
        c.Check((int)http.Send(req).StatusCode == 400, "fake: an empty starting image request is not a 400");
    }

    // ---------------------------------------------------------------- Directional Sprites: accessories

    static void DirectionalAccessories(Ctx c)
    {
        var p = DirectionalPlugin(c, new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        string model = FakeFile(c, "rigged.glb");
        p.Set("directionalModelInput", model);
        c.Check(!ButtonShown(p, "Fit the Item (free)"), "the Accessories step is open before it is asked for");
        p.Set("directionalShowAccessories", true);
        c.Check(!ButtonEnabled(p, "Fit the Item (free)"), "can fit with no item");

        // the automatic fit: nothing but the model, the item and its name
        p.Set("accessoryItemInput", FakeFile(c, "sword.glb"));
        p.Set("accessoryName", "rusty sword");
        p.Click("Fit the Item (free)");
        c.Require(p.RunUntilIdle(20), "fit never finished: " + p.Status);
        var body = LastBody(c, "/assets/sprite/directional-accessory-fit");
        c.Check((string)body?["model"] == model && (string)body?["item"] == FakeFile(c, "sword.glb") && (string)body?["name"] == "rusty sword", $"fit body ({body})");
        foreach (var f in new[] { "kind", "point", "bone", "size", "move", "turn", "flip", "grip", "request_id" }) c.Check(body?[f] == null, $"automatic fit sent '{f}'");
        var fit = p.Get("accessoryFit");
        c.Require(fit != null && (string)PluginDriver.Prop(fit, "Kind") == "blade", "fit not read");
        var frames = (IDictionary)p.Get("accessoryPreviewFrames");
        c.Check(frames.Count == 2 && frames.Values.Cast<IList>().All(l => l.Count == 4 && l.Cast<object>().All(t => t != null)), "fit previews (SW, SE, 4 frames each) not loaded");

        // adjusted: size, move, turn, end for end; each sent in full
        p.Set("accessorySize", 150f);
        p.Set("accessoryMoveUp", 5f);
        p.Set("accessoryTurnOut", 90f);
        p.Set("accessoryFlip", true);
        p.Click("Fit the Item (free)");
        c.Require(p.RunUntilIdle(20), "adjusted fit never finished");
        body = LastBody(c, "/assets/sprite/directional-accessory-fit");
        c.Check(body?["size"]?.GetValue<double>() == 150 && body?["move"]?["up"]?.GetValue<double>() == 5 && body?["move"]?["forward"]?.GetValue<double>() == 0
            && body?["turn"]?["out"]?.GetValue<double>() == 90 && body?["flip"]?.GetValue<bool>() == true && body?["grip"] == null, $"adjusted fit body ({body})");
        p.Click("Add to the List");
        // a second item, never fitted: it goes with its adjustments instead of a placement
        p.Set("accessoryItemInput", FakeFile(c, "shield.glb"));
        p.Set("accessoryKind", "shield");
        p.Set("accessorySize", 100f); p.Set("accessoryMoveUp", 0f); p.Set("accessoryTurnOut", 0f); p.Set("accessoryFlip", false);
        p.Set("accessoryGrip", false);
        p.Click("Add to the List");
        c.Check(PluginDriver.Count(p.Get("directionalAccessories")) == 2, "items not listed");

        p.Click("Put Accessories on the Model (free)");
        c.Require(p.RunUntilIdle(20), "attach never finished: " + p.Status);
        body = LastBody(c, "/assets/sprite/directional-accessories");
        var items = body?["items"]?.AsArray();
        c.Require(items != null && items.Count == 2, $"attach items ({body})");
        c.Check((string)body!["model"] == model && body["keep_saved"]?.GetValue<bool>() == false, $"attach did not go on the model with the full set (keep_saved false): {body["model"]}, {body["keep_saved"]}");
        c.Check(items[0]!["placement"]?["base_scale"] != null && (string)items[0]!["name"] == "rusty sword" && items[0]!["size"] == null, $"a fitted item goes with its placement only ({items[0]})");
        c.Check(items[1]!["placement"] == null && (string)items[1]!["kind"] == "shield" && items[1]!["grip"]?.GetValue<bool>() == false, $"an unfitted item goes with its adjustments ({items[1]})");
        string composed = p.Get<string>("directionalModelInput");
        c.Check(composed != model && composed.Contains("with-items-"), "the model with its accessories did not replace the model");

        // previews and renders use it; fitting again starts from the model, not the composed GLB
        p.Click("Preview (free)");
        c.Require(p.RunUntilIdle(20), "preview never finished");
        c.Check((string)LastBody(c, "/assets/sprite/directional-preview")?["model"] == composed, "the preview did not use the model with its accessories");
        p.Set("accessoryItemInput", FakeFile(c, "helmet.glb"));
        p.Click("Fit the Item (free)");
        c.Require(p.RunUntilIdle(20), "third fit never finished");
        c.Check((string)LastBody(c, "/assets/sprite/directional-accessory-fit")?["model"] == model, "a fit went onto the composed GLB (items would stack)");
        p.Click("Back to the Model Without Them");
        c.Check(p.Get<string>("directionalModelInput") == model, "'Back to the Model Without Them' did not restore the model");
        p.Click("Remove");
        c.Check(PluginDriver.Count(p.Get("directionalAccessories")) == 1, "'Remove' did not take the item off the list");
        // another model: the list fitted to the old skeleton goes
        p.Set("directionalModelInput", FakeFile(c, "other-rigged.glb"));
        p.Gui();
        c.Check(PluginDriver.Count(p.Get("directionalAccessories")) == 0, "items fitted to another model stayed on the list");
        c.CheckClean(p);

        // a model with no skeleton: the API's message is shown
        var q = DirectionalPlugin(c, new FakeLudoApi.Behavior { AccessoryStatus = 400 });
        q.Set("directionalModelInput", FakeFile(c, "static.glb"));
        q.Set("directionalShowAccessories", true);
        q.Set("accessoryItemInput", FakeFile(c, "sword.glb"));
        q.Click("Fit the Item (free)");
        c.Require(q.RunUntilIdle(20), "stuck after a failed fit");
        c.Check(q.ErrorDialogs.Any(d => d.Message.Contains("Rig it first")), $"fit failure not shown; dialogs: {string.Join(" / ", q.Dialogs)}");
        c.Check(q.Get("accessoryFit") == null, "a failed fit left a result");
    }

    // ---------------------------------------------------------------- Upscale Image

    static void Upscale(Ctx c)
    {
        var p = c.NewPlugin();
        c.Require(p.Has("upscaleImageInput"), "no Upscale Image in this build");
        // from an image card
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a potion");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(30), "image generation never finished");
        var image = ((IList)p.Get("generatedImages"))[0];
        c.Check((int)PluginDriver.Prop(image, "Width")! > 0, "image size not taken from its preview");
        p.Click("Upscale");
        c.Check(p.Get("currentSpriteTab").ToString() == "Upscale", "'Upscale' did not open Upscale Image");
        c.Check(p.Get<string>("upscaleImageInput") == (string)PluginDriver.Prop(image, "Url"), "the image did not reach Upscale Image");
        p.Click("Upscale Image (0.5 credits)");
        c.Require(p.RunUntilIdle(30), "upscale never finished: " + p.Status);
        var result = p.Get("currentUpscaledImage");
        c.Require(result != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(result, "Url")), $"no upscaled image; status {p.Status}; dialogs {string.Join(" / ", p.Dialogs)}");
        c.Check(PluginDriver.Count(p.Get("generatedImages")) == 1, "upscaling changed the generated images list");
        ClickSave(c, p, "Save Upscaled Image", "png");

        // from the project: the file goes unchanged (no resize, no re-encode)
        string file = Path.Combine(c.OutDir, "to-upscale.png");
        var bytes = UnityEngine.FakeImage.Png(1500, 900);
        File.WriteAllBytes(file, bytes);
        Harness.OpenFilePanel = (title, ext) => title.Contains("Upscale") ? file : "";
        p.Click("Select from Project");
        c.Check(p.Get<string>("upscaleImageInput") == "data:image/png;base64," + Convert.ToBase64String(bytes), "project image was changed before upload");
        c.Check(p.Get<int>("upscaleSourceWidth") == 1500, "project image size not read");
        p.Click("Upscale Image (0.5 credits)");
        c.Require(p.RunUntilIdle(30), "project upscale never finished");
        c.Check((string)LastBody(c, "/assets/image/upscale")?["image"] == "data:image/png;base64," + Convert.ToBase64String(bytes), "project image not sent as is");

        // 2048px or more on the longest side: refused before any request
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(2048, 1024));
        p.Click("Select from Project");
        int posts = c.Api.Posts("/api/assets/image/upscale").Count;
        c.Check(!ButtonEnabled(p, "Upscale Image (0.5 credits)"), "a 2048px image can be sent for upscaling");
        c.Check(c.Api.Posts("/api/assets/image/upscale").Count == posts, "an oversize image was sent");

        // over 3 megapixels, though under 2048px: refused too (the API's own rule since Nov 19 2026)
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(1900, 1700));
        p.Click("Select from Project");
        c.Check(!ButtonEnabled(p, "Upscale Image (0.5 credits)"), "a 1900x1700 (3.2 MP) image can be sent for upscaling");
        // exactly 3 megapixels goes through
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(2000, 1500));
        p.Click("Select from Project");
        c.Check(ButtonEnabled(p, "Upscale Image (0.5 credits)"), "a 2000x1500 (3.0 MP) image is refused, but the API takes it");
        c.Check(c.Api.Posts("/api/assets/image/upscale").Count == posts, "an oversize image was sent");
        c.CheckClean(p);
    }

    // ---------------------------------------------------------------- failure paths

    static void JobFails(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { FailWith = new JsonObject { ["status"] = 400, ["message"] = "The prompt was flagged by the content filter" } });
        Tab(p, "Audio", "currentAudioTab", "SoundEffect");
        p.Set("soundEffectDescription", "sword clash");
        p.Click("Generate Sound Effect");
        c.Require(p.RunUntilIdle(30), "stuck after a failed job: " + p.Status);
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("content filter")), $"failure reason not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.Check(p.Status.Contains("content filter"), $"status doesn't carry the reason: '{p.Status}'");
        var r = p.Get("currentSoundEffect");
        c.Check(r == null || string.IsNullOrEmpty((string)PluginDriver.Prop(r, "Url")), "a failed job left a result behind");
        c.Check(!Harness.Dialogs.Any(d => d.Message.Contains("successfully")) && !p.Status.Contains("success"), $"failed job reported as success: '{p.Status}'");
    }

    static void QueueFull(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior
        {
            SubmitStatus = 429,
            SubmitCode = "PENDING_JOBS_LIMIT",
            SubmitMessage = "Your generation queue is full: up to 50 generations can be waiting or running at once.",
        });
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a potion");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(30), "stuck after 429: " + p.Status);
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("queue is full")), $"429 reason not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.Check(PluginDriver.Count(p.Get("generatedImages")) == 0, "results appeared after a 429");
    }

    static void BadApiKey(Ctx c)
    {
        var p = c.NewPlugin();
        p.Set("apiKey", "wrong-key");
        Tab(p, "Audio", "currentAudioTab", "Music");
        p.Set("musicDescription", "calm village theme");
        p.Click("Generate Music");
        c.Require(p.RunUntilIdle(30), "stuck after 401: " + p.Status);
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("Invalid API key")), $"401 reason not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
    }

    static void ValidationError(Ctx c)
    {
        var p = c.NewPlugin();
        Tab(p, "Audio", "currentAudioTab", "Voice");
        p.Set("voiceDescription", "old wizard");
        p.Set("voiceText", "You shall not pass");
        p.Set("voiceType", "robot"); // not in the enum
        p.Set("voiceTypeOptions", new[] { "human", "non-human", "robot" });
        p.Click("Generate Voice");
        c.Require(p.RunUntilIdle(30), "stuck after 400: " + p.Status);
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("is not one of")), $"400 reason not shown; dialogs: {string.Join(" / ", p.Dialogs)}");
    }

    static void PollRateLimited(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollRateLimitOnce = 1, PollsUntilDone = 2 });
        Tab(p, "Audio", "currentAudioTab", "SoundEffect");
        p.Set("soundEffectDescription", "coin pickup");
        p.Click("Generate Sound Effect");
        c.Require(p.RunUntilIdle(30), "stuck after a 429 on the poll: " + p.Status);
        c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(p.Get("currentSoundEffect"), "Url")), $"a 429 on a status poll lost the result; status: '{p.Status}'; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.CheckClean(p);
    }

    // poll_after_ms longer than the plugin's own tick, so ignoring it shows.
    static void HonoursPollAfter(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollAfterMs = 800, PollsUntilDone = 3 });
        Tab(p, "Audio", "currentAudioTab", "SoundEffect");
        p.Set("soundEffectDescription", "footsteps on gravel");
        p.Click("Generate Sound Effect");
        c.Require(p.RunUntilIdle(30), "never finished: " + p.Status);
        c.Check(c.Api.Polls().Count == 3, $"expected 3 polls, got {c.Api.Polls().Count}");
        c.Check(c.Api.Polls().All(r => r.Query.Contains("wait=")), "status polls don't long-poll (?wait=)");
        c.CheckClean(p);
    }

    // The gateway 502s and one response is lost after the job was created: retries must
    // reuse the request_id so exactly one job (one charge) exists.
    static void SubmitGatewayRetry(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { SubmitGatewayErrors = 1, LoseSubmitResponses = 1 });
        c.Require(p.Has("submitRetryBaseSeconds"), "submits are not retried (field submitRetryBaseSeconds)");
        p.Set("submitRetryBaseSeconds", 0.3f);
        Tab(p, "Audio", "currentAudioTab", "SoundEffect");
        p.Set("soundEffectDescription", "thunder");
        p.Click("Generate Sound Effect");
        c.Require(p.RunUntilIdle(30), "never finished after gateway errors: " + p.Status);
        c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(p.Get("currentSoundEffect"), "Url")), $"no result after transient 502s; status: '{p.Status}'; dialogs: {string.Join(" / ", p.Dialogs)}");
        var posts = c.Api.Posts("/api/audio/sound-effect");
        c.Check(posts.Count == 3, $"expected 3 submits (502, lost 502, ok), got {posts.Count}");
        var ids = posts.Select(r => (string)r.Body?["request_id"]).Distinct().ToList();
        c.Check(ids.Count == 1 && ids[0] != null, $"retries did not reuse one request_id: {string.Join(", ", ids)}");
        c.Check(c.Api.JobsCreated == 1, $"{c.Api.JobsCreated} jobs created for one click");
        c.CheckClean(p);

        // A second click is a new generation: new request_id.
        p.Click("Generate Sound Effect");
        c.Require(p.RunUntilIdle(30), "second click never finished");
        c.Check(c.Api.Posts("/api/audio/sound-effect").Select(r => (string)r.Body?["request_id"]).Distinct().Count() == 2, "second click reused the first click's request_id");
    }

    static void GatewayDown(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { SubmitGatewayErrors = 99 });
        p.Set("submitRetryBaseSeconds", 0.2f);
        Tab(p, "Audio", "currentAudioTab", "Music");
        p.Set("musicDescription", "boss battle");
        p.Click("Generate Music");
        c.Require(p.RunUntilIdle(30), "stuck while the gateway is down: " + p.Status);
        c.Check(c.Api.Posts().Count == 4, $"expected 4 attempts, got {c.Api.Posts().Count}");
        var d = p.ErrorDialogs.FirstOrDefault();
        c.Check(d != null && d.Message.Contains("temporarily unavailable") && !d.Message.Contains("<html"), $"outage message not readable: {d}");
    }

    static void PollConnectionDrop(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { CloseSocketOnFirstPoll = true, PollsUntilDone = 2 });
        Tab(p, "Audio", "currentAudioTab", "SoundEffect");
        p.Set("soundEffectDescription", "door creak");
        p.Click("Generate Sound Effect");
        c.Require(p.RunUntilIdle(30), "stuck after a dropped poll: " + p.Status);
        c.Check(!string.IsNullOrEmpty((string)PluginDriver.Prop(p.Get("currentSoundEffect"), "Url")), $"a dropped status poll lost the result; status: '{p.Status}'; dialogs: {string.Join(" / ", p.Dialogs)}");
    }

    static void LongJobShowsProgress(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { NeverFinish = true, PollAfterMs = 100 });
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", FakeFile(c, "input-crate.png"));
        c.Require(p.Has("jobTimeoutSeconds"), "no client-side job timeout (field jobTimeoutSeconds)");
        p.Set("jobTimeoutSeconds", 3f);
        p.Click("Create 3D Model");
        p.RunFor(1.5);
        c.Check(p.Processing, "gave up on a running job too early");
        c.Check(p.Status.Contains("running") || p.Status.Contains("queued") || p.Status.Contains("s)"), $"no progress in status while running: '{p.Status}'");
        c.Require(p.RunUntilIdle(15), "never gave up on a job that doesn't finish");
        c.Check(p.ErrorDialogs.Any(d => d.Message.Contains("job_")), $"timeout message doesn't name the job; dialogs: {string.Join(" / ", p.Dialogs)}");
        int polls = c.Api.Polls().Count;
        c.Check(polls >= 2 && polls < 60, $"{polls} polls in ~3s");
        lock (c.Api.Violations) foreach (var v in c.Api.Violations) c.Failures.Add("contract: " + v);
    }

    // ---------------------------------------------------------------- UI / contract sweep

    static void EveryScreenRenders(Ctx c)
    {
        var p = c.NewPlugin();
        var screens = new (string tab, string field, string[] subs)[]
        {
            ("Sprites", "currentSpriteTab", new[] { "Image", "ImageToSpritesheet", "EditSpritesheet", "Upscale", "Edit", "Tileset" }),
            ("Models", "currentModelTab", new[] { "Create", "Rig", "Animate", "Directional", "Export" }),
            ("Audio", "currentAudioTab", new[] { "SoundEffect", "Music", "Ambiance", "Voice", "Speech", "SpeechPreset", "FromSample" }),
            ("Video", "currentVideoTab", new[] { "FromAudio", "Extend", "RemoveBackground" }),
            ("Settings", null, new string[] { null }),
        };
        foreach (var (tab, field, subs) in screens)
            foreach (var sub in subs)
            {
                try
                {
                    if (field != null && sub != null && !Enum.GetNames(p.Get(field).GetType()).Contains(sub)) { c.Note($"{tab}/{sub}: not in this build"); continue; }
                    Tab(p, tab, field, sub); p.Gui();
                }
                catch (Exception e) { c.Failures.Add($"{tab}/{sub}: OnGUI threw {e.GetType().Name}: {e.Message}"); }
            }
        // No API key: the key screen must render and nothing else.
        var q = c.NewPlugin();
        q.Set("apiKey", "");
        q.Gui();
        c.Check(Harness.Buttons.Contains("Save API Key"), "key screen missing without an API key");
    }

    // With the window open, errors from the user's own code must not make the plugin
    // chatter in the console or touch its state.
    static void QuietOnUnrelatedErrors(Ctx c)
    {
        var p = c.NewPlugin();
        p.Gui();
        int before = Harness.Logs.Count;
        UnityEngine.Debug.LogError("Assets/Game/Player.cs(12,5): error CS0103: The name 'speed' does not exist in the current context");
        UnityEngine.Debug.LogError("NullReferenceException: Object reference not set to an instance of an object");
        var chatter = Harness.Logs.Skip(before).Where(l => l.Message.Contains("[LudoAIPlugin]")).ToList();
        c.Check(chatter.Count == 0, $"plugin reacted to unrelated console errors: {string.Join(" | ", chatter.Select(l => l.Message))}");
        p.Close();
    }

    // Every dropdown that feeds an API field may only offer values the API accepts.
    static readonly (string field, string path, string param)[] OptionArrays =
    {
        ("imageTypeOptions", "/assets/image", "image_type"),
        ("artStyleOptions", "/assets/image", "art_style"),
        ("perspectiveOptions", "/assets/image", "perspective"),
        ("aspectRatioOptions", "/assets/image", "aspect_ratio"),
        ("editImageTypeOptions", "/assets/image/edit", "image_type"),
        ("spritesheetModelOptions", "/assets/sprite/animate", "model"),
        ("spritesheetImageTypeOptions", "/assets/sprite/animate", "image_type"),
        ("frameOptions", "/assets/sprite/animate", "frames"),
        ("frameSizeOptions", "/assets/sprite/animate", "frame_size"),
        ("marginModeOptions", "/assets/sprite/animate", "margin_ratio_mode"),
        ("textureSizeOptions", "/assets/3d-model", "texture_size"),
        ("textureTypeOptions", "/assets/3d-model", "texture_type"),
        ("model3DModelOptions", "/assets/3d-model", "model"),
        ("model3DJointNamingOptions", "/assets/3d-model", "joint_naming"),
        // Directional Sprites' perspective and directions take a name or any number of
        // degrees since Nov 2026, so the contract has no enum to hold those dropdowns
        // to there. The same names are still checked against transfer-motion's enums below.
        ("transferModelOptions", "/assets/sprite/transfer-motion", "model"),
        ("transferFrameSizeOptions", "/assets/sprite/transfer-motion", "frame_size"),
        ("transferMarginModeOptions", "/assets/sprite/transfer-motion", "margin_ratio_mode"),
        ("frameOptions", "/assets/sprite/transfer-motion", "frames"),
        ("directionalPerspectiveOptions", "/assets/sprite/transfer-motion", "perspective"),
        ("directionalDirectionOptions", "/assets/sprite/transfer-motion", "direction"),
        ("model3DRigTypeOptions", "/assets/3d-model/rig", "rig_type"),
        ("model3DJointNamingOptions", "/assets/3d-model/rig", "joint_naming"),
        ("model3DAnimateModeOptions", "/assets/3d-model/animate", "mode"),
        ("voiceTypeOptions", "/audio/voice", "type"),
        ("voicePresetOptions", "/audio/speech-preset", "voice_preset_id"),
        ("emotionOptions", "/audio/speech-preset", "emotion"),
        ("languageOptions", "/audio/speech-preset", "language"),
        ("snapColorsOptions", "/assets/sprite/animate", "snap_colors"),
        ("snapColorsOptions", "/assets/sprite/transfer-motion", "snap_colors"),
        ("exportFormatOptions", "/assets/3d-model/export", "format"),
        ("tileGridOptions", "/assets/tile", "grid"),
        ("tileGridOptions", "/assets/tileset", "grid"),
        ("tileImageTypeOptions", "/assets/tile", "image_type"),
        ("artStyleOptions", "/assets/tile", "art_style"),
        ("tilesetKindOptions", "/assets/tileset", "kind"),
        ("tilesetShapeOptions", "/assets/tileset", "shape"),
        ("sampleTypeOptions", "/audio/transform", "sample_type"),
        ("sampleTypeOptions", "/audio/extend", "sample_type"),
        ("sampleTypeOptions", "/audio/same-style", "sample_type"),
        ("editSheetModeOptions", "/assets/sprite/edit", "edit_mode"),
        ("editSheetModelOptions", "/assets/sprite/edit", "model"),
        ("snapColorsOptions", "/assets/sprite/edit", "snap_colors"),
        ("frameOptions", "/assets/sprite/edit", "frames"),
        ("transferFrameSizeOptions", "/assets/sprite/edit", "frame_size"),
    };

    // UI-only values the plugin never sends (it leaves the field out).
    static readonly HashSet<string> UiOnlyValues = new() { "default", "Any style", "Any perspective", "auto" };

    static void DropdownsMatchContract(Ctx c)
    {
        var p = c.NewPlugin();
        var legacy = c.Contract.LegacyModels();
        foreach (var (field, path, param) in OptionArrays)
        {
            if (!p.Has(field)) { c.Note($"{field}: not in this build"); continue; }
            var allowed = c.Contract.Enum("POST", path, param);
            c.Require(allowed != null, $"contract has no enum for {path} {param}");
            foreach (var v in (IEnumerable)p.Get(field))
            {
                string s = Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
                if (UiOnlyValues.Contains(s) && !allowed.Contains(s)) continue;
                c.Check(allowed.Contains(s), $"{field} offers '{s}', not accepted by {path} {param}");
                if (param == "model") c.Check(!legacy.Contains(s), $"{field} offers legacy model '{s}'");
            }
            var dups = ((IEnumerable)p.Get(field)).Cast<object>().GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            c.Check(dups.Count == 0, $"{field} lists duplicates: {string.Join(", ", dups)}");
        }
    }

    // Every model the animate tab offers, with every duration it offers for that model,
    // must produce a payload the API accepts.
    static void AnimateModelDurationSweep(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        c.Require(p.Has("spritesheetModelDurations"), "no per-model duration table (field spritesheetModelDurations)");
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", FakeFile(c, "input.webp"));
        var table = (IDictionary)p.Get("spritesheetModelDurations");
        int runs = 0;
        foreach (var model in (IEnumerable)p.Get("spritesheetModelOptions"))
        {
            c.Check(table.Contains(model), $"no durations listed for model '{model}'");
            if (!table.Contains(model)) continue;
            foreach (var d in (IEnumerable)table[model]!)
            {
                p.Set("spritesheetModel", model);
                p.Set("spritesheetDuration", d);
                p.Click("Animate Sprite");
                c.Require(p.RunUntilIdle(20), $"{model}@{d}s never finished");
                var body = LastBody(c, "/assets/sprite/animate");
                c.Check(body != null && (string)body["model"] == (string)model && Math.Abs(body["duration"]!.GetValue<double>() - Convert.ToDouble(d)) < 1e-6,
                    $"{model}@{d}: UI changed the selection to {body?["model"]}@{body?["duration"]}");
                runs++;
            }
        }
        c.CheckClean(p, "/assets/sprite/animate");
        c.Note($"{runs} model/duration combinations sent");
    }

    // Every art style, perspective and aspect ratio the image tab offers round-trips.
    static void ImageOptionSweep(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a chest");
        int runs = 0;
        foreach (var (field, target) in new[] { ("artStyleOptions", "imageArtStyle"), ("perspectiveOptions", "imagePerspective"), ("imageTypeOptions", "imageType"), ("aspectRatioOptions", "imageAspectRatio") })
            foreach (var v in (IEnumerable)p.Get(field))
            {
                p.Set(target, v);
                p.Click("Generate Image(s)");
                c.Require(p.RunUntilIdle(20), $"{target}={v} never finished");
                runs++;
            }
        c.CheckClean(p, "/assets/image");
        c.Note($"{runs} image option payloads sent");
    }

    // Six style ids were renamed (Nov 4 2026). A style kept from an older build under an
    // old id must keep its look under the new id, never fall back to "Any style" or go out
    // as the old id. The map is the backend's (enumAliases.artStyles): by meaning, not name.
    static void ArtStyleRenamed(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a chest");
        var expected = new Dictionary<string, string>
        {
            ["8-Bit"] = "Micro Pixel", ["16-Bit"] = "8-Bit Pixel", ["32-Bit"] = "16-Bit Pixel",
            ["Hi-Bit"] = "32-Bit Pixel", ["Retro 2D"] = "Free Pixel", ["Anime/Manga"] = "Anime",
        };
        var options = ((IEnumerable)p.Get("artStyleOptions")).Cast<string>().ToList();
        var allowed = c.Contract.Enum("POST", "/assets/image", "art_style");
        foreach (var (old, now) in expected)
        {
            c.Check(!options.Contains(old), $"the dropdown still offers the old id '{old}'");
            c.Check(options.Contains(now) && allowed.Contains(now), $"'{now}' missing from the dropdown or the contract");
            // shown: the dropdown lands on the renamed style
            p.Set("imageArtStyle", old);
            p.Gui();
            c.Check(p.Get<string>("imageArtStyle") == now, $"'{old}' shown as '{p.Get<string>("imageArtStyle")}', expected '{now}'");
            // and goes out under its new id
            p.Set("imageArtStyle", old);
            p.Click("Generate Image(s)");
            c.Require(p.RunUntilIdle(20), $"{old}: generation never finished");
            c.Check((string)LastBody(c, "/assets/image")?["art_style"] == now, $"'{old}' sent as '{LastBody(c, "/assets/image")?["art_style"]}', expected '{now}'");
        }
        c.CheckClean(p, "/assets/image");
    }

    // ---------------------------------------------------------------- 1.0.9: Dec 2026 API round

    // Low Poly: its own model, faces brought down to its 10,000 cap; the back view goes with it.
    static void Model3DLowPoly(Ctx c)
    {
        var p = c.NewPlugin();
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", FakeFile(c, "front.png"));
        p.Set("model3DBackImageUrl", FakeFile(c, "back.png"));
        p.Set("model3DModel", "low-poly");
        p.Set("model3DTargetFaces", 50000);
        p.Gui();
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "low-poly creation never finished: " + p.Status);
        var body = LastBody(c, "/assets/3d-model");
        c.Check((string)body?["model"] == "low-poly", $"model not sent as low-poly ({body})");
        c.Check(body?["target_num_faces"]?.GetValue<double>() <= 10000, $"low-poly sent {body?["target_num_faces"]} faces");
        c.Check(body?["back_image"] != null, "low-poly: back view not sent");
        // back on Prop, the target set before is still the one sent
        p.Set("model3DModel", "prop");
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "prop creation never finished");
        c.Check(LastBody(c, "/assets/3d-model")?["target_num_faces"]?.GetValue<double>() == 50000, $"Low Poly lowered Prop's face target for good ({LastBody(c, "/assets/3d-model")?["target_num_faces"]})");
        c.CheckClean(p, "/assets/3d-model");
    }

    // A rig that fails the humanoid check: said on Create and on Rig, the model kept.
    static void RigNotAnimatable(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { NotAnimatable = true });
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", FakeFile(c, "dragon.png"));
        p.Set("model3DRig", true);
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "creation never finished: " + p.Status);
        c.Check(p.Status.Contains("humanoid"), $"create: the failed humanoid check is not said: '{p.Status}'");
        c.Check(PluginDriver.Prop(p.Get("currentRigged3DModel"), "Animatable") is false, "create: animatable false not carried to the rigged model");
        p.Gui();
        c.Check(Harness.Labels.Any(l => l.Contains("did not pass the humanoid check")), "create: no note under the model");

        Tab(p, "Models", "currentModelTab", "Rig");
        p.Set("model3DRigModelInput", FakeFile(c, "dragon.glb"));
        p.Click("Rig Model");
        c.Require(p.RunUntilIdle(30), "rig never finished: " + p.Status);
        c.Check(p.Status.Contains("humanoid"), $"rig: the failed humanoid check is not said: '{p.Status}'");
        p.Gui();
        c.Check(Harness.Labels.Any(l => l.Contains("did not pass the humanoid check")), "rig: no note under the model");
        c.CheckClean(p);

        // a model that passes says nothing about it
        var q = c.NewPlugin();
        Tab(q, "Models", "currentModelTab", "Rig");
        q.Set("model3DRigModelInput", FakeFile(c, "knight.glb"));
        q.Click("Rig Model");
        c.Require(q.RunUntilIdle(30), "rig never finished: " + q.Status);
        c.Check(!q.Status.Contains("humanoid"), $"an animatable rig warns: '{q.Status}'");
    }

    // Export 3D: from a created model, from Animate 3D candidates (one FBX with the clips),
    // the formats' rules, and the saved file's type.
    static void Export3D(Ctx c)
    {
        var p = c.NewPlugin();
        c.Require(p.Has("exportModelInput"), "no Export 3D in this build");
        Tab(p, "Models", "currentModelTab", "Create");
        p.Set("model3DImageUrl", FakeFile(c, "crate.png"));
        p.Click("Create 3D Model");
        c.Require(p.RunUntilIdle(30), "creation never finished: " + p.Status);
        string modelUrl = (string)PluginDriver.Prop(p.Get("current3DModel"), "ModelUrl");
        p.Click("Export (FBX, OBJ, ...)");
        c.Check(p.Get("currentModelTab").ToString() == "Export", "'Export' did not open Export 3D");
        c.Check(p.Get<string>("exportModelInput") == modelUrl, "the model did not reach Export 3D");

        p.Click("Export 3D Model (free)");
        c.Require(p.RunUntilIdle(30), "FBX export never finished: " + p.Status);
        var body = LastBody(c, "/assets/3d-model/export");
        c.Check((string)body?["format"] == "fbx" && (string)body?["model"] == modelUrl && body?["animations"] == null, $"plain FBX export sent {body}");
        string zip = ClickSave(c, p, "Save Exported File", "zip");
        c.Check(zip != null && zip.EndsWith(".zip"), $"FBX export not saved as a .zip ({zip})");

        // geometry only
        p.Set("exportFormat", "stl");
        p.Click("Export 3D Model (free)");
        c.Require(p.RunUntilIdle(30), "STL export never finished");
        ClickSave(c, p, "Save Exported File", "stl");

        // glb needs animations: not sendable without
        p.Set("exportFormat", "glb");
        int posts = c.Api.Posts("/api/assets/3d-model/export").Count;
        c.Check(!ButtonEnabled(p, "Export 3D Model (free)"), "a GLB export without animations can be sent");

        // animate the model, then one FBX with the candidates
        Tab(p, "Models", "currentModelTab", "Animate");
        p.Set("model3DAnimateModelInput", modelUrl);
        p.Set("model3DAnimateNumVariants", 3);
        p.Click("Animate 3D Model");
        c.Require(p.RunUntilIdle(30), "animate never finished: " + p.Status);
        p.Click("Export Model with These Animations (FBX)");
        c.Check(p.Get("currentModelTab").ToString() == "Export", "the clips did not open Export 3D");
        c.Check((string)p.Get("exportFormat") == "fbx", "'Export Model with These Animations (FBX)' did not pick FBX");
        p.Click("Export 3D Model (free)");
        c.Require(p.RunUntilIdle(30), "FBX with clips never finished: " + p.Status);
        body = LastBody(c, "/assets/3d-model/export");
        var clips = body?["animations"] as JsonArray;
        c.Check(clips != null && clips.Count == 3, $"expected 3 animations in the export, got {body?["animations"]}");
        c.Check(clips != null && clips.All(a => ((string)a!["animation_url"]).EndsWith(".glb") && !string.IsNullOrEmpty((string)a["name"])), $"animations without url or name: {clips}");
        c.Check((string)body?["model"] == modelUrl, "the clips were exported with another model than the one they were made for");
        c.Check((int)PluginDriver.Prop(p.Get("currentExport"), "Animations")! == 3, "the result's animation count not read");

        // an animation pasted by url, and removed again
        p.Set("exportAnimationUrlInput", FakeFile(c, "extra.glb"));
        p.Click("Add Animation");
        c.Check(PluginDriver.Count(p.Get("exportAnimations")) == 4, "'Add Animation' did not add it");
        p.Click("Remove");
        c.Check(PluginDriver.Count(p.Get("exportAnimations")) == 3, "'Remove' did not remove one");

        // names are unique in the request even when the clips share one (the API refuses repeats)
        foreach (var a in (IEnumerable)p.Get("exportAnimations")) a.GetType().GetProperty("Name")!.SetValue(a, "idle");
        p.Click("Export 3D Model (free)");
        c.Require(p.RunUntilIdle(30), "export with repeated names never finished");
        var names = (LastBody(c, "/assets/3d-model/export")?["animations"] as JsonArray)?.Select(a => (string)a!["name"]).ToList() ?? new List<string>();
        c.Check(names.Count == 3 && names.Distinct().Count() == 3, $"repeated clip names sent: {string.Join(", ", names)}");
        // obj takes no animations: none sent
        p.Set("exportFormat", "obj");
        p.Click("Export 3D Model (free)");
        c.Require(p.RunUntilIdle(30), "OBJ export never finished");
        c.Check(LastBody(c, "/assets/3d-model/export")?["animations"] == null, "OBJ export sent animations");
        c.CheckClean(p, "/assets/3d-model/export");
    }

    // Tileset: base tiles fill the slots, a terrain set and a lines set, the save writes the
    // atlas, its normal map and the tile layout, and an edit makes a new set.
    static void Tileset(Ctx c)
    {
        var p = c.NewPlugin();
        c.Require(p.Has("tileGrid"), "no Tileset in this build");
        Tab(p, "Sprites", "currentSpriteTab", "Tileset");
        p.Set("tilePrompt", "lush grass");
        p.Set("tileArtStyle", "16-Bit"); // an old id: goes out under its new name
        p.Click("Make Tile (0.5 credits)");
        c.Require(p.RunUntilIdle(30), "tile never finished: " + p.Status);
        var body = LastBody(c, "/assets/tile");
        c.Check((string)body?["grid"] == "square" && (string)body?["image_type"] == "texture" && (int)body?["n"]!.GetValue<double>()! == 1, $"tile request {body}");
        c.Check((string)body?["art_style"] == "8-Bit Pixel", $"art style sent as {body?["art_style"]}");
        c.Check(!string.IsNullOrEmpty(p.Get<string>("tilesetTileA")), "the first ground tile did not become terrain A");

        p.Set("tilePrompt", "sand");
        p.Set("tileCount", 2);
        p.Set("tileReference", FakeFile(c, "style.png"));
        p.Click("Make Tiles (1 credits)");
        c.Require(p.RunUntilIdle(30), "tiles never finished: " + p.Status);
        body = LastBody(c, "/assets/tile");
        c.Check(body?["reference_image"] != null && body?["art_style"] == null, $"a reference must replace the art style ({body})");
        c.Check(PluginDriver.Count(p.Get("currentTiles")) == 2, "expected 2 candidate tiles");
        c.Check(!string.IsNullOrEmpty(p.Get<string>("tilesetTileB")), "the second ground tile did not become terrain B");
        ClickSave(c, p, "Save Tile", "png");

        p.Set("tilesetTransition", "white sea foam");
        p.Set("tilesetShape", "jagged");
        p.Set("tilesetSaveNormals", true);
        p.Click("Build Tileset (1 credit)");
        c.Require(p.RunUntilIdle(30), "tileset never finished: " + p.Status);
        body = LastBody(c, "/assets/tileset");
        c.Check((string)body?["kind"] == "terrain" && body?["tile_a"] != null && body?["tile_b"] != null, $"terrain set request {body}");
        c.Check((string)body?["transition"] == "white sea foam" && (string)body?["shape"] == "jagged" && body?["save_normals"]?.GetValue<bool>() == true, $"set options not sent {body}");
        c.Require(p.Get("currentTileset") != null, "no tileset");

        ClickSave(c, p, "Save Tileset", null);
        // Three files land together (atlas, its normal map, the layout): find the atlas.
        string atlas = Directory.GetFiles(c.OutDir, "Tileset_*.png").FirstOrDefault(f => !f.EndsWith("_normal.png"));
        c.Check(atlas != null && Sniff(File.ReadAllBytes(atlas)) == "png", "no tileset atlas saved as PNG");
        if (atlas != null)
        {
            string dir = Path.GetDirectoryName(atlas)!, name = Path.GetFileNameWithoutExtension(atlas);
            c.Check(File.Exists(Path.Combine(dir, name + "_normal.png")), "the atlas's normal map was not saved next to it");
            string layoutPath = Path.Combine(dir, name + ".tiles.json");
            c.Check(File.Exists(layoutPath), "no .tiles.json next to the atlas");
            if (File.Exists(layoutPath))
            {
                var layout = JsonNode.Parse(File.ReadAllText(layoutPath))!;
                c.Check(layout["tiles"]?.AsArray().Count == 16 && (int)layout["columns"]! == 4 && (string)layout["kind"] == "terrain" && (string)layout["atlas"] == Path.GetFileName(atlas), $"layout file: {layout.ToJsonString()[..Math.Min(200, layout.ToJsonString().Length)]}");
                c.Check(layout["tiles"]![0]!["corners"] != null, "terrain tiles carry no corners");
            }
        }

        // edit the whole set
        string firstAtlas = (string)PluginDriver.Prop(p.Get("currentTileset"), "AtlasUrl");
        p.Set("tilesetEditPrompt", "cover the ground in snow");
        p.Click("Edit Tileset (1 credit)");
        c.Require(p.RunUntilIdle(30), "tileset edit never finished: " + p.Status);
        body = LastBody(c, "/assets/tileset/edit");
        c.Check((string)body?["atlas_url"] == firstAtlas && (string)body?["prompt"] == "cover the ground in snow", $"edit request {body}");
        c.Check((string)PluginDriver.Prop(p.Get("currentTileset"), "AtlasUrl") != firstAtlas, "the edit did not replace the shown set");

        // a lines set on an isometric grid: the line tile goes to slot B, no ground needed
        p.Set("tilesetTileA", "");
        p.Set("tilesetTileB", "");
        p.Set("tileGrid", "diamond");
        p.Set("tileImageType", "sprite-tiling-horizontal");
        p.Set("tileReference", "");
        p.Set("tileCount", 1);
        p.Set("tilePrompt", "a wooden fence");
        p.Click("Make Tile (0.5 credits)");
        c.Require(p.RunUntilIdle(30), "line tile never finished");
        c.Check((string)p.Get("tilesetKind") == "lines" && !string.IsNullOrEmpty(p.Get<string>("tilesetTileB")), "a line tile did not set up a lines set");
        p.Set("tilesetShape", "default");
        p.Set("tilesetSaveNormals", false);
        p.Click("Build Tileset (1 credit)");
        c.Require(p.RunUntilIdle(30), "lines set never finished: " + p.Status);
        body = LastBody(c, "/assets/tileset");
        c.Check((string)body?["kind"] == "lines" && (string)body?["grid"] == "diamond" && body?["tile_a"] == null && body?["shape"] == null, $"lines set request {body}");
        c.CheckClean(p);

        // a terrain set cannot be built without terrain A
        p.Set("tilesetKind", "terrain");
        c.Check(!ButtonEnabled(p, "Build Tileset (1 credit)"), "a terrain set without terrain A can be sent");
    }

    // Audio limits and prices since Dec 2026: 20 s effects, 300 s music, 1,000-character speech.
    static void AudioLimits(Ctx c)
    {
        Audio(c, "SoundEffect", "/audio/sound-effect", p => { p.Set("soundEffectDescription", "thunder roll"); p.Set("soundEffectDuration", 20f); }, "Generate Sound Effect", "currentSoundEffect", "Save Sound Effect");
        c.Check(LastBody(c, "/audio/sound-effect")?["duration"]?.GetValue<double>() == 20, "a 20 s sound effect not sent");
        Audio(c, "Music", "/audio/music", p => { p.Set("musicDescription", "epic battle"); p.Set("musicDuration", 300); }, "Generate Music", "currentMusic", "Save Music");
        c.Check(LastBody(c, "/audio/music")?["duration"]?.GetValue<double>() == 300, "a 300 s track not sent");
        string text = new string('a', 1000);
        Audio(c, "SpeechPreset", "/audio/speech-preset", p => p.Set("speechPresetText", text), "Generate Speech", "currentSpeechPreset", "Save Speech");
        var body = LastBody(c, "/audio/speech-preset");
        c.Check(((string)body?["text"])?.Length == 1000, "1,000 characters of speech not sent");
        c.Check((string)body?["voice_preset_id"] == "Rachel", $"the default voice is {body?["voice_preset_id"]}, not Rachel (listed first by the API)");

        // the price shown follows the text
        var p2 = c.NewPlugin();
        Tab(p2, "Audio", "currentAudioTab", "Speech");
        p2.Set("speechText", new string('b', 400));
        p2.Gui();
        c.Check(Harness.Labels.Any(l => l.Contains("400/1000") && l.Contains("4 credits")), $"clone speech: 400 characters not priced at 4 credits ({Harness.Labels.FirstOrDefault(l => l.Contains("/1000"))})");
        p2.Set("speechText", new string('b', 1200));
        p2.Gui();
        c.Check(p2.Get<string>("speechText").Length == 1000, "speech text not held to 1,000 characters");
    }

    // From a Sample: a result handed over, each mode's request, and the rules.
    static void FromSample(Ctx c)
    {
        var p = c.NewPlugin();
        c.Require(p.Has("sampleInput"), "no From a Sample in this build");
        Tab(p, "Audio", "currentAudioTab", "Music");
        p.Set("musicDescription", "village theme");
        p.Click("Generate Music");
        c.Require(p.RunUntilIdle(30), "music never finished");
        string url = (string)PluginDriver.Prop(p.Get("currentMusic"), "Url");
        p.Click("Use as Sample (Remix, Extend, Same Style)");
        c.Check(p.Get("currentAudioTab").ToString() == "FromSample" && p.Get<string>("sampleInput") == url, "'Use as Sample' did not hand the track over");

        // remix of music: no prompt needed, no duration sent
        p.Set("sampleLyrics", "instrumental");
        p.Click("Remix Audio");
        c.Require(p.RunUntilIdle(30), "remix never finished: " + p.Status);
        var body = LastBody(c, "/audio/transform");
        c.Check((string)body?["sample"] == url && body?["duration"] == null && body?["sample_type"] == null && (string)body?["lyrics"] == "instrumental", $"remix request {body}");
        c.Check(body?["modification_strength"]?.GetValue<double>() == 0.5, "remix strength not sent at its default");
        c.Require(p.Get("currentSampleAudio") != null, "no remix result");
        ClickSave(c, p, "Save Audio", "mp3");

        // a sound effect remix needs a prompt
        p.Set("sampleType", "sfx");
        p.Set("samplePrompt", "");
        c.Check(!ButtonEnabled(p, "Remix Audio"), "a sound effect remix without a prompt can be sent");
        p.Set("samplePrompt", "make it metallic");
        p.Click("Remix Audio");
        c.Require(p.RunUntilIdle(30), "sfx remix never finished");
        c.Check((string)LastBody(c, "/audio/transform")?["sample_type"] == "sfx", "sample type not sent");

        // a voice is only a sample for Same Style
        p.Set("sampleType", "speech");
        p.Gui();
        c.Check((string)p.Get("sampleType") != "speech", "Remix keeps a voice as the sample type");

        // extend: total length, no strength or loop
        p.Set("sampleMode", "extend");
        p.Set("sampleType", "auto");
        p.Set("samplePrompt", "");
        p.Set("sampleDuration", 120);
        p.Click("Extend Audio");
        c.Require(p.RunUntilIdle(30), "extend never finished");
        body = LastBody(c, "/audio/extend");
        c.Check(body?["duration"]?.GetValue<double>() == 120 && body?["modification_strength"] == null && body?["loop"] == null && body?["prompt"] == null, $"extend request {body}");

        // a voice handed over goes to Same Style, the only mode that takes one
        var v = c.NewPlugin();
        Tab(v, "Audio", "currentAudioTab", "SpeechPreset");
        v.Set("speechPresetText", "Hello there");
        v.Click("Generate Speech");
        c.Require(v.RunUntilIdle(30), "speech never finished");
        v.Click("Use as Sample (Remix, Extend, Same Style)");
        c.Check((string)v.Get("sampleMode") == "same_style" && (string)v.Get("sampleType") == "speech", $"a voice sample landed on {v.Get("sampleMode")}/{v.Get("sampleType")}");

        // same style: prompt required, a voice allowed, from a project file
        p.Set("sampleMode", "same_style");
        string file = Path.Combine(c.OutDir, "voice.mp3");
        File.WriteAllBytes(file, FakeLudoApi.FileBytes("x.mp3"));
        Harness.OpenFilePanel = (title, ext) => title.Contains("Sample") ? file : "";
        p.Click("Select from Project");
        c.Check(p.Get<string>("sampleInput").StartsWith("data:audio/mpeg;base64,"), "a project mp3 not loaded as data:audio/mpeg");
        p.Set("sampleType", "speech");
        p.Set("samplePrompt", "");
        c.Check(!ButtonEnabled(p, "Generate in Same Style"), "Same Style without a prompt can be sent");
        p.Set("samplePrompt", "a sea shanty");
        p.Set("sampleDuration", 60);
        p.Set("sampleLoop", true);
        p.Click("Generate in Same Style");
        c.Require(p.RunUntilIdle(30), "same style never finished");
        body = LastBody(c, "/audio/same-style");
        c.Check((string)body?["sample_type"] == "speech" && body?["duration"]?.GetValue<double>() == 60 && body?["loop"]?.GetValue<bool>() == true && (string)body?["prompt"] == "a sea shanty", $"same style request {body}");
        c.CheckClean(p);
    }

    // Snap Colors on pixel-art sheets, from a description and from an Animation Clip.
    static void SnapColors(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", FakeFile(c, "pixel-knight.png"));
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "animate never finished");
        c.Check((string)LastBody(c, "/assets/sprite/animate")?["snap_colors"] == "adaptive", "snap_colors not sent at its default");
        p.Set("spritesheetSnapColors", "strict");
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "animate never finished");
        c.Check((string)LastBody(c, "/assets/sprite/animate")?["snap_colors"] == "strict", "snap_colors strict not sent");
        c.CheckClean(p, "/assets/sprite/animate");
    }

    static void ConvertToSvg(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "Edit");
        p.Set("editImageInput", FakeFile(c, "icon.png"));
        p.Set("editMode", "svg");
        p.Click("Convert to SVG (1 credit)");
        c.Require(p.RunUntilIdle(20), "svg never finished: " + p.Status);
        var body = LastBody(c, "/assets/image/svg");
        c.Check((string)body?["image"] == FakeFile(c, "icon.png") && body?.Count <= 2, $"svg body: image (and request_id) only ({body})");
        c.Require(p.Get("currentSvg") != null, "no SVG result");
        c.Check(PluginDriver.Count(p.Get("editResults")) == 0, "an SVG showed up as an edited image");
        ClickSave(c, p, "Save SVG", "svg");
        c.CheckClean(p, "/assets/image/svg");

        // a 400 from the converter is shown, nothing kept
        var q = c.NewPlugin(new FakeLudoApi.Behavior { SubmitStatus = 400, SubmitMessage = "The image could not be converted: too many colours" });
        Tab(q, "Sprites", "currentSpriteTab", "Edit");
        q.Set("editImageInput", FakeFile(c, "photo.png"));
        q.Set("editMode", "svg");
        q.Click("Convert to SVG (1 credit)");
        c.Require(q.RunUntilIdle(20), "stuck after a 400");
        c.Check(q.ErrorDialogs.Any(d => d.Message.Contains("could not be converted")), $"400 not shown; dialogs: {string.Join(" / ", q.Dialogs)}");
        c.Check(q.Get("currentSvg") == null, "a failed conversion left a result");
    }

    static void EditSpritesheet(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        Tab(p, "Sprites", "currentSpriteTab", "ImageToSpritesheet");
        p.Set("spritesheetInitialImageUrl", FakeFile(c, "knight.png"));
        p.Click("Animate Sprite");
        c.Require(p.RunUntilIdle(20), "animate never finished");
        string sheet = (string)PluginDriver.Prop(p.Get("currentSpritesheet"), "SpriteSheetB64");
        p.Click("Edit This Spritesheet (prompt, outpaint, fix loop, improve)");
        c.Check(p.Get("currentSpriteTab").ToString() == "EditSpritesheet" && (string)p.Get("editSheetUrl") == sheet, "the hand-off did not open Edit Spritesheet with the sheet");

        // prompt: needs a prompt; everything left on "keep" is left out
        p.Gui();
        c.Check(Harness.Buttons.Contains("Edit Spritesheet (3 credits/s for the source's length)"), $"prompt price label missing (buttons: {string.Join(" | ", Harness.Buttons.Distinct())})");
        p.Set("editSheetPrompt", "make the sword glow");
        p.Click("Edit Spritesheet (3 credits/s for the source's length)");
        c.Require(p.RunUntilIdle(20), "prompt edit never finished: " + p.Status);
        var body = LastBody(c, "/assets/sprite/edit");
        var keys = body?.Select(kv => kv.Key).Where(k => k != "request_id").OrderBy(k => k).ToList() ?? new List<string>();
        c.Check(string.Join(",", keys) == "edit_mode,loop,model,prompt,spritesheet_url", $"a 'keep' edit sent {string.Join(",", keys)}");
        c.Require(p.Get("currentEditedSheet") != null, "no edited sheet");
        ClickSave(c, p, "Save Spritesheet", "image");

        // options set: each is sent; a duration from the model's list; references
        p.Set("editSheetModel", "ignis");
        p.Set("editSheetDuration", 2f);
        p.Set("editSheetFrames", 16);
        p.Set("editSheetFrameSize", 128);
        p.Set("editSheetCrop", 2);
        p.Set("editSheetPixelGrid", 1);
        p.Set("editSheetSnapColors", "strict");
        p.Set("editSheetGif", true);
        p.Set("editSheetSaveNormals", true);
        p.Set("editSheetImageInput", FakeFile(c, "glow-ref.png"));
        p.Click("Add");
        p.Click("Edit Spritesheet (3 credits)");
        c.Require(p.RunUntilIdle(20), "edit with options never finished: " + p.Status);
        body = LastBody(c, "/assets/sprite/edit");
        c.Check((string)body?["model"] == "ignis" && body?["duration"]?.GetValue<double>() == 2 && body?["frames"]?.GetValue<double>() == 16
            && body?["frame_size"]?.GetValue<double>() == 128 && body?["crop"]?.GetValue<bool>() == false && body?["use_pixel_grid"]?.GetValue<bool>() == true
            && (string)body?["snap_colors"] == "strict" && body?["gif"] != null && body?["save_normals"] != null && (body?["images"] as JsonArray)?.Count == 1,
            $"options not sent as set: {body}");
        ClickSave(c, p, "Save GIF Preview", "gif");

        // fix loop / improve: no prompt, no model or duration
        foreach (var mode in new[] { "fix_loop", "improve" })
        {
            p.Set("editSheetMode", mode);
            p.Click("Edit Spritesheet (1 credit per second of the source's video)");
            c.Require(p.RunUntilIdle(20), $"{mode} never finished: " + p.Status);
            body = LastBody(c, "/assets/sprite/edit");
            c.Check((string)body?["edit_mode"] == mode && body?["prompt"] == null && body?["images"] == null && body?["model"] == null && body?["duration"] == null, $"{mode} body: {body}");
        }
        // outpaint: a prompt is optional
        p.Set("editSheetMode", "outpaint");
        p.Set("editSheetPrompt", "");
        p.Click("Edit Spritesheet (1 credit per second of the source's video)");
        c.Require(p.RunUntilIdle(20), "outpaint never finished: " + p.Status);
        c.CheckClean(p, "/assets/sprite/edit");

        // griffin offers only its 5 s
        p.Set("editSheetMode", "prompt");
        p.Set("editSheetPrompt", "add a cape");
        p.Set("editSheetModel", "griffin-hd");
        p.Set("editSheetDuration", 2f);
        p.Gui();
        c.Check((float)p.Get("editSheetDuration") == 5f, $"Griffin left with {p.Get("editSheetDuration")} s, not its 5");

        // a pasted sheet of unknown length: Hydra 2 must get a length it takes, never "keep"
        p.Set("editSheetModel", "hydra-2");
        p.Set("editSheetDuration", 0f);
        p.Set("editSheetSourceDuration", 0f);
        p.Gui();
        c.Check((float)p.Get("editSheetDuration") == 3f, $"Hydra 2 on a sheet of unknown length kept {p.Get("editSheetDuration")} s");

        // a sheet that is not the user's: the API's reason is shown
        var q = c.NewPlugin();
        Tab(q, "Sprites", "currentSpriteTab", "EditSpritesheet");
        q.Set("editSheetUrl", FakeFile(c, "someone-elses.png"));
        q.Set("editSheetMode", "fix_loop");
        q.Click("Edit Spritesheet (1 credit per second of the source's video)");
        c.Require(q.RunUntilIdle(20), "stuck after a 400");
        c.Check(q.ErrorDialogs.Any(d => d.Message.Contains("not found in your generations")), $"400 not shown; dialogs: {string.Join(" / ", q.Dialogs)}");
    }

    // A Ludo audio result with a known length, as the API would have returned it.
    static object NewAudio(string url, float? seconds)
    {
        var t = PluginDriver.PluginAssembly.GetType("LudoAIPlugin+GeneratedAudio", throwOnError: true)!;
        var a = Activator.CreateInstance(t)!;
        t.GetProperty("Url")!.SetValue(a, url);
        t.GetProperty("Duration")!.SetValue(a, seconds);
        return a;
    }

    static List<string> SentKeys(JsonObject body) => body?.Select(kv => kv.Key).Where(k => k != "request_id").OrderBy(k => k).ToList() ?? new List<string>();

    static void VideoFromAudio(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        c.Require(p.Has("fromAudioSound"), "no Video from Audio in this build");

        // the first frame from a generated image, the sound from a speech result
        Tab(p, "Sprites", "currentSpriteTab", "Image");
        p.Set("imagePrompt", "a knight, portrait");
        p.Click("Generate Image(s)");
        c.Require(p.RunUntilIdle(30), "image never finished");
        string image = (string)PluginDriver.Prop(((IList)p.Get("generatedImages"))[0], "Url");
        p.Click("Video from Audio");
        c.Check(p.Get("currentTab").ToString() == "Video" && p.Get("currentVideoTab").ToString() == "FromAudio" && p.Get<string>("fromAudioImage") == image, "'Video from Audio' on an image did not hand it over as the first frame");
        c.Check(!ButtonEnabled(p, "Make Video"), "Make Video can be sent without a sound");

        Tab(p, "Audio", "currentAudioTab", "SpeechPreset");
        p.Set("speechPresetText", "Halt! Who goes there?");
        p.Click("Generate Speech");
        c.Require(p.RunUntilIdle(30), "speech never finished");
        string sound = (string)PluginDriver.Prop(p.Get("currentSpeechPreset"), "Url");
        p.Click("Make a Video from This Sound");
        c.Check(p.Get("currentTab").ToString() == "Video" && p.Get<string>("fromAudioSound") == sound && p.Get<float>("fromAudioSoundSeconds") == 2.5f, "'Make a Video from This Sound' did not hand the line over with its length");

        // auto length: priced at the sound + 0.5 s, rounded up; no duration sent
        p.Gui();
        c.Check(Harness.Labels.Any(l => l.Contains("about 3 credits")), $"auto length not priced at 3 credits ({Harness.Labels.FirstOrDefault(l => l.Contains("credit"))})");
        p.Click("Make Video");
        c.Require(p.RunUntilIdle(30), "video from audio never finished: " + p.Status);
        var body = LastBody(c, "/assets/video/from-audio");
        c.Check(string.Join(",", SentKeys(body)) == "audio,augment_prompt,image" && (string)body?["image"] == image && (string)body?["audio"] == sound
            && body?["augment_prompt"]?.GetValue<bool>() == true, $"auto request {body}");
        var video = p.Get("currentFromAudioVideo");
        c.Require(video != null && !string.IsNullOrEmpty((string)PluginDriver.Prop(video, "Url")), $"no video; dialogs: {string.Join(" / ", p.Dialogs)}");
        ClickSave(c, p, "Save Video", "mp4");

        // everything set: length, directions, end frame from the project, no augment
        string file = Path.Combine(c.OutDir, "end.png");
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(64, 64));
        Harness.OpenFilePanel = (title, ext) => title.Contains("End") ? file : "";
        p.Click("Select End Image");
        c.Check(p.Get<string>("fromAudioFinalImage").StartsWith("data:image/png;base64,"), "end frame not loaded from the project");
        p.Set("fromAudioDuration", 6);
        p.Set("fromAudioPrompt", "he steps forward, raising his sword");
        p.Set("fromAudioAugment", false);
        p.Gui();
        c.Check(Harness.Labels.Any(l => l.Contains("up to 6 credits")), "a 6 s clip not priced at up to 6 credits");
        p.Click("Make Video");
        c.Require(p.RunUntilIdle(30), "second video never finished: " + p.Status);
        body = LastBody(c, "/assets/video/from-audio");
        c.Check(body?["duration"]?.GetValue<double>() == 6 && (string)body?["prompt"] == "he steps forward, raising his sword" && ((string)body?["final_image"] ?? "").StartsWith("data:image/png")
            && body?["augment_prompt"]?.GetValue<bool>() == false, $"full request {body}");
        c.CheckClean(p, "/assets/video/from-audio");

        // a length shorter than the known sound falls back to auto
        p.Set("fromAudioSoundSeconds", 4.2f);
        p.Set("fromAudioDuration", 3);
        p.Gui();
        c.Check(p.Get<int>("fromAudioDuration") == 0, $"a 3 s clip kept for a 4.2 s sound ({p.Get("fromAudioDuration")})");

        // a sound effect over 10 s cannot be handed over
        Tab(p, "Audio", "currentAudioTab", "SoundEffect");
        p.Set("currentSoundEffect", NewAudio(FakeFile(c, "long-audio.mp3"), 14f));
        c.Check(!ButtonEnabled(p, "Too long for Video from Audio (over 10 s)"), "a 14 s sound can be handed to Video from Audio");

        // the result goes on to Extend
        Tab(p, "Video", "currentVideoTab", "FromAudio");
        string url = (string)PluginDriver.Prop(p.Get("currentFromAudioVideo"), "Url");
        p.Click("Extend This Video");
        c.Check(p.Get("currentVideoTab").ToString() == "Extend" && p.Get<string>("extendVideoInput") == url, "'Extend This Video' did not hand the clip over");
    }

    static void ExtendVideo(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        c.Require(p.Has("extendVideoInput"), "no Extend Video in this build");
        Tab(p, "Video", "currentVideoTab", "Extend");
        c.Check(!ButtonEnabled(p, "Extend Video (4 credits)"), "Extend Video can be sent without a video");
        string source = FakeFile(c, "talking-knight-video.mp4");
        p.Set("extendVideoInput", source);
        p.Click("Extend Video (4 credits)");
        c.Require(p.RunUntilIdle(30), "extend never finished: " + p.Status);
        var body = LastBody(c, "/assets/video/extend");
        c.Check(string.Join(",", SentKeys(body)) == "duration,video" && (string)body?["video"] == source && body?["duration"]?.GetValue<double>() == 4, $"default extend request {body}");
        var video = p.Get("currentExtendedVideo");
        c.Require(video != null, $"no extended video; dialogs: {string.Join(" / ", p.Dialogs)}");
        c.Check(Harness.Labels.Any(l => l.Contains("9 s") && l.Contains("with sound")), "the whole clip's length and sound are not shown");
        ClickSave(c, p, "Save Video", "mp4");

        // extend the result again, with what happens next and an end frame
        string url = (string)PluginDriver.Prop(video, "Url");
        p.Click("Extend Again");
        c.Check(p.Get<string>("extendVideoInput") == url, "'Extend Again' did not take the extended clip");
        string file = Path.Combine(c.OutDir, "pose.png");
        File.WriteAllBytes(file, UnityEngine.FakeImage.Png(64, 64));
        Harness.OpenFilePanel = (title, ext) => title.Contains("End") ? file : "";
        p.Click("Select End Image");
        p.Set("extendPrompt", "he sheathes his sword and bows");
        p.Set("extendSeconds", 8);
        p.Click("Extend Video (8 credits)");
        c.Require(p.RunUntilIdle(30), "second extend never finished: " + p.Status);
        body = LastBody(c, "/assets/video/extend");
        c.Check((string)body?["video"] == url && body?["duration"]?.GetValue<double>() == 8 && (string)body?["prompt"] == "he sheathes his sword and bows"
            && ((string)body?["final_image"] ?? "").StartsWith("data:image/png"), $"full extend request {body}");
        c.CheckClean(p, "/assets/video/extend");

        // a video that is not the user's: the API's reason is shown
        var q = c.NewPlugin();
        Tab(q, "Video", "currentVideoTab", "Extend");
        q.Set("extendVideoInput", "https://example.com/some-clip.mp4");
        q.Click("Extend Video (4 credits)");
        c.Require(q.RunUntilIdle(20), "stuck after a 400");
        c.Check(q.ErrorDialogs.Any(d => d.Message.Contains("No video found for this URL")), $"400 not shown; dialogs: {string.Join(" / ", q.Dialogs)}");
        c.Check(q.Get("currentExtendedVideo") == null, "a refused extension left a result");
    }

    static void RemoveVideoBackground(Ctx c)
    {
        var p = c.NewPlugin(new FakeLudoApi.Behavior { PollsUntilDone = 1, PollAfterMs = 1 });
        c.Require(p.Has("removeBgVideoInput"), "no Remove Video Background in this build");

        // from an Extend result
        Tab(p, "Video", "currentVideoTab", "Extend");
        p.Set("extendVideoInput", FakeFile(c, "slime-video.mp4"));
        p.Click("Extend Video (4 credits)");
        c.Require(p.RunUntilIdle(30), "extend never finished: " + p.Status);
        string url = (string)PluginDriver.Prop(p.Get("currentExtendedVideo"), "Url");
        p.Click("Remove Its Background");
        c.Check(p.Get("currentVideoTab").ToString() == "RemoveBackground" && p.Get<string>("removeBgVideoInput") == url, "'Remove Its Background' did not hand the clip over");
        p.Gui();
        c.Check(Harness.Labels.Any(l => l.Contains("0.5 credits per second") && l.Contains("10 credits")), "Remove Background price not shown");
        p.Click("Remove Background");
        c.Require(p.RunUntilIdle(30), "background removal never finished: " + p.Status);
        var body = LastBody(c, "/assets/video/remove-background");
        c.Check(string.Join(",", SentKeys(body)) == "video" && (string)body?["video"] == url, $"remove background request {body}");
        var video = p.Get("currentTransparentVideo");
        c.Require(video != null, $"no transparent video; dialogs: {string.Join(" / ", p.Dialogs)}");
        // a WebM with alpha, saved as .webm; it is offered to nothing else
        p.Gui();
        c.Check(!Harness.Buttons.Contains("Extend This Video") && !Harness.Buttons.Contains("Remove Its Background"), "a transparent result is offered to Extend or Remove Background");
        ClickSave(c, p, "Save Video (.webm)", "webm");

        // a file from the project goes as data:video/...;base64
        string file = Path.Combine(c.OutDir, "walk.mp4");
        File.WriteAllBytes(file, FakeLudoApi.FileBytes("x.mp4"));
        Harness.OpenFilePanel = (title, ext) => title.Contains("Video") ? file : "";
        p.Click("Select from Project");
        c.Check(p.Get<string>("removeBgVideoInput").StartsWith("data:video/mp4;base64,"), "a project mp4 not loaded as data:video/mp4");
        p.Click("Remove Background");
        c.Require(p.RunUntilIdle(30), "file background removal never finished: " + p.Status);
        c.CheckClean(p, "/assets/video/remove-background");

        // the transparent result as a source: refused with the API's reason, nothing kept
        string transparent = (string)PluginDriver.Prop(video, "Url");
        foreach (var (sub, field, button) in new[] { ("RemoveBackground", "removeBgVideoInput", "Remove Background"), ("Extend", "extendVideoInput", "Extend Video (4 credits)") })
        {
            var q = c.NewPlugin();
            Tab(q, "Video", "currentVideoTab", sub);
            q.Set(field, transparent);
            q.Click(button);
            c.Require(q.RunUntilIdle(20), $"{sub}: stuck after a 400");
            c.Check(q.ErrorDialogs.Any(d => d.Message.Contains("transparent background")), $"{sub}: transparent source 400 not shown; dialogs: {string.Join(" / ", q.Dialogs)}");
            c.Check(q.Get("currentTransparentVideo") == null && q.Get("currentExtendedVideo") == null, $"{sub}: a refused request left a result");
        }
    }

    // ---------------------------------------------------------------- registry

    public static class LiveState
    {
        public static string ImageUrl;
        public static string ImageUrl2;
    }

    public static List<Scenario> All() => new()
    {
        new("generate", "images: generate 2, preview, save, select", Images, LiveToo: true),
        new("generate", "sprite animation: animate, preview, save", AnimateSprite, LiveToo: true),
        new("generate", "3D: create -> rig -> animate, with downloads", Model3DChain, LiveToo: true),
        new("generate", "3D: optional back view (URL, from project, clear)", Model3DBackView),
        new("live", "3D: back view accepted by the live API", Model3DBackViewLive, LiveToo: true),
        new("generate", "3D: prop/hero model choice, rig on create", Model3DHeroRig),
        new("generate", "3D: starting image from a description or a redraw, then the model", StartingImage),
        new("generate", "directional sprites: styles, preset, preview, sheets, stills, saves", Directional),
        new("generate", "directional sprites: animation sources and hand-offs", DirectionalSources),
        new("generate", "directional sprites: accessories fit, adjust, attach, render with them", DirectionalAccessories),
        new("generate", "my animations: generate, pick, mirror on directional sprites", MyAnimationsDirectional),
        new("generate", "my animations: animation clips and my animations on animate 3D", AnimationClips3D),
        new("generate", "my animations: animate sprite from a clip or my animation", AnimateSpriteFromClip),
        new("failure", "my animations: deleted animation, one source, list unavailable", AnimationValidation),
        new("generate", "normal maps saved next to the asset, use pixel grid, audio loop", NormalMapsAndOptions),
        new("failure", "directional preview replaced by a newer one (204)", DirectionalPreviewSuperseded),
        new("failure", "directional styles unavailable: message and retry", DirectionalStylesUnavailable),
        new("generate", "upscale image: from a card, from the project, size limit", Upscale),
        new("generate", "edit image: edit, edit with mask, erase with mask, mask size", EditImageModes),
        new("generate", "edit image: convert to pixel art (synchronous), detect without a grid", PixelArtMode),
        new("generate", "edit image: generate normal map, save it alone or next to the image", NormalMapMode),
        new("live", "directional sprites + upscale against the live API", DirectionalLive, LiveToo: true),
        new("generate", "audio: sound effect", c => Audio(c, "SoundEffect", "/audio/sound-effect", p => { p.Set("soundEffectDescription", "sword clash"); p.Set("soundEffectDuration", 2f); }, "Generate Sound Effect", "currentSoundEffect", "Save Sound Effect"), LiveToo: true),
        new("generate", "audio: music", c => Audio(c, "Music", "/audio/music", p => p.Set("musicDescription", "calm village theme"), "Generate Music", "currentMusic", "Save Music"), LiveToo: true),
        new("generate", "audio: voice", c => Audio(c, "Voice", "/audio/voice", p => { p.Set("voiceDescription", "old wizard"); p.Set("voiceText", "You shall not pass"); }, "Generate Voice", "currentVoice", "Save Voice"), LiveToo: true),
        new("generate", "audio: speech (clone)", c => Audio(c, "Speech", "/audio/speech", p => { p.Set("speechText", "Welcome, traveler"); p.Set("speechSample", FakeFile(c, "sample.mp3")); }, "Generate Speech", "currentSpeech", "Save Speech")),
        new("generate", "audio: speech (preset)", c => Audio(c, "SpeechPreset", "/audio/speech-preset", p => p.Set("speechPresetText", "Welcome, traveler"), "Generate Speech", "currentSpeechPreset", "Save Speech"), LiveToo: true),
        new("generate", "audio: preset voice families (emotion vs delivery)", SpeechPresetFamilies),
        new("generate", "audio: voice from character image", VoiceFromImage),
        new("generate", "audio: speech clone with delivery", SpeechCloneDelivery),
        new("generate", "3D: low poly model, face cap, back view", Model3DLowPoly),
        new("generate", "3D: rig that fails the humanoid check is said", RigNotAnimatable),
        new("generate", "3D: export to FBX / STL, with Animate 3D clips, format rules", Export3D),
        new("generate", "tileset: tiles, terrain and lines sets, save with layout, edit", Tileset),
        new("generate", "audio: 20 s effects, 300 s music, 1,000-character speech, prices", AudioLimits),
        new("generate", "audio: from a sample (remix, extend, same style)", FromSample),
        new("generate", "animate: snap colors for pixel art", SnapColors),
        new("generate", "audio: ambiance", c => Audio(c, "Ambiance", "/audio/ambiance", p => { p.Set("ambianceDescription", "windy forest at dusk"); p.Set("ambianceDuration", 12f); }, "Generate Ambiance", "currentAmbiance", "Save Ambiance")),
        new("generate", "edit image: convert to SVG, save the .svg", ConvertToSvg),
        new("generate", "edit spritesheet: from Animate Sprite, every mode, keep vs set options", EditSpritesheet),
        new("generate", "video from audio: image and sound hand-offs, auto vs set length, prices", VideoFromAudio),
        new("generate", "extend video: default, extend again with an end frame, someone else's video", ExtendVideo),
        new("generate", "remove video background: hand-off, file, save .webm, transparent source refused", RemoveVideoBackground),
        new("failure", "job fails: reason shown, no result", JobFails),
        new("failure", "submit 429 queue full: reason shown", QueueFull),
        new("failure", "bad API key: reason shown", BadApiKey),
        new("failure", "400 validation: reason shown", ValidationError),
        new("failure", "poll 429: honours Retry-After, recovers", PollRateLimited),
        new("failure", "polling: long-polls and waits poll_after_ms", HonoursPollAfter),
        new("failure", "poll connection drop: recovers", PollConnectionDrop),
        new("failure", "submit 502 / lost response: retried with one request_id, one job", SubmitGatewayRetry),
        new("failure", "gateway down: readable message after retries", GatewayDown),
        new("failure", "job never finishes: progress, then timeout", LongJobShowsProgress),
        new("ui", "every screen renders", EveryScreenRenders),
        new("ui", "quiet when the user's own code logs errors", QuietOnUnrelatedErrors),
        new("ui", "dropdowns only offer values the API accepts", DropdownsMatchContract),
        new("ui", "animate: every model x duration is accepted", AnimateModelDurationSweep),
        new("ui", "animate: margin modes (auto / none / manual per-axis)", AnimateMargins),
        new("ui", "image: every style/perspective/type/ratio is accepted", ImageOptionSweep),
        new("ui", "image: a renamed art style keeps its look under the new id", ArtStyleRenamed),
    };
}
