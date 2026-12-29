using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.EditorCoroutines.Editor;
using System.Text;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using WebP;

public class LudoAIPlugin : EditorWindow
{
    // ============================
    // ======= CONFIGURATION =======
    // ============================
    // Release version, sent on every API request as x-ludo-tool-version so Ludo can see
    // which builds are still in use. Bump it with every change under Assets/ (and the
    // README and package name to match): tools/check-version.py enforces this.
    public const string PluginVersion = "1.0.13";

    // API key and URL for making requests to Ludo AI
    private string apiKey = ""; // API key loaded from EditorPrefs - user must input their own key
    private string apiUrl = "https://api.ludo.ai/api"; // Base URL for the API

    // Path to the logo image
    private string logoPath = "Assets/LudoAIPlugin/Editor/UnityLogo.png"; // Ensure this path is correct

    // ============================
    // ====== STATE VARIABLES =====
    // ============================

    // Status message displayed in the editor window
    private string statusMessage = "";

    // Flag to indicate if an operation is in progress
    private bool isProcessing = false;

    // Texture for displaying the logo in the editor window
    private Texture2D logoTexture;

    // Tab system for UI
    private enum TabState { Models, Sprites, Audio, Video, Settings }
    private TabState currentTab = TabState.Sprites;

    // Model tab sub-state
    private enum ModelTabState { Create, Rig, Animate, Directional, Export }
    private ModelTabState currentModelTab = ModelTabState.Create;

    // Sprite tab sub-state
    private enum SpriteTabState { Image, ImageToSpritesheet, EditSpritesheet, Upscale, Edit, Tileset }
    private SpriteTabState currentSpriteTab = SpriteTabState.Image;

    // Audio tab sub-state
    private enum AudioTabState { SoundEffect, Music, Ambiance, Voice, Speech, SpeechPreset, FromSample }
    private AudioTabState currentAudioTab = AudioTabState.SoundEffect;

    // Video tab sub-state
    private enum VideoTabState { FromAudio, Extend, RemoveBackground }
    private VideoTabState currentVideoTab = VideoTabState.FromAudio;

    private GeneratedSprite selectedSprite = null;
    
    
    // Spritesheet Variables
    private string spritesheetMotionHint = "walking";
    private string spritesheetInitialImageUrl = ""; // Manual URL input for initial image
    private bool spritesheetLoop = true;
    private bool spritesheetCrop = false;
    private int spritesheetFrames = 9;
    private int spritesheetFrameSize = 256;
    private float spritesheetMarginHorizontal = 0.1f;
    private float spritesheetMarginVertical = 0.1f;
    private string spritesheetMarginMode = "auto"; // "auto", "manual", or "none"
    private bool spritesheetGif = false;
    private GeneratedSpritesheet currentSpritesheet = null;
    private Texture2D spritesheetPreviewTexture = null;
    
    // Spritesheet export options
    private readonly int[] frameOptions = { 4, 9, 16, 25, 36, 49, 64 };
    // 0 = maximum resolution, -9 = match the input frame's size and position
    private readonly int[] frameSizeOptions = { 32, 64, 96, 128, 192, 256, 384, 0, -9 };
    private readonly string[] frameSizeLabels = { "32x32", "64x64", "96x96", "128x128", "192x192", "256x256", "384x384", "Max", "Match input frame" };
    private readonly string[] marginModeOptions = { "auto", "manual", "none" };
    private readonly string[] marginModeLabels = { "Auto", "Manual", "No margin" };
    
    private Vector2 spritesheetScrollPosition;

    // ============================
    // === NEW FEATURE VARIABLES ==
    // ============================

    // Image Generation Variables
    private string imagePrompt = "";
    private string imageType = "screenshot";
    private string imageArtStyle = "Any style";
    private string imagePerspective = "Any perspective";
    private string imageAspectRatio = "default";
    private int imageCount = 1;
    private bool imageAugmentPrompt = true;
    private List<GeneratedImage> generatedImages = new List<GeneratedImage>();
    private GeneratedImage selectedImage = null;
    private Dictionary<string, Texture2D> imagePreviewCache = new Dictionary<string, Texture2D>();
    private Vector2 imagesScrollPosition;

    // Updated Spritesheet Animation Variables
    private string spritesheetModel = "hydra-2";
    private float spritesheetDuration = 3.0f;
    private string spritesheetImageType = "sprite";
    private string spritesheetFinalImage = "";
    private bool spritesheetAugmentPrompt = true;

    // Animate Sprite from an Animation Clip or one of My Animations instead of a text
    // description (POST /assets/sprite/transfer-motion): seen from a camera view, with its
    // own models, rates and sheet options.
    private string spritesheetSource = "prompt";
    private string spritesheetPresetCategory = "";
    private string spritesheetPresetId = "";
    private string spritesheetMyAnimationId = "";
    private bool spritesheetMirror = false;
    private string spritesheetClipPerspective = "horizon";
    private string spritesheetClipDirection = "S";
    private string spritesheetClipPrompt = "";
    private string transferModel = "hydra-2";
    private float transferDuration = 3.0f;
    private string transferMarginMode = "manual";

    // 3D Model Generation Variables
    private string model3DImageUrl = "";
    private string model3DBackImageUrl = ""; // optional back view (same subject, rotated 180 degrees)
    private int model3DTargetFaces = 50000;
    private int model3DTextureSize = 2048;
    private string model3DTextureType = "pbr";
    private string model3DModel = "prop"; // prop | hero | low-poly; every model takes the back view
    // Low Poly brings any higher target down to this many faces.
    private const int LowPolyMaxFaces = 10000;
    private bool model3DRig = false;      // also rig it in the same call
    private string model3DCreateJointNaming = "mixamo";
    private Generated3DModel current3DModel = null;
    // Starting image (POST /assets/3d-model/image, 0.5 credits): a character redrawn or made as a
    // 3D render, ready for Create 3D. The web app's first Directional Sprites step.
    private bool model3DShowStartImage = false;
    private string model3DStartPrompt = "";
    private string model3DStartReference = "";
    private GeneratedImage model3DStartImage = null;
    private List<Texture2D> model3DSnapshotTextures = new List<Texture2D>();
    private Vector2 model3DScrollPosition;

    // 3D Rig Variables
    private string model3DRigModelInput = "";
    private string model3DRigType = "general";
    private string model3DJointNaming = "mixamo";
    private Rigged3DModelResult currentRigged3DModel = null;
    private Vector2 model3DRigScrollPosition;

    // 3D Animate Variables
    private string model3DAnimateModelInput = "";
    private string model3DAnimatePrompt = "breathing gently";
    private string model3DAnimateMode = "rot_trans";
    private int model3DAnimateNumVariants = 4;
    private bool model3DAnimateLoop = true;
    private bool model3DAnimateAugmentPrompt = true;
    // "prompt" animates from a text description; "preset" / "my_animation" retarget an
    // Animation Clip or one of My Animations onto the model (POST /assets/3d-model/animate-preset).
    private string model3DAnimateSource = "prompt";
    private string model3DAnimatePresetCategory = "";
    private string model3DAnimatePresetId = "";
    private string model3DAnimateMyAnimationId = "";
    private bool model3DAnimateMirror = false;
    private List<AnimationClip3D> current3DAnimations = new List<AnimationClip3D>();
    private Vector2 model3DAnimateScrollPosition;
    // The model the candidates above were made for: an export with them needs that model.
    private string current3DAnimationsModel = "";

    // Export 3D (POST /assets/3d-model/export, free): a GLB to FBX / OBJ / ..., or a rigged
    // model with its animation clips written into one FBX or GLB.
    private string exportModelInput = "";
    private string exportFormat = "fbx";
    private List<ExportAnimation> exportAnimations = new List<ExportAnimation>();
    private string exportAnimationUrlInput = "";
    private Export3DResult currentExport = null;
    private Vector2 exportScrollPosition;
    private const int ExportMaxAnimations = 30;
    private readonly string[] exportFormatOptions = { "fbx", "obj", "glb", "stl", "ply", "off" };
    private readonly string[] exportFormatLabels = { "FBX (with rig and animations)", "OBJ (static)", "GLB (add animations)", "STL (geometry only)", "PLY (geometry only)", "OFF (geometry only)" };
    private readonly string[] exportFormatHints =
    {
        "A zip of the FBX and its texture maps. A rigged model keeps its skeleton and skin, and the animations below are written into it: Unity imports them as clips of one model. Keeps the quads of a Low Poly model.",
        "A zip of the static OBJ, its MTL and its texture maps. Keeps the quads of a Low Poly model.",
        "One GLB of the rigged model with the animations below in it. Needs at least one animation: without them the GLB you have is already the file.",
        "The geometry alone, no textures.",
        "The geometry alone, no textures.",
        "The geometry alone, no textures."
    };

    // Directional Sprites Variables (render a 3D model into one sheet or still per direction)
    private string directionalModelInput = "";
    private string directionalAnimationSource = "none";
    private string directionalAnimationUrl = "";
    private string directionalPresetCategory = "";
    private string directionalPresetId = "";
    private string directionalModelAnimation = "";
    private string directionalPerspective = "isometric";
    private List<string> directionalDirections = new List<string> { "SW" };
    private string directionalStyleId = "render_3d";
    // Only the settings changed from the style's defaults, by name, with the option's own value.
    private Dictionary<string, JToken> directionalStyleParams = new Dictionary<string, JToken>();
    private bool directionalShowAdvanced = false;
    private bool directionalKeepHorizontalTravel = false;
    private bool directionalKeepVerticalTravel = true;
    private int directionalFrameSize = 640;
    private int directionalNumFrames = 36;
    private string directionalLoop = "default";
    private bool directionalGif = false;
    private DirectionalStylesResponse directionalStyles = null;
    private bool directionalStylesLoading = false;
    private string directionalStylesError = null;
    private string directionalMyAnimationId = "";
    private bool directionalMirror = false;
    private bool directionalSaveNormals = false;

    // Normal maps (save_normals): made with the asset, saved next to it as <name>_normal.png.
    private bool imageSaveNormals = false;
    private bool spritesheetSaveNormals = false;
    // use_pixel_grid: true (the API's default) packs a sheet on a detected pixel grid.
    private bool spritesheetUsePixelGrid = true;
    // snap_colors: how a pixel-art sheet's colours are snapped to a palette (ignored on other art).
    private string spritesheetSnapColors = "adaptive";
    private readonly string[] snapColorsOptions = { "adaptive", "strict", "off" };
    private readonly string[] snapColorsLabels = { "Adaptive", "Strict", "Off" };
    private readonly string[] snapColorsHints =
    {
        "The input frames' colours, plus the few new colours the animation needs for effects.",
        "Only the input frames' colours: an effect such as fire or a glow takes the nearest of them.",
        "The colours as the video model drew them."
    };
    private bool soundEffectLoop = false;
    private bool musicLoop = false;
    private const string NormalMapSuffix = "_normal";
    // Animation Clips (Ludo's ready-made animations, "presets" in the API), shared by every tool.
    private List<AnimationPreset> animationPresets = null;
    private bool animationPresetsLoading = false;
    // My Animations: the account's own animations (GET /assets/animations), made with
    // Generate Animation here or in the web app, shared by every tool that plays one.
    private List<PublicAnimation> myAnimations = null;
    private bool myAnimationsLoading = false;
    private string myAnimationsError = null;
    private string newAnimationPrompt = "";
    private int newAnimationVariants = 1;
    private const int AnimationPromptMax = 1000;
    private List<DirectionalPreview> directionalPreviews = null;
    private Dictionary<string, List<Texture2D>> directionalPreviewFrames = new Dictionary<string, List<Texture2D>>();
    private List<DirectionalSheet> directionalSheets = null;
    private List<DirectionalStill> directionalStills = null;
    private Dictionary<string, Texture2D> remoteTextureCache = new Dictionary<string, Texture2D>();
    private HashSet<string> remoteTextureLoading = new HashSet<string>();
    private Vector2 directionalScrollPosition;

    // Upscale Image Variables
    private string upscaleImageInput = "";
    private int upscaleSourceWidth = 0;  // 0 = not known yet
    private int upscaleSourceHeight = 0;
    private GeneratedImage currentUpscaledImage = null;
    // The source must be below this on its longest side...
    private const int UpscaleMaxSide = 2048;
    // ...and must be at most this many pixels (width x height), whatever its shape.
    private const long UpscaleMaxPixels = 3000000;
    private const int MaxUploadBytes = 15 * 1024 * 1024;
    private Vector2 upscaleScrollPosition;

    // Edit Image Variables: Ludo's image edit modes on one source image
    private string editImageInput = "";
    private int editSourceWidth = 0;  // 0 = not known (a pasted URL: the server checks)
    private int editSourceHeight = 0;
    private string editMode = "edit";
    private string editPrompt = "";
    private string editReferenceImage = "";
    private string editImageType = "default"; // "default" leaves it out: a Ludo image keeps its own type
    private int editCount = 1;
    private bool editSaveNormals = false;
    private string editMaskInput = "";
    private int editMaskWidth = 0;
    private int editMaskHeight = 0;
    private List<GeneratedImage> editResults = new List<GeneratedImage>();
    private Vector2 editScrollPosition;
    private readonly string[] editModeOptions = { "edit", "mask_replace", "mask_erase", "pixel_art", "normal_map", "svg" };
    private readonly string[] editModeLabels = { "Edit Image", "Edit with Mask", "Erase with Mask", "Convert to Pixel Art", "Generate Normal Map", "Convert to SVG" };
    private readonly string[] editModeHints =
    {
        "Modifications with textual instructions. The whole image is redrawn, so colours and details outside the change can shift. 0.5 credits per result.",
        "Substitute the masked area with new content: only the white part of the mask changes. 1 credit per result.",
        "Remove the selected masked area: what is under the white part of the mask is erased. No prompt. 1 credit per result.",
        "Turn any image into pixel art, with the pixel size and number of colors you choose. The result is about the size of the image. Free.",
        "The normal map of the image, for 2D lighting: the same size and transparency, one normal per art pixel for pixel art, tiling like the image for a seamless tile. Free. For new images and spritesheets, turn on Normal Map when generating them instead.",
        "The same picture as vector shapes, at the image's own size. Works best on clean graphic styles: UI elements, icons, flat illustrations. 1 credit (nothing if the image can't be converted)."
    };
    // Convert to SVG (POST /assets/image/svg, 1 credit, a job)
    private SvgResult currentSvg = null;

    // Edit Spritesheet (POST /assets/sprite/edit): a spritesheet generated in the last 7 days.
    private string editSheetUrl = "";
    private string editSheetMode = "prompt";
    private string editSheetPrompt = "";
    private List<string> editSheetImages = new List<string>();
    private string editSheetImageInput = "";
    private string editSheetModel = "hydra-2";
    private float editSheetDuration = 0f; // 0 = keep the source's
    private float editSheetSourceDuration = 0f; // the source's length when known (handed over), else 0
    private int editSheetFrames = 0;       // 0 = keep the source's
    private int editSheetFrameSize = int.MinValue; // keep the source's
    private int editSheetCrop = 0;         // 0 keep, 1 on, 2 off
    private bool editSheetLoop = true;
    private int editSheetPixelGrid = 0;    // 0 keep, 1 on, 2 off
    private string editSheetSnapColors = "keep";
    private bool editSheetGif = false;
    private bool editSheetSaveNormals = false;
    private GeneratedSpritesheet currentEditedSheet = null;
    private Vector2 editSheetScrollPosition;
    private const int EditSheetMaxImages = 5;
    private readonly string[] editSheetModeOptions = { "prompt", "outpaint", "fix_loop", "improve" };
    private readonly string[] editSheetModeLabels = { "Edit with a Prompt", "Outpaint (extend the frame)", "Fix Loop", "Improve (legacy Hydra sheets)" };
    private readonly string[] editSheetModeHints =
    {
        "Re-prompt the animation: one short change (under about 50 words) per edit, e.g. \"make the sword glow\". Priced per model, for the duration.",
        "Extends the frame beyond its borders, for a sprite cut off at the edge. Ludo picks the extra margin. A prompt is optional. 1 credit per second of the source's video.",
        "Regenerates only the seam of the loop; the other frames look the same. For a sheet whose loop jumps. No prompt. 1 credit per second of the source's video.",
        "Re-renders the animation with finer detail (the extra pass Hydra+ runs). Only for a sheet generated with the legacy Hydra, not an improved one: Hydra 2 sheets already have this detail. No prompt. 1 credit per second of the source's video."
    };
    // The models spritesheet edits take (Forge and Forge Pixel are legacy).
    private readonly string[] editSheetModelOptions = { "hydra-2", "griffin-hd", "ignis" };
    private readonly string[] editSheetModelLabels = { "Hydra 2 (3 credits/s)", "Griffin (15 credits, 5 s)", "Ignis (1.5 credits/s)" };
    private readonly string[] editSheetModelHints =
    {
        "Best motion and prompt adherence. Now with improved resolution and details.",
        "Best for highly detailed sprites with fast motion.",
        "Cheap alternative for appearance edits: the original motion is kept."
    };
    private readonly string[] keepOnOffLabels = { "Keep the source's", "On", "Off" };
    // Generate Normal Map (POST /assets/image/normal-map, free, a job)
    private GeneratedImage currentNormalMap = null; // Url = the source, NormalMapUrl = its map
    // Convert to Pixel Art (POST /assets/image/pixel-art, free and synchronous)
    private bool pixelArtDetectSize = false;   // use the image's own pixel grid (it must have one)
    private float pixelArtPixelSize = 8f;      // one art pixel, in the image's pixels (at least 2)
    private bool pixelArtKeepColors = true;
    private int pixelArtPaletteSize = 16;      // at most this many colours (2-256)
    private PixelArtResult currentPixelArt = null;

    // Tileset: seamless base tiles (POST /assets/tile, 0.5 credits each), then a 16-tile set
    // built from them (POST /assets/tileset, 1 credit), changed as a whole with one sentence
    // (POST /assets/tileset/edit, 1 credit).
    private string tileGrid = "square";
    private string tilePrompt = "";
    private string tileImageType = "texture";
    private string tileArtStyle = "Any style";
    private string tileReference = "";
    private int tileCount = 1;
    private List<TileResult> currentTiles = new List<TileResult>();
    private string tilesetKind = "terrain";
    private string tilesetTileA = "";
    private string tilesetTileB = "";
    private string tilesetTransition = "";
    private string tilesetShape = "default"; // "default" leaves it out
    private bool tilesetSaveNormals = false;
    private string tilesetEditPrompt = "";
    private TilesetResult currentTileset = null;
    private Vector2 tilesetScrollPosition;
    private readonly string[] tileGridOptions = { "square", "diamond", "diamond-true" };
    private readonly string[] tileGridLabels = { "Square (top-down)", "Diamond (2:1 isometric)", "Diamond (true isometric)" };
    private readonly string[] tileImageTypeOptions = { "texture", "sprite-tiling-horizontal", "sprite-tiling-vertical", "scatter-pattern" };
    private readonly string[] tileImageTypeLabels = { "Ground (seamless texture)", "Line strip, horizontal", "Line strip, vertical", "Scattered elements" };
    private readonly string[] tilesetKindOptions = { "terrain", "lines" };
    private readonly string[] tilesetKindLabels = { "Terrain (A blends into B)", "Lines (a line over a ground)" };
    private readonly string[] tilesetShapeOptions = { "default", "natural", "smooth", "jagged", "rounded", "sharp" };
    private readonly string[] tilesetShapeLabels = { "Default", "Natural", "Smooth", "Jagged", "Rounded", "Sharp" };

    // Audio Generation Variables
    private string soundEffectDescription = "";
    private float soundEffectDuration = 0f;
    private bool soundEffectAugment = true;
    private GeneratedAudio currentSoundEffect = null;

    // Ambiance (POST /audio/ambiance): a looping background soundscape, billed like a sound effect.
    private string ambianceDescription = "";
    private float ambianceDuration = 0f; // 0 = auto
    private bool ambianceLoop = true;
    private bool ambianceAugment = true;
    private GeneratedAudio currentAmbiance = null;
    private const float AmbianceMaxSeconds = 20f;

    private string musicDescription = "";
    private string musicLyrics = "";
    private int musicDuration = 0; // 0 = auto; otherwise a multiple of 10 up to MusicMaxSeconds
    private bool musicAugment = true;
    private GeneratedAudio currentMusic = null;

    // Server limits (API audio round): over-limit text is a 400, never truncated.
    private const int VoiceTextMax = 100;
    private const int SpeechTextMax = 1000;
    private const int DeliveryMax = 50;
    private const float SoundEffectMaxSeconds = 20f;
    private const int MusicMaxSeconds = 300;
    // Audio is billed on what is generated (Dec 2026): these rates, rounded to 0.1 credits.
    private const float SoundEffectCreditsPerSecond = 0.2f;
    private const float SpeechCloneCreditsPer1000Chars = 10f;
    private const float SpeechPresetCreditsPer1000Chars = 5f;
    private const float SpeechMinCredits = 0.5f;

    // From a Sample: Remix (POST /audio/transform), Extend (/audio/extend) and Same Style
    // (/audio/same-style) start from audio you have. A Ludo audio URL sends its type and
    // lyrics along, so "Use as Sample" on a result is the best start.
    private string sampleMode = "remix";
    private string sampleInput = "";
    private string sampleType = "auto";   // "auto" leaves sample_type out: the API detects it
    private string samplePrompt = "";
    private string sampleLyrics = "";
    private int sampleDuration = 0;       // Extend: total length; Same Style: the new piece's length
    private float sampleStrength = 0.5f;
    private bool sampleLoop = false;
    private bool sampleAugment = true;
    private GeneratedAudio currentSampleAudio = null;
    private readonly string[] sampleModeOptions = { "remix", "extend", "same_style" };
    private readonly string[] sampleModeLabels = { "Remix", "Extend", "Same Style" };
    private readonly string[] sampleModeHints =
    {
        "A variation of the sample that keeps its length and shape, e.g. \"turn this into a metal version\". A voice cannot be remixed.",
        "The sample continued seamlessly to a longer total length. Only the part added is charged. A voice cannot be extended.",
        "A new piece in the sample's style, e.g. \"tense boss fight\". A voice as the sample gives a song sung in that voice."
    };
    private readonly string[] sampleTypeOptions = { "auto", "sfx", "ambiance", "music", "speech" };
    private readonly string[] sampleTypeLabels = { "Detect from the audio", "Sound Effect", "Ambiance", "Music", "Voice / Speech" };

    // Video from Audio (POST /assets/video/from-audio, Ignis, 1 credit per second of the
    // clip): a first frame that follows a sound of up to 10 s; the sound is its soundtrack.
    private string fromAudioImage = "";
    private string fromAudioSound = "";
    private float fromAudioSoundSeconds = 0f; // a Ludo result's length, 0 = not known
    private string fromAudioPrompt = "";
    private string fromAudioFinalImage = "";
    private int fromAudioDuration = 0;        // 0 = auto (the sound's length plus 0.5 s)
    private bool fromAudioAugment = true;
    private GeneratedVideo currentFromAudioVideo = null;
    private const int FromAudioMaxSeconds = 10;

    // Extend Video (POST /assets/video/extend, Ignis, 1 credit per second added): continues
    // a video the user generated; the result is the whole clip, source included.
    private string extendVideoInput = "";
    private string extendPrompt = "";
    private string extendFinalImage = "";
    private int extendSeconds = 4;
    private GeneratedVideo currentExtendedVideo = null;
    private const int ExtendMaxSeconds = 8;

    // Remove Video Background (POST /assets/video/remove-background, 0.5 credits per started
    // second): a WebM with alpha (VP9), never an MP4. A transparent result cannot be the
    // source of another video operation (the API answers 400), so it is offered nowhere.
    private string removeBgVideoInput = "";
    private GeneratedVideo currentTransparentVideo = null;
    private const float VideoCreditsPerSecond = 1f;
    private const float RemoveVideoBgCreditsPerSecond = 0.5f;
    private const int RemoveVideoBgFileHoldSeconds = 20;
    private Vector2 videoScrollPosition;

    private string voiceDescription = "";
    private string voiceText = "";
    private string voiceImage = "";
    private string voiceType = "human";
    private bool voiceAugment = true;
    private GeneratedAudio currentVoice = null;

    private string speechText = "";
    private string speechSample = "";
    private string speechDelivery = "";
    private GeneratedAudio currentSpeech = null;

    private string speechPresetText = "";
    private string speechPresetVoiceId = "Rachel";
    private string speechPresetEmotion = "Default";
    private string speechPresetDelivery = "";
    private string speechPresetLanguage = "auto";
    private GeneratedAudio currentSpeechPreset = null;

    // Dropdown options for new features
    private readonly string[] imageTypeOptions = { "screenshot", "generic", "art", "asset", "sprite", "sprite-vfx", "sprite-tiling-horizontal", "sprite-tiling-vertical", "icon", "item-icon", "logo", "ui_asset", "portrait", "card-art", "splash", "fixed_background", "side_scrolling_background", "vertical_scrolling_background", "parallax_layer", "texture", "tile", "3d" };
    // The pixel-art styles run from the largest pixels to the most detail: Micro, 8-Bit, 16-Bit, 32-Bit Pixel.
    private readonly string[] artStyleOptions = { "Any style", "Cel-Shaded", "Inked Painterly", "Illustration", "Western Cartoon", "Anime", "Chibi", "Micro Pixel", "8-Bit Pixel", "16-Bit Pixel", "32-Bit Pixel", "Free Pixel", "Hand-Painted", "Digital Painting", "Comic Book", "Block Print", "Sketch", "Watercolor", "Stylized 3D", "Pixar Style", "Low Poly", "Photorealistic 3D", "Voxel Art", "Retro 3D", "Flat Design", "Minimalist", "Silhouette", "Noir", "Neon", "Glitch Art", "Claymation", "Paper Craft", "Textile" };
    // Ludo renamed six style ids on Nov 4 2026 so each matches its label. An old id keeps
    // its old look under the new name, which is not always the same-sounding one: the old
    // "16-Bit" is "8-Bit Pixel" now. Same map as the API's own (enumAliases.artStyles).
    private static readonly Dictionary<string, string> renamedArtStyles = new Dictionary<string, string>
    {
        ["8-Bit"] = "Micro Pixel",
        ["16-Bit"] = "8-Bit Pixel",
        ["32-Bit"] = "16-Bit Pixel",
        ["Hi-Bit"] = "32-Bit Pixel",
        ["Retro 2D"] = "Free Pixel",
        ["Anime/Manga"] = "Anime"
    };
    private static string CurrentArtStyle(string style)
    {
        string renamed;
        return style != null && renamedArtStyles.TryGetValue(style, out renamed) ? renamed : style;
    }
    private readonly string[] perspectiveOptions = { "Any perspective", "Side-Scroll", "Isometric", "High Angle", "Top-Down", "2.5D", "First-Person", "Third-Person", "Over-the-Shoulder", "Free Camera" };
    private readonly string[] editImageTypeOptions = { "default", "screenshot", "generic", "art", "asset", "sprite", "sprite-vfx", "sprite-tiling-horizontal", "sprite-tiling-vertical", "icon", "item-icon", "logo", "ui_asset", "portrait", "card-art", "splash", "fixed_background", "side_scrolling_background", "vertical_scrolling_background", "parallax_layer", "texture", "tile", "3d" };
    private readonly string[] aspectRatioOptions = { "default", "ar_1_1", "ar_4_3", "ar_16_9", "ar_19_9", "ar_3_4", "ar_9_16", "ar_9_19" };
    private readonly string[] aspectRatioLabels = { "Default", "1:1", "4:3", "16:9", "19:9", "3:4", "9:16", "9:19" };
    
    // Current sprite animation models; the API still accepts legacy ones (forge, blitz,
    // eagle, ...) but they are scheduled for removal. Ignis replaced Forge on 2026-11-16.
    private readonly string[] spritesheetModelOptions = { "hydra-2", "griffin-hd", "ignis", "ignis-pixel" };
    private readonly string[] spritesheetModelLabels = { "Hydra 2", "Griffin", "Ignis", "Ignis Pixel" };
    private readonly string[] spritesheetModelHints =
    {
        "Best motion and prompt adherence, now with improved resolution and details, and also generates a sound effect. 3 credits/s.",
        "Best for highly detailed sprites with fast motion. 10 credits per animation, always 5 seconds.",
        "Cheapest alternative, for simple body shapes and simple actions. 1.5 credits/s.",
        "Best for low-res pixel art animations. 1.5 credits/s."
    };
    // Durations (seconds) each model accepts.
    private readonly Dictionary<string, float[]> spritesheetModelDurations = new Dictionary<string, float[]>
    {
        ["hydra-2"] = new[] { 3f, 3.5f, 4f, 4.5f, 5f },
        ["griffin-hd"] = new[] { 5f },
        ["ignis"] = new[] { 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f },
        ["ignis-pixel"] = new[] { 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f }
    };
    // Where an animation comes from on Animate Sprite and Animate 3D.
    private readonly string[] animationSourceOptions = { "prompt", "preset", "my_animation" };
    private readonly string[] animationSourceLabels = { "Text Description", "Animation Clip", "My Animation" };
    // Animating a sprite from an Animation Clip or My Animation: its models and rates differ.
    private readonly string[] transferModelOptions = { "hydra-2", "ignis", "ignis-pixel" };
    private readonly string[] transferModelLabels = { "Hydra 2", "Ignis", "Ignis Pixel" };
    private readonly string[] transferModelHints =
    {
        "Best motion and prompt adherence, now with improved resolution and details, and also generates a sound effect. 3 credits/s.",
        "Cheapest alternative, for simple body shapes and simple actions. 1.5 credits/s.",
        "Best for low-res pixel art animations. 1.5 credits/s."
    };
    private readonly int[] transferFrameSizeOptions = { 32, 64, 96, 128, 192, 256, 384, 0 };
    private readonly string[] transferFrameSizeLabels = { "32x32", "64x64", "96x96", "128x128", "192x192", "256x256", "384x384", "Max" };
    private readonly string[] transferMarginModeOptions = { "manual", "none" };
    private readonly string[] transferMarginModeLabels = { "Manual", "No margin" };
    private readonly string[] spritesheetImageTypeOptions ={ "sprite", "sprite-vfx", "item-icon", "ui_asset", "logo", "sprite-tiling-horizontal", "sprite-tiling-vertical", "parallax_layer", "tile", "texture", "portrait", "card-art" };
    
    private readonly int[] textureSizeOptions = { 1024, 2048 };
    private readonly string[] model3DModelOptions = { "prop", "hero", "low-poly" };
    private readonly string[] model3DModelLabels = { "Prop (4 credits)", "Hero (15 credits)", "Low Poly (10 credits)" };
    private readonly string[] model3DModelHints =
    {
        "Good for simple characters, props, and environment pieces.",
        "Highly detailed, accurate 3D for close-up assets. Slower.",
        "Clean, game-ready quad meshes with artist-style topology, up to 10,000 faces. A GLB stores triangles: Export 3D as FBX or OBJ to get the quads."
    };
    private readonly string[] textureTypeOptions = { "pbr", "simple", "none" };
    private readonly string[] model3DRigTypeOptions = { "general", "humanoid", "game", "humanoid_template", "humanoid_template_hands" };
    private readonly string[] model3DJointNamingOptions = { "mixamo", "smpl", "humanik", "unreal", "godot", "rigify", "vroid" };
    private readonly string[] model3DAnimateModeOptions = { "rot_trans", "rot_only" };
    private readonly string[] model3DAnimateModeLabels = { "Rotation + Translation", "Rotation Only (retargeting)" };

    private readonly string[] directionalAnimationSourceOptions = { "none", "animation", "preset", "my_animation", "model_animation" };
    private readonly string[] directionalAnimationSourceLabels = { "None (rest pose, one frame)", "Animation GLB (from Animate 3D)", "Animation Clip", "My Animation", "Animation inside the GLB" };
    private readonly string[] directionalPerspectiveOptions = { "horizon", "low", "isometric", "high", "top" };
    private readonly string[] directionalPerspectiveLabels = { "Horizon (side view)", "Low", "Isometric", "High", "Top (straight down)" };
    // Where the camera stands around a character facing S.
    private readonly string[] directionalDirectionOptions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
    // "default" leaves the field out, so the preset or animation's own loop flag decides.
    private readonly string[] triStateOptions = { "default", "on", "off" };
    
    private readonly string[] voiceTypeOptions = { "human", "non-human" };
    // Two voice families (API 0.x audio round): descriptive voices take `emotion`, first-name voices take `delivery`.
    // First-name voices first, as the API lists them (Nov 30 2026).
    private readonly string[] voicePresetOptions = { "Rachel", "Aria", "Roger", "Sarah", "Laura", "Charlie", "George", "Callum", "River", "Liam", "Charlotte", "Alice", "Matilda", "Will", "Jessica", "Eric", "Chris", "Brian", "Daniel", "Lily", "Bill", "Serious woman", "Wise woman", "Calm woman", "Fast-paced woman", "Calm young girl", "Expressive teen girl", "Calm teen girl", "Sweet girl", "Patient man", "Determined man", "Young elegant man", "Teen boy", "Friendly man", "Deep voice man" };
    private static readonly HashSet<string> descriptiveVoiceIds = new HashSet<string> { "Serious woman", "Wise woman", "Calm woman", "Fast-paced woman", "Calm young girl", "Expressive teen girl", "Calm teen girl", "Sweet girl", "Patient man", "Determined man", "Young elegant man", "Teen boy", "Friendly man", "Deep voice man" };
    private static bool IsDescriptiveVoice(string id) { return descriptiveVoiceIds.Contains(id); }
    private readonly string[] emotionOptions = { "Default", "Happy", "Sad", "Angry", "Fearful", "Disgusted", "Surprised", "Neutral" };
    private readonly string[] languageOptions = { "auto", "English", "Afrikaans", "Arabic", "Bulgarian", "Catalan", "Chinese", "Chinese,Yue", "Croatian", "Czech", "Danish", "Filipino", "Finnish", "French", "German", "Greek", "Hebrew", "Hindi", "Hungarian", "Indonesian", "Italian", "Japanese", "Korean", "Malay", "Norwegian", "Nynorsk", "Persian", "Polish", "Portuguese", "Romanian", "Russian", "Slovak", "Slovenian", "Spanish", "Swedish", "Tamil", "Thai", "Turkish", "Ukrainian", "Vietnamese", "Armenian", "Assamese", "Asturian", "Azerbaijani", "Belarusian", "Bengali", "Bosnian", "Burmese", "Cebuano", "Dutch", "Estonian", "Galician", "Georgian", "Gujarati", "Hausa", "Icelandic", "Irish", "Javanese", "Kannada", "Kazakh", "Kyrgyz", "Latvian", "Lingala", "Lithuanian", "Luxembourgish", "Macedonian", "Malayalam", "Maltese", "Maori", "Marathi", "Mongolian", "Nepali", "Occitan", "Odia", "Pashto", "Punjabi", "Serbian", "Sindhi", "Somali", "Swahili", "Tajik", "Telugu", "Urdu", "Uzbek", "Welsh", "Yoruba" };

    // ============================
    // ======= INIT & GUI =========
    // ============================

    // Add a menu item for the Ludo AI plugin in the Unity Editor
    [MenuItem("Ludo AI/Ludo AI Plugin")]
    public static void ShowWindow()
    {
        // Open the editor window with the title "Ludo AI"
        GetWindow<LudoAIPlugin>("Ludo AI");
    }

    // Helper method to decode WebP image data using the unity.webp library
    private Texture2D DecodeWebPImage(byte[] webpData)
    {
        try
        {
            // Use the unity.webp library to decode WebP images
            WebP.Error lError;
            Texture2D texture = Texture2DExt.CreateTexture2DFromWebP(webpData, lMipmaps: false, lLinear: false, lError: out lError, scalingFunction: null, makeNoLongerReadable: false);
            
            if (lError == WebP.Error.Success && texture != null)
            {
                Debug.Log($"[LudoAIPlugin] Successfully decoded WebP using unity.webp library.");
                return texture;
            }
            else
            {
                Debug.LogWarning($"[LudoAIPlugin] unity.webp library failed to decode WebP: {lError}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[LudoAIPlugin] unity.webp decode exception: {ex.Message}");
        }
        
        // Fallback: try Unity's built-in LoadImage
        try
        {
            Texture2D texture = new Texture2D(2, 2);
            if (texture.LoadImage(webpData))
            {
                Debug.Log($"[LudoAIPlugin] Successfully decoded WebP using Unity's built-in decoder.");
                return texture;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[LudoAIPlugin] Unity built-in WebP decode also failed: {ex.Message}");
        }
        return null;
    }

    // This method is called when the editor window is enabled
    private void OnEnable()
    {
        // Load the Unity logo image from the specified path
        logoTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(logoPath);

        // Load the saved API key from Editor Preferences, if available
        apiKey = EditorPrefs.GetString("LudoAI_API_Key", ""); // Default value is empty

    }

    // This method is called to render the GUI elements in the editor window
    private void OnGUI()
    {
        GUILayout.Space(10);

        // Display the logo if it's loaded successfully
        if (logoTexture)
        {
            GUILayout.Label(logoTexture, GUILayout.Width(200), GUILayout.Height(100));
        }

        GUILayout.Space(10);

        // If API key is not set, display the API key input
        if (string.IsNullOrEmpty(apiKey))
        {
            ShowAPIKeyInput();
        }
        else
        {
            // Display tabs for Scripts, Models, Sprites, and Settings
            DrawTabBar();

            switch (currentTab)
            {
                case TabState.Models:
                    Draw3DModelsTab();
                    break;
                case TabState.Sprites:
                    DrawSpritesTab();
                    break;
                case TabState.Audio:
                    DrawAudioTab();
                    break;
                case TabState.Video:
                    DrawVideoTab();
                    break;
                case TabState.Settings:
                    ShowAPIKeyInput();
                    break;
            }
        }

        GUILayout.FlexibleSpace();

        // Footer button to visit the Ludo AI website
        if (GUILayout.Button("Open Ludo AI Account", GUILayout.Width(200)))
        {
            Application.OpenURL("https://app.ludo.ai");
        }
    }

    // Draw the tab bar for navigation
    private void DrawTabBar()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Toggle(currentTab == TabState.Sprites, "Sprites & Images", EditorStyles.toolbarButton))
            currentTab = TabState.Sprites;

        if (GUILayout.Toggle(currentTab == TabState.Models, "3D Models", EditorStyles.toolbarButton))
            currentTab = TabState.Models;

        if (GUILayout.Toggle(currentTab == TabState.Audio, "Audio", EditorStyles.toolbarButton))
            currentTab = TabState.Audio;

        if (GUILayout.Toggle(currentTab == TabState.Video, "Video", EditorStyles.toolbarButton))
            currentTab = TabState.Video;

        if (GUILayout.Toggle(currentTab == TabState.Settings, "Settings", EditorStyles.toolbarButton))
            currentTab = TabState.Settings;

        GUILayout.EndHorizontal();

        GUILayout.Space(10);
    }

    // Show API Key input UI
    private void ShowAPIKeyInput()
    {
        GUILayout.Label("Ludo AI API Key Configuration", EditorStyles.boldLabel);
        GUILayout.Space(5);
        
        // Show current API key status
        if (string.IsNullOrEmpty(apiKey))
        {
            EditorGUILayout.HelpBox("⚠️ API Key is not set. You need to enter your API key to use this plugin.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.HelpBox($"✓ API Key is set (Length: {apiKey.Length} characters)", MessageType.Info);
        }
        
        GUILayout.Space(5);
        
        // Help text
        GUILayout.Label("Get your API key from the Ludo AI dashboard:", EditorStyles.wordWrappedLabel);
        if (GUILayout.Button("Open Ludo AI Website", GUILayout.Height(25)))
        {
            Application.OpenURL("https://ludo.ai");
        }
        
        GUILayout.Space(10);
        
        // Input field for entering the Ludo AI API key
        GUILayout.Label("Enter your Ludo AI API Key:");
        apiKey = EditorGUILayout.TextField(apiKey);

        GUILayout.Space(5);

        // Buttons
        GUILayout.BeginHorizontal();
        
        // Button to save the entered API key
        if (GUILayout.Button("Save API Key", GUILayout.Height(30)))
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                EditorUtility.DisplayDialog("Ludo AI Plugin", "Please enter an API key before saving.", "OK");
            }
            else
            {
                // Save the API key in Editor Preferences
                EditorPrefs.SetString("LudoAI_API_Key", apiKey);
                EditorUtility.DisplayDialog("Ludo AI Plugin", "API Key saved successfully!\n\nYou can now use the plugin to generate content.", "OK");
                Debug.Log("[LudoAIPlugin] API Key saved successfully.");
            }
        }
        
        // Button to clear the API key
        if (GUILayout.Button("Clear API Key", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("Ludo AI Plugin", "Are you sure you want to clear the saved API key?", "Yes", "No"))
            {
                apiKey = "";
                EditorPrefs.SetString("LudoAI_API_Key", "");
                Debug.Log("[LudoAIPlugin] API Key cleared.");
            }
        }
        
        GUILayout.EndHorizontal();
    }

    // Draw the Scripts tab content
    // Draw the 3D Models tab content
    private void Draw3DModelsTab()
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(currentModelTab == ModelTabState.Create, "Create 3D", EditorStyles.toolbarButton))
            currentModelTab = ModelTabState.Create;
        if (GUILayout.Toggle(currentModelTab == ModelTabState.Rig, "Rig Model (BETA)", EditorStyles.toolbarButton))
            currentModelTab = ModelTabState.Rig;
        if (GUILayout.Toggle(currentModelTab == ModelTabState.Animate, "Animate 3D (BETA)", EditorStyles.toolbarButton))
            currentModelTab = ModelTabState.Animate;
        if (GUILayout.Toggle(currentModelTab == ModelTabState.Directional, "Directional Sprites (BETA)", EditorStyles.toolbarButton))
            currentModelTab = ModelTabState.Directional;
        if (GUILayout.Toggle(currentModelTab == ModelTabState.Export, "Export 3D", EditorStyles.toolbarButton))
            currentModelTab = ModelTabState.Export;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        switch (currentModelTab)
        {
            case ModelTabState.Create:
                DrawCreate3DModelUI();
                break;
            case ModelTabState.Rig:
                DrawRig3DModelUI();
                break;
            case ModelTabState.Animate:
                DrawAnimate3DModelUI();
                break;
            case ModelTabState.Directional:
                DrawDirectionalSpritesUI();
                break;
            case ModelTabState.Export:
                DrawExport3DModelUI();
                break;
        }
    }

    private void DrawBetaBadge()
    {
        Color prevBg = GUI.backgroundColor;
        Color prevContent = GUI.contentColor;
        GUI.backgroundColor = new Color(0.95f, 0.65f, 0.15f, 1f);
        GUI.contentColor = Color.black;
        GUILayout.Label(" BETA ", EditorStyles.miniButton);
        GUI.backgroundColor = prevBg;
        GUI.contentColor = prevContent;
    }

    private void DrawCreate3DModelUI()
    {
        GUILayout.Label("Create 3D Model from Image", EditorStyles.boldLabel);
        GUILayout.Space(5);

        DrawStartingImage();

        // Option to select image from project
        GUILayout.BeginHorizontal();
        GUILayout.Label("Image URL or Base64:");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string path = EditorUtility.OpenFilePanel("Select Image", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                string dataUri = LoadImageFileAsDataUri(path);
                if (!string.IsNullOrEmpty(dataUri))
                {
                    model3DImageUrl = dataUri;
                    statusMessage = "Image loaded from project (normalized for API)";
                    Debug.Log($"[LudoAIPlugin] Loaded image from: {path}");
                }
            }
        }
        GUILayout.EndHorizontal();
        
        model3DImageUrl = EditorGUILayout.TextField(model3DImageUrl);

        GUILayout.Space(10);

        int modelIndex = Array.IndexOf(model3DModelOptions, model3DModel);
        if (modelIndex < 0) modelIndex = 0;
        modelIndex = EditorGUILayout.Popup("Model:", modelIndex, model3DModelLabels);
        model3DModel = model3DModelOptions[modelIndex];
        GUILayout.Label(model3DModelHints[modelIndex], EditorStyles.helpBox);

        GUILayout.Space(10);

        // Optional back view: the model's back follows it instead of being invented (every model)
        GUILayout.BeginHorizontal();
        GUILayout.Label("Back View (optional):");
        if (GUILayout.Button("Select Back View", GUILayout.Width(150)))
        {
            string path = EditorUtility.OpenFilePanel("Select Back View Image", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                string dataUri = LoadImageFileAsDataUri(path);
                if (!string.IsNullOrEmpty(dataUri))
                {
                    model3DBackImageUrl = dataUri;
                    statusMessage = "Back view loaded from project (normalized for API)";
                    Debug.Log($"[LudoAIPlugin] Loaded back view from: {path}");
                }
            }
        }
        GUI.enabled = !string.IsNullOrEmpty(model3DBackImageUrl);
        if (GUILayout.Button("Clear", GUILayout.Width(60)))
        {
            model3DBackImageUrl = "";
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        model3DBackImageUrl = EditorGUILayout.TextField(model3DBackImageUrl);
        GUILayout.Label("The same subject seen from behind, at the same scale, pose and style. Only a back view works: a side or three-quarter view distorts the model. No extra cost.", EditorStyles.helpBox);

        GUILayout.Space(10);

        // Rig in the same call: ready for Animate 3D and Directional Sprites without a separate Rig step.
        model3DRig = EditorGUILayout.Toggle("Also Rig the Model (+1 credit)", model3DRig);
        if (model3DRig)
        {
            int createNamingIndex = Array.IndexOf(model3DJointNamingOptions, model3DCreateJointNaming);
            if (createNamingIndex < 0) createNamingIndex = 0;
            createNamingIndex = EditorGUILayout.Popup("Joint Naming:", createNamingIndex, model3DJointNamingOptions);
            model3DCreateJointNaming = model3DJointNamingOptions[createNamingIndex];

            // The API builds the general rig here; it takes no rig type (the Rig tab offers the others).
            GUILayout.Label("Rigging here uses the general rig, which suits any shape. For another rig type, rig the model from the Rig tab. The rig credit is charged only if the model comes back rigged.", EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        // Low Poly shows (and sends) at most its cap, but the target set for the other models is kept.
        int maxFaces = model3DModel == "low-poly" ? LowPolyMaxFaces : 200000;
        int shownFaces = Math.Min(model3DTargetFaces, maxFaces);
        GUILayout.Label($"Target Face Count: {shownFaces}");
        int slid = (int)EditorGUILayout.Slider(shownFaces, 1000, maxFaces);
        if (slid != shownFaces) model3DTargetFaces = slid;
        GUILayout.Label(model3DModel == "low-poly"
            ? "Low Poly makes at most 10,000 faces. The count is a target: the mesh can come out a few percent over."
            : "A target, not a cap: the mesh can come out a few percent over.", EditorStyles.miniLabel);

        GUILayout.Space(10);

        if (model3DTextureSize != 1024 && model3DTextureSize != 2048)
        {
            model3DTextureSize = 2048;
        }
        int textureSizeIndex = System.Array.IndexOf(textureSizeOptions, model3DTextureSize);
        if (textureSizeIndex < 0) textureSizeIndex = 1;
        textureSizeIndex = EditorGUILayout.Popup("Texture Size:", textureSizeIndex, new string[] { "1024x1024", "2048x2048" });
        model3DTextureSize = textureSizeOptions[textureSizeIndex];

        GUILayout.Space(10);

        int textureTypeIndex = System.Array.IndexOf(textureTypeOptions, model3DTextureType);
        if (textureTypeIndex < 0) textureTypeIndex = 0;
        textureTypeIndex = EditorGUILayout.Popup("Texture Type:", textureTypeIndex, textureTypeOptions);
        model3DTextureType = textureTypeOptions[textureTypeIndex];

        GUILayout.Space(10);
        GUILayout.Label("API accepts texture sizes 1024 or 2048 only. Generation can take several minutes.", EditorStyles.helpBox);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(model3DImageUrl);
        if (GUILayout.Button("Create 3D Model", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Creating 3D model from image... This can take several minutes.";
            EditorCoroutineUtility.StartCoroutineOwnerless(Create3DModel());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        // Display created 3D model
        if (current3DModel != null)
        {
            GUILayout.Label("Created 3D Model:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");

            GUILayout.Label($"Model URL: {current3DModel.ModelUrl}");

            GUILayout.Space(10);

            // Display snapshot previews if available
            if (model3DSnapshotTextures.Count > 0)
            {
                GUILayout.Label("Preview Snapshots:", EditorStyles.boldLabel);
                
                model3DScrollPosition = GUILayout.BeginScrollView(model3DScrollPosition, GUILayout.Height(200));
                
                GUILayout.BeginHorizontal();
                foreach (var snapshot in model3DSnapshotTextures)
                {
                    GUILayout.Label(snapshot, GUILayout.Width(150), GUILayout.Height(150));
                }
                GUILayout.EndHorizontal();
                
                GUILayout.EndScrollView();
            }

            GUILayout.Space(10);

            if (GUILayout.Button("Download 3D Model", GUILayout.Height(30)))
            {
                Save3DModelToFile(current3DModel);
            }

            GUILayout.Space(5);

            if (current3DModel.Rigged)
            {
                GUILayout.Label(current3DModel.Animatable == false
                    ? NotAnimatableNote
                    : "This model is rigged: animate it, or render it as Directional Sprites.", EditorStyles.helpBox);
                if (GUILayout.Button("Use for Animation", GUILayout.Height(30)))
                {
                    model3DAnimateModelInput = current3DModel.ModelUrl;
                    currentModelTab = ModelTabState.Animate;
                    statusMessage = "Rigged model loaded into Animate tab. Enter a motion prompt and click Animate 3D Model.";
                }
            }
            else if (GUILayout.Button("Use for Rigging", GUILayout.Height(30)))
            {
                model3DRigModelInput = current3DModel.ModelUrl;
                currentModelTab = ModelTabState.Rig;
                statusMessage = "Created model loaded into Rig tab. Choose rig options and click Rig Model.";
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Use for Directional Sprites", GUILayout.Height(30)))
            {
                UseForDirectionalSprites(current3DModel.ModelUrl, null);
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Export (FBX, OBJ, ...)", GUILayout.Height(30)))
            {
                UseForExport(current3DModel.ModelUrl, null);
            }

            GUILayout.EndVertical();
        }
    }

    // A rig that failed the humanoid check still works, but clips and Directional Sprites refuse it.
    private const string NotAnimatableNote = "This model is rigged, but it did not pass the humanoid check: Animation Clips, My Animations and Directional Sprites refuse it. Animate 3D from a text description can still give it idle motions.";

    private void DrawStartingImage()
    {
        model3DShowStartImage = EditorGUILayout.Toggle("Generate Starting Image", model3DShowStartImage);
        if (!model3DShowStartImage)
        {
            GUILayout.Space(5);
            return;
        }
        GUILayout.BeginVertical("box");
        GUILayout.Label("Describe a character, or pick an image of your own, and get a 3D render to make the model from. 0.5 credits per image.", EditorStyles.helpBox);
        GUILayout.Label(string.IsNullOrEmpty(model3DStartReference)
            ? "Description (e.g. \"A knight in green armor, full body, standing\"):"
            : "Changes to make while redrawing it (optional, e.g. \"add a red cape and a sword\"):");
        model3DStartPrompt = EditorGUILayout.TextField(model3DStartPrompt);
        if (model3DStartPrompt.Length > 1000) model3DStartPrompt = model3DStartPrompt.Substring(0, 1000);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Reference Image (optional):");
        if (GUILayout.Button("Pick Starting Model Image", GUILayout.Width(180)))
        {
            string path = EditorUtility.OpenFilePanel("Select Starting Model Image", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                string dataUri = LoadImageFileAsDataUri(path);
                if (!string.IsNullOrEmpty(dataUri)) model3DStartReference = dataUri;
            }
        }
        GUILayout.EndHorizontal();
        model3DStartReference = EditorGUILayout.TextField(model3DStartReference);
        if (!string.IsNullOrEmpty(model3DStartReference))
        {
            GUILayout.Label("Reference image will be redrawn as a 3D render.", EditorStyles.helpBox);
        }

        GUI.enabled = !isProcessing && (!string.IsNullOrWhiteSpace(model3DStartPrompt) || !string.IsNullOrEmpty(model3DStartReference));
        if (GUILayout.Button("Generate Starting Image (0.5 credits)", GUILayout.Height(26)))
        {
            isProcessing = true;
            statusMessage = "Generating 3D Render...";
            EditorCoroutineUtility.StartCoroutineOwnerless(Create3DModelImage());
        }
        GUI.enabled = true;

        if (model3DStartImage != null && !string.IsNullOrEmpty(model3DStartImage.Url))
        {
            GUILayout.BeginHorizontal();
            Texture2D start = RemoteTexture(model3DStartImage.Url);
            if (start != null) GUILayout.Label(start, GUILayout.Width(96), GUILayout.Height(96));
            GUILayout.BeginVertical();
            GUILayout.Label("Starting image", EditorStyles.miniLabel);
            if (GUILayout.Button("Use as the Image Below", GUILayout.Height(24)))
            {
                model3DImageUrl = model3DStartImage.Url;
            }
            if (GUILayout.Button("Save Starting Image", GUILayout.Height(24)))
            {
                SaveImageToFile(model3DStartImage);
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label("A redraw is a new picture each time: generate again for another try.", EditorStyles.helpBox);
        }
        GUILayout.EndVertical();
        GUILayout.Space(5);
    }

    private IEnumerator Create3DModelImage()
    {
        var payload = new Dictionary<string, object>();
        if (!string.IsNullOrWhiteSpace(model3DStartPrompt)) payload["prompt"] = model3DStartPrompt.Trim();
        if (!string.IsNullOrEmpty(model3DStartReference))
        {
            string reference = NormalizeImageInputForApi(model3DStartReference);
            if (string.IsNullOrEmpty(reference))
            {
                statusMessage = "Failed to prepare the reference image.";
                EditorUtility.DisplayDialog("Starting Image Error", statusMessage, "OK");
                isProcessing = false;
                yield break;
            }
            payload["image"] = reference;
        }

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/3d-model/image", payload, "Generating 3D Render", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("generating the starting image", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Starting Image Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            // One image result, not an array.
            var image = JsonConvert.DeserializeObject<GeneratedImage>(job.Body);
            if (image != null && !string.IsNullOrEmpty(image.Url))
            {
                model3DStartImage = image;
                model3DImageUrl = image.Url;
                statusMessage = "Starting image ready, and in the image field: Create 3D Model makes the model from it.";
            }
            else
            {
                statusMessage = "The starting image came back empty.";
                EditorUtility.DisplayDialog("Starting Image Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the starting image: {e.Message}";
            EditorUtility.DisplayDialog("Starting Image Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private void DrawRig3DModelUI()
    {
        model3DRigScrollPosition = GUILayout.BeginScrollView(model3DRigScrollPosition);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Rig 3D Model", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        DrawBetaBadge();
        GUILayout.EndHorizontal();
        GUILayout.Space(5);
        EditorGUILayout.HelpBox(
            "BETA: Rigging is an early preview. Results can vary by mesh shape, and quality is still being improved. Not a final production feature yet.",
            MessageType.Warning);
        GUILayout.Space(5);
        GUILayout.Label(
            "Add a skeleton and skin weights to an existing GLB so it can be animated. Use a model from Create, pick a project GLB, or paste a URL.",
            EditorStyles.helpBox);

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Model URL or Base64 GLB:");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = LoadGlbFromProjectAsDataUri();
            if (!string.IsNullOrEmpty(loaded))
            {
                model3DRigModelInput = loaded;
                statusMessage = "GLB loaded from project for rigging";
            }
        }
        GUILayout.EndHorizontal();

        model3DRigModelInput = EditorGUILayout.TextField(model3DRigModelInput);

        if (current3DModel != null && !string.IsNullOrEmpty(current3DModel.ModelUrl))
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label("Created 3D model ready to use", EditorStyles.helpBox);
            if (GUILayout.Button("Use Created Model", GUILayout.Height(28)))
            {
                model3DRigModelInput = current3DModel.ModelUrl;
                statusMessage = "Using created model URL for rigging";
            }
            GUILayout.EndVertical();
        }

        GUILayout.Space(10);

        int rigTypeIndex = Array.IndexOf(model3DRigTypeOptions, model3DRigType);
        if (rigTypeIndex < 0) rigTypeIndex = 0;
        rigTypeIndex = EditorGUILayout.Popup("Rig Type:", rigTypeIndex, model3DRigTypeOptions);
        model3DRigType = model3DRigTypeOptions[rigTypeIndex];

        if (model3DRigType == "humanoid_template" || model3DRigType == "humanoid_template_hands")
        {
            GUILayout.Label("Template rigs only suit two-armed, two-legged characters. Animation Clips retarget onto any rig type, though not onto every model.", EditorStyles.helpBox);
        }

        GUILayout.Space(5);

        int namingIndex = Array.IndexOf(model3DJointNamingOptions, model3DJointNaming);
        if (namingIndex < 0) namingIndex = 0;
        namingIndex = EditorGUILayout.Popup("Joint Naming:", namingIndex, model3DJointNamingOptions);
        model3DJointNaming = model3DJointNamingOptions[namingIndex];

        if (model3DJointNaming == "mixamo")
        {
            GUILayout.Label("Mixamo naming maps well to Unity's Humanoid avatar auto-mapper.", EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(model3DRigModelInput);
        if (GUILayout.Button("Rig Model", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Rigging 3D model... This can take several minutes.";
            EditorCoroutineUtility.StartCoroutineOwnerless(Rig3DModel());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentRigged3DModel != null)
        {
            GUILayout.Label("Rigged 3D Model:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");

            GUILayout.Label($"Model URL: {currentRigged3DModel.ModelUrl}");
            GUILayout.Label($"Rigged: {currentRigged3DModel.Rigged}");
            if (currentRigged3DModel.Animatable == false)
            {
                GUILayout.Label(NotAnimatableNote, EditorStyles.helpBox);
            }

            GUILayout.Space(10);

            GUI.enabled = !string.IsNullOrEmpty(currentRigged3DModel.ModelUrl);
            if (GUILayout.Button("Download Rigged Model", GUILayout.Height(30)))
            {
                SaveGlbFromUrl(currentRigged3DModel.ModelUrl, "Rigged3DModel");
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Use for Animation", GUILayout.Height(30)))
            {
                model3DAnimateModelInput = currentRigged3DModel.ModelUrl;
                currentModelTab = ModelTabState.Animate;
                statusMessage = "Rigged model loaded into Animate tab. Enter a motion prompt and click Animate 3D Model.";
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Use for Directional Sprites", GUILayout.Height(30)))
            {
                UseForDirectionalSprites(currentRigged3DModel.ModelUrl, null);
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Export (FBX, OBJ, ...)", GUILayout.Height(30)))
            {
                UseForExport(currentRigged3DModel.ModelUrl, null);
            }
            GUI.enabled = true;

            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
    }

    private void DrawAnimate3DModelUI()
    {
        model3DAnimateScrollPosition = GUILayout.BeginScrollView(model3DAnimateScrollPosition);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Animate 3D Model", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        DrawBetaBadge();
        GUILayout.EndHorizontal();
        GUILayout.Space(5);
        EditorGUILayout.HelpBox(
            "BETA: 3D animation is an early preview. Motion quality can be hit-or-miss (multiple candidates are returned so you can pick the best). Not a final production feature yet.",
            MessageType.Warning);
        GUILayout.Space(5);
        GUILayout.Label(
            "Animate an already-rigged GLB: retarget an Animation Clip or one of My Animations onto it, or make idle motions from a text description. Returned clips are animation-only (skeleton + clip, no mesh): download them, or use Export 3D to get the model with its clips in one FBX.",
            EditorStyles.helpBox);

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Rigged Model URL or Base64 GLB:");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = LoadGlbFromProjectAsDataUri();
            if (!string.IsNullOrEmpty(loaded))
            {
                model3DAnimateModelInput = loaded;
                statusMessage = "GLB loaded from project for animation";
            }
        }
        GUILayout.EndHorizontal();

        model3DAnimateModelInput = EditorGUILayout.TextField(model3DAnimateModelInput);

        if (currentRigged3DModel != null && !string.IsNullOrEmpty(currentRigged3DModel.ModelUrl))
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label("Rigged model ready to use", EditorStyles.helpBox);
            if (GUILayout.Button("Use Rigged Model", GUILayout.Height(28)))
            {
                model3DAnimateModelInput = currentRigged3DModel.ModelUrl;
                statusMessage = "Using rigged model URL for animation";
            }
            GUILayout.EndVertical();
        }
        else if (current3DModel != null && !string.IsNullOrEmpty(current3DModel.ModelUrl))
        {
            GUILayout.Label("Tip: Rig your created model first for best results, then animate.", EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        int animateSourceIndex = Array.IndexOf(animationSourceOptions, model3DAnimateSource);
        if (animateSourceIndex < 0) animateSourceIndex = 0;
        animateSourceIndex = EditorGUILayout.Popup("Animation:", animateSourceIndex, animationSourceLabels);
        model3DAnimateSource = animationSourceOptions[animateSourceIndex];

        GUILayout.Space(5);

        bool animateReady;
        if (model3DAnimateSource == "prompt")
        {
            EditorGUILayout.HelpBox(
                "Experimental, and only good for idle motions (breathing, swaying, bobbing) on a model that is not a humanoid: a creature, a prop, a plant. Walks, attacks and other actions do not come out right. For a humanoid character, use an Animation Clip or My Animation instead. Check each candidate's preview before using it. 0.5 credits.",
                MessageType.Info);
            GUILayout.Label("Idle Motion (e.g. \"breathing gently\", \"swaying in the wind\"):");
            model3DAnimatePrompt = EditorGUILayout.TextField(model3DAnimatePrompt);

            GUILayout.Space(5);

            int modeIndex = Array.IndexOf(model3DAnimateModeOptions, model3DAnimateMode);
            if (modeIndex < 0) modeIndex = 0;
            modeIndex = EditorGUILayout.Popup("Mode:", modeIndex, model3DAnimateModeLabels);
            model3DAnimateMode = model3DAnimateModeOptions[modeIndex];

            GUILayout.Space(5);

            GUILayout.Label($"Variants: {model3DAnimateNumVariants}");
            model3DAnimateNumVariants = (int)EditorGUILayout.Slider(model3DAnimateNumVariants, 1, 8);

            GUILayout.Space(5);

            model3DAnimateLoop = EditorGUILayout.Toggle("Loop Animation", model3DAnimateLoop);
            model3DAnimateAugmentPrompt = EditorGUILayout.Toggle("Augment Prompt", model3DAnimateAugmentPrompt);

            if (model3DAnimateLoop)
            {
                GUILayout.Label("Loop mirrors the clip back to the rest pose. Best for one-way motions; cyclic gaits like walking may look odd.", EditorStyles.helpBox);
            }
            animateReady = !string.IsNullOrEmpty(model3DAnimatePrompt);
        }
        else
        {
            if (model3DAnimateSource == "preset")
            {
                DrawAnimationClipPicker(ref model3DAnimatePresetCategory, ref model3DAnimatePresetId);
                animateReady = !string.IsNullOrEmpty(model3DAnimatePresetId);
            }
            else
            {
                DrawMyAnimationPicker(ref model3DAnimateMyAnimationId, id => model3DAnimateMyAnimationId = id);
                animateReady = MyAnimationExists(model3DAnimateMyAnimationId);
            }
            model3DAnimateMirror = DrawMirrorToggle(model3DAnimateMirror);
            GUILayout.Label("The animation is retargeted onto the rigged model: one animation GLB comes back, 0.5 credits. An animation that loops is trimmed to its loop and plays on the spot.", EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(model3DAnimateModelInput) && animateReady;
        if (GUILayout.Button("Animate 3D Model", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Animating 3D model... This can take several minutes.";
            EditorCoroutineUtility.StartCoroutineOwnerless(Animate3DModel());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (current3DAnimations != null && current3DAnimations.Count > 0)
        {
            GUILayout.Label($"Animation Candidates ({current3DAnimations.Count}):", EditorStyles.boldLabel);
            GUILayout.Label(
                "Each candidate is an animation-only GLB. Download the ones you like and use them with your rigged mesh, or export the model with them as one FBX.",
                EditorStyles.helpBox);

            GUILayout.Space(5);

            if (GUILayout.Button("Download All Animation GLBs", GUILayout.Height(28)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAll3DAnimations());
            }

            GUI.enabled = !string.IsNullOrEmpty(current3DAnimationsModel);
            if (GUILayout.Button("Export Model with These Animations (FBX)", GUILayout.Height(28)))
            {
                var clips = new List<ExportAnimation>();
                for (int i = 0; i < current3DAnimations.Count && clips.Count < ExportMaxAnimations; i++)
                {
                    AnimationClip3D clip = current3DAnimations[i];
                    if (string.IsNullOrEmpty(clip.GlbUrl)) continue;
                    clips.Add(new ExportAnimation { Url = clip.GlbUrl, Name = ExportClipName(clip, i) });
                }
                UseForExport(current3DAnimationsModel, clips);
                exportFormat = "fbx";
            }
            GUI.enabled = true;

            GUILayout.Space(5);

            for (int i = 0; i < current3DAnimations.Count; i++)
            {
                AnimationClip3D clip = current3DAnimations[i];
                GUILayout.BeginVertical("box");

                string title = !string.IsNullOrEmpty(clip.ClipName) ? clip.ClipName : $"Variant {i + 1}";
                GUILayout.Label(title, EditorStyles.boldLabel);

                if (!string.IsNullOrEmpty(clip.Prompt))
                {
                    GUILayout.Label($"Prompt: {clip.Prompt}");
                }

                if (!string.IsNullOrEmpty(clip.Mode))
                {
                    GUILayout.Label($"Mode: {clip.Mode}");
                }

                if (clip.Mirror)
                {
                    GUILayout.Label("Mirrored (left and right swapped)");
                }

                if (clip.Seed != 0 || clip.Motion != 0f || clip.FitRmse != 0f)
                {
                    GUILayout.Label($"Seed: {clip.Seed}  |  Motion: {clip.Motion:F3}  |  Fit RMSE: {clip.FitRmse:F3}");
                }

                GUILayout.BeginHorizontal();

                GUI.enabled = !string.IsNullOrEmpty(clip.PreviewUrl);
                if (GUILayout.Button("Open Preview", GUILayout.Height(26)))
                {
                    Application.OpenURL(clip.PreviewUrl);
                }

                GUI.enabled = !string.IsNullOrEmpty(clip.GlbUrl);
                if (GUILayout.Button("Download Animation GLB", GUILayout.Height(26)))
                {
                    string safeName = SanitizeFileName(title);
                    SaveGlbFromUrl(clip.GlbUrl, $"Anim3D_{safeName}");
                }

                if (GUILayout.Button("Use for Directional Sprites", GUILayout.Height(26)))
                {
                    // The clip is made for the model it was animated from: hand over both.
                    UseForDirectionalSprites(string.IsNullOrEmpty(current3DAnimationsModel) ? model3DAnimateModelInput : current3DAnimationsModel, clip.GlbUrl);
                }
                GUI.enabled = true;

                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                GUILayout.Space(4);
            }
        }

        GUILayout.EndScrollView();
    }

    // ============================
    // ======== EXPORT 3D =========
    // ============================
    // POST /assets/3d-model/export, free: a GLB as FBX (with its rig, and animation clips
    // written into it), OBJ, STL, PLY or OFF, or a rigged GLB with its clips in one file.

    private void UseForExport(string modelUrl, List<ExportAnimation> animations)
    {
        exportModelInput = modelUrl ?? "";
        exportAnimations = animations ?? new List<ExportAnimation>();
        if (exportAnimations.Count > 0 && exportFormat != "fbx" && exportFormat != "glb") exportFormat = "fbx";
        currentExport = null;
        currentTab = TabState.Models;
        currentModelTab = ModelTabState.Export;
        statusMessage = exportAnimations.Count > 0
            ? $"Model and {exportAnimations.Count} animation(s) loaded into Export 3D."
            : "Model loaded into Export 3D.";
    }

    private static string ExportClipName(AnimationClip3D clip, int index)
    {
        string name = !string.IsNullOrEmpty(clip.ClipName) ? clip.ClipName : $"animation_{index + 1}";
        if (clip.Mirror && !name.EndsWith("-mirror")) name += "-mirror";
        return name.Length > 80 ? name.Substring(0, 80) : name;
    }

    private string FreeAnimationName()
    {
        for (int n = exportAnimations.Count + 1; ; n++)
        {
            string name = $"animation_{n}";
            if (!exportAnimations.Exists(a => a.Name == name)) return name;
        }
    }

    private bool ExportTakesAnimations() { return exportFormat == "fbx" || exportFormat == "glb"; }

    private void DrawExport3DModelUI()
    {
        exportScrollPosition = GUILayout.BeginScrollView(exportScrollPosition);

        GUILayout.Label("Export 3D Model", EditorStyles.boldLabel);
        GUILayout.Space(5);
        GUILayout.Label("Turn a GLB into an FBX, OBJ or other format, or write a rigged model's animation clips into one file. Free.", EditorStyles.helpBox);

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Model URL or Base64 GLB:");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = LoadGlbFromProjectAsDataUri();
            if (!string.IsNullOrEmpty(loaded))
            {
                exportModelInput = loaded;
                exportAnimations.Clear();
                statusMessage = "GLB loaded from project for export";
            }
        }
        GUILayout.EndHorizontal();
        string editedModel = EditorGUILayout.TextField(exportModelInput);
        if (editedModel != exportModelInput)
        {
            exportModelInput = editedModel;
            exportAnimations.Clear(); // clips are made for one model
        }

        if (currentRigged3DModel != null && !string.IsNullOrEmpty(currentRigged3DModel.ModelUrl) && currentRigged3DModel.ModelUrl != exportModelInput)
        {
            if (GUILayout.Button("Use Rigged Model", GUILayout.Height(24))) UseForExport(currentRigged3DModel.ModelUrl, null);
        }
        else if (current3DModel != null && !string.IsNullOrEmpty(current3DModel.ModelUrl) && current3DModel.ModelUrl != exportModelInput)
        {
            if (GUILayout.Button("Use Created Model", GUILayout.Height(24))) UseForExport(current3DModel.ModelUrl, null);
        }

        GUILayout.Space(10);

        int formatIndex = Array.IndexOf(exportFormatOptions, exportFormat);
        if (formatIndex < 0) formatIndex = 0;
        formatIndex = EditorGUILayout.Popup("Format:", formatIndex, exportFormatLabels);
        exportFormat = exportFormatOptions[formatIndex];
        GUILayout.Label(exportFormatHints[formatIndex], EditorStyles.helpBox);

        if (ExportTakesAnimations())
        {
            GUILayout.Space(5);
            GUILayout.Label($"Animations ({exportAnimations.Count}/{ExportMaxAnimations}):", EditorStyles.boldLabel);
            GUILayout.Label("Clips made for this model by Animate 3D (any source). A clip made for another model, or for this one before it was rigged again, is refused.", EditorStyles.miniLabel);
            int remove = -1;
            for (int i = 0; i < exportAnimations.Count; i++)
            {
                GUILayout.BeginHorizontal();
                exportAnimations[i].Name = EditorGUILayout.TextField(exportAnimations[i].Name ?? "");
                if (exportAnimations[i].Name.Length > 80) exportAnimations[i].Name = exportAnimations[i].Name.Substring(0, 80);
                if (GUILayout.Button("Remove", GUILayout.Width(70))) remove = i;
                GUILayout.EndHorizontal();
            }
            if (remove >= 0) exportAnimations.RemoveAt(remove);

            GUILayout.Label("Animation GLB URL (the glb_url of an Animate 3D result):", EditorStyles.miniLabel);
            GUILayout.BeginHorizontal();
            exportAnimationUrlInput = EditorGUILayout.TextField(exportAnimationUrlInput);
            GUI.enabled = !string.IsNullOrWhiteSpace(exportAnimationUrlInput) && exportAnimations.Count < ExportMaxAnimations;
            if (GUILayout.Button("Add Animation", GUILayout.Width(120)))
            {
                exportAnimations.Add(new ExportAnimation { Url = exportAnimationUrlInput.Trim(), Name = FreeAnimationName() });
                exportAnimationUrlInput = "";
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (current3DAnimations != null && current3DAnimations.Count > 0 && current3DAnimationsModel == exportModelInput)
            {
                if (GUILayout.Button($"Add the Animate 3D Candidates ({current3DAnimations.Count})", GUILayout.Height(24)))
                {
                    for (int i = 0; i < current3DAnimations.Count && exportAnimations.Count < ExportMaxAnimations; i++)
                    {
                        string url = current3DAnimations[i].GlbUrl;
                        if (string.IsNullOrEmpty(url) || exportAnimations.Exists(a => a.Url == url)) continue;
                        exportAnimations.Add(new ExportAnimation { Url = url, Name = ExportClipName(current3DAnimations[i], i) });
                    }
                }
            }
        }

        GUILayout.Space(10);

        bool needsAnimations = exportFormat == "glb" && exportAnimations.Count == 0;
        if (needsAnimations) GUILayout.Label("GLB export adds animations: add at least one.", EditorStyles.helpBox);
        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(exportModelInput) && !needsAnimations;
        if (GUILayout.Button("Export 3D Model (free)", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Exporting 3D model...";
            EditorCoroutineUtility.StartCoroutineOwnerless(Export3DModel());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentExport != null && !string.IsNullOrEmpty(currentExport.FileUrl))
        {
            GUILayout.Label("Exported File:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            string type = ExportFileExtension(currentExport);
            GUILayout.Label($"{(currentExport.Format ?? exportFormat).ToUpperInvariant()} ({type})" + (currentExport.Animations > 0 ? $", {currentExport.Animations} animation(s)" : ""));
            if (type == "zip")
            {
                GUILayout.Label("A zip of the model and its texture images: unzip it into your Assets folder and Unity imports it.", EditorStyles.helpBox);
            }
            if (GUILayout.Button("Save Exported File", GUILayout.Height(28)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveFile(currentExport.FileUrl, "Save Exported 3D Model", $"Model_{DateTime.Now:yyyyMMdd_HHmmss}", type, "Exported 3D model"));
            }
            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
    }

    private static string ExportFileExtension(Export3DResult result)
    {
        string type = !string.IsNullOrEmpty(result.FileType) ? result.FileType : result.Format;
        if (string.IsNullOrEmpty(type)) type = ExtensionFromUrl(result.FileUrl, "bin");
        return type.ToLowerInvariant();
    }

    private IEnumerator Export3DModel()
    {
        var payload = new Dictionary<string, object>
        {
            ["model"] = exportModelInput,
            ["format"] = exportFormat
        };
        if (ExportTakesAnimations() && exportAnimations.Count > 0)
        {
            // The API refuses two clips with the same name: every clip gets one of its own.
            var clips = new List<Dictionary<string, object>>();
            var used = new HashSet<string>();
            for (int i = 0; i < exportAnimations.Count; i++)
            {
                var a = exportAnimations[i];
                string name = string.IsNullOrWhiteSpace(a.Name) ? $"animation_{i + 1}" : a.Name.Trim();
                string unique = name;
                for (int n = 2; !used.Add(unique); n++)
                {
                    string suffix = "_" + n;
                    unique = (name.Length + suffix.Length > 80 ? name.Substring(0, 80 - suffix.Length) : name) + suffix;
                }
                clips.Add(new Dictionary<string, object> { ["animation_url"] = a.Url, ["name"] = unique });
            }
            payload["animations"] = clips;
        }

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/3d-model/export", payload, "Exporting 3D model", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("exporting 3D model", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Export 3D Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var result = JsonConvert.DeserializeObject<Export3DResult>(job.Body);
            if (result != null && !string.IsNullOrEmpty(result.FileUrl))
            {
                currentExport = result;
                statusMessage = "Exported! Save the file to your project.";
            }
            else
            {
                statusMessage = "The export response contained no file.";
                EditorUtility.DisplayDialog("Export 3D Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the export: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Export 3D Error", statusMessage, "OK");
        }
        isProcessing = false;
    }
    // ============================
    // === DIRECTIONAL SPRITES ====
    // ============================
    // Render a 3D model, as it is or animated, into one spritesheet (or one still) per
    // direction in a style. Styles and their settings come from the API, so new styles
    // appear here without a plugin update.

    private void UseForDirectionalSprites(string modelUrl, string animationUrl)
    {
        directionalModelInput = modelUrl ?? "";
        if (!string.IsNullOrEmpty(animationUrl))
        {
            directionalAnimationSource = "animation";
            directionalAnimationUrl = animationUrl;
        }
        currentTab = TabState.Models;
        currentModelTab = ModelTabState.Directional;
        statusMessage = string.IsNullOrEmpty(animationUrl)
            ? "Model loaded into Directional Sprites. Pick an animation, style and directions, then Preview."
            : "Model and animation loaded into Directional Sprites. Pick a style and directions, then Preview.";
    }

    private DirectionalStyle SelectedDirectionalStyle()
    {
        if (directionalStyles == null || directionalStyles.Styles == null) return null;
        foreach (var style in directionalStyles.Styles)
        {
            if (style.Id == directionalStyleId) return style;
        }
        return null;
    }

    private void DrawDirectionalSpritesUI()
    {
        // Discovery is free: load the styles the first time the tab is shown.
        if (directionalStyles == null && !directionalStylesLoading && directionalStylesError == null)
        {
            EditorCoroutineUtility.StartCoroutineOwnerless(LoadDirectionalStyles());
        }

        directionalScrollPosition = GUILayout.BeginScrollView(directionalScrollPosition);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Directional Sprites", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        DrawBetaBadge();
        GUILayout.EndHorizontal();
        GUILayout.Space(5);
        GUILayout.Label(
            "Render a 3D model into one spritesheet per direction, in a 2D style. Every direction is rendered together on the same frame size, scale and floor, so the sheets line up. Preview is free; spritesheets cost 1 credit per direction, stills 0.5.",
            EditorStyles.helpBox);

        GUILayout.Space(10);

        // ---- model
        GUILayout.BeginHorizontal();
        GUILayout.Label("Model URL or Base64 GLB:");
        if (GUILayout.Button("Select GLB from Project", GUILayout.Width(170)))
        {
            string loaded = LoadGlbFromProjectAsDataUri();
            if (!string.IsNullOrEmpty(loaded))
            {
                directionalModelInput = loaded;
                statusMessage = "GLB loaded from project for Directional Sprites";
            }
        }
        GUILayout.EndHorizontal();
        directionalModelInput = EditorGUILayout.TextField(directionalModelInput);

        if (currentRigged3DModel != null && !string.IsNullOrEmpty(currentRigged3DModel.ModelUrl) && directionalModelInput != currentRigged3DModel.ModelUrl)
        {
            if (GUILayout.Button("Use Rigged Model", GUILayout.Height(24)))
            {
                directionalModelInput = currentRigged3DModel.ModelUrl;
            }
        }
        GUILayout.Label("To animate it, the model must be rigged (Rig tab, or Create 3D with Also Rig). Without an animation each direction is a single frame.", EditorStyles.helpBox);

        GUILayout.Space(10);

        // ---- accessories
        DrawDirectionalAccessories();

        // ---- animation
        int sourceIndex = Array.IndexOf(directionalAnimationSourceOptions, directionalAnimationSource);
        if (sourceIndex < 0) sourceIndex = 0;
        sourceIndex = EditorGUILayout.Popup("Animation:", sourceIndex, directionalAnimationSourceLabels);
        directionalAnimationSource = directionalAnimationSourceOptions[sourceIndex];

        if (directionalAnimationSource == "animation")
        {
            GUILayout.Label("Animation GLB URL or Base64 (made for this model's skeleton):");
            GUILayout.BeginHorizontal();
            directionalAnimationUrl = EditorGUILayout.TextField(directionalAnimationUrl);
            if (GUILayout.Button("Select Animation GLB", GUILayout.Width(150)))
            {
                string loaded = LoadGlbFromProjectAsDataUri();
                if (!string.IsNullOrEmpty(loaded)) directionalAnimationUrl = loaded;
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Tip: in Animate 3D, 'Use for Directional Sprites' on a candidate fills in the model and its animation.", EditorStyles.helpBox);
        }
        else if (directionalAnimationSource == "preset")
        {
            DrawAnimationClipPicker(ref directionalPresetCategory, ref directionalPresetId);
            directionalMirror = DrawMirrorToggle(directionalMirror);
        }
        else if (directionalAnimationSource == "my_animation")
        {
            DrawMyAnimationPicker(ref directionalMyAnimationId, id => directionalMyAnimationId = id);
            directionalMirror = DrawMirrorToggle(directionalMirror);
        }
        else if (directionalAnimationSource == "model_animation")
        {
            directionalModelAnimation = EditorGUILayout.TextField("Animation Name:", directionalModelAnimation);
            GUILayout.Label("The name of an animation the GLB itself carries (e.g. a clip exported from Blender).", EditorStyles.helpBox);
        }

        if (directionalAnimationSource != "none")
        {
            directionalKeepHorizontalTravel = EditorGUILayout.Toggle("Keep Ground Travel", directionalKeepHorizontalTravel);
            directionalKeepVerticalTravel = EditorGUILayout.Toggle("Keep Vertical Motion", directionalKeepVerticalTravel);
            GUILayout.Label("Ground travel off keeps the character in place (best for game sprites); vertical motion keeps jumps and bobbing.", EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        // ---- camera
        int perspectiveIndex = Array.IndexOf(directionalPerspectiveOptions, directionalPerspective);
        if (perspectiveIndex < 0) perspectiveIndex = 2;
        perspectiveIndex = EditorGUILayout.Popup("Perspective:", perspectiveIndex, directionalPerspectiveLabels);
        directionalPerspective = directionalPerspectiveOptions[perspectiveIndex];

        GUILayout.Label("Directions (where the camera stands around a character facing S):");
        GUILayout.BeginHorizontal();
        foreach (string direction in directionalDirectionOptions)
        {
            bool on = directionalDirections.Contains(direction);
            bool now = GUILayout.Toggle(on, direction, EditorStyles.miniButton, GUILayout.Width(36));
            if (now != on) SetDirection(direction, now);
        }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("All 8", GUILayout.Width(60))) directionalDirections = new List<string>(directionalDirectionOptions);
        if (GUILayout.Button("Just SW", GUILayout.Width(60))) directionalDirections = new List<string> { "SW" };
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        // ---- style
        DrawDirectionalStylePicker();

        GUILayout.Space(10);

        // ---- actions
        bool ready = !isProcessing && !string.IsNullOrEmpty(directionalModelInput) && directionalDirections.Count > 0 && DirectionalAnimationReady();

        GUI.enabled = ready;
        if (GUILayout.Button("Preview (free)", GUILayout.Height(28)))
        {
            isProcessing = true;
            statusMessage = "Rendering a preview...";
            EditorCoroutineUtility.StartCoroutineOwnerless(PreviewDirectionalSprites());
        }
        GUI.enabled = true;

        GUILayout.Space(5);

        GUILayout.Label("Spritesheets", EditorStyles.boldLabel);
        directionalFrameSize = EditorGUILayout.IntSlider("Frame Size (px):", directionalFrameSize, 32, 640);
        if (directionalAnimationSource != "none")
        {
            directionalNumFrames = EditorGUILayout.IntSlider("Frames per Sheet:", directionalNumFrames, 4, 100);
            int loopIndex = Array.IndexOf(triStateOptions, directionalLoop);
            if (loopIndex < 0) loopIndex = 0;
            loopIndex = EditorGUILayout.Popup("Seamless Loop:", loopIndex, new[] { "Animation default", "Loop", "Don't loop" });
            directionalLoop = triStateOptions[loopIndex];
        }
        directionalGif = EditorGUILayout.Toggle("Also Return GIFs", directionalGif);
        directionalSaveNormals = EditorGUILayout.Toggle("Normal Maps", directionalSaveNormals);
        if (directionalSaveNormals)
        {
            GUILayout.Label(NormalMapHint("The model's own surface normals, 0.5 credits per spritesheet, free with stills."), EditorStyles.helpBox);
        }

        GUI.enabled = ready;
        int count = directionalDirections.Count;
        float sheetCost = count * (directionalSaveNormals ? 1.5f : 1f);
        string sheetCredits = sheetCost.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + (sheetCost == 1f ? " credit" : " credits");
        if (GUILayout.Button($"Render Spritesheets ({sheetCredits})", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Rendering spritesheets...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateDirectionalSprites());
        }
        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(directionalModelInput) && directionalDirections.Count > 0;
        if (GUILayout.Button($"Render Stills ({(count * 0.5f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} credit{(count == 2 ? "" : "s")})", GUILayout.Height(26)))
        {
            isProcessing = true;
            statusMessage = "Rendering stills...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateDirectionalStills());
        }
        GUI.enabled = true;
        GUILayout.Label("Stills render the model as it is (no animation): one large image per direction, ready for Animate Sprite.", EditorStyles.helpBox);

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        DrawDirectionalPreviews();
        DrawDirectionalSheets();
        DrawDirectionalStills();

        GUILayout.EndScrollView();
    }

    // Directions are kept in compass order whatever order they were clicked in.
    private void SetDirection(string direction, bool on)
    {
        var next = new List<string>();
        foreach (string d in directionalDirectionOptions)
        {
            bool include = d == direction ? on : directionalDirections.Contains(d);
            if (include) next.Add(d);
        }
        directionalDirections = next;
    }

    private bool DirectionalAnimationReady()
    {
        switch (directionalAnimationSource)
        {
            case "animation": return !string.IsNullOrEmpty(directionalAnimationUrl);
            case "preset": return !string.IsNullOrEmpty(directionalPresetId);
            case "my_animation": return MyAnimationExists(directionalMyAnimationId);
            case "model_animation": return !string.IsNullOrEmpty(directionalModelAnimation);
            default: return true;
        }
    }

    // ============================
    // == ANIMATION CLIPS & MINE ==
    // ============================
    // Shared by Directional Sprites, Animate 3D and Animate Sprite: Ludo's Animation Clips,
    // the account's My Animations, Generate Animation, and the Mirror toggle.

    private void DrawAnimationClipPicker(ref string category, ref string clipId)
    {
        if (animationPresets == null)
        {
            if (!animationPresetsLoading)
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(LoadAnimationPresets());
            }
            GUILayout.Label("Loading Animation Clips...");
            return;
        }
        if (animationPresets.Count == 0)
        {
            GUILayout.Label("No Animation Clips available.", EditorStyles.helpBox);
            return;
        }

        var categories = new List<string>();
        foreach (var preset in animationPresets)
        {
            string c = string.IsNullOrEmpty(preset.Category) ? "Other" : preset.Category;
            if (!categories.Contains(c)) categories.Add(c);
        }
        int categoryIndex = categories.IndexOf(category);
        if (categoryIndex < 0) categoryIndex = 0;
        categoryIndex = EditorGUILayout.Popup("Category:", categoryIndex, categories.ToArray());
        string picked = categories[categoryIndex];
        category = picked;

        var inCategory = animationPresets.FindAll(p => (string.IsNullOrEmpty(p.Category) ? "Other" : p.Category) == picked);
        var names = inCategory.ConvertAll(p => string.IsNullOrEmpty(p.Name) ? p.Id : p.Name).ToArray();
        string current = clipId;
        int clipIndex = inCategory.FindIndex(p => p.Id == current);
        if (clipIndex < 0) clipIndex = 0;
        clipIndex = EditorGUILayout.Popup("Animation Clip:", clipIndex, names);
        AnimationPreset chosen = inCategory[clipIndex];
        clipId = chosen.Id;

        if (!string.IsNullOrEmpty(chosen.Description))
        {
            GUILayout.Label(chosen.Description, EditorStyles.helpBox);
        }
        if (!string.IsNullOrEmpty(chosen.PreviewUrl) && GUILayout.Button("Watch Clip Preview", GUILayout.Width(170)))
        {
            Application.OpenURL(chosen.PreviewUrl);
        }

        GUILayout.Label("Any rig type can take an Animation Clip, though retargeting does not succeed on every model: when it does not, the call returns an error.", EditorStyles.helpBox);
    }

    private bool MyAnimationExists(string id)
    {
        return !string.IsNullOrEmpty(id) && myAnimations != null && myAnimations.Exists(a => a.Id == id);
    }

    private static string MyAnimationLabel(PublicAnimation a)
    {
        string name = !string.IsNullOrEmpty(a.Name) ? a.Name : (!string.IsNullOrEmpty(a.Prompt) ? a.Prompt : a.Id);
        string length = a.Duration > 0 ? $" ({a.Duration.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}s{(a.Loop ? ", loops" : "")})" : "";
        return name + length;
    }

    // Picks one of My Animations into `animationId`, with Generate Animation underneath;
    // `pick` receives the id of an animation generated here once it is ready.
    private void DrawMyAnimationPicker(ref string animationId, Action<string> pick)
    {
        if (myAnimations == null)
        {
            if (myAnimationsError != null)
            {
                EditorGUILayout.HelpBox(myAnimationsError, MessageType.Warning);
                if (GUILayout.Button("Retry Loading My Animations", GUILayout.Width(200)))
                {
                    myAnimationsError = null;
                }
            }
            else
            {
                if (!myAnimationsLoading)
                {
                    EditorCoroutineUtility.StartCoroutineOwnerless(LoadMyAnimations());
                }
                GUILayout.Label("Loading My Animations...");
            }
        }
        else if (myAnimations.Count == 0)
        {
            GUILayout.Label("No animations yet. Animations you generate are kept in My Animations, ready to use on any character.", EditorStyles.helpBox);
        }
        else
        {
            string current = animationId;
            int index = myAnimations.FindIndex(a => a.Id == current);
            if (index < 0) index = 0;
            index = EditorGUILayout.Popup("My Animation:", index, myAnimations.ConvertAll(MyAnimationLabel).ToArray());
            PublicAnimation chosen = myAnimations[index];
            animationId = chosen.Id;

            if (!string.IsNullOrEmpty(chosen.Prompt))
            {
                GUILayout.Label($"Made from: {chosen.Prompt}", EditorStyles.helpBox);
            }
            GUILayout.BeginHorizontal();
            if (!string.IsNullOrEmpty(chosen.PreviewUrl) && GUILayout.Button("Watch Animation Preview", GUILayout.Width(180)))
            {
                Application.OpenURL(chosen.PreviewUrl);
            }
            GUI.enabled = !myAnimationsLoading;
            if (GUILayout.Button("Refresh My Animations", GUILayout.Width(170)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(LoadMyAnimations());
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(5);
        DrawGenerateAnimation(pick);
    }

    private void DrawGenerateAnimation(Action<string> pick)
    {
        GUILayout.BeginVertical("box");
        GUILayout.Label("Generate Animation", EditorStyles.boldLabel);
        GUILayout.Label("Describe a move and get an animation any humanoid character can play. It is saved to My Animations, to use again on any character and from any view.", EditorStyles.helpBox);
        GUILayout.Label("Description (e.g. \"overhead sword slash\", \"zombie walk\"):");
        newAnimationPrompt = EditorGUILayout.TextField(newAnimationPrompt);
        if (newAnimationPrompt.Length > AnimationPromptMax) newAnimationPrompt = newAnimationPrompt.Substring(0, AnimationPromptMax);
        newAnimationVariants = EditorGUILayout.IntSlider("Variations:", newAnimationVariants, 1, 4);

        float cost = 0.5f * newAnimationVariants;
        string credits = cost.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + (cost == 1f ? " credit" : " credits");
        string label = newAnimationVariants > 1 ? $"Generate Animations ({credits})" : $"Generate Animation ({credits})";
        GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(newAnimationPrompt);
        if (GUILayout.Button(label, GUILayout.Height(26)))
        {
            isProcessing = true;
            statusMessage = "Generating animation...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateAnimation(pick));
        }
        GUI.enabled = true;
        GUILayout.EndVertical();
    }

    private bool DrawMirrorToggle(bool on)
    {
        on = EditorGUILayout.Toggle("Mirror", on);
        GUILayout.Label("Plays the move on the other side, left and right swapped. Use it when the animation's weapon hand is not your character's.", EditorStyles.helpBox);
        return on;
    }

    private IEnumerator LoadMyAnimations()
    {
        myAnimationsLoading = true;
        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Get, apiUrl + "/assets/animations?limit=200", null, 60, result);
        myAnimationsLoading = false;

        if (!result.Success)
        {
            myAnimationsError = FormatEditorHttpError("loading My Animations", result);
            Debug.LogWarning($"[LudoAIPlugin] {myAnimationsError}");
            myAnimations = null;
            Repaint();
            yield break;
        }
        try
        {
            var response = JsonConvert.DeserializeObject<AnimationsResult>(result.Body);
            myAnimations = response != null && response.Animations != null ? response.Animations : new List<PublicAnimation>();
            myAnimationsError = null;
        }
        catch (Exception e)
        {
            myAnimationsError = $"Could not read My Animations: {e.Message}";
            myAnimations = null;
        }
        Repaint();
    }

    private IEnumerator CreateAnimation(Action<string> pick)
    {
        string prompt = newAnimationPrompt.Trim();
        if (!ValidateRequired(prompt, "Animation description"))
        {
            isProcessing = false;
            yield break;
        }

        var payload = new Dictionary<string, object>
        {
            ["prompt"] = prompt,
            ["num_variants"] = newAnimationVariants
        };

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/animation", payload, "Generating animation", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("generating animation", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Generate Animation Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var response = JsonConvert.DeserializeObject<AnimationsResult>(job.Body);
            var made = response != null && response.Animations != null ? response.Animations.FindAll(a => !string.IsNullOrEmpty(a.Id)) : new List<PublicAnimation>();
            if (made.Count > 0)
            {
                bool loaded = myAnimations != null;
                if (!loaded) myAnimations = new List<PublicAnimation>();
                myAnimations.RemoveAll(a => made.Exists(m => m.Id == a.Id));
                myAnimations.InsertRange(0, made); // newest first, like the list
                if (!loaded)
                {
                    // The list had not loaded (or failed): read it whole, the new ones included.
                    myAnimationsError = null;
                    EditorCoroutineUtility.StartCoroutineOwnerless(LoadMyAnimations());
                }
                if (pick != null) pick(made[0].Id);
                statusMessage = made.Count == 1
                    ? $"Animation \"{MyAnimationLabel(made[0])}\" generated and saved to My Animations."
                    : $"Generated {made.Count} animations and saved them to My Animations. The first one is picked.";
            }
            else
            {
                statusMessage = "The animation came back empty.";
                EditorUtility.DisplayDialog("Generate Animation Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the animation: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Generate Animation Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private void DrawDirectionalStylePicker()
    {
        if (directionalStyles == null)
        {
            if (directionalStylesError != null)
            {
                EditorGUILayout.HelpBox(directionalStylesError, MessageType.Warning);
                if (GUILayout.Button("Retry Loading Styles", GUILayout.Width(170)))
                {
                    directionalStylesError = null;
                }
            }
            else
            {
                GUILayout.Label("Loading styles...");
            }
            return;
        }

        var styles = directionalStyles.Styles ?? new List<DirectionalStyle>();
        if (styles.Count == 0)
        {
            GUILayout.Label("No styles available.", EditorStyles.helpBox);
            return;
        }

        int styleIndex = styles.FindIndex(st => st.Id == directionalStyleId);
        if (styleIndex < 0) styleIndex = 0;
        int newIndex = EditorGUILayout.Popup("Style:", styleIndex, styles.ConvertAll(st => string.IsNullOrEmpty(st.Label) ? st.Id : st.Label).ToArray());
        if (styles[newIndex].Id != directionalStyleId)
        {
            // Settings belong to a style: start the new one from its defaults.
            directionalStyleParams.Clear();
        }
        directionalStyleId = styles[newIndex].Id;
        DirectionalStyle style = styles[newIndex];

        GUILayout.BeginHorizontal();
        Texture2D thumb = RemoteTexture(style.ThumbnailUrl);
        if (thumb != null)
        {
            GUILayout.Label(thumb, GUILayout.Width(96), GUILayout.Height(96));
        }
        if (!string.IsNullOrEmpty(style.Description))
        {
            GUILayout.Label(style.Description, EditorStyles.helpBox);
        }
        GUILayout.EndHorizontal();

        DrawStyleSettings(style.Settings);
        if (style.AdvancedSettings != null && style.AdvancedSettings.Count > 0)
        {
            directionalShowAdvanced = EditorGUILayout.Toggle("Advanced Style Settings", directionalShowAdvanced);
            if (directionalShowAdvanced)
            {
                DrawStyleSettings(style.AdvancedSettings);
            }
        }
        if (directionalStyleParams.Count > 0 && GUILayout.Button("Reset Style Settings", GUILayout.Width(170)))
        {
            directionalStyleParams.Clear();
        }
    }

    // One control per setting: a dropdown of its options, a toggle for a bool, and for a
    // color its named options plus any custom colour (#rrggbb). Only changes are sent.
    private void DrawStyleSettings(List<DirectionalStyleSetting> settings)
    {
        if (settings == null) return;
        foreach (var setting in settings)
        {
            if (setting == null || string.IsNullOrEmpty(setting.Name)) continue;
            string label = (string.IsNullOrEmpty(setting.Label) ? setting.Name : setting.Label) + ":";
            JToken current;
            if (!directionalStyleParams.TryGetValue(setting.Name, out current)) current = setting.Default;

            if (setting.Kind == "bool")
            {
                bool value = current != null && current.Type == JTokenType.Boolean && current.Value<bool>();
                bool next = EditorGUILayout.Toggle(label, value);
                SetStyleParam(setting, new JValue(next));
                continue;
            }

            var options = setting.Options ?? new List<DirectionalStyleOption>();
            var labels = options.ConvertAll(o => string.IsNullOrEmpty(o.Label) ? TokenText(o.Value) : o.Label);
            int index = options.FindIndex(o => JToken.DeepEquals(o.Value, current));
            bool isColor = setting.Kind == "color";
            if (isColor)
            {
                labels.Add("Custom colour...");
                if (index < 0) index = options.Count; // a custom colour is set
            }
            if (labels.Count == 0) continue;
            if (index < 0) index = 0;
            int picked = EditorGUILayout.Popup(label, index, labels.ToArray());

            if (picked < options.Count)
            {
                SetStyleParam(setting, options[picked].Value);
            }
            else
            {
                string hex = current != null && current.Type == JTokenType.String && TokenText(current).StartsWith("#") ? TokenText(current) : "#ffffff";
                hex = EditorGUILayout.TextField("    Colour (#rrggbb):", hex);
                if (IsHexColor(hex))
                {
                    SetStyleParam(setting, new JValue(hex));
                }
                else
                {
                    GUILayout.Label("Enter a colour like #ff8800.", EditorStyles.helpBox);
                }
            }
        }
    }

    private void SetStyleParam(DirectionalStyleSetting setting, JToken value)
    {
        if (value == null || JToken.DeepEquals(value, setting.Default))
        {
            directionalStyleParams.Remove(setting.Name);
        }
        else
        {
            directionalStyleParams[setting.Name] = value;
        }
    }

    private static bool IsHexColor(string text)
    {
        return !string.IsNullOrEmpty(text) && System.Text.RegularExpressions.Regex.IsMatch(text, "^#[0-9a-fA-F]{6}$");
    }

    private static string TokenText(JToken token)
    {
        if (token == null) return "";
        return token.Type == JTokenType.String ? token.Value<string>() : token.ToString(Formatting.None);
    }

    private void DrawDirectionalPreviews()
    {
        if (directionalPreviews == null || directionalPreviews.Count == 0) return;

        GUILayout.Label("Preview:", EditorStyles.boldLabel);
        GUILayout.BeginHorizontal();
        bool playing = false;
        foreach (var preview in directionalPreviews)
        {
            GUILayout.BeginVertical("box", GUILayout.Width(140));
            GUILayout.Label(preview.Direction, EditorStyles.miniLabel);
            List<Texture2D> frames;
            if (directionalPreviewFrames.TryGetValue(preview.Direction ?? "", out frames) && frames.Count > 0)
            {
                // Play the frames at the animation's own rate.
                float fps = preview.Fps > 0 ? preview.Fps : 12f;
                int frame = frames.Count == 1 ? 0 : (int)(EditorApplication.timeSinceStartup * fps) % frames.Count;
                Texture2D texture = frames[Mathf.Clamp(frame, 0, frames.Count - 1)];
                if (texture != null) GUILayout.Label(texture, GUILayout.Width(128), GUILayout.Height(128));
                playing |= frames.Count > 1;
            }
            else
            {
                GUILayout.Label("Loading...", GUILayout.Width(128), GUILayout.Height(128));
            }
            GUILayout.EndVertical();
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("Previews are small and nothing is saved. Render spritesheets for the real thing.", EditorStyles.helpBox);
        GUILayout.Space(10);

        if (playing) Repaint();
    }

    private void DrawDirectionalSheets()
    {
        if (directionalSheets == null || directionalSheets.Count == 0) return;

        GUILayout.Label($"Spritesheets ({directionalSheets.Count}):", EditorStyles.boldLabel);
        if (GUILayout.Button("Save All Spritesheets", GUILayout.Height(28)))
        {
            var urls = new List<KeyValuePair<string, string>>();
            foreach (var sheet in directionalSheets)
            {
                urls.Add(new KeyValuePair<string, string>(sheet.SpritesheetUrl, $"Directional_{sheet.Direction}"));
            }
            var normals = new Dictionary<string, string>();
            foreach (var sheet in directionalSheets) if (!string.IsNullOrEmpty(sheet.SpritesheetUrl) && !string.IsNullOrEmpty(sheet.NormalMapUrl)) normals[sheet.SpritesheetUrl] = sheet.NormalMapUrl;
            EditorCoroutineUtility.StartCoroutineOwnerless(DownloadImagesToFolder(urls, "Save Spritesheets", "spritesheet", normals));
        }

        foreach (var sheet in directionalSheets)
        {
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D texture = RemoteTexture(sheet.SpritesheetUrl);
            if (texture != null) GUILayout.Label(texture, GUILayout.Width(128), GUILayout.Height(128));
            GUILayout.BeginVertical();
            GUILayout.Label($"Direction {sheet.Direction}", EditorStyles.boldLabel);
            GUILayout.Label($"{sheet.NumFrames} frames in a {sheet.NumCols}x{sheet.NumRows} grid, {sheet.Fps:0.##} fps{(string.IsNullOrEmpty(sheet.NormalMapUrl) ? "" : ", with normal map")}", EditorStyles.miniLabel);
            GUI.enabled = !string.IsNullOrEmpty(sheet.SpritesheetUrl);
            if (GUILayout.Button("Save Spritesheet", GUILayout.Height(24)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(sheet.SpritesheetUrl, "Save Spritesheet", $"Directional_{sheet.Direction}_{DateTime.Now:yyyyMMdd_HHmmss}", "Spritesheet", sheet.NormalMapUrl));
            }
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(sheet.GifUrl) && GUILayout.Button("Save GIF", GUILayout.Height(24)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveFile(sheet.GifUrl, "Save GIF", $"Directional_{sheet.Direction}_{DateTime.Now:yyyyMMdd_HHmmss}", "gif", "GIF"));
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
        GUILayout.Label("Slice a sheet in Unity's Sprite Editor with Grid By Cell Count, using the columns and rows above.", EditorStyles.helpBox);
        GUILayout.Space(10);
    }

    private void DrawDirectionalStills()
    {
        if (directionalStills == null || directionalStills.Count == 0) return;

        GUILayout.Label($"Stills ({directionalStills.Count}):", EditorStyles.boldLabel);
        if (GUILayout.Button("Save All Stills", GUILayout.Height(28)))
        {
            var urls = new List<KeyValuePair<string, string>>();
            foreach (var still in directionalStills)
            {
                urls.Add(new KeyValuePair<string, string>(still.Url, $"DirectionalStill_{still.Direction}"));
            }
            var normals = new Dictionary<string, string>();
            foreach (var still in directionalStills) if (!string.IsNullOrEmpty(still.Url) && !string.IsNullOrEmpty(still.NormalMapUrl)) normals[still.Url] = still.NormalMapUrl;
            EditorCoroutineUtility.StartCoroutineOwnerless(DownloadImagesToFolder(urls, "Save Stills", "still", normals));
        }

        foreach (var still in directionalStills)
        {
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D texture = RemoteTexture(still.Url);
            if (texture != null) GUILayout.Label(texture, GUILayout.Width(128), GUILayout.Height(128));
            GUILayout.BeginVertical();
            GUILayout.Label($"Direction {still.Direction}", EditorStyles.boldLabel);
            if (still.Width > 0) GUILayout.Label($"{still.Width}x{still.Height}", EditorStyles.miniLabel);
            GUI.enabled = !string.IsNullOrEmpty(still.Url);
            if (GUILayout.Button("Save Still", GUILayout.Height(24)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(still.Url, "Save Still", $"DirectionalStill_{still.Direction}_{DateTime.Now:yyyyMMdd_HHmmss}", "Still", still.NormalMapUrl));
            }
            if (GUILayout.Button("Animate This Still", GUILayout.Height(24)))
            {
                spritesheetInitialImageUrl = still.Url;
                currentTab = TabState.Sprites;
                currentSpriteTab = SpriteTabState.ImageToSpritesheet;
                statusMessage = $"Still ({still.Direction}) loaded into Animate Sprite.";
            }
            GUI.enabled = true;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
        GUILayout.Space(10);
    }

    // The fields previews, spritesheets and stills share. Stills take no animation.
    private Dictionary<string, object> DirectionalPayload(bool withAnimation)
    {
        var payload = new Dictionary<string, object>
        {
            ["model"] = directionalModelInput,
            ["perspective"] = directionalPerspective,
            ["directions"] = new List<string>(directionalDirections),
            ["style_id"] = directionalStyleId
        };
        if (directionalStyleParams.Count > 0)
        {
            var styleParams = new JObject();
            foreach (var pair in directionalStyleParams) styleParams[pair.Key] = pair.Value;
            payload["style_params"] = styleParams;
        }
        if (!withAnimation) return payload;

        switch (directionalAnimationSource)
        {
            case "animation":
                payload["animation_url"] = directionalAnimationUrl;
                break;
            case "preset":
                payload["preset_id"] = directionalPresetId;
                break;
            case "my_animation":
                payload["animation_id"] = directionalMyAnimationId;
                break;
            case "model_animation":
                payload["model_animation"] = directionalModelAnimation;
                break;
        }
        // Mirror takes a clip or one of My Animations; with anything else the API answers 400.
        if (directionalMirror && (directionalAnimationSource == "preset" || directionalAnimationSource == "my_animation"))
        {
            payload["mirror"] = true;
        }
        if (directionalAnimationSource != "none")
        {
            payload["keep_horizontal_travel"] = directionalKeepHorizontalTravel;
            payload["keep_vertical_travel"] = directionalKeepVerticalTravel;
        }
        return payload;
    }

    private IEnumerator LoadDirectionalStyles()
    {
        directionalStylesLoading = true;
        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Get, apiUrl + "/assets/sprite/directional-styles", null, 60, result);
        directionalStylesLoading = false;

        if (!result.Success)
        {
            directionalStylesError = FormatEditorHttpError("loading Directional Sprites styles", result);
            Debug.LogWarning($"[LudoAIPlugin] {directionalStylesError}");
            yield break;
        }
        try
        {
            directionalStyles = JsonConvert.DeserializeObject<DirectionalStylesResponse>(result.Body);
            if (directionalStyles != null && directionalStyles.Styles != null && SelectedDirectionalStyle() == null && directionalStyles.Styles.Count > 0)
            {
                directionalStyleId = directionalStyles.Styles[0].Id;
            }
        }
        catch (Exception e)
        {
            directionalStylesError = $"Could not read the styles: {e.Message}";
        }
        Repaint();
    }

    private IEnumerator LoadAnimationPresets()
    {
        animationPresetsLoading = true;
        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Get, apiUrl + "/assets/sprite/animation-presets", null, 60, result);
        animationPresetsLoading = false;

        if (!result.Success)
        {
            statusMessage = FormatEditorHttpError("loading Animation Clips", result);
            Debug.LogWarning($"[LudoAIPlugin] {statusMessage}");
            animationPresets = new List<AnimationPreset>();
            yield break;
        }
        try
        {
            var response = JsonConvert.DeserializeObject<AnimationPresetsResponse>(result.Body);
            animationPresets = response != null && response.Animations != null ? response.Animations : new List<AnimationPreset>();
        }
        catch (Exception e)
        {
            statusMessage = $"Could not read the Animation Clips: {e.Message}";
            animationPresets = new List<AnimationPreset>();
        }
        Repaint();
    }

    // The preview is not a job: one synchronous call, nothing saved, no credits. A newer
    // preview from the same account replaces a running one, which then answers 204.
    private IEnumerator PreviewDirectionalSprites()
    {
        var payload = DirectionalPayload(true);
        var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Post, apiUrl + "/assets/sprite/directional-preview", JsonConvert.SerializeObject(payload, settings), 600, result);

        if (result.StatusCode == 204)
        {
            statusMessage = "This preview was replaced by a newer one from your account.";
            isProcessing = false;
            yield break;
        }
        if (!result.Success)
        {
            statusMessage = FormatEditorHttpError("previewing Directional Sprites", result);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var response = JsonConvert.DeserializeObject<DirectionalPreviewResponse>(result.Body);
            ClearPreviewFrames();
            directionalPreviews = response != null && response.Previews != null ? response.Previews : new List<DirectionalPreview>();
            foreach (var preview in directionalPreviews)
            {
                var frames = new List<Texture2D>();
                directionalPreviewFrames[preview.Direction ?? ""] = frames;
                if (preview.FrameUrls == null) continue;
                foreach (string url in preview.FrameUrls) frames.Add(null);
                for (int i = 0; i < preview.FrameUrls.Count; i++)
                {
                    int slot = i;
                    EditorCoroutineUtility.StartCoroutineOwnerless(LoadTexture(preview.FrameUrls[i], t => { if (slot < frames.Count) frames[slot] = t; }));
                }
            }
            statusMessage = directionalPreviews.Count > 0
                ? $"Preview ready ({directionalPreviews.Count} direction{(directionalPreviews.Count == 1 ? "" : "s")})."
                : "The preview came back empty.";
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the preview: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private void ClearPreviewFrames()
    {
        foreach (var frames in directionalPreviewFrames.Values)
        {
            foreach (var texture in frames)
            {
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }
        }
        directionalPreviewFrames.Clear();
    }

    private IEnumerator CreateDirectionalSprites()
    {
        var payload = DirectionalPayload(true);
        payload["target_frame_size"] = directionalFrameSize;
        if (directionalAnimationSource != "none")
        {
            payload["num_frames"] = directionalNumFrames;
            if (directionalLoop != "default") payload["loop"] = directionalLoop == "on";
        }
        if (directionalGif) payload["gif"] = true;
        if (directionalSaveNormals) payload["save_normals"] = true;

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/sprite/directional", payload, "Rendering spritesheets", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("rendering Directional Sprites", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var response = JsonConvert.DeserializeObject<DirectionalSpritesResponse>(job.Body);
            directionalSheets = response != null && response.Sheets != null ? response.Sheets : new List<DirectionalSheet>();
            if (directionalSheets.Count > 0)
            {
                statusMessage = $"Rendered {directionalSheets.Count} spritesheet(s).";
            }
            else
            {
                statusMessage = "The render came back with no spritesheets.";
                EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the spritesheets: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private IEnumerator CreateDirectionalStills()
    {
        var payload = DirectionalPayload(false);
        if (directionalSaveNormals) payload["save_normals"] = true;

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/sprite/directional-stills", payload, "Rendering stills", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("rendering Directional Sprites stills", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var response = JsonConvert.DeserializeObject<DirectionalStillsResponse>(job.Body);
            directionalStills = response != null && response.Images != null ? response.Images : new List<DirectionalStill>();
            if (directionalStills.Count > 0)
            {
                statusMessage = $"Rendered {directionalStills.Count} still(s).";
            }
            else
            {
                statusMessage = "The render came back with no stills.";
                EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the stills: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Directional Sprites Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    // ============================
    // ======= ACCESSORIES ========
    // ============================
    // Directional Sprites' Accessories step, as in the web app (3D Model, Accessories, Style,
    // Sprites): give the rigged model a sword, a shield, a helmet... Ludo fits each item
    // automatically for what it is (fitDirectionalAccessory, free, a few seconds with previews);
    // the fit is adjusted with numbers relative to that automatic fit, since there is no 3D
    // viewport here, and checked on the previews Ludo renders. Put Accessories on the Model
    // (attachDirectionalAccessories, free) then builds one GLB holding every item, which
    // becomes the model the previews and renders use.

    private readonly string[] accessoryKindOptions = { "auto", "blade", "gun", "staff", "bow", "shield", "helmet", "hat", "back", "other" };
    private readonly string[] accessoryKindLabels = { "Guess from the name and shape", "Sword or axe", "Gun", "Staff or spear", "Bow", "Shield", "Helmet", "Hat or crown", "Backpack", "Other" };
    private readonly string[] accessoryPointOptions = { "auto", "right_hand", "left_hand", "head", "back", "hips" };
    private readonly string[] accessoryPointLabels = { "Where its kind goes", "Right hand", "Left hand", "Head", "Back", "Hips" };

    private bool directionalShowAccessories = false;
    private string accessoryItemInput = "";
    private string accessoryName = "";
    private string accessoryKind = "auto";
    private string accessoryPoint = "auto";
    private string accessoryBone = "";
    private float accessorySize = 100f;
    private float accessoryMoveForward, accessoryMoveUp, accessoryMoveOut;
    private float accessoryTurnForward, accessoryTurnUp, accessoryTurnOut;
    private bool accessoryFlip = false;
    private bool accessoryGrip = true;
    private AccessoryFitResult accessoryFit = null;
    // The inputs the shown fit was made with (compared, never concatenated: GLBs can be 30MB of base64).
    private string accessoryFitModel, accessoryFitItem, accessoryFitName, accessoryFitAdjustments;
    // The model the listed items were fitted to: a list for another skeleton is cleared.
    private string accessoryListModel = null;
    private Dictionary<string, List<Texture2D>> accessoryPreviewFrames = new Dictionary<string, List<Texture2D>>();
    private List<AccessoryEntry> directionalAccessories = new List<AccessoryEntry>();
    // The model the accessories go on, and the GLB holding them that replaced it in the field.
    private string accessoryBaseModel = "";
    private string accessoryComposedModel = "";

    public class AccessoryEntry
    {
        public string Item;
        public string Name;
        public Dictionary<string, object> Adjustments; // kind/point/bone/size/move/turn/flip/grip, as sent to the fit
        public JToken Placement;                       // the fit's placement, when it matches the adjustments
        public string Summary;
    }

    // The model to fit and attach to: the one in the field, or, while the field holds the GLB
    // this step built, the model it was built on (the items are put on again, not stacked).
    private string AccessoryBaseModel()
    {
        if (!string.IsNullOrEmpty(accessoryComposedModel) && directionalModelInput == accessoryComposedModel) return accessoryBaseModel;
        return directionalModelInput;
    }

    private Dictionary<string, object> AccessoryAdjustments()
    {
        var a = new Dictionary<string, object>();
        if (accessoryKind != "auto") a["kind"] = accessoryKind;
        if (!string.IsNullOrWhiteSpace(accessoryBone)) a["bone"] = accessoryBone.Trim();
        else if (accessoryPoint != "auto") a["point"] = accessoryPoint;
        if (Math.Abs(accessorySize - 100f) > 0.01f) a["size"] = accessorySize;
        if (accessoryMoveForward != 0 || accessoryMoveUp != 0 || accessoryMoveOut != 0)
            a["move"] = new Dictionary<string, object> { ["forward"] = accessoryMoveForward, ["up"] = accessoryMoveUp, ["out"] = accessoryMoveOut };
        if (accessoryTurnForward != 0 || accessoryTurnUp != 0 || accessoryTurnOut != 0)
            a["turn"] = new Dictionary<string, object> { ["forward"] = accessoryTurnForward, ["up"] = accessoryTurnUp, ["out"] = accessoryTurnOut };
        if (accessoryFlip) a["flip"] = true;
        if (!accessoryGrip) a["grip"] = false;
        return a;
    }

    private bool AccessoryFitIsCurrent()
    {
        return accessoryFit != null
            && accessoryFitModel == AccessoryBaseModel()
            && accessoryFitItem == accessoryItemInput
            && accessoryFitName == accessoryName
            && accessoryFitAdjustments == JsonConvert.SerializeObject(AccessoryAdjustments());
    }

    private void DrawDirectionalAccessories()
    {
        directionalShowAccessories = EditorGUILayout.Toggle("Add Weapons & Accessories", directionalShowAccessories);
        if (!directionalShowAccessories) return;

        if (directionalAccessories.Count > 0 && accessoryListModel != null && accessoryListModel != AccessoryBaseModel())
        {
            // Placements name the bones of the model they were fitted to.
            directionalAccessories.Clear();
            accessoryFit = null;
            ClearAccessoryPreviewFrames();
            statusMessage = "The model changed, so the accessory list was cleared: fit the items to this model.";
        }

        GUILayout.BeginVertical("box");
        GUILayout.Label("Accessories", EditorStyles.boldLabel);
        GUILayout.Label("Give it a sword, a shield or a helmet: add a 3D model of the item (a GLB). Ludo reads what it is and fits it for you: a sword in the hand, a shield on the arm, a helmet over the head. Adjust it if you like, and it is drawn with your character in every view and animation. Free.", EditorStyles.helpBox);

        // items already added
        for (int i = 0; i < directionalAccessories.Count; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{i + 1}. {directionalAccessories[i].Summary}", EditorStyles.miniLabel);
            if (GUILayout.Button("Remove", GUILayout.Width(70)))
            {
                directionalAccessories.RemoveAt(i);
                GUILayout.EndHorizontal();
                break;
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.Label(directionalAccessories.Count == 0 ? "Add a Weapon or Accessory" : "Add Another Item", EditorStyles.boldLabel);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Item GLB URL or Base64:");
        if (GUILayout.Button("Select Item GLB", GUILayout.Width(130)))
        {
            string loaded = LoadGlbFromProjectAsDataUri();
            if (!string.IsNullOrEmpty(loaded)) accessoryItemInput = loaded;
        }
        if (current3DModel != null && !string.IsNullOrEmpty(current3DModel.ModelUrl) && !current3DModel.Rigged && GUILayout.Button("Use Created Model", GUILayout.Width(140)))
        {
            accessoryItemInput = current3DModel.ModelUrl;
        }
        GUILayout.EndHorizontal();
        accessoryItemInput = EditorGUILayout.TextField(accessoryItemInput);
        GUILayout.Label("Any 3D model of the item, standing as it was made (Create 3D without rigging).", EditorStyles.helpBox);

        accessoryName = EditorGUILayout.TextField("Name (e.g. rusty sword):", accessoryName);
        if (accessoryName.Length > 120) accessoryName = accessoryName.Substring(0, 120);
        int kindIndex = Array.IndexOf(accessoryKindOptions, accessoryKind);
        if (kindIndex < 0) kindIndex = 0;
        kindIndex = EditorGUILayout.Popup("What it is:", kindIndex, accessoryKindLabels);
        accessoryKind = accessoryKindOptions[kindIndex];
        int pointIndex = Array.IndexOf(accessoryPointOptions, accessoryPoint);
        if (pointIndex < 0) pointIndex = 0;
        pointIndex = EditorGUILayout.Popup("Held by:", pointIndex, accessoryPointLabels);
        accessoryPoint = accessoryPointOptions[pointIndex];
        accessoryBone = EditorGUILayout.TextField("Any bone (name, optional):", accessoryBone);
        if (accessoryFit != null && accessoryFit.Points != null && accessoryFit.Points.Count > 0)
        {
            GUILayout.Label("This skeleton: " + string.Join(", ", accessoryFit.Points.ConvertAll(pt => $"{pt.Point} = {pt.Bone}").ToArray()), EditorStyles.miniLabel);
        }

        GUILayout.Label("Adjust the fit (from the automatic fit):", EditorStyles.boldLabel);
        accessorySize = EditorGUILayout.Slider("Size (%):", accessorySize, 10f, 300f);
        accessoryMoveForward = EditorGUILayout.Slider("Move Forward (%):", accessoryMoveForward, -50f, 50f);
        accessoryMoveUp = EditorGUILayout.Slider("Move Up (%):", accessoryMoveUp, -50f, 50f);
        accessoryMoveOut = EditorGUILayout.Slider("Move Out (%):", accessoryMoveOut, -50f, 50f);
        accessoryTurnForward = EditorGUILayout.Slider("Turn about Forward (deg):", accessoryTurnForward, -180f, 180f);
        accessoryTurnUp = EditorGUILayout.Slider("Turn about Up (deg):", accessoryTurnUp, -180f, 180f);
        accessoryTurnOut = EditorGUILayout.Slider("Turn about Out (deg):", accessoryTurnOut, -180f, 180f);
        accessoryFlip = EditorGUILayout.Toggle("End for End", accessoryFlip);
        accessoryGrip = EditorGUILayout.Toggle("Close the Hand", accessoryGrip);
        GUILayout.Label("Move is in % of the character's height, turns in degrees. End for End holds the item by its other end, when the fit grabbed the wrong one. Each fit starts from the automatic fit.", EditorStyles.helpBox);

        bool canFit = !isProcessing && !string.IsNullOrEmpty(AccessoryBaseModel()) && !string.IsNullOrEmpty(accessoryItemInput);
        GUILayout.BeginHorizontal();
        GUI.enabled = canFit;
        if (GUILayout.Button("Fit the Item (free)", GUILayout.Height(26)))
        {
            isProcessing = true;
            statusMessage = "Fitting the item...";
            EditorCoroutineUtility.StartCoroutineOwnerless(FitAccessory());
        }
        GUI.enabled = canFit && directionalAccessories.Count < 8;
        if (GUILayout.Button("Add to the List", GUILayout.Height(26)))
        {
            AddAccessory();
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        DrawAccessoryFit();

        GUILayout.Space(5);
        GUI.enabled = !isProcessing && directionalAccessories.Count > 0 && !string.IsNullOrEmpty(AccessoryBaseModel());
        if (GUILayout.Button($"Put Accessories on the Model (free)", GUILayout.Height(28)))
        {
            isProcessing = true;
            statusMessage = "Putting the accessories on the model...";
            EditorCoroutineUtility.StartCoroutineOwnerless(AttachAccessories());
        }
        GUI.enabled = true;
        if (!string.IsNullOrEmpty(accessoryComposedModel) && directionalModelInput == accessoryComposedModel)
        {
            GUILayout.Label("The model field holds the model with its accessories (kept 7 days). Previews and renders use it.", EditorStyles.helpBox);
            if (GUILayout.Button("Back to the Model Without Them", GUILayout.Width(220)))
            {
                directionalModelInput = accessoryBaseModel;
            }
        }
        GUILayout.EndVertical();
        GUILayout.Space(5);
    }

    private void DrawAccessoryFit()
    {
        if (accessoryFit == null) return;
        bool current = AccessoryFitIsCurrent();
        GUILayout.Label(current ? "Fit:" : "Fit (settings changed since: fit again to see them):", EditorStyles.boldLabel);
        string held = !string.IsNullOrEmpty(accessoryFit.Point) ? accessoryFit.Point : accessoryFit.Bone;
        GUILayout.Label($"Fitted as {accessoryFit.Kind}, held by {held}" + (accessoryFit.Bone != null && accessoryFit.Bone != held ? $" ({accessoryFit.Bone})" : ""), EditorStyles.miniLabel);
        if (accessoryFit.Checks != null)
        {
            var c = accessoryFit.Checks;
            var parts = new List<string>();
            if (c.Sink.HasValue) parts.Add($"sinks {c.Sink.Value:0.#}% into the body");
            if (c.GripGap.HasValue) parts.Add($"grip {c.GripGap.Value:0.#}% from the palm");
            if (c.Through.HasValue) parts.Add($"{c.Through.Value:0.#}% of the head pokes through");
            if (parts.Count > 0) GUILayout.Label("Checks: " + string.Join(", ", parts.ToArray()) + ". Near 0 is right.", EditorStyles.helpBox);
        }
        if (!string.IsNullOrEmpty(accessoryFit.PreviewError))
        {
            GUILayout.Label("No previews: " + accessoryFit.PreviewError, EditorStyles.helpBox);
        }
        if (accessoryFit.Previews == null || accessoryFit.Previews.Count == 0) return;
        GUILayout.BeginHorizontal();
        bool playing = false;
        foreach (var preview in accessoryFit.Previews)
        {
            GUILayout.BeginVertical("box", GUILayout.Width(140));
            GUILayout.Label(preview.Direction, EditorStyles.miniLabel);
            List<Texture2D> frames;
            if (accessoryPreviewFrames.TryGetValue(preview.Direction ?? "", out frames) && frames.Count > 0 && frames.TrueForAll(t => t != null))
            {
                float fps = preview.Fps > 0 ? preview.Fps : 8f;
                int frame = frames.Count == 1 ? 0 : (int)(EditorApplication.timeSinceStartup * fps) % frames.Count;
                GUILayout.Label(frames[Mathf.Clamp(frame, 0, frames.Count - 1)], GUILayout.Width(128), GUILayout.Height(128));
                playing |= frames.Count > 1;
            }
            else
            {
                GUILayout.Label("Loading...", GUILayout.Width(128), GUILayout.Height(128));
            }
            GUILayout.EndVertical();
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("The model walking with the item, isometric from SW and SE.", EditorStyles.helpBox);
        if (playing) Repaint();
    }

    private void AddAccessory()
    {
        var entry = new AccessoryEntry
        {
            Item = accessoryItemInput,
            Name = string.IsNullOrWhiteSpace(accessoryName) ? null : accessoryName.Trim(),
            Adjustments = AccessoryAdjustments()
        };
        // A fit made with exactly these settings gives the placement; otherwise Ludo
        // places the item from the same adjustments, as the fit would.
        if (AccessoryFitIsCurrent() && accessoryFit.Placement != null)
        {
            entry.Placement = accessoryFit.Placement;
        }
        string what = entry.Name ?? (accessoryKind != "auto" ? accessoryKindLabels[Array.IndexOf(accessoryKindOptions, accessoryKind)] : "Item");
        string where = accessoryFit != null && entry.Placement != null && !string.IsNullOrEmpty(accessoryFit.Point) ? accessoryFit.Point : (accessoryPoint != "auto" ? accessoryPoint : "its kind's place");
        entry.Summary = $"{what}, {where}{(entry.Placement != null ? ", as fitted" : "")}";
        directionalAccessories.Add(entry);
        accessoryListModel = AccessoryBaseModel();
        accessoryItemInput = "";
        accessoryName = "";
        accessoryFit = null;
        ClearAccessoryPreviewFrames();
        statusMessage = $"{what} added. Put Accessories on the Model when the list is ready.";
    }

    private void ClearAccessoryPreviewFrames()
    {
        foreach (var frames in accessoryPreviewFrames.Values)
            foreach (var texture in frames)
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
        accessoryPreviewFrames.Clear();
    }

    private IEnumerator FitAccessory()
    {
        string fitModel = AccessoryBaseModel(), fitItem = accessoryItemInput, fitName = accessoryName;
        string fitAdjustments = JsonConvert.SerializeObject(AccessoryAdjustments());
        var payload = AccessoryAdjustments();
        payload["model"] = AccessoryBaseModel();
        payload["item"] = accessoryItemInput;
        if (!string.IsNullOrWhiteSpace(accessoryName)) payload["name"] = accessoryName.Trim();

        var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Post, apiUrl + "/assets/sprite/directional-accessory-fit", JsonConvert.SerializeObject(payload, settings), 600, result);

        if (!result.Success)
        {
            statusMessage = FormatEditorHttpError("fitting the item", result);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Accessories Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            accessoryFit = JsonConvert.DeserializeObject<AccessoryFitResult>(result.Body);
            accessoryFitModel = fitModel;
            accessoryFitItem = fitItem;
            accessoryFitName = fitName;
            accessoryFitAdjustments = fitAdjustments;
            ClearAccessoryPreviewFrames();
            if (accessoryFit != null && accessoryFit.Previews != null)
            {
                foreach (var preview in accessoryFit.Previews)
                {
                    var frames = new List<Texture2D>();
                    accessoryPreviewFrames[preview.Direction ?? ""] = frames;
                    if (preview.FrameUrls == null) continue;
                    foreach (string url in preview.FrameUrls) frames.Add(null);
                    for (int i = 0; i < preview.FrameUrls.Count; i++)
                    {
                        int slot = i;
                        EditorCoroutineUtility.StartCoroutineOwnerless(LoadTexture(preview.FrameUrls[i], t => { if (slot < frames.Count) frames[slot] = t; }));
                    }
                }
            }
            statusMessage = accessoryFit != null ? $"Fitted as {accessoryFit.Kind}. Adjust and fit again, or add it to the list." : "The fit came back empty.";
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the fit: {e.Message}";
            EditorUtility.DisplayDialog("Accessories Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private IEnumerator AttachAccessories()
    {
        string baseModel = AccessoryBaseModel();
        var items = new List<Dictionary<string, object>>();
        foreach (var entry in directionalAccessories)
        {
            var item = new Dictionary<string, object> { ["item"] = entry.Item };
            if (entry.Name != null) item["name"] = entry.Name;
            if (entry.Placement != null) item["placement"] = entry.Placement;
            else foreach (var pair in entry.Adjustments) item[pair.Key] = pair.Value;
            items.Add(item);
        }
        // The list is the full set: items saved on the model by an earlier pass must not stay
        // (removed or moved ones would come back, or push it past 8).
        var payload = new Dictionary<string, object> { ["model"] = baseModel, ["items"] = items, ["keep_saved"] = false };

        var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Post, apiUrl + "/assets/sprite/directional-accessories", JsonConvert.SerializeObject(payload, settings), 600, result);

        if (!result.Success)
        {
            statusMessage = FormatEditorHttpError("putting the accessories on the model", result);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Accessories Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            var made = JsonConvert.DeserializeObject<AccessoriesResult>(result.Body);
            if (made != null && !string.IsNullOrEmpty(made.ModelUrl))
            {
                accessoryBaseModel = baseModel;
                accessoryComposedModel = made.ModelUrl;
                directionalModelInput = made.ModelUrl;
                int kept = made.Kept != null ? made.Kept.Count : 0;
                statusMessage = $"The model now holds {directionalAccessories.Count + kept} item(s){(kept > 0 ? $", {kept} of them saved on it before" : "")}{(made.Saved ? ", saved on your model" : "")}. Preview and render use it.";
            }
            else
            {
                statusMessage = "The model with its accessories came back empty.";
                EditorUtility.DisplayDialog("Accessories Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the model with its accessories: {e.Message}";
            EditorUtility.DisplayDialog("Accessories Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    // POST /assets/sprite/directional-accessory-fit
    [Serializable]
    public class AccessoryFitResult
    {
        [JsonProperty("kind")] public string Kind { get; set; }
        [JsonProperty("point")] public string Point { get; set; }
        [JsonProperty("bone")] public string Bone { get; set; }
        [JsonProperty("placement")] public JToken Placement { get; set; }
        [JsonProperty("checks")] public AccessoryChecks Checks { get; set; }
        [JsonProperty("points")] public List<AccessoryPoint> Points { get; set; }
        [JsonProperty("model_url")] public string ModelUrl { get; set; }
        [JsonProperty("previews")] public List<DirectionalPreview> Previews { get; set; }
        [JsonProperty("preview_error")] public string PreviewError { get; set; }
    }

    [Serializable]
    public class AccessoryChecks
    {
        [JsonProperty("sink")] public float? Sink { get; set; }
        [JsonProperty("inside")] public float? Inside { get; set; }
        [JsonProperty("grip_gap")] public float? GripGap { get; set; }
        [JsonProperty("through")] public float? Through { get; set; }
    }

    [Serializable]
    public class AccessoryPoint
    {
        [JsonProperty("point")] public string Point { get; set; }
        [JsonProperty("bone")] public string Bone { get; set; }
    }

    // POST /assets/sprite/directional-accessories
    [Serializable]
    public class AccessoriesResult
    {
        [JsonProperty("model_url")] public string ModelUrl { get; set; }
        [JsonProperty("saved")] public bool Saved { get; set; }
        [JsonProperty("kept")] public List<AccessoryPoint> Kept { get; set; }
    }

    // ============================
    // ====== UPSCALE IMAGE =======
    // ============================

    // The API's own check: at most 3 megapixels and under 2048px on the longest side.
    // An unknown size (0) goes through; the server has the last word.
    private static bool CanUpscale(int width, int height)
    {
        return Mathf.Max(width, height) < UpscaleMaxSide && (long)width * height <= UpscaleMaxPixels;
    }

    private void UseForUpscale(string url, int width, int height)
    {
        upscaleImageInput = url ?? "";
        upscaleSourceWidth = width;
        upscaleSourceHeight = height;
        currentTab = TabState.Sprites;
        currentSpriteTab = SpriteTabState.Upscale;
        statusMessage = "Image loaded into Upscale Image.";
    }

    private void DrawUpscaleImageUI()
    {
        upscaleScrollPosition = GUILayout.BeginScrollView(upscaleScrollPosition);

        GUILayout.Label("Upscale Image", EditorStyles.boldLabel);
        GUILayout.Space(5);
        GUILayout.Label("The same picture at a higher resolution: up to 4x, to at most about 3.1 megapixels. The source must be at most 3 megapixels (e.g. 1700x1700 or 2000x1500) and under 2048px on its longest side. 0.5 credits. The upscaled image is a new image; the original is kept.", EditorStyles.helpBox);

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Image URL or Base64:");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string path = EditorUtility.OpenFilePanel("Select Image to Upscale", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                int w, h;
                string dataUri = LoadImageFileUnchangedAsDataUri(path, out w, out h);
                if (!string.IsNullOrEmpty(dataUri))
                {
                    upscaleImageInput = dataUri;
                    upscaleSourceWidth = w;
                    upscaleSourceHeight = h;
                    statusMessage = $"Image loaded from project ({w}x{h})";
                }
            }
        }
        GUILayout.EndHorizontal();

        string edited = EditorGUILayout.TextField(upscaleImageInput);
        if (edited != upscaleImageInput)
        {
            upscaleImageInput = edited;
            upscaleSourceWidth = upscaleSourceHeight = 0; // a pasted image: the server checks the size
        }

        bool tooLong = Mathf.Max(upscaleSourceWidth, upscaleSourceHeight) >= UpscaleMaxSide;
        bool tooLarge = !CanUpscale(upscaleSourceWidth, upscaleSourceHeight);
        if (upscaleSourceWidth > 0)
        {
            string why = tooLong ? "at 2048px or more on its longest side" : "over 3 megapixels";
            GUILayout.Label(tooLarge
                ? $"This image is {upscaleSourceWidth}x{upscaleSourceHeight}: {why}, it cannot be upscaled."
                : $"Source: {upscaleSourceWidth}x{upscaleSourceHeight}", tooLarge ? EditorStyles.helpBox : EditorStyles.miniLabel);
        }

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(upscaleImageInput) && !tooLarge;
        if (GUILayout.Button("Upscale Image (0.5 credits)", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Upscaling image...";
            EditorCoroutineUtility.StartCoroutineOwnerless(UpscaleImage());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentUpscaledImage != null)
        {
            GUILayout.Label("Upscaled Image:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            Texture2D preview;
            if (imagePreviewCache.TryGetValue(currentUpscaledImage.Url, out preview) && preview != null)
            {
                GUILayout.Label(preview, GUILayout.Width(200), GUILayout.Height(200));
            }
            if (currentUpscaledImage.Width > 0)
            {
                GUILayout.Label($"Size: {currentUpscaledImage.Width}x{currentUpscaledImage.Height}", EditorStyles.miniLabel);
            }
            if (GUILayout.Button("Save Upscaled Image", GUILayout.Height(28)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(currentUpscaledImage.Url, "Save Upscaled Image", $"Upscaled_{DateTime.Now:yyyyMMdd_HHmmss}", "Upscaled image"));
            }
            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
    }

    private IEnumerator UpscaleImage()
    {
        var payload = new Dictionary<string, object> { ["image"] = upscaleImageInput };

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/image/upscale", payload, "Upscaling image", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("upscaling image", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Upscale Image Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            // One image, not an array.
            GeneratedImage image = JsonConvert.DeserializeObject<GeneratedImage>(job.Body);
            if (image != null && !string.IsNullOrEmpty(image.Url))
            {
                currentUpscaledImage = image;
                EditorCoroutineUtility.StartCoroutineOwnerless(LoadImagePreview(image));
                statusMessage = "Image upscaled! Save it to your project.";
            }
            else
            {
                statusMessage = "The upscale response contained no image.";
                EditorUtility.DisplayDialog("Upscale Image Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the upscaled image: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Upscale Image Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    // Upscaling wants the original pixels, so unlike the 3D upload path this neither
    // resizes nor re-encodes: the file goes as it is, with its size read for the size check.
    private string LoadImageFileUnchangedAsDataUri(string path, out int width, out int height)
    {
        width = height = 0;
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length > MaxUploadBytes)
            {
                statusMessage = "This image is larger than 15MB, the most the API takes.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }
            Texture2D texture = DecodeImageBytesToTexture(bytes);
            if (texture == null)
            {
                statusMessage = "Could not decode image. Use PNG, JPEG, or WebP.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }
            width = texture.width;
            height = texture.height;
            UnityEngine.Object.DestroyImmediate(texture);

            string mime = "image/png";
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8) mime = "image/jpeg";
            else if (bytes.Length >= 12 && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[8] == (byte)'W' && bytes[9] == (byte)'E') mime = "image/webp";
            return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception e)
        {
            statusMessage = $"Error loading image: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] Error loading image: {e.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to load image: {e.Message}", "OK");
            return null;
        }
    }

    // ============================
    // ======== EDIT IMAGE ========
    // ============================
    // The web app's image edit modes, on one image: from a card's Edit button, the
    // project, or a URL. A mask is a black-and-white image the user picks (white = the
    // part to change), the same size as the image; there is no painter in the editor.

    private void UseForEdit(string url, int width, int height)
    {
        editImageInput = url ?? "";
        editSourceWidth = width;
        editSourceHeight = height;
        currentTab = TabState.Sprites;
        currentSpriteTab = SpriteTabState.Edit;
        statusMessage = "Image loaded into Edit Image.";
    }

    private bool EditUsesMask() { return editMode == "mask_replace" || editMode == "mask_erase"; }

    private bool EditMaskSizeMismatch()
    {
        return editSourceWidth > 0 && editMaskWidth > 0 && (editSourceWidth != editMaskWidth || editSourceHeight != editMaskHeight);
    }

    private void DrawEditImageUI()
    {
        editScrollPosition = GUILayout.BeginScrollView(editScrollPosition);

        GUILayout.Label("Edit Image", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Image URL or Base64:");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string path = EditorUtility.OpenFilePanel("Select Image to Edit", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                int w, h;
                string dataUri = LoadImageFileUnchangedAsDataUri(path, out w, out h);
                if (!string.IsNullOrEmpty(dataUri))
                {
                    editImageInput = dataUri;
                    editSourceWidth = w;
                    editSourceHeight = h;
                    statusMessage = $"Image loaded from project ({w}x{h})";
                }
            }
        }
        GUILayout.EndHorizontal();
        string edited = EditorGUILayout.TextField(editImageInput);
        if (edited != editImageInput)
        {
            editImageInput = edited;
            editSourceWidth = editSourceHeight = 0;
        }
        if (editSourceWidth > 0) GUILayout.Label($"Source: {editSourceWidth}x{editSourceHeight}", EditorStyles.miniLabel);

        GUILayout.Space(10);

        int modeIndex = Array.IndexOf(editModeOptions, editMode);
        if (modeIndex < 0) modeIndex = 0;
        modeIndex = EditorGUILayout.Popup("Mode:", modeIndex, editModeLabels);
        editMode = editModeOptions[modeIndex];
        GUILayout.Label(editModeHints[modeIndex], EditorStyles.helpBox);

        GUILayout.Space(5);

        bool ready = !isProcessing && !string.IsNullOrEmpty(editImageInput);
        string action = "Edit Image";
        if (editMode == "edit" || EditUsesMask())
        {
            if (EditUsesMask())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Mask (white = change, black = keep):");
                if (GUILayout.Button("Select Mask", GUILayout.Width(150)))
                {
                    string path = EditorUtility.OpenFilePanel("Select Mask Image", "Assets", "png,jpg,jpeg,webp");
                    if (!string.IsNullOrEmpty(path))
                    {
                        int w, h;
                        string dataUri = LoadImageFileAsPngDataUri(path, out w, out h);
                        if (!string.IsNullOrEmpty(dataUri))
                        {
                            editMaskInput = dataUri;
                            editMaskWidth = w;
                            editMaskHeight = h;
                            statusMessage = $"Mask loaded from project ({w}x{h})";
                        }
                    }
                }
                GUILayout.EndHorizontal();
                string mask = EditorGUILayout.TextField(editMaskInput);
                if (mask != editMaskInput)
                {
                    editMaskInput = mask;
                    editMaskWidth = editMaskHeight = 0;
                }
                if (EditMaskSizeMismatch())
                {
                    EditorGUILayout.HelpBox($"The mask is {editMaskWidth}x{editMaskHeight}, the image {editSourceWidth}x{editSourceHeight}: it must be exactly the same size.", MessageType.Warning);
                }
                else
                {
                    GUILayout.Label("A PNG exactly the same size as the image: paint the part to change white and the rest black, in any image editor.", EditorStyles.helpBox);
                }
                ready &= !string.IsNullOrEmpty(editMaskInput) && !EditMaskSizeMismatch();
                action = editMode == "mask_erase" ? "Erase with Mask" : "Edit with Mask";
            }

            if (editMode != "mask_erase")
            {
                GUILayout.Label(editMode == "edit"
                    ? "Changes (e.g. \"give the character a hat\", \"make it darker\"):"
                    : "What should fill the masked area (e.g. \"a mountain landscape\"):");
                editPrompt = EditorGUILayout.TextArea(editPrompt, GUILayout.Height(50));
                ready &= !string.IsNullOrWhiteSpace(editPrompt);
                GUILayout.Label("Describe only the change. Never ask for a transparent background: a sprite keeps its transparency on its own.", EditorStyles.helpBox);

                GUILayout.Label("Reference Image (optional, URL or Base64):");
                editReferenceImage = EditorGUILayout.TextField(editReferenceImage);
            }

            int typeIndex = Array.IndexOf(editImageTypeOptions, editImageType);
            if (typeIndex < 0) typeIndex = 0;
            var typeLabels = (string[])editImageTypeOptions.Clone();
            typeLabels[0] = "Keep the image's own";
            typeIndex = EditorGUILayout.Popup("Image Type:", typeIndex, typeLabels);
            editImageType = editImageTypeOptions[typeIndex];
            GUILayout.Label("A Ludo image keeps its own type. Set one for an image from elsewhere, so a sprite is edited as a sprite.", EditorStyles.helpBox);

            editCount = EditorGUILayout.IntSlider("Variations:", editCount, 1, 4);
            editSaveNormals = EditorGUILayout.Toggle("Normal Map", editSaveNormals);
            if (editSaveNormals) GUILayout.Label(NormalMapHint("Free."), EditorStyles.helpBox);

            float cost = editCount * (EditUsesMask() ? 1f : 0.5f);
            action = $"{action} ({cost.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} credit{(cost == 1f ? "" : "s")})";
        }
        else if (editMode == "pixel_art")
        {
            pixelArtDetectSize = EditorGUILayout.Toggle("Detect Pixel Size", pixelArtDetectSize);
            if (pixelArtDetectSize)
            {
                GUILayout.Label("Uses the image's own pixel size, so it only works on an image already on a pixel grid (broken AI pixel art, for example).", EditorStyles.helpBox);
            }
            else
            {
                pixelArtPixelSize = EditorGUILayout.Slider("Pixel Size:", pixelArtPixelSize, 2f, 64f);
                pixelArtPixelSize = (float)Math.Round(pixelArtPixelSize * 2f) / 2f;
                GUILayout.Label("The size of one pixel-art pixel, in the image's pixels: larger values give coarser art.", EditorStyles.helpBox);
            }
            pixelArtKeepColors = EditorGUILayout.Toggle("Keep All Colors", pixelArtKeepColors);
            if (!pixelArtKeepColors)
            {
                pixelArtPaletteSize = EditorGUILayout.IntSlider("Colors:", pixelArtPaletteSize, 2, 256);
            }
            action = "Convert to Pixel Art (free)";
        }
        else if (editMode == "normal_map")
        {
            GUILayout.Label("It is in the OpenGL convention Unity reads; set its Texture Type to Normal map. Limited to 20 maps per 5 minutes.", EditorStyles.helpBox);
            action = "Generate Normal Map (free)";
        }
        else if (editMode == "svg")
        {
            GUILayout.Label("Unity imports an .svg with the Vector Graphics package (com.unity.vectorgraphics); without it the file is kept as is.", EditorStyles.helpBox);
            action = "Convert to SVG (1 credit)";
        }

        GUILayout.Space(10);

        GUI.enabled = ready;
        if (GUILayout.Button(action, GUILayout.Height(30)))
        {
            isProcessing = true;
            if (editMode == "pixel_art")
            {
                statusMessage = "Converting to pixel art...";
                EditorCoroutineUtility.StartCoroutineOwnerless(ConvertToPixelArt());
            }
            else if (editMode == "normal_map")
            {
                statusMessage = "Making the normal map...";
                EditorCoroutineUtility.StartCoroutineOwnerless(CreateNormalMap());
            }
            else if (editMode == "svg")
            {
                statusMessage = "Converting to SVG...";
                EditorCoroutineUtility.StartCoroutineOwnerless(ConvertToSvg());
            }
            else
            {
                statusMessage = "Editing image...";
                EditorCoroutineUtility.StartCoroutineOwnerless(EditImage());
            }
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        DrawEditResults();

        GUILayout.EndScrollView();
    }

    private void DrawEditResults()
    {
        if (currentSvg != null && !string.IsNullOrEmpty(currentSvg.SvgUrl))
        {
            GUILayout.Label("SVG:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D svgPreview = RemoteTexture(currentSvg.Url);
            if (svgPreview != null) GUILayout.Label(svgPreview, GUILayout.Width(100), GUILayout.Height(100));
            GUILayout.BeginVertical();
            if (currentSvg.Width > 0) GUILayout.Label($"Size: {currentSvg.Width}x{currentSvg.Height}", EditorStyles.miniLabel);
            if (GUILayout.Button("Save SVG", GUILayout.Height(25)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveFile(currentSvg.SvgUrl, "Save SVG", $"Vector_{DateTime.Now:yyyyMMdd_HHmmss}", "svg", "SVG"));
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label("The preview is a small raster of the SVG; the saved file is the vector.", EditorStyles.miniLabel);
            GUILayout.EndVertical();
        }

        if (currentNormalMap != null && !string.IsNullOrEmpty(currentNormalMap.NormalMapUrl))
        {
            GUILayout.Label("Normal Map:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D map = RemoteTexture(currentNormalMap.NormalMapUrl);
            if (map != null) GUILayout.Label(map, GUILayout.Width(100), GUILayout.Height(100));
            GUILayout.BeginVertical();
            if (GUILayout.Button("Save Normal Map", GUILayout.Height(25)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(currentNormalMap.NormalMapUrl, "Save Normal Map", $"Image_{DateTime.Now:yyyyMMdd_HHmmss}{NormalMapSuffix}", "Normal map"));
            }
            if (!string.IsNullOrEmpty(currentNormalMap.Url) && !currentNormalMap.Url.StartsWith("data:") && GUILayout.Button("Save Image and Normal Map", GUILayout.Height(25)))
            {
                SaveImageToFile(currentNormalMap);
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        if (currentPixelArt != null && !string.IsNullOrEmpty(currentPixelArt.Url))
        {
            GUILayout.Label("Pixel Art:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D art = RemoteTexture(currentPixelArt.Url);
            if (art != null) GUILayout.Label(art, GUILayout.Width(100), GUILayout.Height(100));
            GUILayout.BeginVertical();
            if (currentPixelArt.Columns > 0)
            {
                GUILayout.Label($"{currentPixelArt.Columns}x{currentPixelArt.Rows} art pixels, pixel size {currentPixelArt.PixelSize.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}", EditorStyles.miniLabel);
            }
            if (GUILayout.Button("Save Pixel Art", GUILayout.Height(25)))
            {
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(currentPixelArt.Url, "Save Pixel Art", $"PixelArt_{DateTime.Now:yyyyMMdd_HHmmss}", "Pixel art"));
            }
            if (GUILayout.Button("Edit This Result", GUILayout.Height(25)))
            {
                UseForEdit(currentPixelArt.Url, 0, 0);
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label("The art is about the size of the image. For one image pixel per art pixel, import it with Filter Mode Point and scale it to the columns x rows above.", EditorStyles.helpBox);
            GUILayout.EndVertical();
        }

        if (editResults.Count == 0) return;
        GUILayout.Label($"Edited Images ({editResults.Count}):", EditorStyles.boldLabel);
        foreach (var image in editResults)
        {
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D preview;
            if (imagePreviewCache.TryGetValue(image.Url ?? "", out preview) && preview != null)
                GUILayout.Label(preview, GUILayout.Width(100), GUILayout.Height(100));
            else
                GUILayout.Label("Loading...", GUILayout.Width(100), GUILayout.Height(100));
            GUILayout.BeginVertical();
            if (image.Width > 0) GUILayout.Label($"Size: {image.Width}x{image.Height}", EditorStyles.miniLabel);
            if (!string.IsNullOrEmpty(image.NormalMapUrl)) GUILayout.Label("With normal map (saved next to it)", EditorStyles.miniLabel);
            if (GUILayout.Button("Save Edited Image", GUILayout.Height(25)))
            {
                SaveImageToFile(image);
            }
            if (GUILayout.Button("Edit This Result", GUILayout.Height(25)))
            {
                UseForEdit(image.Url, image.Width, image.Height);
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
    }

    private IEnumerator EditImage()
    {
        bool erase = editMode == "mask_erase";
        var payload = new Dictionary<string, object> { ["image"] = editImageInput, ["n"] = editCount };
        if (!erase)
        {
            payload["prompt"] = editPrompt.Trim();
            if (!string.IsNullOrWhiteSpace(editReferenceImage)) payload["reference_image"] = editReferenceImage.Trim();
        }
        if (EditUsesMask())
        {
            payload["mask"] = editMaskInput;
            payload["mask_mode"] = erase ? "erase" : "replace";
        }
        if (editImageType != "default") payload["image_type"] = editImageType;
        if (editSaveNormals) payload["save_normals"] = true;

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/image/edit", payload, "Editing image", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("editing image", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Edit Image Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var images = JsonConvert.DeserializeObject<List<GeneratedImage>>(job.Body);
            if (images != null && images.Count > 0)
            {
                editResults = images;
                foreach (var image in images) EditorCoroutineUtility.StartCoroutineOwnerless(LoadImagePreview(image));
                statusMessage = $"Edited: {images.Count} image(s). The original is kept.";
            }
            else
            {
                statusMessage = "The edit came back with no image.";
                EditorUtility.DisplayDialog("Edit Image Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the edited images: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Edit Image Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private IEnumerator ConvertToSvg()
    {
        var payload = new Dictionary<string, object> { ["image"] = editImageInput };
        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/image/svg", payload, "Converting to SVG", job);

        if (!job.Success)
        {
            // An image the converter can't handle is a 400 that says why; nothing is charged.
            statusMessage = FormatEditorHttpError("converting to SVG", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Convert to SVG Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            var svg = JsonConvert.DeserializeObject<SvgResult>(job.Body);
            if (svg != null && !string.IsNullOrEmpty(svg.SvgUrl))
            {
                currentSvg = svg;
                statusMessage = "SVG ready. Save it into the project.";
            }
            else
            {
                statusMessage = "The conversion came back with no SVG.";
                EditorUtility.DisplayDialog("Convert to SVG Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the SVG: {e.Message}";
            EditorUtility.DisplayDialog("Convert to SVG Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private IEnumerator CreateNormalMap()
    {
        var payload = new Dictionary<string, object> { ["image"] = editImageInput };
        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/image/normal-map", payload, "Making the normal map", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("making the normal map", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Generate Normal Map Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            // { url: the source, normal_map_url }: the same shape as an image with its map.
            var made = JsonConvert.DeserializeObject<GeneratedImage>(job.Body);
            if (made != null && !string.IsNullOrEmpty(made.NormalMapUrl))
            {
                if (string.IsNullOrEmpty(made.Url)) made.Url = editImageInput;
                currentNormalMap = made;
                statusMessage = "Normal map ready. Save it, or save the image with its map next to it.";
            }
            else
            {
                statusMessage = "The normal map could not be made. Please try again.";
                EditorUtility.DisplayDialog("Generate Normal Map Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the normal map: {e.Message}";
            EditorUtility.DisplayDialog("Generate Normal Map Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    // Free and synchronous: the answer is the result, no job. Limited to 20 calls per 5 minutes.
    private IEnumerator ConvertToPixelArt()
    {
        var payload = new Dictionary<string, object> { ["image"] = editImageInput };
        if (!pixelArtDetectSize) payload["pixel_size"] = Mathf.Max(2f, pixelArtPixelSize);
        if (!pixelArtKeepColors) payload["palette_size"] = Mathf.Clamp(pixelArtPaletteSize, 2, 256);

        var result = new EditorHttpResult();
        yield return SendJsonWithHttpClient(HttpMethod.Post, apiUrl + "/assets/image/pixel-art", JsonConvert.SerializeObject(payload), 300, result);

        if (!result.Success)
        {
            statusMessage = FormatEditorHttpError("converting to pixel art", result);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Convert to Pixel Art Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            var art = JsonConvert.DeserializeObject<PixelArtResult>(result.Body);
            if (art != null && !string.IsNullOrEmpty(art.Url))
            {
                currentPixelArt = art;
                statusMessage = art.Columns > 0
                    ? $"Converted to pixel art: {art.Columns}x{art.Rows} art pixels. The original is kept."
                    : "Converted to pixel art. The original is kept.";
            }
            else
            {
                statusMessage = "The conversion came back with no image.";
                EditorUtility.DisplayDialog("Convert to Pixel Art Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the pixel art: {e.Message}";
            EditorUtility.DisplayDialog("Convert to Pixel Art Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    // A mask must be a PNG: whatever the file is, it is decoded and sent as PNG, at its own size.
    private string LoadImageFileAsPngDataUri(string path, out int width, out int height)
    {
        width = height = 0;
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D texture = DecodeImageBytesToTexture(bytes);
            if (texture == null)
            {
                statusMessage = "Could not decode image. Use PNG, JPEG, or WebP.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }
            width = texture.width;
            height = texture.height;
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            if (png.Length > MaxUploadBytes)
            {
                width = height = 0;
                statusMessage = "This image is larger than 15MB as a PNG, the most the API takes.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }
            return "data:image/png;base64," + Convert.ToBase64String(png);
        }
        catch (Exception e)
        {
            statusMessage = $"Error loading image: {e.Message}";
            EditorUtility.DisplayDialog("Error", $"Failed to load image: {e.Message}", "OK");
            return null;
        }
    }

    // ============================
    // ===== REMOTE IMAGES ========
    // ============================

    // A texture for a result url, loaded once in the background; null until it arrives.
    private Texture2D RemoteTexture(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        Texture2D texture;
        if (remoteTextureCache.TryGetValue(url, out texture)) return texture;
        if (remoteTextureLoading.Add(url))
        {
            EditorCoroutineUtility.StartCoroutineOwnerless(LoadTexture(url, t =>
            {
                remoteTextureCache[url] = t;
                remoteTextureLoading.Remove(url);
            }));
        }
        return null;
    }

    private IEnumerator LoadTexture(string url, Action<Texture2D> done)
    {
        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            www.SetRequestHeader("x-ludo-tool", "unity");
            www.timeout = 120;
            yield return www.SendWebRequest();

            Texture2D texture = null;
            if (www.result == UnityWebRequest.Result.Success && www.downloadHandler != null && www.downloadHandler.data != null)
            {
                texture = DecodeImageBytesToTexture(www.downloadHandler.data);
            }
            if (texture == null)
            {
                Debug.LogWarning($"[LudoAIPlugin] Could not load image {url}: {www.error}");
            }
            done(texture);
            Repaint();
        }
    }

    // Downloads an image result and saves it as PNG (Unity does not import WebP).
    // `onSaved` (optional) gets the saved file's path, after its normal map.
    private IEnumerator DownloadAndSaveImageUrl(string url, string dialogTitle, string baseName, string what, string normalMapUrl = null, Action<string> onSaved = null)
    {
        string savedPath = null;
        UnityWebRequest www = UnityWebRequest.Get(url);
        www.SetRequestHeader("x-ludo-tool", "unity");
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to download {what}: {www.error}");
            EditorUtility.DisplayDialog("Download Error", $"Failed to download {what}: {www.error}", "OK");
            yield break;
        }

        try
        {
            string extension;
            byte[] data = ConvertImageForUnity(www.downloadHandler.data, url, out extension);
            string savePath = EditorUtility.SaveFilePanel(dialogTitle, "Assets", $"{baseName}.{extension}", extension);
            if (!string.IsNullOrEmpty(savePath))
            {
                File.WriteAllBytes(savePath, data);
                if (savePath.StartsWith(Application.dataPath)) AssetDatabase.Refresh();
                Debug.Log($"[LudoAIPlugin] {what} saved to: {savePath}");
                savedPath = savePath;
                EditorUtility.DisplayDialog("Success", $"{what} saved successfully to:\n{savePath}{NormalMapNote(normalMapUrl, savePath)}", "OK");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to save {what}: {e.Message}");
            EditorUtility.DisplayDialog("Save Error", $"Failed to save {what}: {e.Message}", "OK");
        }
        if (savedPath != null) yield return SaveNormalMapNextTo(normalMapUrl, savedPath);
        if (savedPath != null && onSaved != null) onSaved(savedPath);
    }

    // The normal map of a saved file goes next to it, as <name>_normal.png.
    private static string NormalMapPath(string savedPath, string extension)
    {
        return Path.Combine(Path.GetDirectoryName(savedPath) ?? "", Path.GetFileNameWithoutExtension(savedPath) + NormalMapSuffix + "." + extension);
    }

    private static string NormalMapNote(string normalMapUrl, string savedPath)
    {
        return string.IsNullOrEmpty(normalMapUrl) ? "" : $"\nIts normal map goes next to it: {Path.GetFileName(NormalMapPath(savedPath, "png"))}";
    }

    private static string NormalMapHint(string cost)
    {
        return "A normal map for 2D lighting, saved next to the file as <name>_normal.png. It is in the OpenGL convention Unity reads; set its Texture Type to Normal map. " + cost;
    }

    // Downloads a normal map and writes it (as PNG) next to the file saved at `savedPath`.
    private IEnumerator SaveNormalMapNextTo(string normalMapUrl, string savedPath)
    {
        if (string.IsNullOrEmpty(normalMapUrl) || string.IsNullOrEmpty(savedPath)) yield break;
        UnityWebRequest www = UnityWebRequest.Get(normalMapUrl);
        www.SetRequestHeader("x-ludo-tool", "unity");
        www.timeout = 300;
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to download the normal map: {www.error}");
            EditorUtility.DisplayDialog("Download Error", $"The file was saved, but its normal map could not be downloaded: {www.error}", "OK");
            yield break;
        }
        try
        {
            string extension;
            byte[] data = ConvertImageForUnity(www.downloadHandler.data, normalMapUrl, out extension);
            string path = NormalMapPath(savedPath, extension);
            File.WriteAllBytes(path, data);
            if (path.StartsWith(Application.dataPath) || path.Replace('\\', '/').Contains("/Assets")) AssetDatabase.Refresh();
            Debug.Log($"[LudoAIPlugin] Normal map saved to: {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to save the normal map: {e.Message}");
            EditorUtility.DisplayDialog("Save Error", $"Failed to save the normal map: {e.Message}", "OK");
        }
    }

    // Saves each (url, base name) as PNG into one folder the user picks.
    // `normals` (optional): file url -> its normal map url, saved next to it.
    private IEnumerator DownloadImagesToFolder(List<KeyValuePair<string, string>> items, string dialogTitle, string what, Dictionary<string, string> normals = null)
    {
        string folderPath = EditorUtility.SaveFolderPanel(dialogTitle, "Assets", "DirectionalSprites");
        if (string.IsNullOrEmpty(folderPath)) yield break;

        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        int saved = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.IsNullOrEmpty(items[i].Key)) continue;
            statusMessage = $"Downloading {what} {i + 1}/{items.Count}...";
            UnityWebRequest www = UnityWebRequest.Get(items[i].Key);
            www.SetRequestHeader("x-ludo-tool", "unity");
            www.timeout = 300;
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[LudoAIPlugin] Failed to download {what} {i + 1}: {www.error}");
                continue;
            }
            string written = null;
            try
            {
                string extension;
                byte[] data = ConvertImageForUnity(www.downloadHandler.data, items[i].Key, out extension);
                written = Path.Combine(folderPath, $"{SanitizeFileName(items[i].Value)}_{stamp}.{extension}");
                File.WriteAllBytes(written, data);
                saved++;
            }
            catch (Exception e)
            {
                Debug.LogError($"[LudoAIPlugin] Failed to save {what} {i + 1}: {e.Message}");
            }
            string normal;
            if (written != null && normals != null && normals.TryGetValue(items[i].Key, out normal))
            {
                yield return SaveNormalMapNextTo(normal, written);
            }
        }

        if (folderPath.StartsWith(Application.dataPath) || folderPath.Replace('\\', '/').Contains("/Assets"))
        {
            AssetDatabase.Refresh();
        }
        statusMessage = $"Saved {saved} of {items.Count} {what}(s).";
        EditorUtility.DisplayDialog("Download Complete", statusMessage, "OK");
    }

    // ============================
    // ======= CUSTOM YIELD =======
    // ============================

    // Custom yield instruction to wait for a specified duration in editor coroutines
    private class EditorWaitForSeconds : IEnumerator
    {
        private double targetTime;

        public EditorWaitForSeconds(float seconds)
        {
            targetTime = EditorApplication.timeSinceStartup + seconds;
        }

        public bool MoveNext()
        {
            return EditorApplication.timeSinceStartup < targetTime;
        }

        public void Reset()
        {
        }

        public object Current => null;
    }

    // ============================
    // ======= SPRITE TAB UI ======
    // ============================

    private void DrawSpritesTab()
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(currentSpriteTab == SpriteTabState.Image, "Generate Sprite", EditorStyles.toolbarButton))
            currentSpriteTab = SpriteTabState.Image;
        if (GUILayout.Toggle(currentSpriteTab == SpriteTabState.ImageToSpritesheet, "Animate Sprite", EditorStyles.toolbarButton))
            currentSpriteTab = SpriteTabState.ImageToSpritesheet;
        if (GUILayout.Toggle(currentSpriteTab == SpriteTabState.EditSpritesheet, "Edit Spritesheet", EditorStyles.toolbarButton))
            currentSpriteTab = SpriteTabState.EditSpritesheet;
        if (GUILayout.Toggle(currentSpriteTab == SpriteTabState.Upscale, "Upscale Image", EditorStyles.toolbarButton))
            currentSpriteTab = SpriteTabState.Upscale;
        if (GUILayout.Toggle(currentSpriteTab == SpriteTabState.Edit, "Edit Image", EditorStyles.toolbarButton))
            currentSpriteTab = SpriteTabState.Edit;
        if (GUILayout.Toggle(currentSpriteTab == SpriteTabState.Tileset, "Tileset", EditorStyles.toolbarButton))
            currentSpriteTab = SpriteTabState.Tileset;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        switch (currentSpriteTab)
        {
            case SpriteTabState.Image:
                DrawGenerateImageUI();
                break;
            case SpriteTabState.ImageToSpritesheet:
                DrawImageToSpritesheetUI();
                break;
            case SpriteTabState.EditSpritesheet:
                DrawEditSpritesheetUI();
                break;
            case SpriteTabState.Upscale:
                DrawUpscaleImageUI();
                break;
            case SpriteTabState.Edit:
                DrawEditImageUI();
                break;
            case SpriteTabState.Tileset:
                DrawTilesetUI();
                break;
        }
    }

    // ============================
    // ========= TILESET ==========
    // ============================

    private static string IndexLabel(string[] options, string[] labels, string value)
    {
        int i = Array.IndexOf(options, value);
        return i >= 0 ? labels[i] : value;
    }

    // Which tile slot a tile type is for: a ground is terrain A or B, a line part is B.
    private static bool IsLineTile(string imageType)
    {
        return !string.IsNullOrEmpty(imageType) && !imageType.StartsWith("texture");
    }

    private void DrawTilesetUI()
    {
        tilesetScrollPosition = GUILayout.BeginScrollView(tilesetScrollPosition);

        GUILayout.Label("Tileset", EditorStyles.boldLabel);
        GUILayout.Space(5);
        GUILayout.Label("A 16-tile set for a 2D map, every arrangement the map needs, so edges and corners fall into place: 1. make a seamless tile for each terrain (or the line), 2. build the set from them, 3. change the whole set with one sentence if you like.", EditorStyles.helpBox);

        GUILayout.Space(5);
        int gridIndex = Array.IndexOf(tileGridOptions, tileGrid);
        if (gridIndex < 0) gridIndex = 0;
        gridIndex = EditorGUILayout.Popup("Map Grid:", gridIndex, tileGridLabels);
        tileGrid = tileGridOptions[gridIndex];
        GUILayout.Label("Square tiles are 1024x1024; 2:1 isometric diamonds 1472x736; true isometric 1376x774. A diamond tile is transparent outside its shape. The tiles of a set must be made for its grid.", EditorStyles.miniLabel);

        // ---- 1. Base tiles
        GUILayout.Space(10);
        GUILayout.Label("1. Make a Base Tile", EditorStyles.boldLabel);
        GUILayout.BeginVertical("box");
        int typeIndex = Array.IndexOf(tileImageTypeOptions, tileImageType);
        if (typeIndex < 0) typeIndex = 0;
        typeIndex = EditorGUILayout.Popup("Tile:", typeIndex, tileImageTypeLabels);
        tileImageType = tileImageTypeOptions[typeIndex];
        GUILayout.Label(typeIndex == 0
            ? "A ground that repeats with no seams, one per terrain (grass, sand, water...)."
            : "The line of a Lines set (a road, river, fence, wall) on a transparent background: a strip along it, or the separate elements it is made of (rocks, bushes).", EditorStyles.miniLabel);
        GUILayout.Label(typeIndex == 0 ? "Description (e.g. \"mossy cobblestones\"):" : "Description (e.g. \"a wooden picket fence\"):");
        tilePrompt = EditorGUILayout.TextField(tilePrompt);

        bool hasReference = !string.IsNullOrEmpty(tileReference);
        GUI.enabled = !hasReference;
        int styleIndex = Array.IndexOf(artStyleOptions, CurrentArtStyle(tileArtStyle));
        if (styleIndex < 0) styleIndex = 0;
        styleIndex = EditorGUILayout.Popup("Art Style:", styleIndex, artStyleOptions);
        tileArtStyle = artStyleOptions[styleIndex];
        GUI.enabled = true;

        GUILayout.BeginHorizontal();
        GUILayout.Label("Style Reference (optional, replaces the art style):");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string path = EditorUtility.OpenFilePanel("Select Style Reference", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                string dataUri = LoadImageFileAsDataUri(path);
                if (!string.IsNullOrEmpty(dataUri)) tileReference = dataUri;
            }
        }
        GUILayout.EndHorizontal();
        tileReference = EditorGUILayout.TextField(tileReference);

        tileCount = EditorGUILayout.IntSlider("Candidates:", tileCount, 1, 4);

        GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(tilePrompt);
        string tileCredits = (tileCount * 0.5f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        if (GUILayout.Button(tileCount == 1 ? "Make Tile (0.5 credits)" : $"Make Tiles ({tileCredits} credits)", GUILayout.Height(28)))
        {
            isProcessing = true;
            statusMessage = "Making tiles...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateTiles());
        }
        GUI.enabled = true;

        if (currentTiles.Count > 0)
        {
            GUILayout.Space(5);
            foreach (var tile in currentTiles.ToArray())
            {
                GUILayout.BeginHorizontal("box");
                Texture2D preview = RemoteTexture(tile.Url);
                if (preview != null) GUILayout.Label(preview, GUILayout.Width(80), GUILayout.Height(80));
                else GUILayout.Label("Loading...", GUILayout.Width(80), GUILayout.Height(80));
                GUILayout.BeginVertical();
                GUILayout.Label($"{tile.ImageType} ({tile.Grid})", EditorStyles.miniLabel);
                if (!IsLineTile(tile.ImageType))
                {
                    if (GUILayout.Button("Use as Terrain A / Ground", GUILayout.Height(20))) { tilesetTileA = tile.Url; tileGrid = tile.Grid ?? tileGrid; }
                    if (GUILayout.Button("Use as Terrain B", GUILayout.Height(20))) { tilesetTileB = tile.Url; tilesetKind = "terrain"; tileGrid = tile.Grid ?? tileGrid; }
                }
                else if (GUILayout.Button("Use as the Line", GUILayout.Height(20)))
                {
                    tilesetTileB = tile.Url;
                    tilesetKind = "lines";
                    tileGrid = tile.Grid ?? tileGrid;
                }
                if (GUILayout.Button("Save Tile", GUILayout.Height(20)))
                {
                    EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(tile.Url, "Save Tile", $"Tile_{DateTime.Now:yyyyMMdd_HHmmss}", "Tile"));
                }
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }
        GUILayout.EndVertical();

        // ---- 2. The set
        GUILayout.Space(10);
        GUILayout.Label("2. Build the Tileset", EditorStyles.boldLabel);
        GUILayout.BeginVertical("box");
        int kindIndex = Array.IndexOf(tilesetKindOptions, tilesetKind);
        if (kindIndex < 0) kindIndex = 0;
        kindIndex = EditorGUILayout.Popup("Kind:", kindIndex, tilesetKindLabels);
        tilesetKind = tilesetKindOptions[kindIndex];
        bool lines = tilesetKind == "lines";
        GUILayout.Label(lines
            ? "The line over the ground, in every dead end, straight, turn, T and crossing: tiles matched by their sides. Without a ground the set is a transparent overlay."
            : "Terrain A blending into terrain B: tiles matched by their corners. Without terrain B the tiles are cut out there, transparent (floors over a void, islands).", EditorStyles.miniLabel);

        DrawTileSlot(lines ? "Ground (optional):" : "Terrain A:", ref tilesetTileA, "Select Tile A");
        DrawTileSlot(lines ? "Line:" : "Terrain B (optional):", ref tilesetTileB, "Select Tile B");

        GUILayout.Label(lines ? "How the set is built from the line (optional, e.g. \"stone posts at the corners\"):" : "Boundary (e.g. \"white sea foam\", \"a low stone curb\"):");
        tilesetTransition = EditorGUILayout.TextField(tilesetTransition);

        int shapeIndex = Array.IndexOf(tilesetShapeOptions, tilesetShape);
        if (shapeIndex < 0) shapeIndex = 0;
        shapeIndex = EditorGUILayout.Popup("Outline:", shapeIndex, tilesetShapeLabels);
        tilesetShape = tilesetShapeOptions[shapeIndex];

        tilesetSaveNormals = EditorGUILayout.Toggle("Normal Map", tilesetSaveNormals);
        if (tilesetSaveNormals) GUILayout.Label(NormalMapHint("One map of the whole atlas, free."), EditorStyles.helpBox);

        bool slotsReady = lines ? !string.IsNullOrEmpty(tilesetTileB) : !string.IsNullOrEmpty(tilesetTileA);
        GUI.enabled = !isProcessing && slotsReady;
        if (GUILayout.Button("Build Tileset (1 credit)", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Building the tileset...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateTileset());
        }
        GUI.enabled = true;
        GUILayout.EndVertical();

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        // ---- 3. The result, and edits
        if (currentTileset != null && !string.IsNullOrEmpty(currentTileset.AtlasUrl))
        {
            GUILayout.Label("Tileset:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            Texture2D atlas = RemoteTexture(currentTileset.AtlasUrl);
            if (atlas != null) GUILayout.Label(atlas, GUILayout.Width(200), GUILayout.Height(200 * Mathf.Max(1, currentTileset.TileHeight) / (float)Mathf.Max(1, currentTileset.TileWidth)));
            if (!string.IsNullOrEmpty(currentTileset.PreviewUrl))
            {
                Texture2D map = RemoteTexture(currentTileset.PreviewUrl);
                if (map != null) GUILayout.Label(map, GUILayout.Width(200), GUILayout.Height(200));
            }
            GUILayout.EndHorizontal();
            GUILayout.Label($"{IndexLabel(tilesetKindOptions, tilesetKindLabels, currentTileset.Kind)}, {IndexLabel(tileGridOptions, tileGridLabels, currentTileset.Grid)}: 16 tiles of {currentTileset.TileWidth}x{currentTileset.TileHeight} on a 4 x 4 atlas" + (currentTileset.Transparent ? ", with transparent parts" : ""), EditorStyles.miniLabel);
            GUILayout.Label("Saving writes the atlas as PNG and, next to it, <name>.tiles.json: each tile's row and column with its corner terrains or line sides, for your autotile or Rule Tile setup. In the Sprite Editor, slice the atlas with Grid By Cell Count, 4 x 4.", EditorStyles.helpBox);
            if (GUILayout.Button("Save Tileset", GUILayout.Height(28)))
            {
                TilesetResult toSave = currentTileset;
                EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImageUrl(toSave.AtlasUrl, "Save Tileset Atlas", $"Tileset_{DateTime.Now:yyyyMMdd_HHmmss}", "Tileset atlas", toSave.NormalMapUrl, path => SaveTilesetLayout(toSave, path)));
            }

            GUILayout.Space(5);
            GUILayout.Label("Change the whole set (e.g. \"cover the ground in snow\", \"replace the curb with a hedge\"):");
            tilesetEditPrompt = EditorGUILayout.TextField(tilesetEditPrompt);
            GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(tilesetEditPrompt);
            if (GUILayout.Button("Edit Tileset (1 credit)", GUILayout.Height(28)))
            {
                isProcessing = true;
                statusMessage = "Editing the tileset...";
                EditorCoroutineUtility.StartCoroutineOwnerless(EditTileset());
            }
            GUI.enabled = true;
            GUILayout.Label("The result is a new set whose tiles fit together the same way, so it drops into a map painted with this one. Save this one first to keep it.", EditorStyles.miniLabel);
            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
    }

    private void DrawTileSlot(string label, ref string value, string pickTitle)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label);
        if (GUILayout.Button(pickTitle, GUILayout.Width(110)))
        {
            string path = EditorUtility.OpenFilePanel(pickTitle, "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                int w, h;
                // The pixels as they are: a resized tile would no longer repeat seamlessly.
                string dataUri = LoadImageFileUnchangedAsDataUri(path, out w, out h);
                if (!string.IsNullOrEmpty(dataUri)) value = dataUri;
            }
        }
        GUI.enabled = !string.IsNullOrEmpty(value);
        if (GUILayout.Button("Clear", GUILayout.Width(50))) value = "";
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        value = EditorGUILayout.TextField(value);
    }

    private IEnumerator CreateTiles()
    {
        var payload = new Dictionary<string, object>
        {
            ["grid"] = tileGrid,
            ["prompt"] = tilePrompt.Trim(),
            ["image_type"] = tileImageType,
            ["n"] = tileCount
        };
        if (!string.IsNullOrEmpty(tileReference))
        {
            string reference = NormalizeImageInputForApi(tileReference);
            if (string.IsNullOrEmpty(reference))
            {
                statusMessage = "Failed to prepare the style reference.";
                EditorUtility.DisplayDialog("Tile Error", statusMessage, "OK");
                isProcessing = false;
                yield break;
            }
            payload["reference_image"] = reference;
        }
        else
        {
            payload["art_style"] = CurrentArtStyle(tileArtStyle);
        }

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/tile", payload, "Making tiles", job);
        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("making tiles", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Tile Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            var tiles = JsonConvert.DeserializeObject<List<TileResult>>(job.Body);
            tiles = tiles?.FindAll(t => t != null && !string.IsNullOrEmpty(t.Url));
            if (tiles != null && tiles.Count > 0)
            {
                currentTiles = tiles;
                // A tile made for the set fills its slot at once.
                TileResult first = tiles[0];
                if (IsLineTile(first.ImageType)) { tilesetTileB = first.Url; tilesetKind = "lines"; }
                else if (string.IsNullOrEmpty(tilesetTileA)) tilesetTileA = first.Url;
                else if (tilesetKind == "terrain" && string.IsNullOrEmpty(tilesetTileB)) tilesetTileB = first.Url;
                statusMessage = tiles.Count == 1 ? "Tile ready: build the tileset with it." : $"{tiles.Count} tiles ready: pick one for each slot.";
            }
            else
            {
                statusMessage = "The tile response contained no tile.";
                EditorUtility.DisplayDialog("Tile Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the tiles: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Tile Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private IEnumerator CreateTileset()
    {
        var payload = new Dictionary<string, object>
        {
            ["grid"] = tileGrid,
            ["kind"] = tilesetKind
        };
        if (!string.IsNullOrEmpty(tilesetTileA)) payload["tile_a"] = tilesetTileA.Trim();
        if (!string.IsNullOrEmpty(tilesetTileB)) payload["tile_b"] = tilesetTileB.Trim();
        if (!string.IsNullOrWhiteSpace(tilesetTransition)) payload["transition"] = tilesetTransition.Trim();
        if (tilesetShape != "default") payload["shape"] = tilesetShape;
        if (tilesetSaveNormals) payload["save_normals"] = true;
        yield return RunTilesetJob("/assets/tileset", payload, "Building the tileset", "building the tileset");
    }

    private IEnumerator EditTileset()
    {
        var payload = new Dictionary<string, object>
        {
            ["atlas_url"] = currentTileset.AtlasUrl,
            ["prompt"] = tilesetEditPrompt.Trim()
        };
        if (tilesetSaveNormals) payload["save_normals"] = true;
        yield return RunTilesetJob("/assets/tileset/edit", payload, "Editing the tileset", "editing the tileset");
    }

    private IEnumerator RunTilesetJob(string endpoint, Dictionary<string, object> payload, string progressLabel, string action)
    {
        var job = new EditorHttpResult();
        yield return RunApiJob(endpoint, payload, progressLabel, job);
        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError(action, job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Tileset Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            var tileset = JsonConvert.DeserializeObject<TilesetResult>(job.Body);
            if (tileset != null && !string.IsNullOrEmpty(tileset.AtlasUrl))
            {
                currentTileset = tileset;
                statusMessage = "Tileset ready: save it to your project.";
            }
            else
            {
                statusMessage = "The tileset response contained no atlas.";
                EditorUtility.DisplayDialog("Tileset Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the tileset: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Tileset Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    // <atlas>.tiles.json next to the saved atlas: what an autotile or Rule Tile setup is built from.
    private void SaveTilesetLayout(TilesetResult tileset, string atlasPath)
    {
        try
        {
            var layout = new JObject
            {
                ["atlas"] = Path.GetFileName(atlasPath),
                ["grid"] = tileset.Grid,
                ["kind"] = tileset.Kind,
                ["tile_width"] = tileset.TileWidth,
                ["tile_height"] = tileset.TileHeight,
                ["columns"] = 4,
                ["rows"] = 4,
                ["transparent"] = tileset.Transparent,
                ["tiles"] = tileset.Tiles ?? new JArray()
            };
            string path = Path.Combine(Path.GetDirectoryName(atlasPath) ?? "", Path.GetFileNameWithoutExtension(atlasPath) + ".tiles.json");
            File.WriteAllText(path, layout.ToString(Formatting.Indented));
            if (path.StartsWith(Application.dataPath)) AssetDatabase.Refresh();
            Debug.Log($"[LudoAIPlugin] Tileset layout saved to: {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to save the tileset layout: {e.Message}");
            EditorUtility.DisplayDialog("Save Error", $"The atlas was saved, but its tile layout could not be: {e.Message}", "OK");
        }
    }
    private void DrawGenerateImageUI()
    {
        GUILayout.Label("Generate Sprite", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label("Image Description:");
        imagePrompt = EditorGUILayout.TextArea(imagePrompt, GUILayout.Height(60));

        GUILayout.Space(10);

        // Image Type dropdown
        int imageTypeIndex = System.Array.IndexOf(imageTypeOptions, imageType);
        imageTypeIndex = EditorGUILayout.Popup("Image Type:", imageTypeIndex, imageTypeOptions);
        imageType = imageTypeOptions[imageTypeIndex];

        // Art Style dropdown (a style kept from an older build under a renamed id keeps its look)
        imageArtStyle = CurrentArtStyle(imageArtStyle);
        int artStyleIndex = System.Array.IndexOf(artStyleOptions, imageArtStyle);
        if (artStyleIndex < 0) artStyleIndex = 0;
        artStyleIndex = EditorGUILayout.Popup("Art Style:", artStyleIndex, artStyleOptions);
        imageArtStyle = artStyleOptions[artStyleIndex];

        // Perspective dropdown
        int perspectiveIndex = System.Array.IndexOf(perspectiveOptions, imagePerspective);
        perspectiveIndex = EditorGUILayout.Popup("Perspective:", perspectiveIndex, perspectiveOptions);
        imagePerspective = perspectiveOptions[perspectiveIndex];

        // Aspect Ratio dropdown
        int aspectRatioIndex = System.Array.IndexOf(aspectRatioOptions, imageAspectRatio);
        aspectRatioIndex = EditorGUILayout.Popup("Aspect Ratio:", aspectRatioIndex, aspectRatioLabels);
        imageAspectRatio = aspectRatioOptions[aspectRatioIndex];

        GUILayout.Space(10);

        // Number of images slider
        GUILayout.Label($"Number of Images: {imageCount}");
        imageCount = (int)EditorGUILayout.Slider(imageCount, 1, 8);

        GUILayout.Space(10);

        imageAugmentPrompt = EditorGUILayout.Toggle("Augment Prompt", imageAugmentPrompt);
        imageSaveNormals = EditorGUILayout.Toggle("Normal Map", imageSaveNormals);
        if (imageSaveNormals)
        {
            GUILayout.Label(NormalMapHint("Free."), EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(imagePrompt);
        if (GUILayout.Button("Generate Image(s)", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating image(s)...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateImage());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        // Display generated images
        if (generatedImages.Count > 0)
        {
            GUILayout.Label($"Generated Images ({generatedImages.Count}):", EditorStyles.boldLabel);
            
            imagesScrollPosition = GUILayout.BeginScrollView(imagesScrollPosition, GUILayout.Height(300));
            
            for (int i = 0; i < generatedImages.Count; i++)
            {
                GeneratedImage image = generatedImages[i];
                
                GUILayout.BeginVertical("box");
                GUILayout.BeginHorizontal();
                
                // Display preview if available
                if (imagePreviewCache.ContainsKey(image.Url))
                {
                    Texture2D preview = imagePreviewCache[image.Url];
                    GUILayout.Label(preview, GUILayout.Width(100), GUILayout.Height(100));
                }
                else
                {
                    GUILayout.Label("Loading...", GUILayout.Width(100), GUILayout.Height(100));
                }

                GUILayout.BeginVertical();
                GUILayout.Label($"Size: {image.Width}x{image.Height}", EditorStyles.miniLabel);
                if (!string.IsNullOrEmpty(image.NormalMapUrl)) GUILayout.Label("With normal map (saved next to it)", EditorStyles.miniLabel);
                
                if (GUILayout.Button("Save to File", GUILayout.Height(25)))
                {
                    SaveImageToFile(image);
                }
                
                if (GUILayout.Button("Select", GUILayout.Height(25)))
                {
                    selectedImage = image;
                    // Also update selectedSprite for backwards compatibility with Animate Sprite tab
                    selectedSprite = new GeneratedSprite
                    {
                        Id = System.Guid.NewGuid().ToString(),
                        Prompt = imagePrompt,
                        OriginalPrompt = imagePrompt,
                        Image = new SpriteImage
                        {
                            Url = image.Url,
                            Width = image.Width,
                            Height = image.Height,
                            Prompt = imagePrompt
                        }
                    };
                    statusMessage = "Sprite selected. Go to 'Animate Sprite' to animate it.";
                }

                // Known once the preview has loaded; an image at the cap or above cannot be upscaled.
                bool tooLarge = !CanUpscale(image.Width, image.Height);
                GUI.enabled = !tooLarge;
                if (GUILayout.Button(tooLarge ? "Too large to upscale" : "Upscale", GUILayout.Height(25)))
                {
                    UseForUpscale(image.Url, image.Width, image.Height);
                }
                GUI.enabled = true;
                if (GUILayout.Button("Edit", GUILayout.Height(25)))
                {
                    UseForEdit(image.Url, image.Width, image.Height);
                }
                if (GUILayout.Button("Video from Audio", GUILayout.Height(25)))
                {
                    UseAsVideoFirstFrame(image.Url);
                }
                GUILayout.EndVertical();
                
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                
                GUILayout.Space(5);
            }
            
            GUILayout.EndScrollView();
        }
    }

    // ============================
    // ===== EDIT SPRITESHEET =====
    // ============================

    private void UseForSpritesheetEdit(string url, float sourceDuration = 0f)
    {
        editSheetUrl = url ?? "";
        editSheetSourceDuration = sourceDuration;
        currentEditedSheet = null;
        currentSpriteTab = SpriteTabState.EditSpritesheet;
        statusMessage = "Spritesheet ready to edit.";
    }

    private static int KeepOnOffPopup(string label, int value, string[] labels)
    {
        return EditorGUILayout.Popup(label, Math.Max(0, Math.Min(2, value)), labels);
    }

    private string EditSheetCostLabel()
    {
        if (editSheetMode != "prompt") return "1 credit per second of the source's video";
        if (editSheetModel == "griffin-hd") return "15 credits";
        float rate = editSheetModel == "ignis" ? 1.5f : 3f;
        if (editSheetDuration <= 0f) return $"{rate.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} credits/s for the source's length";
        return FormatCredits((float)(Math.Floor(rate * editSheetDuration * 10.0 + 0.5) / 10.0));
    }

    private void DrawEditSpritesheetUI()
    {
        editSheetScrollPosition = GUILayout.BeginScrollView(editSheetScrollPosition);

        GUILayout.Label("Edit Spritesheet", EditorStyles.boldLabel);
        GUILayout.Label("Edit a spritesheet you generated in the last 7 days (Animate Sprite, or an earlier edit). Edit the original rather than an edit's result: apart from Fix Loop every edit re-renders the whole animation, so colours and detail drift with each pass. If an edit did not work, retry from the original.", EditorStyles.helpBox);
        GUILayout.Space(5);

        GUILayout.Label("Spritesheet URL:");
        string pastedSheet = EditorGUILayout.TextField(editSheetUrl);
        if (pastedSheet != editSheetUrl)
        {
            editSheetUrl = pastedSheet;
            editSheetSourceDuration = 0f; // a pasted sheet's length is not known here
        }
        if (currentSpritesheet != null && !string.IsNullOrEmpty(currentSpritesheet.SpriteSheetB64) && currentSpritesheet.SpriteSheetB64 != editSheetUrl)
        {
            if (GUILayout.Button("Use the Animate Sprite Result", GUILayout.Height(22)))
            {
                UseForSpritesheetEdit(currentSpritesheet.SpriteSheetB64, currentSpritesheet.Duration);
            }
        }

        GUILayout.Space(10);

        int modeIndex = Array.IndexOf(editSheetModeOptions, editSheetMode);
        if (modeIndex < 0) modeIndex = 0;
        modeIndex = EditorGUILayout.Popup("Edit:", modeIndex, editSheetModeLabels);
        editSheetMode = editSheetModeOptions[modeIndex];
        GUILayout.Label(editSheetModeHints[modeIndex], EditorStyles.helpBox);

        bool takesPrompt = editSheetMode == "prompt" || editSheetMode == "outpaint";
        bool ready = !isProcessing && !string.IsNullOrWhiteSpace(editSheetUrl);
        if (takesPrompt)
        {
            GUILayout.Label(editSheetMode == "prompt" ? "Change:" : "Change (optional):");
            editSheetPrompt = EditorGUILayout.TextArea(editSheetPrompt, GUILayout.Height(45));
            if (editSheetMode == "prompt") ready &= !string.IsNullOrWhiteSpace(editSheetPrompt);

            GUILayout.Label($"Reference Images (optional, up to {EditSheetMaxImages}; two, at most three, work best):");
            int remove = -1;
            bool canAddImage = editSheetImages.Count < EditSheetMaxImages; // fixed for this event's layout
            for (int i = 0; i < editSheetImages.Count; i++)
            {
                GUILayout.BeginHorizontal();
                string shown = editSheetImages[i].StartsWith("data:") ? "(image from the project)" : editSheetImages[i];
                GUILayout.Label($"{i + 1}. {shown}", EditorStyles.miniLabel);
                if (GUILayout.Button("Remove", GUILayout.Width(70))) remove = i;
                GUILayout.EndHorizontal();
            }
            if (remove >= 0) editSheetImages.RemoveAt(remove);
            if (canAddImage)
            {
                GUILayout.BeginHorizontal();
                editSheetImageInput = EditorGUILayout.TextField(editSheetImageInput);
                GUI.enabled = !string.IsNullOrWhiteSpace(editSheetImageInput);
                if (GUILayout.Button("Add", GUILayout.Width(50)))
                {
                    editSheetImages.Add(editSheetImageInput.Trim());
                    editSheetImageInput = "";
                }
                GUI.enabled = true;
                if (GUILayout.Button("Select from Project", GUILayout.Width(140)))
                {
                    string path = EditorUtility.OpenFilePanel("Select Reference Image", "Assets", "png,jpg,jpeg,webp");
                    if (!string.IsNullOrEmpty(path))
                    {
                        int w, h;
                        string dataUri = LoadImageFileUnchangedAsDataUri(path, out w, out h);
                        if (!string.IsNullOrEmpty(dataUri)) editSheetImages.Add(dataUri);
                    }
                }
                GUILayout.EndHorizontal();
            }
        }

        GUILayout.Space(5);

        if (editSheetMode == "prompt")
        {
            int modelIndex = Array.IndexOf(editSheetModelOptions, editSheetModel);
            if (modelIndex < 0) modelIndex = 0;
            modelIndex = EditorGUILayout.Popup("Model:", modelIndex, editSheetModelLabels);
            editSheetModel = editSheetModelOptions[modelIndex];
            GUILayout.Label(editSheetModelHints[modelIndex], EditorStyles.miniLabel);

            // Duration: one of the model's own, or the source's when the model takes that
            // length. The server sends a left-out duration on unchecked, so "keep" is only
            // offered when it is known to fit (Ignis takes every length a sheet can have).
            float[] durations = spritesheetModelDurations[editSheetModel];
            bool keepFits = editSheetSourceDuration > 0f
                ? Array.Exists(durations, d => Math.Abs(d - editSheetSourceDuration) < 0.01f)
                : editSheetModel == "ignis";
            var durationLabels = new List<string>();
            if (keepFits) durationLabels.Add("Keep the source's");
            foreach (var d in durations) durationLabels.Add(d.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s");
            int offset = keepFits ? 1 : 0;
            int durationIndex = Array.IndexOf(durations, editSheetDuration) + offset;
            if (durationIndex < 0) durationIndex = 0; // keep, or the model's first length
            durationIndex = EditorGUILayout.Popup("Duration:", durationIndex, durationLabels.ToArray());
            editSheetDuration = keepFits && durationIndex == 0 ? 0f : durations[durationIndex - offset];
        }
        else if (editSheetMode == "improve")
        {
            GUILayout.Label("Only for a sheet generated with the legacy Hydra (not one improved, loop-fixed or outpainted after an improve); it runs on Hydra.", EditorStyles.miniLabel);
        }

        GUILayout.Space(5);

        var frameLabels = new List<string> { "Keep the source's" };
        foreach (var f in frameOptions) frameLabels.Add(f.ToString());
        int frameIndex = Array.IndexOf(frameOptions, editSheetFrames) + 1;
        frameIndex = EditorGUILayout.Popup("Frames:", frameIndex, frameLabels.ToArray());
        editSheetFrames = frameIndex == 0 ? 0 : frameOptions[frameIndex - 1];

        var sizeLabels = new List<string> { "Keep the source's" };
        sizeLabels.AddRange(transferFrameSizeLabels);
        int sizeIndex = Array.IndexOf(transferFrameSizeOptions, editSheetFrameSize) + 1;
        sizeIndex = EditorGUILayout.Popup("Frame Size:", sizeIndex, sizeLabels.ToArray());
        editSheetFrameSize = sizeIndex == 0 ? int.MinValue : transferFrameSizeOptions[sizeIndex - 1];

        editSheetCrop = KeepOnOffPopup("Crop to Content:", editSheetCrop, keepOnOffLabels);
        editSheetLoop = EditorGUILayout.Toggle("Loop Animation", editSheetLoop);
        editSheetPixelGrid = KeepOnOffPopup("Use Pixel Grid:", editSheetPixelGrid, keepOnOffLabels);

        var snapOptions = new List<string> { "keep" };
        snapOptions.AddRange(snapColorsOptions);
        var snapLabels = new List<string> { "Keep the source's" };
        snapLabels.AddRange(snapColorsLabels);
        int snapIndex = Math.Max(0, snapOptions.IndexOf(editSheetSnapColors));
        snapIndex = EditorGUILayout.Popup("Snap Colors (pixel art):", snapIndex, snapLabels.ToArray());
        editSheetSnapColors = snapOptions[snapIndex];

        editSheetGif = EditorGUILayout.Toggle("Also create a GIF", editSheetGif);
        editSheetSaveNormals = EditorGUILayout.Toggle("Normal Map", editSheetSaveNormals);
        if (editSheetSaveNormals) GUILayout.Label(NormalMapHint("0.5 credits on top of the edit."), EditorStyles.helpBox);

        GUILayout.Space(10);

        GUI.enabled = ready;
        if (GUILayout.Button($"Edit Spritesheet ({EditSheetCostLabel()})", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Editing spritesheet...";
            EditorCoroutineUtility.StartCoroutineOwnerless(EditSpritesheet());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentEditedSheet != null)
        {
            GUILayout.Label("Edited Spritesheet:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            Texture2D preview = RemoteTexture(currentEditedSheet.SpriteSheetB64);
            if (preview != null) GUILayout.Label(preview, GUILayout.Width(400), GUILayout.Height(200));
            GUILayout.Label($"Frames: {currentEditedSheet.NumFrames}");
            if (!string.IsNullOrEmpty(currentEditedSheet.NormalMapUrl)) GUILayout.Label("With normal map (saved next to the spritesheet)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Spritesheet", GUILayout.Height(30)))
            {
                SaveSpritesheetToFile(currentEditedSheet);
            }
            if (!string.IsNullOrEmpty(currentEditedSheet.GifB64) && GUILayout.Button("Save GIF Preview", GUILayout.Height(30)))
            {
                SaveGifToFile(currentEditedSheet);
            }
            if (!string.IsNullOrEmpty(currentEditedSheet.AudioUrl) && GUILayout.Button("Save Sound Effect", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(new GeneratedAudio { Url = currentEditedSheet.AudioUrl }, "SpriteSound");
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
    }

    private IEnumerator EditSpritesheet()
    {
        bool takesPrompt = editSheetMode == "prompt" || editSheetMode == "outpaint";
        var payload = new Dictionary<string, object>
        {
            ["spritesheet_url"] = editSheetUrl.Trim(),
            ["edit_mode"] = editSheetMode,
            ["loop"] = editSheetLoop
        };
        if (takesPrompt && !string.IsNullOrWhiteSpace(editSheetPrompt)) payload["prompt"] = editSheetPrompt.Trim();
        if (takesPrompt && editSheetImages.Count > 0) payload["images"] = new List<string>(editSheetImages);
        // The model and duration only matter to a prompt edit; the fixes run their own pipeline.
        if (editSheetMode == "prompt")
        {
            payload["model"] = editSheetModel;
            if (editSheetDuration > 0f) payload["duration"] = editSheetDuration;
        }
        if (editSheetFrames > 0) payload["frames"] = editSheetFrames;
        if (editSheetFrameSize != int.MinValue) payload["frame_size"] = editSheetFrameSize;
        if (editSheetCrop != 0) payload["crop"] = editSheetCrop == 1;
        if (editSheetPixelGrid != 0) payload["use_pixel_grid"] = editSheetPixelGrid == 1;
        if (editSheetSnapColors != "keep") payload["snap_colors"] = editSheetSnapColors;
        if (editSheetGif) payload["gif"] = true;
        if (editSheetSaveNormals) payload["save_normals"] = true;

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/sprite/edit", payload, "Editing spritesheet", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("editing the spritesheet", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Edit Spritesheet Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }
        try
        {
            var edited = JsonConvert.DeserializeObject<AnimatedSpriteResponse>(job.Body);
            if (edited != null && !string.IsNullOrEmpty(edited.SpritesheetUrl))
            {
                currentEditedSheet = new GeneratedSpritesheet
                {
                    SpriteSheetB64 = edited.SpritesheetUrl,
                    Video = new VideoInfo { Url = edited.VideoUrl },
                    GifB64 = edited.GifUrl,
                    AudioUrl = edited.AudioUrl,
                    NormalMapUrl = edited.NormalMapUrl,
                    NumFrames = edited.NumFrames,
                    Loop = editSheetLoop,
                    Duration = edited.Duration
                };
                statusMessage = "Spritesheet edited. The original is kept.";
            }
            else
            {
                statusMessage = "The edit came back with no spritesheet.";
                EditorUtility.DisplayDialog("Edit Spritesheet Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the edited spritesheet: {e.Message}";
            EditorUtility.DisplayDialog("Edit Spritesheet Error", statusMessage, "OK");
        }
        isProcessing = false;
    }

    private void DrawImageToSpritesheetUI()
    {
        spritesheetScrollPosition = GUILayout.BeginScrollView(spritesheetScrollPosition);

        GUILayout.Label("Animate Sprite", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label("Initial Image URL:");
        spritesheetInitialImageUrl = EditorGUILayout.TextField(spritesheetInitialImageUrl);

        GUILayout.Space(5);

        if (selectedSprite != null && selectedSprite.Image != null)
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label($"Selected sprite: {selectedSprite.OriginalPrompt}", EditorStyles.helpBox);
            if (GUILayout.Button("Use Selected Sprite", GUILayout.Height(30)))
            {
                spritesheetInitialImageUrl = selectedSprite.Image.Url;
                statusMessage = "Using selected sprite URL";
            }
            GUILayout.EndVertical();
        }
        else if (selectedImage != null)
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label("Selected image ready to use", EditorStyles.helpBox);
            if (GUILayout.Button("Use Selected Image", GUILayout.Height(30)))
            {
                spritesheetInitialImageUrl = selectedImage.Url;
                statusMessage = "Using selected image URL";
            }
            GUILayout.EndVertical();
        }
        else
        {
            GUILayout.Label("No sprite/image selected. Generate one first or enter URL above.", EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        int spriteSourceIndex = Array.IndexOf(animationSourceOptions, spritesheetSource);
        if (spriteSourceIndex < 0) spriteSourceIndex = 0;
        spriteSourceIndex = EditorGUILayout.Popup("Animation:", spriteSourceIndex, animationSourceLabels);
        spritesheetSource = animationSourceOptions[spriteSourceIndex];
        // An Animation Clip or one of My Animations is played on the sprite from a camera view
        // (transfer-motion), with its own models, rates and sheet options.
        bool fromClip = spritesheetSource != "prompt";
        bool sourceReady;

        GUILayout.Space(5);

        if (!fromClip)
        {
            GUILayout.Label("Motion Description:");
            spritesheetMotionHint = EditorGUILayout.TextField(spritesheetMotionHint);
            sourceReady = !string.IsNullOrEmpty(spritesheetMotionHint);
        }
        else
        {
            if (spritesheetSource == "preset")
            {
                DrawAnimationClipPicker(ref spritesheetPresetCategory, ref spritesheetPresetId);
                sourceReady = !string.IsNullOrEmpty(spritesheetPresetId);
            }
            else
            {
                DrawMyAnimationPicker(ref spritesheetMyAnimationId, id => spritesheetMyAnimationId = id);
                sourceReady = MyAnimationExists(spritesheetMyAnimationId);
            }
            spritesheetMirror = DrawMirrorToggle(spritesheetMirror);

            int viewIndex = Array.IndexOf(directionalPerspectiveOptions, spritesheetClipPerspective);
            if (viewIndex < 0) viewIndex = 0;
            viewIndex = EditorGUILayout.Popup("Camera Height:", viewIndex, directionalPerspectiveLabels);
            spritesheetClipPerspective = directionalPerspectiveOptions[viewIndex];
            int directionIndex = Array.IndexOf(directionalDirectionOptions, spritesheetClipDirection);
            if (directionIndex < 0) directionIndex = 0;
            directionIndex = EditorGUILayout.Popup("Camera Direction:", directionIndex, directionalDirectionOptions);
            spritesheetClipDirection = directionalDirectionOptions[directionIndex];
            GUILayout.Label("Pick the view your sprite is drawn from: the camera height, and where the camera stands around a character facing S.", EditorStyles.helpBox);

            GUILayout.Label("Extra Instructions (optional, e.g. \"keep the cape still\"):");
            spritesheetClipPrompt = EditorGUILayout.TextField(spritesheetClipPrompt);
        }

        GUILayout.Space(5);

        spritesheetLoop = EditorGUILayout.Toggle("Loop Animation", spritesheetLoop);
        spritesheetCrop = EditorGUILayout.Toggle("Crop to Content", spritesheetCrop);
        spritesheetUsePixelGrid = EditorGUILayout.Toggle("Use Pixel Grid", spritesheetUsePixelGrid);
        if (!spritesheetUsePixelGrid)
        {
            GUILayout.Label("Off packs the sheet as ordinary art, for when a detected pixel grid is wrong for your sprite (a smooth sprite coming back as coarse blocks). Ignis Pixel always uses its grid.", EditorStyles.helpBox);
        }
        int snapIndex = Array.IndexOf(snapColorsOptions, spritesheetSnapColors);
        if (snapIndex < 0) snapIndex = 0;
        snapIndex = EditorGUILayout.Popup("Snap Colors (pixel art):", snapIndex, snapColorsLabels);
        spritesheetSnapColors = snapColorsOptions[snapIndex];
        GUILayout.Label("Pixel-art sheets only: " + snapColorsHints[snapIndex], EditorStyles.miniLabel);

        GUILayout.Space(5);

        // Frames dropdown with predefined options
        GUILayout.Label("Frames:");
        int currentFrameIndex = Array.IndexOf(frameOptions, spritesheetFrames);
        if (currentFrameIndex < 0) currentFrameIndex = 1; // Default to 9 frames
        currentFrameIndex = EditorGUILayout.Popup(currentFrameIndex, Array.ConvertAll(frameOptions, x => x.ToString()));
        spritesheetFrames = frameOptions[currentFrameIndex];

        // Frame Size dropdown with predefined options (no AI upscale or input match from a clip)
        GUILayout.Label("Frame Size:");
        int[] sizeOptions = fromClip ? transferFrameSizeOptions : frameSizeOptions;
        string[] sizeLabels = fromClip ? transferFrameSizeLabels : frameSizeLabels;
        int currentFrameSizeIndex = Array.IndexOf(sizeOptions, spritesheetFrameSize);
        if (currentFrameSizeIndex < 0) currentFrameSizeIndex = Array.IndexOf(sizeOptions, 256);
        currentFrameSizeIndex = EditorGUILayout.Popup(currentFrameSizeIndex, sizeLabels);
        spritesheetFrameSize = sizeOptions[currentFrameSizeIndex];

        GUILayout.Space(5);

        // Margin Mode dropdown (a clip has no Auto)
        GUILayout.Label("Margin Mode:");
        string marginMode;
        if (fromClip)
        {
            int transferMarginIndex = Array.IndexOf(transferMarginModeOptions, transferMarginMode);
            if (transferMarginIndex < 0) transferMarginIndex = 0;
            transferMarginIndex = EditorGUILayout.Popup(transferMarginIndex, transferMarginModeLabels);
            transferMarginMode = transferMarginModeOptions[transferMarginIndex];
            marginMode = transferMarginMode;
        }
        else
        {
            int marginModeIndex = Array.IndexOf(marginModeOptions, spritesheetMarginMode);
            if (marginModeIndex < 0) marginModeIndex = 0; // Default to auto
            marginModeIndex = EditorGUILayout.Popup(marginModeIndex, marginModeLabels);
            spritesheetMarginMode = marginModeOptions[marginModeIndex];
            marginMode = spritesheetMarginMode;
        }

        // Margin sliders (as a ratio of the sprite size) only in manual mode
        if (marginMode == "manual")
        {
            spritesheetMarginHorizontal = EditorGUILayout.Slider("Horizontal Margin", spritesheetMarginHorizontal, 0f, 1f);
            spritesheetMarginVertical = EditorGUILayout.Slider("Vertical Margin", spritesheetMarginVertical, 0f, 1f);
        }

        GUILayout.Space(5);

        // Model selection, and its durations
        GUILayout.Label("Animation Model:");
        if (fromClip)
        {
            int transferModelIndex = Array.IndexOf(transferModelOptions, transferModel);
            if (transferModelIndex < 0) transferModelIndex = 0;
            transferModelIndex = EditorGUILayout.Popup(transferModelIndex, transferModelLabels);
            transferModel = transferModelOptions[transferModelIndex];
            EditorGUILayout.LabelField(transferModelHints[transferModelIndex], EditorStyles.helpBox);
        }
        else
        {
            int modelIndex = Array.IndexOf(spritesheetModelOptions, spritesheetModel);
            if (modelIndex < 0) modelIndex = 0; // Default to hydra-2
            modelIndex = EditorGUILayout.Popup(modelIndex, spritesheetModelLabels);
            spritesheetModel = spritesheetModelOptions[modelIndex];
            EditorGUILayout.LabelField(spritesheetModelHints[modelIndex], EditorStyles.helpBox);
        }

        GUILayout.Space(5);

        // Duration: each model offers its own set (the same sets from a clip)
        GUILayout.Label("Duration (seconds):");
        float[] durations = spritesheetModelDurations[fromClip ? transferModel : spritesheetModel];
        float currentDuration = fromClip ? transferDuration : spritesheetDuration;
        int durationIndex = Array.IndexOf(durations, currentDuration);
        if (durationIndex < 0) durationIndex = 0;
        durationIndex = EditorGUILayout.Popup(durationIndex, Array.ConvertAll(durations, d => d.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s"));
        if (fromClip) transferDuration = durations[durationIndex];
        else spritesheetDuration = durations[durationIndex];

        GUILayout.Space(5);

        if (!fromClip)
        {
            // Image Type dropdown
            GUILayout.Label("Image Type:");
            int imageTypeIndex = Array.IndexOf(spritesheetImageTypeOptions, spritesheetImageType);
            if (imageTypeIndex < 0) imageTypeIndex = 0; // Default to sprite
            imageTypeIndex = EditorGUILayout.Popup(imageTypeIndex, spritesheetImageTypeOptions);
            spritesheetImageType = spritesheetImageTypeOptions[imageTypeIndex];

            GUILayout.Space(5);
        }

        spritesheetGif = EditorGUILayout.Toggle("Also create a GIF", spritesheetGif);
        spritesheetSaveNormals = EditorGUILayout.Toggle("Normal Map", spritesheetSaveNormals);
        if (spritesheetSaveNormals)
        {
            GUILayout.Label(NormalMapHint("0.5 credits on top of the animation. It lines up with the sheet frame for frame."), EditorStyles.helpBox);
        }

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(spritesheetInitialImageUrl) && sourceReady;
        if (GUILayout.Button("Animate Sprite", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Animating sprite...";
            EditorCoroutineUtility.StartCoroutineOwnerless(ImageToSpritesheet());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        // Display current spritesheet
        if (currentSpritesheet != null)
        {
            GUILayout.Label("Generated Spritesheet:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");

            if (spritesheetPreviewTexture != null)
            {
                GUILayout.Label(spritesheetPreviewTexture, GUILayout.Width(400), GUILayout.Height(200));
            }

            GUILayout.Label($"Frames: {currentSpritesheet.NumFrames}");
            GUILayout.Label($"Frame Size: {currentSpritesheet.TargetFrameSize}");
            GUILayout.Label($"Loop: {currentSpritesheet.Loop}");
            if (!string.IsNullOrEmpty(currentSpritesheet.NormalMapUrl)) GUILayout.Label("With normal map (saved next to the spritesheet)");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Spritesheet", GUILayout.Height(30)))
            {
                SaveSpritesheetToFile(currentSpritesheet);
            }
            if (!string.IsNullOrEmpty(currentSpritesheet.GifB64) && GUILayout.Button("Save GIF Preview", GUILayout.Height(30)))
            {
                SaveGifToFile(currentSpritesheet);
            }
            if (!string.IsNullOrEmpty(currentSpritesheet.AudioUrl) && GUILayout.Button("Save Sound Effect", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(new GeneratedAudio { Url = currentSpritesheet.AudioUrl }, "SpriteSound");
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Edit This Spritesheet (prompt, outpaint, fix loop, improve)", GUILayout.Height(24)))
            {
                UseForSpritesheetEdit(currentSpritesheet.SpriteSheetB64, currentSpritesheet.Duration);
            }

            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
    }
    // ============================
    // ======= AUDIO TAB UI =======
    // ============================

    private void DrawAudioTab()
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.SoundEffect, "Sound Effect", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.SoundEffect;
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.Music, "Music", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.Music;
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.Ambiance, "Ambiance", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.Ambiance;
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.Voice, "Voice", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.Voice;
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.Speech, "Speech (Clone)", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.Speech;
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.SpeechPreset, "Speech (Preset)", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.SpeechPreset;
        if (GUILayout.Toggle(currentAudioTab == AudioTabState.FromSample, "From a Sample", EditorStyles.toolbarButton))
            currentAudioTab = AudioTabState.FromSample;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        switch (currentAudioTab)
        {
            case AudioTabState.SoundEffect:
                DrawSoundEffectUI();
                break;
            case AudioTabState.Music:
                DrawMusicUI();
                break;
            case AudioTabState.Ambiance:
                DrawAmbianceUI();
                break;
            case AudioTabState.Voice:
                DrawVoiceUI();
                break;
            case AudioTabState.Speech:
                DrawSpeechUI();
                break;
            case AudioTabState.SpeechPreset:
                DrawSpeechPresetUI();
                break;
            case AudioTabState.FromSample:
                DrawFromSampleUI();
                break;
        }
    }

    private void DrawSoundEffectUI()
    {
        GUILayout.Label("Generate Sound Effect", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label("Description:");
        soundEffectDescription = EditorGUILayout.TextArea(soundEffectDescription, GUILayout.Height(60));

        GUILayout.Space(10);

        GUILayout.Label($"Duration (seconds, 0 = auto): {soundEffectDuration:F1}");
        soundEffectDuration = EditorGUILayout.Slider(soundEffectDuration, 0f, SoundEffectMaxSeconds);
        GUILayout.Label(soundEffectDuration > 0f
            ? $"0.2 credits per second generated, at least 1 credit: up to {FormatCredits(AudioCredits(soundEffectDuration * SoundEffectCreditsPerSecond, 1f))}."
            : "0.2 credits per second generated, at least 1 credit. Auto is billed on the length it makes.", EditorStyles.miniLabel);

        GUILayout.Space(10);

        soundEffectAugment = EditorGUILayout.Toggle("Augment Prompt", soundEffectAugment);
        soundEffectLoop = EditorGUILayout.Toggle("Loop", soundEffectLoop);
        if (soundEffectLoop) GUILayout.Label("Generate a sound effect that loops seamlessly.", EditorStyles.helpBox);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(soundEffectDescription);
        if (GUILayout.Button("Generate Sound Effect", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating sound effect...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateSoundEffect());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentSoundEffect != null)
        {
            GUILayout.Label("Generated Sound Effect:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentSoundEffect.Url}");
            if (GUILayout.Button("Save Sound Effect", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentSoundEffect, "SoundEffect");
            }
            if (GUILayout.Button("Use as Sample (Remix, Extend, Same Style)", GUILayout.Height(24)))
            {
                UseAsSample(currentSoundEffect.Url);
            }
            DrawVideoFromSoundButton(currentSoundEffect);
            GUILayout.EndVertical();
        }
    }

    private void DrawAmbianceUI()
    {
        GUILayout.Label("Generate Ambiance", EditorStyles.boldLabel);
        GUILayout.Label("A continuous background soundscape that loops (\"windy forest at dusk\", \"busy tavern interior\"). For short discrete sounds use Sound Effect; for a musical piece, Music.", EditorStyles.helpBox);
        GUILayout.Space(5);

        GUILayout.Label("Description:");
        ambianceDescription = EditorGUILayout.TextArea(ambianceDescription, GUILayout.Height(60));

        GUILayout.Space(10);

        GUILayout.Label($"Duration (seconds, 0 = auto): {ambianceDuration:F1}");
        ambianceDuration = EditorGUILayout.Slider(ambianceDuration, 0f, AmbianceMaxSeconds);
        GUILayout.Label(ambianceDuration > 0f
            ? $"0.2 credits per second generated, at least 1 credit: up to {FormatCredits(AudioCredits(ambianceDuration * SoundEffectCreditsPerSecond, 1f))}."
            : $"0.2 credits per second generated, at least 1 credit. Auto holds {FormatCredits(AudioCredits(AmbianceMaxSeconds * SoundEffectCreditsPerSecond, 1f))} and is billed on the length it makes.", EditorStyles.miniLabel);

        GUILayout.Space(10);

        ambianceAugment = EditorGUILayout.Toggle("Augment Prompt", ambianceAugment);
        ambianceLoop = EditorGUILayout.Toggle("Loop", ambianceLoop);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(ambianceDescription);
        if (GUILayout.Button("Generate Ambiance", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating ambiance...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateAmbiance());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentAmbiance != null)
        {
            GUILayout.Label("Generated Ambiance:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentAmbiance.Url}");
            if (GUILayout.Button("Save Ambiance", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentAmbiance, "Ambiance");
            }
            if (GUILayout.Button("Use as Sample (Remix, Extend, Same Style)", GUILayout.Height(24)))
            {
                UseAsSample(currentAmbiance.Url);
            }
            GUILayout.EndVertical();
        }
    }

    private IEnumerator CreateAmbiance()
    {
        if (!ValidateRequired(ambianceDescription, "Ambiance description") ||
            !ValidateRange(ambianceDuration, 0, AmbianceMaxSeconds, "Ambiance duration"))
        {
            isProcessing = false;
            yield break;
        }
        var requestData = new Dictionary<string, object>
        {
            ["description"] = ambianceDescription.Trim(),
            ["duration"] = ambianceDuration,
            ["loop"] = ambianceLoop,
            ["augment_prompt"] = ambianceAugment
        };
        yield return GenerateAudio("/audio/ambiance", requestData, "ambiance", "Ambiance", audio => currentAmbiance = audio);
    }

    private void DrawMusicUI()
    {
        GUILayout.Label("Generate Music", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label("Description:");
        musicDescription = EditorGUILayout.TextArea(musicDescription, GUILayout.Height(60));

        GUILayout.Space(10);

        GUILayout.Label("Lyrics (optional):");
        musicLyrics = EditorGUILayout.TextArea(musicLyrics, GUILayout.Height(80));

        GUILayout.Space(10);

        int[] musicDurations = MusicDurationOptions();
        int musicDurationIndex = Array.IndexOf(musicDurations, musicDuration);
        if (musicDurationIndex < 0) musicDurationIndex = 0;
        musicDurationIndex = EditorGUILayout.Popup("Duration:", musicDurationIndex, Array.ConvertAll(musicDurations, d => d == 0 ? "Auto" : (d % 60 == 0 ? $"{d / 60} min" : (d > 60 ? $"{d / 60} min {d % 60} s" : $"{d} s"))));
        musicDuration = musicDurations[musicDurationIndex];
        GUILayout.Label(musicDuration > 0
            ? $"1 credit per minute generated, at least 1 credit: up to {FormatCredits(AudioCredits(musicDuration / 60f, 1f))}."
            : "1 credit per minute generated, at least 1 credit. Auto is billed on the length it makes.", EditorStyles.miniLabel);

        GUILayout.Space(10);

        musicAugment = EditorGUILayout.Toggle("Augment Prompt", musicAugment);
        musicLoop = EditorGUILayout.Toggle("Loop", musicLoop);
        if (musicLoop) GUILayout.Label("Generate music that loops seamlessly.", EditorStyles.helpBox);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(musicDescription);
        if (GUILayout.Button("Generate Music", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating music...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateMusic());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentMusic != null)
        {
            GUILayout.Label("Generated Music:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentMusic.Url}");
            if (GUILayout.Button("Save Music", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentMusic, "Music");
            }
            if (GUILayout.Button("Use as Sample (Remix, Extend, Same Style)", GUILayout.Height(24)))
            {
                UseAsSample(currentMusic.Url);
            }
            GUILayout.EndVertical();
        }
    }

    private void DrawVoiceUI()
    {
        GUILayout.Label("Generate Voice from Description or Character Image (2 credits)", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label(string.IsNullOrEmpty(voiceImage) ? "Voice Description:" : "Voice Description (optional hints, the image drives the voice):");
        voiceDescription = EditorGUILayout.TextArea(voiceDescription, GUILayout.Height(60));

        GUILayout.Space(10);

        // Optional character image: the voice is designed from it
        GUILayout.BeginHorizontal();
        GUILayout.Label("Character Image (optional, URL or Base64):");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string path = EditorUtility.OpenFilePanel("Select Character Image", "Assets", "png,jpg,jpeg,webp");
            if (!string.IsNullOrEmpty(path))
            {
                string dataUri = LoadImageFileAsDataUri(path);
                if (!string.IsNullOrEmpty(dataUri))
                {
                    voiceImage = dataUri;
                    statusMessage = "Character image loaded from project (normalized for API)";
                }
            }
        }
        GUILayout.EndHorizontal();
        voiceImage = EditorGUILayout.TextField(voiceImage);

        GUILayout.Space(10);

        GUILayout.Label($"Text to Speak (max {VoiceTextMax} chars): {voiceText.Length}/{VoiceTextMax}");
        voiceText = EditorGUILayout.TextArea(voiceText, GUILayout.Height(60));
        if (voiceText.Length > VoiceTextMax)
        {
            voiceText = voiceText.Substring(0, VoiceTextMax);
        }

        GUILayout.Space(10);

        int voiceTypeIndex = System.Array.IndexOf(voiceTypeOptions, voiceType);
        voiceTypeIndex = EditorGUILayout.Popup("Voice Type:", voiceTypeIndex, voiceTypeOptions);
        voiceType = voiceTypeOptions[voiceTypeIndex];

        GUILayout.Space(10);

        voiceAugment = EditorGUILayout.Toggle("Augment Prompt", voiceAugment);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && (!string.IsNullOrEmpty(voiceDescription) || !string.IsNullOrEmpty(voiceImage)) && !string.IsNullOrEmpty(voiceText);
        if (GUILayout.Button("Generate Voice", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating voice...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateVoice());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentVoice != null)
        {
            GUILayout.Label("Generated Voice:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentVoice.Url}");
            if (GUILayout.Button("Save Voice", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentVoice, "Voice");
            }
            if (GUILayout.Button("Use as Sample (Remix, Extend, Same Style)", GUILayout.Height(24)))
            {
                UseAsSample(currentVoice.Url, true);
            }
            DrawVideoFromSoundButton(currentVoice);
            GUILayout.EndVertical();
        }
    }

    private void DrawSpeechUI()
    {
        GUILayout.Label("Generate Speech with Voice Cloning", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label($"Text to Speak (max {SpeechTextMax} chars): {speechText.Length}/{SpeechTextMax} · {SpeechCreditsLabel(speechText, SpeechCloneCreditsPer1000Chars)}");
        speechText = EditorGUILayout.TextArea(speechText, GUILayout.Height(80));
        if (speechText.Length > SpeechTextMax)
        {
            speechText = speechText.Substring(0, SpeechTextMax);
        }

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Voice Sample (URL or base64):");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = PickAudioFileAsDataUri("Select Voice Sample");
            if (!string.IsNullOrEmpty(loaded)) speechSample = loaded;
        }
        GUILayout.EndHorizontal();
        speechSample = EditorGUILayout.TextField(speechSample);

        GUILayout.Space(10);

        GUILayout.Label($"Delivery (optional, e.g. \"angry, shouting\", max {DeliveryMax} chars): {speechDelivery.Length}/{DeliveryMax}");
        speechDelivery = EditorGUILayout.TextField(speechDelivery);
        if (speechDelivery.Length > DeliveryMax)
            speechDelivery = speechDelivery.Substring(0, DeliveryMax);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(speechText) && !string.IsNullOrEmpty(speechSample);
        if (GUILayout.Button("Generate Speech", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating speech with voice cloning...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateSpeech());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentSpeech != null)
        {
            GUILayout.Label("Generated Speech:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentSpeech.Url}");
            if (GUILayout.Button("Save Speech", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentSpeech, "Speech");
            }
            if (GUILayout.Button("Use as Sample (Remix, Extend, Same Style)", GUILayout.Height(24)))
            {
                UseAsSample(currentSpeech.Url, true);
            }
            DrawVideoFromSoundButton(currentSpeech);
            GUILayout.EndVertical();
        }
    }

    private void DrawSpeechPresetUI()
    {
        GUILayout.Label("Generate Speech with Preset Voice", EditorStyles.boldLabel);
        GUILayout.Space(5);

        GUILayout.Label($"Text to Speak (max {SpeechTextMax} chars): {speechPresetText.Length}/{SpeechTextMax} · {SpeechCreditsLabel(speechPresetText, SpeechPresetCreditsPer1000Chars)}");
        speechPresetText = EditorGUILayout.TextArea(speechPresetText, GUILayout.Height(80));
        if (speechPresetText.Length > SpeechTextMax)
        {
            speechPresetText = speechPresetText.Substring(0, SpeechTextMax);
        }

        GUILayout.Space(10);

        int voicePresetIndex = System.Array.IndexOf(voicePresetOptions, speechPresetVoiceId);
        voicePresetIndex = EditorGUILayout.Popup("Voice Preset:", voicePresetIndex, voicePresetOptions);
        speechPresetVoiceId = voicePresetOptions[voicePresetIndex];

        GUILayout.Space(10);

        if (IsDescriptiveVoice(speechPresetVoiceId))
        {
            int emotionIndex = System.Array.IndexOf(emotionOptions, speechPresetEmotion);
            emotionIndex = EditorGUILayout.Popup("Emotion:", emotionIndex, emotionOptions);
            speechPresetEmotion = emotionOptions[emotionIndex];
        }
        else
        {
            GUILayout.Label($"Delivery (optional, e.g. \"whispering, out of breath\", max {DeliveryMax} chars): {speechPresetDelivery.Length}/{DeliveryMax}");
            speechPresetDelivery = EditorGUILayout.TextField(speechPresetDelivery);
            if (speechPresetDelivery.Length > DeliveryMax)
                speechPresetDelivery = speechPresetDelivery.Substring(0, DeliveryMax);
        }

        GUILayout.Space(10);

        int languageIndex = System.Array.IndexOf(languageOptions, speechPresetLanguage);
        languageIndex = EditorGUILayout.Popup("Language:", languageIndex, languageOptions);
        speechPresetLanguage = languageOptions[languageIndex];

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(speechPresetText);
        if (GUILayout.Button("Generate Speech", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating speech with preset voice...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateSpeechPreset());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentSpeechPreset != null)
        {
            GUILayout.Label("Generated Speech:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentSpeechPreset.Url}");
            if (GUILayout.Button("Save Speech", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentSpeechPreset, "SpeechPreset");
            }
            if (GUILayout.Button("Use as Sample (Remix, Extend, Same Style)", GUILayout.Height(24)))
            {
                UseAsSample(currentSpeechPreset.Url, true);
            }
            DrawVideoFromSoundButton(currentSpeechPreset);
            GUILayout.EndVertical();
        }
    }

    // ============================
    // ====== AUDIO HELPERS =======
    // ============================

    // A generation's price: rounded to 0.1 credits, at least its minimum.
    private static float AudioCredits(float raw, float min)
    {
        return Mathf.Max(min, (float)(Math.Floor(raw * 10.0 + 0.5) / 10.0));
    }

    private static string FormatCredits(float credits)
    {
        string n = credits.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return credits == 1f ? $"{n} credit" : $"{n} credits";
    }

    private static string SpeechCreditsLabel(string text, float per1000)
    {
        string rate = $"{per1000.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} credits per 1,000 characters";
        if (string.IsNullOrEmpty(text)) return rate + $", at least {FormatCredits(SpeechMinCredits)}";
        return $"{FormatCredits(AudioCredits(text.Length * per1000 / 1000f, SpeechMinCredits))} ({rate})";
    }

    private static int[] MusicDurationOptions()
    {
        var options = new int[MusicMaxSeconds / 10 + 1];
        for (int i = 0; i < options.Length; i++) options[i] = i * 10;
        return options;
    }

    // A voice can only be the sample of Same Style (a song sung in that voice).
    private void UseAsSample(string url, bool isVoice = false)
    {
        sampleInput = url ?? "";
        sampleType = isVoice ? "speech" : "auto"; // a Ludo URL also sends its own type and lyrics
        if (isVoice) sampleMode = "same_style";
        currentTab = TabState.Audio;
        currentAudioTab = AudioTabState.FromSample;
        statusMessage = "Audio loaded as the sample: pick Remix, Extend or Same Style.";
    }

    // An audio file from disk as a data URI (the API takes data:audio/...;base64, up to 15MB).
    private string PickAudioFileAsDataUri(string title)
    {
        string path = EditorUtility.OpenFilePanel(title, "Assets", "mp3,wav,ogg,m4a,flac");
        if (string.IsNullOrEmpty(path)) return null;
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length > MaxUploadBytes)
            {
                statusMessage = "This audio file is larger than 15MB, the most the API takes.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }
            string ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            string mime = ext == "mp3" ? "mpeg" : ext == "m4a" ? "mp4" : ext;
            statusMessage = $"Audio loaded from project ({Path.GetFileName(path)})";
            return $"data:audio/{mime};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception e)
        {
            statusMessage = $"Error loading audio: {e.Message}";
            EditorUtility.DisplayDialog("Error", $"Failed to load audio: {e.Message}", "OK");
            return null;
        }
    }

    private void DrawFromSampleUI()
    {
        GUILayout.Label("Audio from a Sample", EditorStyles.boldLabel);
        GUILayout.Space(5);

        int modeIndex = Array.IndexOf(sampleModeOptions, sampleMode);
        if (modeIndex < 0) modeIndex = 0;
        modeIndex = EditorGUILayout.Popup("Mode:", modeIndex, sampleModeLabels);
        sampleMode = sampleModeOptions[modeIndex];
        GUILayout.Label(sampleModeHints[modeIndex], EditorStyles.helpBox);

        GUILayout.Space(5);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Sample (URL or base64):");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = PickAudioFileAsDataUri("Select Audio Sample");
            if (!string.IsNullOrEmpty(loaded)) sampleInput = loaded;
        }
        GUILayout.EndHorizontal();
        sampleInput = EditorGUILayout.TextField(sampleInput);
        GUILayout.Label("Audio you made on Ludo in the last 30 days (\"Use as Sample\" on a result) brings its type and lyrics along. 15MB at most.", EditorStyles.miniLabel);

        // A voice can only be the sample of Same Style.
        bool voiceAllowed = sampleMode == "same_style";
        if (!voiceAllowed && sampleType == "speech") sampleType = "auto";
        string[] typeOptions = voiceAllowed ? sampleTypeOptions : Array.FindAll(sampleTypeOptions, t => t != "speech");
        string[] typeLabels = voiceAllowed ? sampleTypeLabels : Array.FindAll(sampleTypeLabels, l => l != "Voice / Speech");
        int typeIndex = Array.IndexOf(typeOptions, sampleType);
        if (typeIndex < 0) typeIndex = 0;
        typeIndex = EditorGUILayout.Popup("The Sample Is:", typeIndex, typeLabels);
        sampleType = typeOptions[typeIndex];

        GUILayout.Space(5);

        bool promptRequired = sampleMode == "same_style" || (sampleMode == "remix" && (sampleType == "sfx" || sampleType == "ambiance"));
        string promptLabel;
        if (sampleMode == "remix") promptLabel = promptRequired ? "Remix (e.g. \"make it metallic\"):" : "Remix (e.g. \"an 80s synthwave version\"; optional for music, required for a sound effect or ambiance):";
        else if (sampleMode == "extend") promptLabel = "How it continues (optional, e.g. \"builds up to a big finale\"):";
        else promptLabel = "The new piece (e.g. \"calm village theme\", \"tense boss fight\"):";
        GUILayout.Label(promptLabel);
        samplePrompt = EditorGUILayout.TextArea(samplePrompt, GUILayout.Height(40));

        GUILayout.Label(sampleMode == "remix" ? "New lyrics (optional; left out, the song keeps its own; \"instrumental\" removes the vocals):"
            : sampleMode == "extend" ? "Lyrics of the new part (optional, for a song):"
            : "Lyrics (optional; \"instrumental\" for no vocals):");
        sampleLyrics = EditorGUILayout.TextArea(sampleLyrics, GUILayout.Height(40));

        if (sampleMode == "extend")
        {
            sampleDuration = EditorGUILayout.IntSlider("Total Length (s, 0 = +30 s):", sampleDuration, 0, MusicMaxSeconds);
            GUILayout.Label("The length of the result, the sample included: it must be longer than the sample. Only the part added is charged.", EditorStyles.miniLabel);
        }
        else if (sampleMode == "same_style")
        {
            sampleDuration = EditorGUILayout.IntSlider("Length (s, 0 = auto):", sampleDuration, 0, MusicMaxSeconds);
            GUILayout.Label("Music and voices take at least 10 s (auto gives 30 s); for a sound effect or ambiance, auto gives the sample's length.", EditorStyles.miniLabel);
        }
        else
        {
            GUILayout.Label("A remix is as long as its sample. Use Extend to make it longer.", EditorStyles.miniLabel);
        }

        if (sampleMode != "extend")
        {
            sampleStrength = EditorGUILayout.Slider(sampleMode == "remix" ? "Change Strength:" : "Departure from the Style:", sampleStrength, 0f, 1f);
            sampleLoop = EditorGUILayout.Toggle("Loop", sampleLoop);
        }
        sampleAugment = EditorGUILayout.Toggle("Augment Prompt", sampleAugment);

        GUILayout.Label("1 credit per minute generated, at least 1 credit, up to 5 credits.", EditorStyles.miniLabel);

        GUILayout.Space(10);

        string button = sampleMode == "remix" ? "Remix Audio" : sampleMode == "extend" ? "Extend Audio" : "Generate in Same Style";
        GUI.enabled = !isProcessing && !string.IsNullOrEmpty(sampleInput) && (!promptRequired || !string.IsNullOrWhiteSpace(samplePrompt));
        if (GUILayout.Button(button, GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Generating audio from the sample...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateFromSample());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        if (currentSampleAudio != null)
        {
            GUILayout.Label("Generated Audio:", EditorStyles.boldLabel);
            GUILayout.BeginVertical("box");
            GUILayout.Label($"URL: {currentSampleAudio.Url}");
            if (GUILayout.Button("Save Audio", GUILayout.Height(30)))
            {
                SaveGeneratedAudioToFile(currentSampleAudio, sampleMode == "remix" ? "Remix" : sampleMode == "extend" ? "Extended" : "SameStyle");
            }
            if (GUILayout.Button("Use as Sample", GUILayout.Height(24)))
            {
                UseAsSample(currentSampleAudio.Url);
            }
            GUILayout.EndVertical();
        }
    }

    private IEnumerator CreateFromSample()
    {
        var requestData = new Dictionary<string, object>
        {
            ["sample"] = sampleInput.Trim(),
            ["augment_prompt"] = sampleAugment
        };
        if (sampleType != "auto") requestData["sample_type"] = sampleType;
        if (!string.IsNullOrWhiteSpace(samplePrompt)) requestData["prompt"] = samplePrompt.Trim();
        if (!string.IsNullOrWhiteSpace(sampleLyrics)) requestData["lyrics"] = sampleLyrics.Trim();

        string endpoint, what;
        if (sampleMode == "extend")
        {
            endpoint = "/audio/extend";
            what = "extended audio";
            requestData["duration"] = sampleDuration;
        }
        else if (sampleMode == "same_style")
        {
            endpoint = "/audio/same-style";
            what = "audio in the same style";
            requestData["duration"] = sampleDuration;
            requestData["modification_strength"] = sampleStrength;
            requestData["loop"] = sampleLoop;
        }
        else
        {
            // A remix is always as long as its sample: no duration (deprecated and ignored).
            endpoint = "/audio/transform";
            what = "remix";
            requestData["modification_strength"] = sampleStrength;
            requestData["loop"] = sampleLoop;
        }

        yield return GenerateAudio(endpoint, requestData, what, "Audio from a Sample", audio => currentSampleAudio = audio);
    }
    // ============================
    // ======= VIDEO TAB UI =======
    // ============================
    // Ludo's video tools that start from what the user has: a first frame and a sound
    // (Video from Audio), a video they generated (Extend), or any clip (Remove Background).
    // Every video operation refuses a transparent source with a 400; its message is shown.

    private void DrawVideoTab()
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(currentVideoTab == VideoTabState.FromAudio, "Video from Audio", EditorStyles.toolbarButton))
            currentVideoTab = VideoTabState.FromAudio;
        if (GUILayout.Toggle(currentVideoTab == VideoTabState.Extend, "Extend Video", EditorStyles.toolbarButton))
            currentVideoTab = VideoTabState.Extend;
        if (GUILayout.Toggle(currentVideoTab == VideoTabState.RemoveBackground, "Remove Background", EditorStyles.toolbarButton))
            currentVideoTab = VideoTabState.RemoveBackground;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        videoScrollPosition = GUILayout.BeginScrollView(videoScrollPosition);
        switch (currentVideoTab)
        {
            case VideoTabState.FromAudio:
                DrawVideoFromAudioUI();
                break;
            case VideoTabState.Extend:
                DrawExtendVideoUI();
                break;
            case VideoTabState.RemoveBackground:
                DrawRemoveVideoBackgroundUI();
                break;
        }
        GUILayout.EndScrollView();
    }

    // Hand-offs into the Video tab.
    private void UseAsVideoSound(GeneratedAudio audio)
    {
        fromAudioSound = audio.Url ?? "";
        fromAudioSoundSeconds = audio.Duration ?? 0f;
        currentTab = TabState.Video;
        currentVideoTab = VideoTabState.FromAudio;
        statusMessage = "Sound loaded into Video from Audio: add the first frame.";
    }

    private void UseAsVideoFirstFrame(string url)
    {
        fromAudioImage = url ?? "";
        currentTab = TabState.Video;
        currentVideoTab = VideoTabState.FromAudio;
        statusMessage = "Image loaded as the first frame: add the sound.";
    }

    private void UseForVideoExtend(string url)
    {
        extendVideoInput = url ?? "";
        currentTab = TabState.Video;
        currentVideoTab = VideoTabState.Extend;
        statusMessage = "Video loaded into Extend Video.";
    }

    private void UseForVideoBackgroundRemoval(string url)
    {
        removeBgVideoInput = url ?? "";
        currentTab = TabState.Video;
        currentVideoTab = VideoTabState.RemoveBackground;
        statusMessage = "Video loaded into Remove Background.";
    }

    // On a sound result in the Audio tab. A sound known to be over 10 s cannot be used.
    private void DrawVideoFromSoundButton(GeneratedAudio audio)
    {
        if (audio == null) return;
        bool tooLong = audio.Duration.HasValue && audio.Duration.Value > FromAudioMaxSeconds;
        GUI.enabled = !tooLong;
        if (GUILayout.Button(tooLong ? "Too long for Video from Audio (over 10 s)" : "Make a Video from This Sound", GUILayout.Height(24)))
        {
            UseAsVideoSound(audio);
        }
        GUI.enabled = true;
    }

    // A video file from disk as a data URI (MP4, WebM or MOV, up to 15MB).
    private string PickVideoFileAsDataUri(string title)
    {
        string path = EditorUtility.OpenFilePanel(title, "Assets", "mp4,webm,mov");
        if (string.IsNullOrEmpty(path)) return null;
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length > MaxUploadBytes)
            {
                statusMessage = "This video file is larger than 15MB, the most the API takes.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }
            string ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            string mime = ext == "mov" ? "quicktime" : ext;
            statusMessage = $"Video loaded from project ({Path.GetFileName(path)})";
            return $"data:video/{mime};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception e)
        {
            statusMessage = $"Error loading video: {e.Message}";
            EditorUtility.DisplayDialog("Error", $"Failed to load video: {e.Message}", "OK");
            return null;
        }
    }

    private static string VideoDurationOption(int seconds)
    {
        return seconds == 1 ? "1 second" : $"{seconds} seconds";
    }

    private void DrawVideoFromAudioUI()
    {
        GUILayout.Label("Video from Audio", EditorStyles.boldLabel);
        GUILayout.Label("A clip from a first frame that follows a sound: a character says a voice line in sync, the scene reacts on cue to a sound effect, or moves to music. The sound becomes the clip's soundtrack. Runs on Ignis; a render takes about 40-90 seconds.", EditorStyles.helpBox);
        GUILayout.Space(5);

        DrawTileSlot("First Frame (URL or base64):", ref fromAudioImage, "Select Image");

        GUILayout.Space(5);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Sound (URL or base64):");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = PickAudioFileAsDataUri("Select Sound for the Video");
            if (!string.IsNullOrEmpty(loaded))
            {
                fromAudioSound = loaded;
                fromAudioSoundSeconds = 0f;
            }
        }
        GUILayout.EndHorizontal();
        string sound = EditorGUILayout.TextField(fromAudioSound);
        if (sound != fromAudioSound)
        {
            fromAudioSound = sound;
            fromAudioSoundSeconds = 0f;
        }
        GUILayout.Label("Up to 10 seconds; silent audio is refused. The spoken words are transcribed from the sound, so they need not be typed. \"Make a Video from This Sound\" on a voice line or sound effect in the Audio tab brings it here.", EditorStyles.miniLabel);

        GUILayout.Space(5);

        GUILayout.Label("Directions (optional: acting, gestures, camera moves, what happens before or after the line):");
        fromAudioPrompt = EditorGUILayout.TextArea(fromAudioPrompt, GUILayout.Height(40));

        GUILayout.Space(5);

        DrawTileSlot("End Frame (optional):", ref fromAudioFinalImage, "Select End Image");

        GUILayout.Space(5);

        // 0 = auto; a set length must be at least the sound's (the API checks it).
        var labels = new string[FromAudioMaxSeconds + 1];
        labels[0] = "Auto (the sound's length + 0.5 s)";
        for (int i = 1; i <= FromAudioMaxSeconds; i++) labels[i] = VideoDurationOption(i);
        int minSeconds = fromAudioSoundSeconds > 0f ? Mathf.CeilToInt(fromAudioSoundSeconds) : 1;
        if (fromAudioDuration > 0 && fromAudioDuration < minSeconds) fromAudioDuration = 0;
        fromAudioDuration = Math.Max(0, Math.Min(FromAudioMaxSeconds, EditorGUILayout.Popup("Length:", fromAudioDuration, labels)));
        if (fromAudioDuration > 0 && fromAudioDuration < minSeconds) fromAudioDuration = 0;

        fromAudioAugment = EditorGUILayout.Toggle("Augment Prompt", fromAudioAugment);

        string cost;
        if (fromAudioDuration > 0)
            cost = $"1 credit per second of the clip: up to {FormatCredits(fromAudioDuration * VideoCreditsPerSecond)}.";
        else if (fromAudioSoundSeconds > 0f)
            cost = $"1 credit per second of the clip: about {FormatCredits(Math.Min(FromAudioMaxSeconds, Mathf.CeilToInt(fromAudioSoundSeconds + 0.5f)) * VideoCreditsPerSecond)}.";
        else
            cost = "1 credit per second of the clip, rounded to the second. A sound that is not one of your Ludo results holds 10 credits until the clip's length is known; the rest is refunded.";
        GUILayout.Label(cost, EditorStyles.miniLabel);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(fromAudioImage) && !string.IsNullOrWhiteSpace(fromAudioSound);
        if (GUILayout.Button("Make Video", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Making the video...";
            EditorCoroutineUtility.StartCoroutineOwnerless(CreateVideoFromAudio());
        }
        GUI.enabled = true;

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        DrawVideoResult(currentFromAudioVideo, "Video", false);
    }

    private void DrawExtendVideoUI()
    {
        GUILayout.Label("Extend Video", EditorStyles.boldLabel);
        GUILayout.Label("Continues a video you generated by 1 to 8 seconds, on Ignis. The result is the whole clip, the source with the new part attached, so it can be extended again. Sound continues if the source has any.", EditorStyles.helpBox);
        GUILayout.Space(5);

        GUILayout.Label("Video URL:");
        extendVideoInput = EditorGUILayout.TextField(extendVideoInput);
        GUILayout.Label("A video you generated on Ludo in the last 7 days (in the web app, through the API, or here), about 0.7 to 60 seconds long. Files from disk are not accepted; pixel-art and tiling clips are refused.", EditorStyles.miniLabel);

        GUILayout.Space(5);

        GUILayout.Label("What happens next (optional; left empty, the scene continues naturally):");
        extendPrompt = EditorGUILayout.TextArea(extendPrompt, GUILayout.Height(40));

        GUILayout.Space(5);

        DrawTileSlot("End Frame (optional):", ref extendFinalImage, "Select End Image");
        GUILayout.Label("Works best as a small change within the same shot (a new pose, an action, something picked up). It does not change the price.", EditorStyles.miniLabel);

        GUILayout.Space(5);

        extendSeconds = EditorGUILayout.IntSlider("Seconds to Add:", extendSeconds, 1, ExtendMaxSeconds);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(extendVideoInput);
        if (GUILayout.Button($"Extend Video ({FormatCredits(extendSeconds * VideoCreditsPerSecond)})", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Extending the video...";
            EditorCoroutineUtility.StartCoroutineOwnerless(ExtendVideo());
        }
        GUI.enabled = true;
        GUILayout.Label("1 credit per second added, whatever the source's length.", EditorStyles.miniLabel);

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        DrawVideoResult(currentExtendedVideo, "ExtendedVideo", false);
    }

    private void DrawRemoveVideoBackgroundUI()
    {
        GUILayout.Label("Remove Video Background", EditorStyles.boldLabel);
        GUILayout.Label("The clip with a transparent background, as a WebM with an alpha channel (VP9), not an MP4. Made for sprite animations and other clips of a subject on a plain background. Up to 480 frames (20 seconds at 24 fps); a source larger than 768p comes back at 768p. Keep the source: a transparent video cannot be extended, upscaled or edited.", EditorStyles.helpBox);
        GUILayout.Space(5);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Video (URL or base64):");
        if (GUILayout.Button("Select from Project", GUILayout.Width(150)))
        {
            string loaded = PickVideoFileAsDataUri("Select Video");
            if (!string.IsNullOrEmpty(loaded)) removeBgVideoInput = loaded;
        }
        GUILayout.EndHorizontal();
        removeBgVideoInput = EditorGUILayout.TextField(removeBgVideoInput);
        GUILayout.Label("A video you generated on Ludo in the last 7 days, or a file of your own (MP4, WebM or MOV, up to 15MB).", EditorStyles.miniLabel);

        GUILayout.Space(10);

        GUI.enabled = !isProcessing && !string.IsNullOrWhiteSpace(removeBgVideoInput);
        if (GUILayout.Button("Remove Background", GUILayout.Height(30)))
        {
            isProcessing = true;
            statusMessage = "Removing the video's background...";
            EditorCoroutineUtility.StartCoroutineOwnerless(RemoveVideoBackground());
        }
        GUI.enabled = true;
        GUILayout.Label($"0.5 credits per second of video, each started second counted. A file holds {FormatCredits(RemoveVideoBgFileHoldSeconds * RemoveVideoBgCreditsPerSecond)} until the result's length is known; the rest is refunded.", EditorStyles.miniLabel);

        GUILayout.Space(10);
        GUILayout.Label($"Status: {statusMessage}");
        GUILayout.Space(10);

        DrawVideoResult(currentTransparentVideo, "TransparentVideo", true);
    }

    // A video result: what it is, Save, and the hand-offs it can take. A transparent
    // result is saved as .webm and goes nowhere else.
    private void DrawVideoResult(GeneratedVideo video, string baseName, bool transparent)
    {
        if (video == null || string.IsNullOrEmpty(video.Url)) return;
        GUILayout.Label(transparent ? "Transparent Video:" : "Generated Video:", EditorStyles.boldLabel);
        GUILayout.BeginVertical("box");
        GUILayout.Label($"URL: {video.Url}");
        var facts = new List<string>();
        if (video.Duration.HasValue) facts.Add($"{video.Duration.Value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} s");
        if (video.HasAudio.HasValue) facts.Add(video.HasAudio.Value ? "with sound" : "no sound");
        if (transparent) facts.Add("WebM with alpha");
        if (facts.Count > 0) GUILayout.Label(string.Join(" · ", facts), EditorStyles.miniLabel);

        if (GUILayout.Button(transparent ? "Save Video (.webm)" : "Save Video", GUILayout.Height(30)))
        {
            string extension = transparent ? "webm" : ExtensionFromUrl(video.Url, "mp4");
            EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveFile(video.Url, "Save Video", $"{baseName}_{DateTime.Now:yyyyMMdd_HHmmss}", extension, "Video"));
        }
        if (!transparent)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(currentVideoTab == VideoTabState.Extend ? "Extend Again" : "Extend This Video", GUILayout.Height(24)))
            {
                UseForVideoExtend(video.Url);
            }
            if (GUILayout.Button("Remove Its Background", GUILayout.Height(24)))
            {
                UseForVideoBackgroundRemoval(video.Url);
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndVertical();
    }

    private IEnumerator CreateVideoFromAudio()
    {
        var payload = new Dictionary<string, object>
        {
            ["image"] = fromAudioImage.Trim(),
            ["audio"] = fromAudioSound.Trim(),
            ["augment_prompt"] = fromAudioAugment
        };
        if (!string.IsNullOrWhiteSpace(fromAudioPrompt)) payload["prompt"] = fromAudioPrompt.Trim();
        if (!string.IsNullOrWhiteSpace(fromAudioFinalImage)) payload["final_image"] = fromAudioFinalImage.Trim();
        if (fromAudioDuration > 0) payload["duration"] = fromAudioDuration;
        yield return RunVideoJob("/assets/video/from-audio", payload, "Making the video", "making the video", "Video from Audio", v => currentFromAudioVideo = v);
    }

    private IEnumerator ExtendVideo()
    {
        var payload = new Dictionary<string, object>
        {
            ["video"] = extendVideoInput.Trim(),
            ["duration"] = extendSeconds
        };
        if (!string.IsNullOrWhiteSpace(extendPrompt)) payload["prompt"] = extendPrompt.Trim();
        if (!string.IsNullOrWhiteSpace(extendFinalImage)) payload["final_image"] = extendFinalImage.Trim();
        yield return RunVideoJob("/assets/video/extend", payload, "Extending the video", "extending the video", "Extend Video", v => currentExtendedVideo = v);
    }

    private IEnumerator RemoveVideoBackground()
    {
        var payload = new Dictionary<string, object> { ["video"] = removeBgVideoInput.Trim() };
        yield return RunVideoJob("/assets/video/remove-background", payload, "Removing the background", "removing the video's background", "Remove Video Background", v => currentTransparentVideo = v);
    }

    private IEnumerator RunVideoJob(string endpoint, Dictionary<string, object> payload, string progressLabel, string action, string dialogName, Action<GeneratedVideo> assign)
    {
        var job = new EditorHttpResult();
        yield return RunApiJob(endpoint, payload, progressLabel, job);

        string dialogTitle = $"{dialogName} Error";
        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError(action, job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog(dialogTitle, statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            GeneratedVideo video = JsonConvert.DeserializeObject<GeneratedVideo>(job.Body);
            if (video != null && !string.IsNullOrEmpty(video.Url))
            {
                assign(video);
                statusMessage = "Video ready! Save it to your project.";
            }
            else
            {
                statusMessage = "The response contained no video.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage} Body: {job.Body}");
                EditorUtility.DisplayDialog(dialogTitle, statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error reading the video: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog(dialogTitle, statusMessage, "OK");
        }
        isProcessing = false;
    }

    // ============================
    // ===== SPRITE API CALLS =====
    // ============================
    // NOTE: Ludo AI API returns WebP format images by default.
    // Unity supports WebP decoding at runtime since version 2021.2+ (including Unity 6).
    // SOLUTIONS:
    //   1. Contact Ludo AI to request PNG format option in their API
    //   2. Install a Unity WebP decoder package
    //   3. Convert WebP files manually after download
    // ============================

    private IEnumerator ImageToSpritesheet()
    {
        // Use the manually entered URL or fall back to selected sprite
        string initialImageUrl = !string.IsNullOrEmpty(spritesheetInitialImageUrl)
            ? spritesheetInitialImageUrl
            : (selectedSprite != null ? selectedSprite.Image.Url : "");

        bool fromClip = spritesheetSource != "prompt";
        Dictionary<string, object> requestData;
        string marginMode;
        if (!fromClip)
        {
            // Build the request payload according to the new API schema
            requestData = new Dictionary<string, object>
            {
                ["motion_prompt"] = spritesheetMotionHint,
                ["initial_image"] = initialImageUrl,
                ["loop"] = spritesheetLoop,
                ["crop"] = spritesheetCrop,
                ["frames"] = spritesheetFrames,
                ["frame_size"] = spritesheetFrameSize,
                ["model"] = spritesheetModel,
                ["duration"] = spritesheetDuration,
                ["image_type"] = spritesheetImageType,
                ["augment_prompt"] = spritesheetAugmentPrompt
            };
            marginMode = spritesheetMarginMode;
            if (!string.IsNullOrEmpty(spritesheetFinalImage))
            {
                requestData["final_image"] = spritesheetFinalImage;
            }
        }
        else
        {
            // An Animation Clip or one of My Animations, seen from a camera view (both required).
            requestData = new Dictionary<string, object>
            {
                ["image"] = initialImageUrl,
                ["perspective"] = spritesheetClipPerspective,
                ["direction"] = spritesheetClipDirection,
                ["loop"] = spritesheetLoop,
                ["crop"] = spritesheetCrop,
                ["frames"] = spritesheetFrames,
                ["frame_size"] = Array.IndexOf(transferFrameSizeOptions, spritesheetFrameSize) >= 0 ? spritesheetFrameSize : 256,
                ["model"] = transferModel,
                ["duration"] = transferDuration
            };
            if (spritesheetSource == "preset") requestData["preset_id"] = spritesheetPresetId;
            else requestData["animation_id"] = spritesheetMyAnimationId;
            if (spritesheetMirror) requestData["mirror"] = true;
            if (!string.IsNullOrWhiteSpace(spritesheetClipPrompt)) requestData["prompt"] = spritesheetClipPrompt.Trim();
            marginMode = transferMarginMode;
        }

        // Margins: per-axis values only in manual mode ("auto"/"none" reject a value)
        requestData["margin_ratio_mode"] = marginMode;
        if (marginMode == "manual")
        {
            requestData["margin_ratio_horizontal"] = spritesheetMarginHorizontal;
            requestData["margin_ratio_vertical"] = spritesheetMarginVertical;
        }

        if (spritesheetGif)
        {
            requestData["gif"] = true;
        }
        requestData["use_pixel_grid"] = spritesheetUsePixelGrid;
        requestData["snap_colors"] = spritesheetSnapColors;
        if (spritesheetSaveNormals)
        {
            requestData["save_normals"] = true;
        }

        var job = new EditorHttpResult();
        yield return RunApiJob(fromClip ? "/assets/sprite/transfer-motion" : "/assets/sprite/animate", requestData, "Animating sprite", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("animating sprite", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Sprite Animation Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var animatedResponse = JsonConvert.DeserializeObject<AnimatedSpriteResponse>(job.Body);

            if (animatedResponse != null && !string.IsNullOrEmpty(animatedResponse.SpritesheetUrl))
            {
                statusMessage = "Sprite animated successfully!";
                Debug.Log($"[LudoAIPlugin] {statusMessage}");

                // For backwards compatibility, also populate currentSpritesheet if needed
                currentSpritesheet = new GeneratedSpritesheet
                {
                    SpriteSheetB64 = animatedResponse.SpritesheetUrl,
                    Video = new VideoInfo { Url = animatedResponse.VideoUrl },
                    GifB64 = animatedResponse.GifUrl,
                    AudioUrl = animatedResponse.AudioUrl,
                    NormalMapUrl = animatedResponse.NormalMapUrl,
                    NumFrames = animatedResponse.NumFrames,
                    TargetFrameSize = spritesheetFrameSize,
                    Loop = spritesheetLoop,
                    Duration = animatedResponse.Duration
                };

                // Load preview texture
                EditorCoroutineUtility.StartCoroutineOwnerless(LoadSpritesheetPreview(animatedResponse.SpritesheetUrl));
            }
            else
            {
                statusMessage = "Sprite animation response contained no spritesheet.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage} Body: {job.Body}");
                EditorUtility.DisplayDialog("Sprite Animation Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error parsing sprite animation response: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Sprite Animation Error", statusMessage, "OK");
        }

        isProcessing = false;
    }

    // ============================
    // ==== VALIDATION HELPERS ====
    // ============================

    private bool ValidateTextLength(string text, int maxLength, string fieldName)
    {
        if (text.Length > maxLength)
        {
            statusMessage = $"{fieldName} exceeds maximum length of {maxLength} characters";
            Debug.LogWarning($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Validation Error", statusMessage, "OK");
            return false;
        }
        return true;
    }

    private bool ValidateRange(float value, float min, float max, string fieldName)
    {
        if (value < min || value > max)
        {
            statusMessage = $"{fieldName} must be between {min} and {max}";
            Debug.LogWarning($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Validation Error", statusMessage, "OK");
            return false;
        }
        return true;
    }

    private bool ValidateRequired(string value, string fieldName)
    {
        if (string.IsNullOrEmpty(value))
        {
            statusMessage = $"{fieldName} is required";
            Debug.LogWarning($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Validation Error", statusMessage, "OK");
            return false;
        }
        return true;
    }

    // ============================
    // ===== IMAGE API CALLS ======
    // ============================

    private IEnumerator CreateImage()
    {
        // Validate parameters
        if (!ValidateRequired(imagePrompt, "Image prompt"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateRange(imageCount, 1, 8, "Image count"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["image_type"] = imageType,
            ["prompt"] = imagePrompt,
            ["n"] = imageCount,
            ["augment_prompt"] = imageAugmentPrompt
        };

        // Add optional parameters
        imageArtStyle = CurrentArtStyle(imageArtStyle);
        if (!string.IsNullOrEmpty(imageArtStyle) && imageArtStyle != "Any style")
            requestData["art_style"] = imageArtStyle;

        if (!string.IsNullOrEmpty(imagePerspective) && imagePerspective != "Any perspective")
            requestData["perspective"] = imagePerspective;

        if (!string.IsNullOrEmpty(imageAspectRatio) && imageAspectRatio != "default")
            requestData["aspect_ratio"] = imageAspectRatio;

        if (imageSaveNormals)
            requestData["save_normals"] = true;

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/image", requestData, "Generating image(s)", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("generating image", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Image Generation Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            var images = JsonConvert.DeserializeObject<List<GeneratedImage>>(job.Body);

            if (images != null && images.Count > 0)
            {
                generatedImages.AddRange(images);
                statusMessage = $"Generated {images.Count} image(s) successfully!";
                Debug.Log($"[LudoAIPlugin] {statusMessage}");

                // Load preview images
                foreach (var image in images)
                {
                    EditorCoroutineUtility.StartCoroutineOwnerless(LoadImagePreview(image));
                }
            }
            else
            {
                statusMessage = "No images generated.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage}");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error parsing image response: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("Image Generation Error", statusMessage, "OK");
        }

        isProcessing = false;
    }

    private IEnumerator LoadImagePreview(GeneratedImage image)
    {
        if (string.IsNullOrEmpty(image.Url)) yield break;

        // Check if already cached
        if (imagePreviewCache.ContainsKey(image.Url))
            yield break;

        UnityWebRequest www = UnityWebRequest.Get(image.Url);
        www.SetRequestHeader("x-ludo-tool", "unity");
        www.downloadHandler = new DownloadHandlerBuffer();
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            byte[] imageData = www.downloadHandler.data;
            Texture2D texture = null;
            bool loadSuccess = false;
            bool isWebP = image.Url.EndsWith(".webp", System.StringComparison.OrdinalIgnoreCase);
            
            // Method 1: Try Unity's built-in LoadImage first
            try
            {
                texture = new Texture2D(2, 2);
                loadSuccess = texture.LoadImage(imageData);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LudoAIPlugin] Unity built-in decoder failed for image preview: {ex.Message}");
                loadSuccess = false;
            }
            
            // Method 2: If Unity's decoder failed and it's a WebP, try unity.webp library
            if (!loadSuccess && isWebP)
            {
                texture = DecodeWebPImage(imageData);
                loadSuccess = (texture != null);
            }
            
            if (loadSuccess && texture != null)
            {
                imagePreviewCache[image.Url] = texture;
                // The API's image results carry only a url: take the size from the picture.
                if (image.Width <= 0 || image.Height <= 0)
                {
                    image.Width = texture.width;
                    image.Height = texture.height;
                }
                Debug.Log($"[LudoAIPlugin] Successfully loaded image preview");
            }
            else
            {
                Debug.LogWarning($"[LudoAIPlugin] Failed to decode image preview. Format may not be supported.");
            }
        }
        else
        {
            Debug.LogWarning($"[LudoAIPlugin] Failed to load image preview: {www.error}");
        }
    }

    // ============================
    // === 3D MODEL API CALLS =====
    // ============================

    private IEnumerator Create3DModel()
    {
        // Validate parameters
        if (!ValidateRequired(model3DImageUrl, "Image URL"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateRange(model3DTargetFaces, 1000, 200000, "Target face count"))
        {
            isProcessing = false;
            yield break;
        }

        if (model3DTextureSize != 1024 && model3DTextureSize != 2048)
        {
            model3DTextureSize = 2048;
        }

        string normalizedImage = NormalizeImageInputForApi(model3DImageUrl);
        if (string.IsNullOrEmpty(normalizedImage))
        {
            statusMessage = "Failed to prepare image for 3D generation.";
            EditorUtility.DisplayDialog("3D Model Creation Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        // Match Create3DModelPayload from API swagger (no high_detail_shape / 4096 texture).
        var requestData = new Dictionary<string, object>
        {
            ["image"] = normalizedImage,
            ["target_num_faces"] = model3DModel == "low-poly" ? Math.Min(model3DTargetFaces, LowPolyMaxFaces) : model3DTargetFaces,
            ["texture_size"] = model3DTextureSize,
            ["texture_type"] = model3DTextureType,
            ["model"] = model3DModel
        };

        if (model3DRig)
        {
            requestData["rig"] = true;
            requestData["joint_naming"] = model3DCreateJointNaming;
        }

        // Every model takes the optional back view.
        if (!string.IsNullOrEmpty(model3DBackImageUrl))
        {
            string normalizedBack = NormalizeImageInputForApi(model3DBackImageUrl);
            if (string.IsNullOrEmpty(normalizedBack))
            {
                statusMessage = "Failed to prepare the back view image for 3D generation.";
                EditorUtility.DisplayDialog("3D Model Creation Error", statusMessage, "OK");
                isProcessing = false;
                yield break;
            }
            requestData["back_image"] = normalizedBack;
        }

        Debug.Log($"[LudoAIPlugin] 3D Model creation request (model={model3DModel}, faces={model3DTargetFaces}, texture={model3DTextureSize}, type={model3DTextureType}, image_chars={normalizedImage.Length}, back_view={requestData.ContainsKey("back_image")}, rig={model3DRig})");

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/3d-model", requestData, "Creating 3D model", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("creating 3D model", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("3D Model Creation Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            current3DModel = JsonConvert.DeserializeObject<Generated3DModel>(job.Body);
            model3DSnapshotTextures.Clear();

            if (current3DModel != null && !string.IsNullOrEmpty(current3DModel.ModelUrl))
            {
                if (current3DModel.Rigged)
                {
                    // Rigged in the same call: the Rig step's result, so its hand-offs work too.
                    currentRigged3DModel = new Rigged3DModelResult { ModelUrl = current3DModel.ModelUrl, Rigged = true, Animatable = current3DModel.Animatable };
                    statusMessage = current3DModel.Animatable == false
                        ? "3D Model created and rigged, but it did not pass the humanoid check: Animation Clips and Directional Sprites refuse it."
                        : "3D Model created and rigged! Use it for animation or Directional Sprites, or download it.";
                }
                else
                {
                    statusMessage = model3DRig
                        ? "3D Model created, but it could not be rigged (no rig credit charged). Try the Rig tab with another rig type."
                        : "3D Model created successfully! Use 'Use for Rigging' to continue, or download the model.";
                }
                Debug.Log($"[LudoAIPlugin] {statusMessage} URL: {current3DModel.ModelUrl}");

                if (current3DModel.Snapshots != null && current3DModel.Snapshots.Count > 0)
                {
                    foreach (var snapshotUrl in current3DModel.Snapshots)
                    {
                        EditorCoroutineUtility.StartCoroutineOwnerless(Load3DModelSnapshot(snapshotUrl));
                    }
                }
            }
            else
            {
                current3DModel = null;
                statusMessage = "3D model response contained no model.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage} Body: {job.Body}");
                EditorUtility.DisplayDialog("3D Model Creation Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error parsing 3D model response: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("3D Model Creation Error", statusMessage, "OK");
        }

        isProcessing = false;
    }

    // ============================
    // ====== API JOB RUNNER ======
    // ============================
    // Generation endpoints answer 202 with a job ({ id, status, poll_after_ms }) and the
    // work runs on Ludo's queue. The result arrives by polling GET /assets/jobs/{id}
    // until status is succeeded or failed; a succeeded job's `result` is exactly the
    // body the endpoint documents, so callers parse it as before.

    // How long to keep polling one job before handing control back to the user.
    private float jobTimeoutSeconds = 30 * 60;
    // Long-poll: the server holds the status request until the job finishes or this many
    // seconds pass (max 60), so a job is seen the moment it completes.
    private const int JobLongPollSeconds = 30;
    // Consecutive failed status polls (network, 5xx) tolerated before giving up.
    private const int MaxConsecutivePollFailures = 5;
    // Submits that hit a gateway error or a dropped connection are retried this many times,
    // waiting submitRetryBaseSeconds x attempt in between (5 + 10 + 15 s).
    private const int MaxSubmitAttempts = 4;
    private float submitRetryBaseSeconds = 5f;

    private class EditorHttpResult
    {
        public bool Done;
        public bool Success;
        public long StatusCode;
        public string Body = "";
        public string Error = "";
        public float RetryAfterSeconds;
    }

    // Submits a generation and follows its job to the end. On success result.Body holds
    // the operation's result JSON; on failure result.Error / result.Body say why.
    private IEnumerator RunApiJob(string endpoint, Dictionary<string, object> payload, string progressLabel, EditorHttpResult result)
    {
        string fullUrl = apiUrl + endpoint;

        // The API treats request_id as an idempotency key: re-sending it returns the job
        // already created instead of generating (and charging) again. That makes a submit
        // whose response was lost safe to retry.
        if (!payload.ContainsKey("request_id"))
        {
            payload["request_id"] = "unity-" + Guid.NewGuid().ToString("N");
        }

        var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
        string jsonData = JsonConvert.SerializeObject(payload, settings);
        Debug.Log($"[LudoAIPlugin] POST {fullUrl} ({Encoding.UTF8.GetByteCount(jsonData)} bytes, request_id {payload["request_id"]})");

        // HttpClient rather than UnityWebRequest: UnityWebRequest often fails with HTTP 0 /
        // "Unknown Error" on large base64 JSON uploads (3D models, images from disk).
        var submit = new EditorHttpResult();
        for (int attempt = 1; ; attempt++)
        {
            submit = new EditorHttpResult();
            yield return SendJsonWithHttpClient(HttpMethod.Post, fullUrl, jsonData, 600, submit);

            bool transient = !submit.Success && (submit.StatusCode == 0 || submit.StatusCode == 502 || submit.StatusCode == 503 || submit.StatusCode == 504);
            if (!transient || attempt >= MaxSubmitAttempts)
            {
                break;
            }

            float delay = submit.RetryAfterSeconds > 0 ? submit.RetryAfterSeconds : submitRetryBaseSeconds * attempt;
            Debug.LogWarning($"[LudoAIPlugin] Submit to {endpoint} failed ({(submit.StatusCode == 0 ? submit.Error : "HTTP " + submit.StatusCode)}), retrying in {delay:F0}s");
            statusMessage = $"{progressLabel}... the server is busy, retrying in {delay:F0}s";
            Repaint();
            yield return new EditorWaitForSeconds(delay);
        }

        if (!submit.Success)
        {
            CopyHttpResult(submit, result);
            yield break;
        }

        // 200 is a synchronous body (async: false, or an older server); 202 is a job.
        if (submit.StatusCode != 202)
        {
            CopyHttpResult(submit, result);
            yield break;
        }

        ApiJob job = ParseApiJob(submit.Body);
        if (job == null)
        {
            result.Success = false;
            result.StatusCode = submit.StatusCode;
            result.Error = "Unexpected response from the job queue";
            result.Body = submit.Body;
            yield break;
        }
        Debug.Log($"[LudoAIPlugin] Job {job.Id} {job.Status}");

        double started = EditorApplication.timeSinceStartup;
        int consecutiveFailures = 0;
        float waitSeconds = (job.PollAfterMs ?? 2000) / 1000f;

        while (true)
        {
            if (job.Status == "succeeded")
            {
                result.Success = true;
                result.StatusCode = 200;
                result.Error = "";
                result.Body = job.Result != null ? job.Result.ToString(Formatting.None) : "";
                Debug.Log($"[LudoAIPlugin] Job {job.Id} succeeded after {EditorApplication.timeSinceStartup - started:F0}s");
                yield break;
            }

            if (job.Status == "failed" || job.Status == "canceled")
            {
                result.Success = false;
                result.StatusCode = job.Error != null && job.Error.Status.HasValue ? job.Error.Status.Value : 0;
                result.Error = job.Status == "canceled"
                    ? "The job was canceled"
                    : (job.Error != null && !string.IsNullOrEmpty(job.Error.Message) ? job.Error.Message : "Generation failed");
                result.Body = "";
                yield break;
            }

            double elapsed = EditorApplication.timeSinceStartup - started;
            if (elapsed >= jobTimeoutSeconds)
            {
                result.Success = false;
                result.StatusCode = 0;
                result.Error = $"Job {job.Id} is still {job.Status} after {FormatElapsed(elapsed)}. " +
                               "It may still finish: its result will be listed under your API generations.";
                result.Body = "";
                yield break;
            }

            statusMessage = $"{progressLabel}... {job.Status} ({FormatElapsed(elapsed)})";
            Repaint();

            yield return new EditorWaitForSeconds(Mathf.Max(waitSeconds, 0f));

            var poll = new EditorHttpResult();
            string pollUrl = $"{apiUrl}/assets/jobs/{Uri.EscapeDataString(job.Id)}?wait={JobLongPollSeconds}";
            yield return SendJsonWithHttpClient(HttpMethod.Get, pollUrl, null, JobLongPollSeconds + 60, poll);

            ApiJob next = poll.Success ? ParseApiJob(poll.Body) : null;
            if (next != null)
            {
                consecutiveFailures = 0;
                job = next;
                waitSeconds = (job.PollAfterMs ?? 2000) / 1000f;
                continue;
            }

            // 429: the status endpoint is rate-limited per key; wait as told and carry on.
            if (poll.StatusCode == 429)
            {
                waitSeconds = poll.RetryAfterSeconds > 0 ? poll.RetryAfterSeconds : 5f;
                Debug.LogWarning($"[LudoAIPlugin] Job {job.Id}: status polls rate-limited, retrying in {waitSeconds:F0}s");
                continue;
            }

            // Any other 4xx (404: no such job for this key) will not get better by retrying.
            bool transient = poll.Success || poll.StatusCode == 0 || poll.StatusCode == 408 || poll.StatusCode >= 500;
            consecutiveFailures++;
            if (!transient || consecutiveFailures > MaxConsecutivePollFailures)
            {
                CopyHttpResult(poll, result);
                result.Success = false;
                if (string.IsNullOrEmpty(result.Error)) result.Error = "Could not read the job status";
                result.Error = $"{result.Error} (job {job.Id})";
                yield break;
            }

            waitSeconds = Mathf.Min(2f * consecutiveFailures, 10f);
            Debug.LogWarning($"[LudoAIPlugin] Job {job.Id}: status poll failed ({(string.IsNullOrEmpty(poll.Error) ? "HTTP " + poll.StatusCode : poll.Error)}), retrying in {waitSeconds:F0}s");
        }
    }

    private static ApiJob ParseApiJob(string body)
    {
        try
        {
            ApiJob job = JsonConvert.DeserializeObject<ApiJob>(body);
            return job != null && !string.IsNullOrEmpty(job.Id) && !string.IsNullOrEmpty(job.Status) ? job : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void CopyHttpResult(EditorHttpResult from, EditorHttpResult to)
    {
        to.Success = from.Success;
        to.StatusCode = from.StatusCode;
        to.Body = from.Body;
        to.Error = from.Error;
        to.RetryAfterSeconds = from.RetryAfterSeconds;
    }

    private static string FormatElapsed(double seconds)
    {
        int s = (int)seconds;
        return s < 60 ? $"{s}s" : $"{s / 60}m {s % 60:D2}s";
    }

    private IEnumerator SendJsonWithHttpClient(HttpMethod method, string url, string jsonBody, int timeoutSeconds, EditorHttpResult result)
    {
        string authKey = apiKey;
        Task task = Task.Run(async () =>
        {
            try
            {
                using (var handler = new HttpClientHandler
                {
                    AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
                })
                using (var client = new HttpClient(handler))
                {
                    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
                    using (var request = new HttpRequestMessage(method, url))
                    {
                        request.Headers.TryAddWithoutValidation("Authorization", "ApiKey " + authKey);
                        request.Headers.TryAddWithoutValidation("x-ludo-tool", "unity");
                        request.Headers.TryAddWithoutValidation("x-ludo-tool-version", PluginVersion);
                        if (jsonBody != null)
                        {
                            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                        }

                        using (var response = await client.SendAsync(request).ConfigureAwait(false))
                        {
                            result.StatusCode = (long)response.StatusCode;
                            result.Body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                            result.Success = response.IsSuccessStatusCode;
                            if (response.Headers.RetryAfter != null && response.Headers.RetryAfter.Delta.HasValue)
                            {
                                result.RetryAfterSeconds = (float)response.Headers.RetryAfter.Delta.Value.TotalSeconds;
                            }
                            if (!result.Success && string.IsNullOrEmpty(result.Error))
                            {
                                result.Error = $"HTTP {result.StatusCode}";
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                result.Success = false;
                result.StatusCode = 0;
                result.Error = e.GetBaseException().Message;
                Debug.LogWarning($"[LudoAIPlugin] HttpClient {method} {url} failed: {e.GetBaseException().Message}");
            }
            finally
            {
                result.Done = true;
            }
        });

        while (!result.Done)
        {
            yield return new EditorWaitForSeconds(0.25f);
        }

        // Ensure task observed
        try { task.Wait(100); } catch { /* logged above */ }
    }

    private string FormatEditorHttpError(string action, EditorHttpResult result)
    {
        // Prefer the API's own explanation ({"message": ...}) over the bare status line.
        string reason = null;
        string extra = null;
        string trimmed = string.IsNullOrEmpty(result.Body) ? "" : result.Body.Trim();
        if (trimmed.StartsWith("<"))
        {
            // An HTML error page from a proxy/load balancer, not the API itself.
            reason = result.StatusCode >= 500
                ? "The Ludo AI server is temporarily unavailable. Please try again in a minute."
                : result.Error;
        }
        else if (trimmed.Length > 0)
        {
            string body = trimmed;
            try
            {
                JObject err = JObject.Parse(body);
                reason = err.Value<string>("message");
                if (string.IsNullOrEmpty(reason))
                {
                    extra = TruncateForUi(body, 500);
                }
            }
            catch
            {
                extra = TruncateForUi(body, 500);
            }
        }
        if (string.IsNullOrEmpty(reason))
        {
            reason = string.IsNullOrEmpty(result.Error) ? "Request failed" : result.Error;
        }

        string details = $"Error {action}: {reason}";
        if (result.StatusCode > 0)
        {
            details += $" (HTTP {result.StatusCode})";
        }
        if (!string.IsNullOrEmpty(extra))
        {
            details += $"\n{extra}";
        }
        return details;
    }

    private static string TruncateForUi(string text, int maxLen)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLen) return text;
        return text.Substring(0, maxLen) + "...";
    }

    private IEnumerator Rig3DModel()
    {
        if (!ValidateRequired(model3DRigModelInput, "Model URL or GLB"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["model"] = model3DRigModelInput,
            ["rig_type"] = model3DRigType,
            ["joint_naming"] = model3DJointNaming
        };

        Debug.Log($"[LudoAIPlugin] 3D Model rig request (rig_type={model3DRigType}, joint_naming={model3DJointNaming}, model_chars={model3DRigModelInput.Length})");

        var job = new EditorHttpResult();
        yield return RunApiJob("/assets/3d-model/rig", requestData, "Rigging 3D model", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("rigging 3D model", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("3D Model Rig Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            currentRigged3DModel = JsonConvert.DeserializeObject<Rigged3DModelResult>(job.Body);

            if (currentRigged3DModel != null && !string.IsNullOrEmpty(currentRigged3DModel.ModelUrl))
            {
                statusMessage = currentRigged3DModel.Animatable == false
                    ? "3D Model rigged, but it did not pass the humanoid check: Animation Clips, My Animations and Directional Sprites refuse it."
                    : "3D Model rigged successfully! Download it or click 'Use for Animation'.";
                Debug.Log($"[LudoAIPlugin] {statusMessage} URL: {currentRigged3DModel.ModelUrl}");
            }
            else
            {
                currentRigged3DModel = null;
                statusMessage = "Rig response contained no model.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage} Body: {job.Body}");
                EditorUtility.DisplayDialog("3D Model Rig Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error parsing rigged 3D model response: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("3D Model Rig Error", statusMessage, "OK");
        }

        isProcessing = false;
    }

    private IEnumerator Animate3DModel()
    {
        if (!ValidateRequired(model3DAnimateModelInput, "Rigged model URL or GLB"))
        {
            isProcessing = false;
            yield break;
        }

        // The clips are made for this model, whatever the field holds when the job ends.
        string animatedModel = model3DAnimateModelInput;
        Dictionary<string, object> requestData;
        string endpoint;
        if (model3DAnimateSource == "prompt")
        {
            if (!ValidateRequired(model3DAnimatePrompt, "Motion prompt"))
            {
                isProcessing = false;
                yield break;
            }

            if (!ValidateRange(model3DAnimateNumVariants, 1, 8, "Number of variants"))
            {
                isProcessing = false;
                yield break;
            }

            requestData = new Dictionary<string, object>
            {
                ["model"] = model3DAnimateModelInput,
                ["prompt"] = model3DAnimatePrompt,
                ["mode"] = model3DAnimateMode,
                ["num_variants"] = model3DAnimateNumVariants,
                ["loop"] = model3DAnimateLoop,
                ["augment_prompt"] = model3DAnimateAugmentPrompt
            };
            endpoint = "/assets/3d-model/animate";
            Debug.Log($"[LudoAIPlugin] 3D Model animate request (prompt={model3DAnimatePrompt}, variants={model3DAnimateNumVariants}, mode={model3DAnimateMode})");
        }
        else
        {
            // Exactly one of an Animation Clip and one of My Animations.
            requestData = new Dictionary<string, object> { ["model"] = model3DAnimateModelInput };
            if (model3DAnimateSource == "preset") requestData["preset_id"] = model3DAnimatePresetId;
            else requestData["animation_id"] = model3DAnimateMyAnimationId;
            if (model3DAnimateMirror) requestData["mirror"] = true;
            endpoint = "/assets/3d-model/animate-preset";
            Debug.Log($"[LudoAIPlugin] 3D Model retarget request ({model3DAnimateSource}, mirror={model3DAnimateMirror})");
        }

        var job = new EditorHttpResult();
        yield return RunApiJob(endpoint, requestData, "Animating 3D model", job);

        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError("animating 3D model", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("3D Model Animate Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            AnimationCandidates response = JsonConvert.DeserializeObject<AnimationCandidates>(job.Body);

            if (response != null && response.Animations != null && response.Animations.Count > 0)
            {
                current3DAnimations = response.Animations;
                current3DAnimationsModel = animatedModel;
                statusMessage = $"Generated {current3DAnimations.Count} animation candidate(s). Open MP4 previews and download the GLB clips you want.";
                Debug.Log($"[LudoAIPlugin] {statusMessage}");
            }
            else
            {
                current3DAnimations = new List<AnimationClip3D>();
                statusMessage = "Animation response contained no candidates.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage}");
                EditorUtility.DisplayDialog("3D Model Animate Error", statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error parsing 3D animation response: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog("3D Model Animate Error", statusMessage, "OK");
        }

        isProcessing = false;
    }

    private IEnumerator Load3DModelSnapshot(string snapshotUrl)
    {
        if (string.IsNullOrEmpty(snapshotUrl)) yield break;

        // Download raw bytes — UnityWebRequestTexture fails on WebP (common for Ludo asset URLs).
        using (UnityWebRequest www = UnityWebRequest.Get(snapshotUrl))
        {
            www.SetRequestHeader("x-ludo-tool", "unity");
            www.timeout = 120;
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success || www.downloadHandler == null || www.downloadHandler.data == null)
            {
                Debug.LogWarning($"[LudoAIPlugin] Failed to download 3D model snapshot: {www.error}");
                yield break;
            }

            byte[] imageData = www.downloadHandler.data;
            Texture2D texture = null;
            bool loadSuccess = false;

            try
            {
                texture = new Texture2D(2, 2);
                loadSuccess = texture.LoadImage(imageData);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LudoAIPlugin] Unity decoder failed for 3D snapshot: {ex.Message}");
                loadSuccess = false;
            }

            bool isWebP = imageData.Length >= 12 &&
                          imageData[0] == (byte)'R' && imageData[1] == (byte)'I' && imageData[2] == (byte)'F' && imageData[3] == (byte)'F' &&
                          imageData[8] == (byte)'W' && imageData[9] == (byte)'E' && imageData[10] == (byte)'B' && imageData[11] == (byte)'P';

            if (!loadSuccess || isWebP)
            {
                Texture2D webpTexture = DecodeWebPImage(imageData);
                if (webpTexture != null)
                {
                    if (texture != null)
                    {
                        UnityEngine.Object.DestroyImmediate(texture);
                    }
                    texture = webpTexture;
                    loadSuccess = true;
                }
            }

            if (loadSuccess && texture != null)
            {
                model3DSnapshotTextures.Add(texture);
                Repaint();
            }
            else
            {
                if (texture != null)
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }
                Debug.LogWarning($"[LudoAIPlugin] Failed to decode 3D model snapshot from: {snapshotUrl}");
            }
        }
    }

    // ============================
    // ===== AUDIO API CALLS ======
    // ============================

    private IEnumerator CreateSoundEffect()
    {
        // Validate parameters
        if (!ValidateRequired(soundEffectDescription, "Sound effect description"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateRange(soundEffectDuration, 0, SoundEffectMaxSeconds, "Sound effect duration"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["description"] = soundEffectDescription,
            ["duration"] = soundEffectDuration,
            ["augment_prompt"] = soundEffectAugment,
            ["loop"] = soundEffectLoop
        };

        yield return GenerateAudio("/audio/sound-effect", requestData, "sound effect", "Sound Effect", audio => currentSoundEffect = audio);
    }

    private IEnumerator CreateMusic()
    {
        // Validate parameters
        if (!ValidateRequired(musicDescription, "Music description"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["description"] = musicDescription,
            ["duration"] = musicDuration,
            ["augment_prompt"] = musicAugment,
            ["loop"] = musicLoop
        };

        // Add optional lyrics
        if (!string.IsNullOrEmpty(musicLyrics))
            requestData["lyrics"] = musicLyrics;

        yield return GenerateAudio("/audio/music", requestData, "music", "Music", audio => currentMusic = audio);
    }

    private IEnumerator CreateVoice()
    {
        // Validate parameters
        if (string.IsNullOrEmpty(voiceDescription) && string.IsNullOrEmpty(voiceImage))
        {
            statusMessage = "Enter a voice description or a character image.";
            EditorUtility.DisplayDialog("Voice Error", statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        if (!ValidateRequired(voiceText, "Voice text"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateTextLength(voiceText, VoiceTextMax, "Voice text"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["text"] = voiceText,
            ["type"] = voiceType,
            ["augment_prompt"] = voiceAugment
        };
        if (!string.IsNullOrEmpty(voiceDescription))
            requestData["voice_description"] = voiceDescription;
        if (!string.IsNullOrEmpty(voiceImage))
        {
            string normalizedVoiceImage = NormalizeImageInputForApi(voiceImage);
            if (string.IsNullOrEmpty(normalizedVoiceImage))
            {
                statusMessage = "Failed to prepare the character image.";
                EditorUtility.DisplayDialog("Voice Error", statusMessage, "OK");
                isProcessing = false;
                yield break;
            }
            requestData["image"] = normalizedVoiceImage;
        }

        yield return GenerateAudio("/audio/voice", requestData, "voice", "Voice", audio => currentVoice = audio);
    }

    private IEnumerator CreateSpeech()
    {
        // Validate parameters
        if (!ValidateRequired(speechText, "Speech text"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateTextLength(speechText, SpeechTextMax, "Speech text"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateRequired(speechSample, "Voice sample"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["text"] = speechText,
            ["sample"] = speechSample
        };
        if (!string.IsNullOrWhiteSpace(speechDelivery))
            requestData["delivery"] = speechDelivery.Trim();

        yield return GenerateAudio("/audio/speech", requestData, "speech", "Speech", audio => currentSpeech = audio);
    }

    private IEnumerator CreateSpeechPreset()
    {
        // Validate parameters
        if (!ValidateRequired(speechPresetText, "Speech text"))
        {
            isProcessing = false;
            yield break;
        }

        if (!ValidateTextLength(speechPresetText, SpeechTextMax, "Speech text"))
        {
            isProcessing = false;
            yield break;
        }

        var requestData = new Dictionary<string, object>
        {
            ["text"] = speechPresetText,
            ["voice_preset_id"] = speechPresetVoiceId,
            ["language"] = speechPresetLanguage
        };
        // Descriptive voices take emotion only; first-name voices take delivery only (the other is a 400).
        if (IsDescriptiveVoice(speechPresetVoiceId))
            requestData["emotion"] = speechPresetEmotion;
        else if (!string.IsNullOrWhiteSpace(speechPresetDelivery))
            requestData["delivery"] = speechPresetDelivery.Trim();

        yield return GenerateAudio("/audio/speech-preset", requestData, "speech preset", "Speech Preset", audio => currentSpeechPreset = audio);
    }

    // Shared by every audio generator: run the job, then hand the result to `assign`.
    private IEnumerator GenerateAudio(string endpoint, Dictionary<string, object> requestData, string what, string dialogName, Action<GeneratedAudio> assign)
    {
        var job = new EditorHttpResult();
        yield return RunApiJob(endpoint, requestData, $"Generating {what}", job);

        string dialogTitle = $"{dialogName} Generation Error";
        if (!job.Success)
        {
            statusMessage = FormatEditorHttpError($"generating {what}", job);
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog(dialogTitle, statusMessage, "OK");
            isProcessing = false;
            yield break;
        }

        try
        {
            GeneratedAudio audio = JsonConvert.DeserializeObject<GeneratedAudio>(job.Body);

            if (audio != null && !string.IsNullOrEmpty(audio.Url))
            {
                assign(audio);
                statusMessage = $"{char.ToUpper(what[0])}{what.Substring(1)} generated successfully!";
                Debug.Log($"[LudoAIPlugin] {statusMessage}");
            }
            else
            {
                statusMessage = $"The {what} response contained no audio.";
                Debug.LogWarning($"[LudoAIPlugin] {statusMessage} Body: {job.Body}");
                EditorUtility.DisplayDialog(dialogTitle, statusMessage, "OK");
            }
        }
        catch (Exception e)
        {
            statusMessage = $"Error parsing {what} response: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] {statusMessage}");
            EditorUtility.DisplayDialog(dialogTitle, statusMessage, "OK");
        }

        isProcessing = false;
    }

    // ============================
    // ==== SPRITE SAVE HELPERS ===
    // ============================

    private IEnumerator LoadSpritesheetPreview(string url)
    {
        // Use DownloadHandlerBuffer to handle all image formats including webp
        UnityWebRequest www = UnityWebRequest.Get(url);
        www.SetRequestHeader("x-ludo-tool", "unity");
        www.downloadHandler = new DownloadHandlerBuffer();
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            byte[] imageData = www.downloadHandler.data;
            Texture2D texture = null;
            bool loadSuccess = false;
            bool isWebP = url.EndsWith(".webp", System.StringComparison.OrdinalIgnoreCase);
            
            // Method 1: Try Unity's built-in LoadImage first
            try
            {
                texture = new Texture2D(2, 2);
                loadSuccess = texture.LoadImage(imageData);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LudoAIPlugin] Unity built-in decoder failed for spritesheet preview: {ex.Message}");
                loadSuccess = false;
            }
            
            // Method 2: If Unity's decoder failed and it's a WebP, try unity.webp library
            if (!loadSuccess && isWebP)
            {
                texture = DecodeWebPImage(imageData);
                loadSuccess = (texture != null);
            }
            
            if (loadSuccess && texture != null)
            {
                // Successfully loaded! Convert to PNG format for better compatibility
                byte[] pngData = texture.EncodeToPNG();
                
                // Create display texture from PNG data
                spritesheetPreviewTexture = new Texture2D(2, 2);
                if (spritesheetPreviewTexture.LoadImage(pngData))
                {
                    Debug.Log("[LudoAIPlugin] Spritesheet preview loaded and converted successfully.");
                }
                else
                {
                    // Fallback to original texture
                    spritesheetPreviewTexture = texture;
                    Debug.Log("[LudoAIPlugin] Spritesheet preview loaded successfully.");
                }
            }
            else
            {
                Debug.LogError("[LudoAIPlugin] Failed to load spritesheet preview image data. All decoding methods failed.");
            }
        }
        else
        {
            Debug.LogError($"[LudoAIPlugin] Failed to load spritesheet preview: {www.error}");
        }
    }

    private void SaveSpritesheetToFile(GeneratedSpritesheet spritesheet)
    {
        if (spritesheet == null || string.IsNullOrEmpty(spritesheet.SpriteSheetB64)) return;

        // SpriteSheetB64 is actually a URL, so download it
        EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveSpritesheet(spritesheet));
    }

    private IEnumerator DownloadAndSaveSpritesheet(GeneratedSpritesheet spritesheet)
    {
        // Use DownloadHandlerBuffer to handle all formats
        UnityWebRequest www = UnityWebRequest.Get(spritesheet.SpriteSheetB64);
        www.SetRequestHeader("x-ludo-tool", "unity");
        www.downloadHandler = new DownloadHandlerBuffer();
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LudoAIPlugin] Error downloading spritesheet: {www.error}");
            EditorUtility.DisplayDialog("Error", $"Failed to download spritesheet:\n{www.error}", "OK");
        }
        else
        {
            string extension;
            byte[] finalData = ConvertImageForUnity(www.downloadHandler.data, spritesheet.SpriteSheetB64, out extension);

            string fileName = $"Spritesheet_{spritesheet.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.{extension}";
            string savePath = EditorUtility.SaveFilePanel("Save Spritesheet", "Assets", fileName, extension);

            if (!string.IsNullOrEmpty(savePath))
            {
                File.WriteAllBytes(savePath, finalData);
                AssetDatabase.Refresh();
                Debug.Log($"[LudoAIPlugin] Spritesheet saved to: {savePath}");
                EditorUtility.DisplayDialog("Success", $"Spritesheet saved successfully as {extension.ToUpper()} to:\n{savePath}{NormalMapNote(spritesheet.NormalMapUrl, savePath)}", "OK");
                yield return SaveNormalMapNextTo(spritesheet.NormalMapUrl, savePath);
            }
        }
    }

    private void SaveGifToFile(GeneratedSpritesheet spritesheet)
    {
        if (spritesheet == null || string.IsNullOrEmpty(spritesheet.GifB64)) return;

        // GifB64 holds the gif_url returned by the API
        EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveFile(spritesheet.GifB64, "Save GIF Preview", $"Preview_{DateTime.Now:yyyyMMdd_HHmmss}", "gif", "GIF preview"));
    }

    // ============================
    // === NEW SAVE HELPERS =======
    // ============================

    private void SaveImageToFile(GeneratedImage image)
    {
        if (image == null || string.IsNullOrEmpty(image.Url)) return;

        EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveImage(image));
    }

    private IEnumerator DownloadAndSaveImage(GeneratedImage image)
    {
        string savedPath = null;
        UnityWebRequest www = UnityWebRequest.Get(image.Url);
        www.SetRequestHeader("x-ludo-tool", "unity");
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to download image: {www.error}");
            EditorUtility.DisplayDialog("Download Error", $"Failed to download image: {www.error}", "OK");
            yield break;
        }

        try
        {
            string extension;
            byte[] imageData = ConvertImageForUnity(www.downloadHandler.data, image.Url, out extension);
            string fileName = $"GeneratedImage_{DateTime.Now:yyyyMMdd_HHmmss}.{extension}";
            string savePath = EditorUtility.SaveFilePanel("Save Image", "Assets", fileName, extension);

            if (!string.IsNullOrEmpty(savePath))
            {
                File.WriteAllBytes(savePath, imageData);
                
                if (savePath.StartsWith(Application.dataPath))
                {
                    AssetDatabase.Refresh();
                }
                
                Debug.Log($"[LudoAIPlugin] Image saved to: {savePath}");
                savedPath = savePath;
                EditorUtility.DisplayDialog("Success", $"Image saved successfully to:\n{savePath}{NormalMapNote(image.NormalMapUrl, savePath)}", "OK");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to save image: {e.Message}");
            EditorUtility.DisplayDialog("Save Error", $"Failed to save image: {e.Message}", "OK");
        }
        if (savedPath != null) yield return SaveNormalMapNextTo(image.NormalMapUrl, savedPath);
    }

    private void Save3DModelToFile(Generated3DModel model)
    {
        if (model == null || string.IsNullOrEmpty(model.ModelUrl)) return;

        SaveGlbFromUrl(model.ModelUrl, "Generated3DModel");
    }

    private void SaveGlbFromUrl(string url, string defaultNamePrefix)
    {
        if (string.IsNullOrEmpty(url)) return;

        EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveGlbFromUrl(url, defaultNamePrefix));
    }

    private IEnumerator DownloadAndSaveGlbFromUrl(string url, string defaultNamePrefix)
    {
        UnityWebRequest www = UnityWebRequest.Get(url);
        www.SetRequestHeader("x-ludo-tool", "unity");
        www.timeout = 300;
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to download 3D model: {www.error}");
            EditorUtility.DisplayDialog("Download Error", $"Failed to download 3D model: {www.error}", "OK");
            yield break;
        }

        try
        {
            byte[] modelData = www.downloadHandler.data;
            string extension = url.IndexOf(".fbx", StringComparison.OrdinalIgnoreCase) >= 0 ? "fbx" : "glb";
            string fileName = $"{defaultNamePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.{extension}";
            string defaultDir = Path.Combine(Application.dataPath, "3DModels");
            if (!Directory.Exists(defaultDir))
            {
                Directory.CreateDirectory(defaultDir);
            }
            string savePath = EditorUtility.SaveFilePanel("Save 3D Model", defaultDir, fileName, extension);

            if (!string.IsNullOrEmpty(savePath))
            {
                File.WriteAllBytes(savePath, modelData);

                if (savePath.StartsWith(Application.dataPath))
                {
                    AssetDatabase.Refresh();
                }

                Debug.Log($"[LudoAIPlugin] 3D Model saved to: {savePath}");
                EditorUtility.DisplayDialog("Success", $"3D Model saved successfully to:\n{savePath}", "OK");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to save 3D model: {e.Message}");
            EditorUtility.DisplayDialog("Save Error", $"Failed to save 3D model: {e.Message}", "OK");
        }
    }

    private IEnumerator DownloadAll3DAnimations()
    {
        if (current3DAnimations == null || current3DAnimations.Count == 0)
        {
            yield break;
        }

        string folderPath = EditorUtility.SaveFolderPanel("Save Animation GLBs", "Assets", "3DModels");
        if (string.IsNullOrEmpty(folderPath))
        {
            yield break;
        }

        int savedCount = 0;
        for (int i = 0; i < current3DAnimations.Count; i++)
        {
            AnimationClip3D clip = current3DAnimations[i];
            if (clip == null || string.IsNullOrEmpty(clip.GlbUrl))
            {
                continue;
            }

            statusMessage = $"Downloading animation {i + 1}/{current3DAnimations.Count}...";

            UnityWebRequest www = UnityWebRequest.Get(clip.GlbUrl);
            www.SetRequestHeader("x-ludo-tool", "unity");
            www.timeout = 300;
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[LudoAIPlugin] Failed to download animation {i + 1}: {www.error}");
                continue;
            }

            try
            {
                string title = !string.IsNullOrEmpty(clip.ClipName) ? clip.ClipName : $"Variant{i + 1}";
                string fileName = $"Anim3D_{SanitizeFileName(title)}_{DateTime.Now:yyyyMMdd_HHmmss}_{i + 1}.glb";
                string savePath = Path.Combine(folderPath, fileName);
                File.WriteAllBytes(savePath, www.downloadHandler.data);
                savedCount++;
                Debug.Log($"[LudoAIPlugin] Animation saved to: {savePath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LudoAIPlugin] Failed to save animation {i + 1}: {e.Message}");
            }
        }

        if (folderPath.StartsWith(Application.dataPath) || folderPath.Replace('\\', '/').Contains("/Assets"))
        {
            AssetDatabase.Refresh();
        }

        statusMessage = $"Downloaded {savedCount} of {current3DAnimations.Count} animation GLB(s).";
        EditorUtility.DisplayDialog("Download Complete", statusMessage, "OK");
    }

    private string LoadGlbFromProjectAsDataUri()
    {
        string path = EditorUtility.OpenFilePanel("Select GLB Model", "Assets", "glb");
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        try
        {
            byte[] modelBytes = File.ReadAllBytes(path);
            string base64 = Convert.ToBase64String(modelBytes);
            Debug.Log($"[LudoAIPlugin] Loaded GLB from: {path}");
            return $"data:model/gltf-binary;base64,{base64}";
        }
        catch (Exception e)
        {
            statusMessage = $"Error loading GLB: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] Error loading GLB: {e.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to load GLB: {e.Message}", "OK");
            return null;
        }
    }

    private string LoadImageFileAsDataUri(string path)
    {
        try
        {
            byte[] imageBytes = File.ReadAllBytes(path);
            string dataUri = CompressImageBytesFor3DApi(imageBytes);
            if (string.IsNullOrEmpty(dataUri))
            {
                statusMessage = "Could not decode image. Use PNG, JPEG, or WebP.";
                EditorUtility.DisplayDialog("Error", statusMessage, "OK");
                return null;
            }

            return dataUri;
        }
        catch (Exception e)
        {
            statusMessage = $"Error loading image: {e.Message}";
            Debug.LogError($"[LudoAIPlugin] Error loading image: {e.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to load image: {e.Message}", "OK");
            return null;
        }
    }

    private string NormalizeImageInputForApi(string imageInput)
    {
        if (string.IsNullOrEmpty(imageInput))
        {
            return null;
        }

        // Remote URLs are passed through unchanged.
        if (imageInput.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            imageInput.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return imageInput;
        }

        string data = imageInput.Trim();
        string base64Part = data;
        if (data.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            int comma = data.IndexOf(',');
            if (comma < 0)
            {
                return null;
            }
            base64Part = data.Substring(comma + 1);
        }

        try
        {
            byte[] raw = Convert.FromBase64String(base64Part);
            return CompressImageBytesFor3DApi(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[LudoAIPlugin] Could not normalize image input: {e.Message}");
            return imageInput;
        }
    }

    /// <summary>
    /// Decode any common format, optionally downscale, and encode as RGBA PNG.
    /// The 3D API requires RGBA with transparency — JPEG / flattened RGB is rejected.
    /// Downscaling keeps UnityWebRequest uploads reliable (avoids HTTP 0 transmit failures).
    /// </summary>
    private string CompressImageBytesFor3DApi(byte[] imageBytes)
    {
        if (imageBytes == null || imageBytes.Length < 12)
        {
            return null;
        }

        bool isPng = imageBytes.Length >= 8 &&
                     imageBytes[0] == 0x89 && imageBytes[1] == 0x50 && imageBytes[2] == 0x4E && imageBytes[3] == 0x47;

        Texture2D source = DecodeImageBytesToTexture(imageBytes);
        if (source == null)
        {
            return null;
        }

        int srcW = source.width;
        int srcH = source.height;
        Color32[] pixels = source.GetPixels32();
        bool hasTransparency = false;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a < 255)
            {
                hasTransparency = true;
                break;
            }
        }

        // Prefer original PNG bytes when already RGBA-friendly and reasonably sized —
        // re-encoding can inflate size and Unity may fail the upload (HTTP 0).
        const int maxSide = 1024;
        const int maxPassThroughBytes = 450000;
        if (isPng && hasTransparency && srcW <= maxSide && srcH <= maxSide && imageBytes.Length <= maxPassThroughBytes)
        {
            UnityEngine.Object.DestroyImmediate(source);
            Debug.Log($"[LudoAIPlugin] Using original RGBA PNG for 3D upload ({imageBytes.Length} bytes, {srcW}x{srcH}).");
            return $"data:image/png;base64,{Convert.ToBase64String(imageBytes)}";
        }

        Texture2D working = source;
        bool createdScaled = false;
        if (srcW > maxSide || srcH > maxSide)
        {
            float scale = Mathf.Min((float)maxSide / srcW, (float)maxSide / srcH);
            int newW = Mathf.Max(1, Mathf.RoundToInt(srcW * scale));
            int newH = Mathf.Max(1, Mathf.RoundToInt(srcH * scale));
            working = ResizeTexture(source, newW, newH);
            createdScaled = true;
            Debug.Log($"[LudoAIPlugin] Resized 3D source image to {newW}x{newH} for upload reliability.");
        }

        Texture2D rgba = working;
        if (working.format != TextureFormat.RGBA32 && working.format != TextureFormat.ARGB32)
        {
            rgba = new Texture2D(working.width, working.height, TextureFormat.RGBA32, false);
            rgba.SetPixels32(working.GetPixels32());
            rgba.Apply(false, false);
        }

        int outW = rgba.width;
        int outH = rgba.height;
        byte[] pngBytes = rgba.EncodeToPNG();

        if (rgba != working && rgba != source)
        {
            UnityEngine.Object.DestroyImmediate(rgba);
        }
        if (createdScaled)
        {
            UnityEngine.Object.DestroyImmediate(working);
        }
        UnityEngine.Object.DestroyImmediate(source);

        if (pngBytes == null || pngBytes.Length == 0)
        {
            return null;
        }

        if (!hasTransparency)
        {
            Debug.LogWarning("[LudoAIPlugin] Source image has no transparency. The 3D API requires RGBA with alpha, so generation may fail. Prefer a PNG with a transparent background.");
        }

        Debug.Log($"[LudoAIPlugin] Prepared 3D upload image as RGBA PNG ({pngBytes.Length} bytes, {outW}x{outH}).");
        return $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
    }

    private Texture2D DecodeImageBytesToTexture(byte[] imageBytes)
    {
        bool isWebP = imageBytes.Length >= 12 &&
                      imageBytes[0] == (byte)'R' && imageBytes[1] == (byte)'I' && imageBytes[2] == (byte)'F' && imageBytes[3] == (byte)'F' &&
                      imageBytes[8] == (byte)'W' && imageBytes[9] == (byte)'E' && imageBytes[10] == (byte)'B' && imageBytes[11] == (byte)'P';

        if (isWebP)
        {
            return DecodeWebPImage(imageBytes);
        }

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (texture.LoadImage(imageBytes, false))
        {
            return texture;
        }

        UnityEngine.Object.DestroyImmediate(texture);
        return DecodeWebPImage(imageBytes);
    }

    private static Texture2D ResizeTexture(Texture2D source, int width, int height)
    {
        RenderTexture rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        RenderTexture prev = RenderTexture.active;
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;
        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        result.Apply(false, false);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return result;
    }

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return "clip";
        }

        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        name = name.Trim();
        return string.IsNullOrEmpty(name) ? "clip" : name;
    }

    private void SaveGeneratedAudioToFile(GeneratedAudio audio, string defaultName)
    {
        if (audio == null || string.IsNullOrEmpty(audio.Url)) return;

        EditorCoroutineUtility.StartCoroutineOwnerless(DownloadAndSaveGeneratedAudio(audio, defaultName));
    }

    private IEnumerator DownloadAndSaveGeneratedAudio(GeneratedAudio audio, string defaultName)
    {
        // The API returns MP3; keep the URL's extension so Unity imports it as what it is.
        string extension = ExtensionFromUrl(audio.Url, "mp3");
        yield return DownloadAndSaveFile(audio.Url, "Save Audio", $"{defaultName}_{DateTime.Now:yyyyMMdd_HHmmss}", extension, "Audio");
    }

    // Downloads `url` and saves it unchanged wherever the user picks.
    private IEnumerator DownloadAndSaveFile(string url, string dialogTitle, string baseName, string extension, string what)
    {
        UnityWebRequest www = UnityWebRequest.Get(url);
        www.SetRequestHeader("x-ludo-tool", "unity");
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to download {what}: {www.error}");
            EditorUtility.DisplayDialog("Download Error", $"Failed to download {what}: {www.error}", "OK");
            yield break;
        }

        try
        {
            string savePath = EditorUtility.SaveFilePanel(dialogTitle, "Assets", $"{baseName}.{extension}", extension);

            if (!string.IsNullOrEmpty(savePath))
            {
                File.WriteAllBytes(savePath, www.downloadHandler.data);

                if (savePath.StartsWith(Application.dataPath))
                {
                    AssetDatabase.Refresh();
                }

                Debug.Log($"[LudoAIPlugin] {what} saved to: {savePath}");
                EditorUtility.DisplayDialog("Success", $"{what} saved successfully to:\n{savePath}", "OK");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LudoAIPlugin] Failed to save {what}: {e.Message}");
            EditorUtility.DisplayDialog("Save Error", $"Failed to save {what}: {e.Message}", "OK");
        }
    }

    // Generated images arrive as WebP, which Unity does not import; decode (unity.webp)
    // and re-encode as PNG. If that fails, keep the original bytes under their real
    // extension rather than mislabel them.
    private byte[] ConvertImageForUnity(byte[] imageData, string url, out string extension)
    {
        Texture2D texture = DecodeImageBytesToTexture(imageData);
        if (texture != null)
        {
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            if (png != null && png.Length > 0)
            {
                extension = "png";
                return png;
            }
        }

        extension = ExtensionFromUrl(url, "webp");
        Debug.LogWarning($"[LudoAIPlugin] Could not convert the image to PNG; saving it as .{extension}. Unity cannot import WebP; convert it before use.");
        return imageData;
    }

    private static string ExtensionFromUrl(string url, string fallback)
    {
        try
        {
            string ext = Path.GetExtension(new Uri(url).AbsolutePath).TrimStart('.').ToLowerInvariant();
            return string.IsNullOrEmpty(ext) ? fallback : ext;
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    // ============================
    // === INITIAL PAYLOAD CLASSES =
    // ============================

    // ============================
    // ===== SPRITE DATA CLASSES ==
    // ============================

    [Serializable]
    public class GeneratedSprite
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("motion_prompt")]
        public string MotionPrompt { get; set; }

        [JsonProperty("original_prompt")]
        public string OriginalPrompt { get; set; }

        [JsonProperty("prompt")]
        public string Prompt { get; set; }

        [JsonProperty("image")]
        public SpriteImage Image { get; set; }
    }

    [Serializable]
    public class SpriteImage
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; }

        [JsonProperty("prompt")]
        public string Prompt { get; set; }

        [JsonProperty("hints")]
        public List<string> Hints { get; set; }

        [JsonProperty("image_type")]
        public string ImageType { get; set; }

        [JsonProperty("is_safe")]
        public bool IsSafe { get; set; }

        [JsonProperty("nsfw_prob")]
        public float NsfwProb { get; set; }

        [JsonProperty("original_hints")]
        public List<string> OriginalHints { get; set; }

        [JsonProperty("request_id")]
        public string RequestId { get; set; }

        [JsonProperty("selected_perspective")]
        public string SelectedPerspective { get; set; }

        [JsonProperty("selected_style")]
        public string SelectedStyle { get; set; }
    }

    [Serializable]
    public class GeneratedSpritesheet
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("sprite_sheet_b64")]
        public string SpriteSheetB64 { get; set; }

        [JsonProperty("sprite_sheet")]
        public SpritesheetInfo SpriteSheet { get; set; }

        [JsonProperty("gif_b64")]
        public string GifB64 { get; set; }

        [JsonProperty("preview_video_b64")]
        public string PreviewVideoB64 { get; set; }

        [JsonProperty("num_frames")]
        public int NumFrames { get; set; }

        [JsonProperty("target_frame_size")]
        public int TargetFrameSize { get; set; }

        [JsonProperty("loop")]
        public bool Loop { get; set; }

        [JsonProperty("crop")]
        public bool Crop { get; set; }

        [JsonProperty("duration")]
        public float Duration { get; set; }

        [JsonProperty("start_timestamp")]
        public float StartTimestamp { get; set; }

        [JsonProperty("end_timestamp")]
        public float EndTimestamp { get; set; }

        [JsonProperty("pixel_art_filter")]
        public string PixelArtFilter { get; set; }

        [JsonProperty("original_prompt")]
        public string OriginalPrompt { get; set; }

        [JsonProperty("motion_prompt")]
        public string MotionPrompt { get; set; }

        [JsonProperty("image")]
        public SpriteImage Image { get; set; }

        [JsonProperty("video")]
        public VideoInfo Video { get; set; }

        [JsonProperty("audio_url")]
        public string AudioUrl { get; set; }

        // With save_normals: the normal map (lossless WebP), saved next to the file.
        [JsonProperty("normal_map_url")]
        public string NormalMapUrl { get; set; }
    }

    [Serializable]
    public class SpritesheetInfo
    {
        [JsonProperty("format")]
        public string Format { get; set; }

        [JsonProperty("format_description")]
        public string FormatDescription { get; set; }
    }

    [Serializable]
    public class VideoInfo
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }
    }
    // ============================
    // ===== NEW DATA CLASSES =====
    // ============================

    [Serializable]
    public class GeneratedImage
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        // With save_normals: the normal map (lossless WebP), saved next to the file.
        [JsonProperty("normal_map_url")]
        public string NormalMapUrl { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; }
    }

    [Serializable]
    public class Generated3DModel
    {
        [JsonProperty("model_url")]
        public string ModelUrl { get; set; }

        [JsonProperty("snapshots")]
        public List<string> Snapshots { get; set; }

        [JsonProperty("rigged")]
        public bool Rigged { get; set; }

        // Whether the rig passed the humanoid check; null when not reported.
        [JsonProperty("animatable")]
        public bool? Animatable { get; set; }
    }

    [Serializable]
    public class Rigged3DModelResult
    {
        [JsonProperty("model_url")]
        public string ModelUrl { get; set; }

        [JsonProperty("rigged")]
        public bool Rigged { get; set; }

        [JsonProperty("animatable")]
        public bool? Animatable { get; set; }
    }

    [Serializable]
    public class AnimationCandidates
    {
        [JsonProperty("animations")]
        public List<AnimationClip3D> Animations { get; set; }
    }

    [Serializable]
    public class AnimationClip3D
    {
        [JsonProperty("clip_name")]
        public string ClipName { get; set; }

        [JsonProperty("prompt")]
        public string Prompt { get; set; }

        [JsonProperty("preset_id")]
        public string PresetId { get; set; }

        [JsonProperty("animation_id")]
        public string AnimationId { get; set; }

        [JsonProperty("mirror")]
        public bool Mirror { get; set; }

        [JsonProperty("mode")]
        public string Mode { get; set; }

        [JsonProperty("seed")]
        public int Seed { get; set; }

        [JsonProperty("glb_url")]
        public string GlbUrl { get; set; }

        [JsonProperty("preview_url")]
        public string PreviewUrl { get; set; }

        [JsonProperty("motion")]
        public float Motion { get; set; }

        [JsonProperty("fit_rmse")]
        public float FitRmse { get; set; }
    }

    [Serializable]
    public class GeneratedAudio
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        // Seconds; null when the response leaves it out.
        [JsonProperty("duration")]
        public float? Duration { get; set; }
    }

    // VideoResult: extendVideo, createVideoFromAudio, removeVideoBackground.
    [Serializable]
    public class GeneratedVideo
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("duration")]
        public float? Duration { get; set; }

        [JsonProperty("has_audio")]
        public bool? HasAudio { get; set; }
    }

    // One clip of an Export 3D request (animation_url + its name in the file).
    public class ExportAnimation
    {
        public string Url { get; set; }
        public string Name { get; set; }
    }

    [Serializable]
    public class Export3DResult
    {
        [JsonProperty("file_url")]
        public string FileUrl { get; set; }

        [JsonProperty("format")]
        public string Format { get; set; }

        // zip for fbx and obj, else the format itself
        [JsonProperty("file_type")]
        public string FileType { get; set; }

        [JsonProperty("animations")]
        public int Animations { get; set; }
    }

    [Serializable]
    public class TileResult
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("image_type")]
        public string ImageType { get; set; }

        [JsonProperty("grid")]
        public string Grid { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; }
    }

    [Serializable]
    public class TilesetResult
    {
        [JsonProperty("atlas_url")]
        public string AtlasUrl { get; set; }

        [JsonProperty("normal_map_url")]
        public string NormalMapUrl { get; set; }

        [JsonProperty("preview_url")]
        public string PreviewUrl { get; set; }

        [JsonProperty("grid")]
        public string Grid { get; set; }

        [JsonProperty("kind")]
        public string Kind { get; set; }

        [JsonProperty("tile_width")]
        public int TileWidth { get; set; }

        [JsonProperty("tile_height")]
        public int TileHeight { get; set; }

        [JsonProperty("transparent")]
        public bool Transparent { get; set; }

        [JsonProperty("tiles")]
        public JArray Tiles { get; set; }
    }
    // POST /assets/image/svg
    public class SvgResult
    {
        [JsonProperty("svg_url")]
        public string SvgUrl { get; set; }

        // A WebP preview of the SVG, at most 512px on its longest side.
        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; }
    }

    [Serializable]
    public class AnimatedSpriteResponse
    {
        [JsonProperty("spritesheet_url")]
        public string SpritesheetUrl { get; set; }

        [JsonProperty("video_url")]
        public string VideoUrl { get; set; }

        [JsonProperty("gif_url")]
        public string GifUrl { get; set; }

        [JsonProperty("audio_url")]
        public string AudioUrl { get; set; }

        // With save_normals: the normal map (lossless WebP), saved next to the file.
        [JsonProperty("normal_map_url")]
        public string NormalMapUrl { get; set; }

        [JsonProperty("num_frames")]
        public int NumFrames { get; set; }

        [JsonProperty("num_cols")]
        public int NumCols { get; set; }

        [JsonProperty("num_rows")]
        public int NumRows { get; set; }

        [JsonProperty("duration")]
        public float Duration { get; set; }
    }

    // GET /assets/sprite/directional-styles
    [Serializable]
    public class DirectionalStylesResponse
    {
        [JsonProperty("styles")]
        public List<DirectionalStyle> Styles { get; set; }

        [JsonProperty("perspectives")]
        public List<string> Perspectives { get; set; }

        [JsonProperty("directions")]
        public List<string> Directions { get; set; }
    }

    [Serializable]
    public class DirectionalStyle
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("label")]
        public string Label { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("family")]
        public string Family { get; set; }

        [JsonProperty("pixel")]
        public bool Pixel { get; set; }

        [JsonProperty("thumbnail_url")]
        public string ThumbnailUrl { get; set; }

        [JsonProperty("version")]
        public int Version { get; set; }

        [JsonProperty("settings")]
        public List<DirectionalStyleSetting> Settings { get; set; }

        [JsonProperty("advanced_settings")]
        public List<DirectionalStyleSetting> AdvancedSettings { get; set; }
    }

    // kind: choice | bool | color (a color also takes any #rrggbb). Values keep their JSON
    // type (a pixel resolution is a number), so they are sent back exactly as listed.
    [Serializable]
    public class DirectionalStyleSetting
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("label")]
        public string Label { get; set; }

        [JsonProperty("kind")]
        public string Kind { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("options")]
        public List<DirectionalStyleOption> Options { get; set; }

        [JsonProperty("default")]
        public JToken Default { get; set; }
    }

    [Serializable]
    public class DirectionalStyleOption
    {
        [JsonProperty("label")]
        public string Label { get; set; }

        [JsonProperty("value")]
        public JToken Value { get; set; }
    }

    // GET /assets/sprite/animation-presets
    [Serializable]
    public class AnimationPresetsResponse
    {
        [JsonProperty("animations")]
        public List<AnimationPreset> Animations { get; set; }
    }

    [Serializable]
    public class AnimationPreset
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("category")]
        public string Category { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("preview_url")]
        public string PreviewUrl { get; set; }
    }

    // POST /assets/image/pixel-art
    [Serializable]
    public class PixelArtResult
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        // The pixel size used, in the input's pixels: the one sent, or the detected one (can be fractional).
        [JsonProperty("pixel_size")]
        public float PixelSize { get; set; }

        [JsonProperty("columns")]
        public int Columns { get; set; }

        [JsonProperty("rows")]
        public int Rows { get; set; }
    }

    // GET /assets/animations (My Animations) and the result of POST /assets/animation
    [Serializable]
    public class AnimationsResult
    {
        [JsonProperty("animations")]
        public List<PublicAnimation> Animations { get; set; }
    }

    [Serializable]
    public class PublicAnimation
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("prompt")]
        public string Prompt { get; set; }

        [JsonProperty("caption")]
        public string Caption { get; set; }

        [JsonProperty("duration")]
        public float Duration { get; set; }

        [JsonProperty("loop")]
        public bool Loop { get; set; }

        // An mp4 of the move on a mannequin; it does not expire.
        [JsonProperty("preview_url")]
        public string PreviewUrl { get; set; }

        [JsonProperty("created_at")]
        public long CreatedAt { get; set; }
    }

    [Serializable]
    public class DirectionalPreviewResponse
    {
        [JsonProperty("previews")]
        public List<DirectionalPreview> Previews { get; set; }
    }

    [Serializable]
    public class DirectionalPreview
    {
        [JsonProperty("direction")]
        public string Direction { get; set; }

        [JsonProperty("frame_urls")]
        public List<string> FrameUrls { get; set; }

        [JsonProperty("num_frames")]
        public int NumFrames { get; set; }

        [JsonProperty("fps")]
        public float Fps { get; set; }
    }

    [Serializable]
    public class DirectionalSpritesResponse
    {
        [JsonProperty("sheets")]
        public List<DirectionalSheet> Sheets { get; set; }
    }

    [Serializable]
    public class DirectionalSheet
    {
        [JsonProperty("direction")]
        public string Direction { get; set; }

        [JsonProperty("spritesheet_url")]
        public string SpritesheetUrl { get; set; }

        [JsonProperty("gif_url")]
        public string GifUrl { get; set; }

        // With save_normals: the normal map (lossless WebP), saved next to the file.
        [JsonProperty("normal_map_url")]
        public string NormalMapUrl { get; set; }

        [JsonProperty("num_frames")]
        public int NumFrames { get; set; }

        [JsonProperty("num_cols")]
        public int NumCols { get; set; }

        [JsonProperty("num_rows")]
        public int NumRows { get; set; }

        [JsonProperty("fps")]
        public float Fps { get; set; }
    }

    [Serializable]
    public class DirectionalStillsResponse
    {
        [JsonProperty("images")]
        public List<DirectionalStill> Images { get; set; }
    }

    [Serializable]
    public class DirectionalStill
    {
        [JsonProperty("direction")]
        public string Direction { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }

        // With save_normals: the normal map (lossless WebP), saved next to the file.
        [JsonProperty("normal_map_url")]
        public string NormalMapUrl { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; }
    }

    // GET /assets/jobs/{id} (and the 202 a generation endpoint answers with).
    [Serializable]
    public class ApiJob
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("task_type")]
        public string TaskType { get; set; }

        // queued | running | succeeded | failed | canceled
        [JsonProperty("status")]
        public string Status { get; set; }

        // Present when succeeded: the operation's documented response body.
        [JsonProperty("result")]
        public JToken Result { get; set; }

        [JsonProperty("error")]
        public ApiJobError Error { get; set; }

        // Present while queued/running: wait at least this long before polling again.
        [JsonProperty("poll_after_ms")]
        public int? PollAfterMs { get; set; }
    }

    [Serializable]
    public class ApiJobError
    {
        [JsonProperty("status")]
        public int? Status { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }
    }
}