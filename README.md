# Ludo AI Plugin for Unity - Complete Guide

![Ludo AI Plugin](https://ludo.ai/logo.png)

> **AI-Powered Asset Generation for Unity**  
> Generate sprites, images, 3D models, and audio directly in your Unity Editor using Ludo AI's powerful API.

---

## What's New in 1.0.13

- **Hydra 2 is the new default model** for **Animate Sprite** and **Edit Spritesheet**: much finer detail and a higher resolution than Hydra, at the same price (3 credits per second), and it still comes with a sound effect. It replaces Hydra in the model lists.
- **AI upscale (1.5x) is gone from Frame Size**, as on Ludo. Use **Max** for the full resolution.

## What's New in 1.0.12

- **Create 3D**: the **Prop** model's hint now reads "Good for simple characters, props, and environment pieces", as on Ludo.

## What's New in 1.0.11

- **Video** (a new tab) with three tools that start from what you have:
  - **Video from Audio**: a clip from a first frame that follows a sound of up to 10 seconds. A character says a voice line in sync, the scene reacts on cue to a sound effect, or moves to music; the sound becomes the clip's soundtrack. Runs on Ignis, 1 credit per second of the clip. **Make a Video from This Sound** on a sound effect, voice or speech result, and **Video from Audio** on a generated image, bring them here.
  - **Extend Video**: continues a video you generated on Ludo in the last 7 days by 1 to 8 seconds, with an optional description of what happens next and an optional end frame. The result is the whole clip, so it can be extended again. Ignis, 1 credit per second added.
  - **Remove Background**: the clip with a transparent background, saved as a **WebM with an alpha channel** (VP9), not an MP4. From a video you generated or a file of your own (MP4, WebM or MOV, up to 15MB). 0.5 credits per second, each started second counted.
- A transparent video cannot be extended or have its background removed again: Ludo refuses it, and the plugin shows why. Keep the source.
- **Edit Spritesheet**: Griffin edits cost 15 credits (was 10), as on Ludo.

## What's New in 1.0.10

- **Edit Spritesheet** (a new **Sprites & Images** subtab): change a spritesheet you generated in the last 7 days. **Edit with a Prompt** re-prompts the animation with Hydra, Griffin or Ignis (optionally with up to 5 reference images); **Outpaint** extends the frame beyond its borders; **Fix Loop** regenerates only the seam of a loop that jumps; **Improve** re-renders a Hydra sheet with finer detail. Frames, frame size, crop, pixel grid and snap colors keep the source's settings unless you set them. **Edit This Spritesheet** on an Animate Sprite result opens it there.
- **Ambiance** (a new **Audio** subtab): a continuous background soundscape that loops ("windy forest at dusk", "busy tavern interior"), up to 20 seconds, 0.2 credits per second (at least 1).
- **Edit Image: Convert to SVG** (1 credit): the same picture as vector shapes, at the image's own size, for UI elements, icons and flat illustrations. **Save SVG** writes the `.svg`; Unity imports it with the Vector Graphics package.

## What's New in 1.0.9

- **Tileset** (a new **Sprites & Images** subtab): a 16-tile set for a 2D map, every arrangement the map needs so edges and corners fall into place, on a square, 2:1 isometric or true isometric grid. Make a seamless base tile for each terrain, or for a line such as a road or fence (0.5 credits each), build a **Terrain** set (A blending into B) or a **Lines** set (a line over a ground) from them (1 credit), and change the whole set with one sentence ("cover the ground in snow", 1 credit). **Save Tileset** writes the atlas as PNG, its optional normal map, and `<name>.tiles.json`: each tile's row and column with its corner terrains or line sides, for your autotile or Rule Tile setup.
- **Export 3D** (a new **3D Models** subtab, free): turn a GLB into an **FBX** (a zip with the FBX and its textures; a rigged model keeps its skeleton, and its animation clips go into the same file, so Unity imports them as clips of one model), **OBJ**, **STL**, **PLY** or **OFF**, or bundle the clips into one **GLB**. **Export Model with These Animations (FBX)** on Animate 3D's candidates does it in one click; **Export** buttons on Create and Rig hand the model over.
- **Create 3D: Low Poly** (10 credits): clean, game-ready quad meshes with artist-style topology, up to 10,000 faces. A GLB stores triangles, so export it as FBX or OBJ to get the quads.
- **Create 3D: the back view works with every model**, Hero included.
- **Rigging says when a model is not animatable**: a rig that fails Ludo's humanoid check still works, but Animation Clips, My Animations and Directional Sprites refuse it; the plugin now says so under the model.
- **Animate 3D from a text description is marked experimental**: it only does idle motions (breathing, swaying, bobbing) on models that are not humanoids. For a humanoid character use an Animation Clip or My Animation.
- **Audio: From a Sample** (a new **Audio** subtab): **Remix** a sound effect, ambiance or track into a variation of the same length, **Extend** it to a longer total length (only the added part is charged), or make a new piece in its **Same Style** (a voice as the sample gives a song sung in that voice). **Use as Sample** on any generated audio hands it over with its type and lyrics, or pick an audio file from the project.
- **Audio is priced by what it makes**, with longer limits: sound effects 0.2 credits per second, up to 20 s (was 10); music 1 credit per minute, up to 5 minutes, with a new **Duration** choice; speech 10 (clone) or 5 (preset) credits per 1,000 characters, up to 1,000 characters (was 250). Each at least 1 credit (speech 0.5); the price is shown next to the setting. The first-name preset voices (Rachel, Aria, ...) come first, Rachel by default.
- **Animate Sprite: Snap Colors** for pixel-art sheets: **Adaptive** (default: the input frames' colours plus the few an effect needs), **Strict** (only the input frames' colours) or **Off**.
- **Upscale Image** follows Ludo's limit: the source must be at most 3 megapixels (e.g. 1700x1700 or 2000x1500) as well as under 2048px on its longest side; the result can be up to about 3.1 megapixels.

## What's New in 1.0.8

- **Ignis and Ignis Pixel replace Forge and Forge Pixel** in **Animate Sprite**: Ludo's new lowest-cost animation models, 1.5 credits per second from 1 to 5 seconds, whether you animate from a text description, an Animation Clip or one of My Animations (Forge cost 2 credits per second on the last two). Ignis is for simple body shapes and simple actions, Ignis Pixel for low-res pixel art. Forge and Forge Pixel are legacy on Ludo since 16 November 2026 and are no longer offered by the plugin.

## What's New in 1.0.7

- **My Animations**: generate an animation from a short description (**Generate Animation**, 0.5 credits) and use it on any humanoid character. Your animations, including the ones made in the Ludo web app, are listed under **My Animation** in **Directional Sprites**, **Animate 3D** and **Animate Sprite**, next to the **Animation Clips** (what the plugin called animation presets).
- **Mirror**: play an Animation Clip or one of My Animations on the other side, left and right swapped, in all three tools.
- **Animate 3D** can retarget an Animation Clip or one of My Animations onto a rigged model (0.5 credits), as well as animate from a text prompt.
- **Animate Sprite** can play an Animation Clip or one of My Animations on a sprite, seen from the camera view the sprite is drawn from, as well as animate from a text description.
- **Directional Sprites: Accessories**: add weapons and accessories (a sword, a shield, a helmet...) as 3D items. Ludo fits each one automatically for what it is; check it on Ludo's previews, adjust size, position and rotation with numbers, and put them on the model, which then renders with them in every view. Free.
- **Create 3D: Generate Starting Image** (0.5 credits): describe a character, or pick an image to redraw as a 3D render, and the result is ready for **Create 3D Model**.
- **Edit Image**: a new **Sprites & Images** subtab, and an **Edit** button on every generated image. **Edit Image** changes an image from a description (0.5 credits); **Edit with Mask** and **Erase with Mask** change or remove only the area a mask image marks (1 credit). Masks are images you pick from the project. **Convert to Pixel Art** (free) is there too, with the pixel size and number of colors you choose, and **Generate Normal Map** (free) for an image you already have.
- **Normal maps** for 2D lighting: a **Normal Map** option on **Generate Sprite** (free), **Animate Sprite** (0.5 credits) and **Directional Sprites** (0.5 credits per sheet, free with stills). Saving the image or sheet saves its normal map next to it as `<name>_normal.png`.
- **Use Pixel Grid** on **Animate Sprite**: turn it off when a detected pixel grid is wrong for your sprite.
- **Loop** for sound effects and music: generate audio that loops seamlessly.
- **Art styles renamed to match Ludo**: the pixel-art styles are now **Micro Pixel**, **8-Bit Pixel**, **16-Bit Pixel**, **32-Bit Pixel** and **Free Pixel**, and Anime/Manga is **Anime**. The new names keep the old looks, though not always under the same-sounding name: the old 8-Bit is Micro Pixel, 16-Bit is 8-Bit Pixel, 32-Bit is 16-Bit Pixel, Hi-Bit is 32-Bit Pixel and Retro 2D is Free Pixel. A style chosen in an open window before the update moves to its new name.
- **Griffin for sprite animation**: the highest-resolution model, with the best image fidelity. 10 credits per animation, always 5 seconds. The model notes now match Ludo's own.
- **Directional Sprites: the Trim to Loop choice is gone.** Ludo now trims an Animation Clip by its own loop flag and no longer takes a trim setting, so the plugin stops offering and sending it. Keep Ground Travel, Keep Vertical Motion and Seamless Loop work as before.

## What's New in 1.0.6

- **Create 3D: Also Rig the Model uses the general rig**, which suits any shape. Ludo no longer takes a rig type there, so the **Rig Type** choice is gone from Create; the **Rig** tab still offers every rig type.
- **Animation presets work on any rig type**, though retargeting does not succeed on every model. The help text no longer says they need a humanoid template rig.

## What's New in 1.0.5

- **Directional Sprites (BETA)**: a new **3D Models** subtab that renders a 3D model into one spritesheet per direction (up to 8), in a 2D style - pixel art, anime cel, hand-painted, watercolour, comic ink, 3D render and more, each with its own settings. Animate it with a clip from **Animate 3D**, an animation preset, or an animation inside the GLB; check it with a free **Preview** first. Spritesheets cost 1 credit per direction; **stills** (the model as it is, one large image per direction, ready for **Animate Sprite**) cost 0.5.
- **Create 3D**: choose the **Prop** (4 credits) or **Hero** (15 credits, far more detailed, front image only) model, and **Also Rig the Model** in the same call (+1 credit, charged only if it comes back rigged).
- **Upscale Image**: a new **Sprites & Images** subtab, and an **Upscale** button on every generated image. Up to 4x, capped at 2048px; the upscaled image is a new image. 0.5 credits.
- **Audio**: voices can be designed from a **character image**; first-name preset voices and voice cloning take a **delivery** note ("whispering, out of breath"); the full preset list (35 voices); text limits match the API (voice 100, speech 250 characters) instead of being cut off.

## What's New in 1.0.4

- **The plugin now tells Ludo which version it is** (an `x-ludo-tool-version` header on every API request), so we can tell when older builds are still in use. No change to what you see or generate.

## What's New in 1.0.3

- **Works with the current Ludo AI API.** Generations now run as jobs on Ludo's queue: the plugin submits the job, shows its progress (queued / running and elapsed time) and picks up the result when it's ready. Version 1.0.2 stopped working when the API switched to jobs on September 10, 2026 - please update.
- **Current sprite animation models**: Hydra (default, also generates a sound effect), Griffin, Ignis and Ignis Pixel, each with the durations it supports.
- **3D back view**: Create 3D accepts an optional image of the subject seen from behind, so the back of the model follows it instead of being invented.
- **Up-to-date options**: art styles, perspectives, image types and frame sizes match the API; manual margins are set per axis (horizontal / vertical); optional GIF output.
- **Saved files are what they say they are**: images and spritesheets are converted from WebP and saved as real PNGs, audio is saved as MP3, and "Save GIF Preview" works.
- **Clearer errors**: the API's own message is shown (e.g. "Your generation queue is full") instead of a bare HTTP status.
- **Quieter**: the plugin no longer reacts to errors from your own scripts in the Console. The retired Projects/Scripts features were removed.

---

## Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Installation](#installation)
- [Quick Start](#quick-start)
- [Sprites & Images](#sprites--images)
- [3D Models](#3d-models)
- [Audio Generation](#audio-generation)
- [Video](#video)
- [Settings](#settings)
- [Best Practices](#best-practices)
- [Troubleshooting](#troubleshooting)
- [API & MCP Integration](#api--mcp-integration)
- [FAQ](#faq)

---

## Overview

The **Ludo AI Plugin** is a Unity Editor extension that integrates AI-powered asset generation directly into your workflow. Create game-ready sprites, images, 3D models, sound effects, music, and voice lines without leaving Unity.

### Key Benefits

- **Fast Prototyping**: Generate placeholder assets in seconds
- **No External Tools**: Everything works directly in Unity Editor
- **AI-Powered**: Describe what you want in plain text
- **Multiple Asset Types**: Sprites, images, 3D models, audio
- **Batch Generation**: Create multiple variations at once
- **Direct Import**: Assets save directly to your project

### Compatibility

- **Unity Version**: Unity 2020.2 or later
- **Platform**: Unity Editor only (Windows, macOS, Linux)
- **Dependencies**: Included (Editor Coroutines, Newtonsoft.Json, WebP support)

---

## Features

### Sprite & Image Generation
- Generate sprites and images from text descriptions
- 22 image types: sprites, icons, logos, UI assets, portraits, card art, backgrounds, tiles, textures and more
- 30+ art styles (Micro, 8-Bit, 16-Bit and 32-Bit Pixel, Free Pixel, Low Poly, Anime, Watercolor, etc.)
- 10 perspective options (Top-Down, Isometric, Side-Scroll, High Angle, etc.)
- Multiple aspect ratios (1:1, 16:9, 9:16, etc.)
- Batch generation (1-8 images at once)
- Edit an image with a description, or only a masked area (Edit with Mask, Erase with Mask); Convert to Pixel Art (free); Generate Normal Map for an existing image (free); Convert to SVG
- Tilesets for 2D maps: seamless base tiles, 16-tile terrain or lines sets (square, 2:1 isometric, true isometric), whole-set edits, saved with their tile layout

### Sprite Animation
- Convert static sprites to animated spritesheets
- Models: Hydra 2 (default, with sound effect), Griffin (highly detailed sprites with fast motion), Ignis (cheapest), Ignis Pixel (pixel art)
- Control frame count (4-64 frames)
- Frame sizes from 32x32 to 384x384, Max or matching the input frame
- Export as spritesheet (PNG), GIF, and the sound effect (Hydra 2 and Ignis)
- Edit a generated spritesheet: re-prompt it, outpaint, fix its loop, or improve a legacy Hydra sheet

### 3D Model Generation
- Convert 2D images to 3D models (Prop, Hero or Low Poly), optionally with a back view of the subject
- Rig models with Mixamo-friendly joint naming for Unity (BETA)
- Animate rigged models with Animation Clips, My Animations, or idle motions from a text description (BETA)
- Adjustable face count (1,000-200,000; Low Poly up to 10,000)
- Texture sizes 1024x1024 or 2048x2048 (API-supported)
- PBR or simple textures
- GLB, or Export 3D to FBX (with rig and animations), OBJ, STL, PLY or OFF

### Audio Generation
- **Sound Effects**: up to 20 seconds
- **Music**: up to 5 minutes, with optional lyrics
- **Ambiance**: looping background soundscapes, up to 20 seconds
- **From a Sample**: remix, extend, or make a new piece in the style of audio you have
- **Voice**: AI-generated voices (human/non-human)
- **Speech (Clone)**: Clone voices from samples
- **Speech (Preset)**: 35 preset voices (21 first-name voices with a delivery note, 14 descriptive with 8 emotions), 80+ languages

### Video
- **Video from Audio**: a clip from a first frame that follows a sound (lip sync for voice lines)
- **Extend Video**: continue a video you generated by 1 to 8 seconds
- **Remove Background**: a transparent WebM from a generated video or a file of your own

---

## Installation

### Step 1: Install the Plugin

1. Download **`LudoAI_Plugin_1.0.13.unitypackage`** from the [latest release](https://github.com/Ludo-AI/ludo-unity-plugin/releases/latest)
2. In Unity: **Assets** → **Import Package** → **Custom Package...**, pick the file, and click **Import** (or double-click the file with your project open)
3. Everything lands in `Assets/LudoAIPlugin/`, dependencies included (Editor Coroutines, Newtonsoft.Json, WebP decoder)

**Updating from an older version:** import the new package over the old one; Unity replaces the changed files.

### Step 2: Get Your API Key

1. Visit [https://ludo.ai](https://ludo.ai)
2. Sign up or log in to your account
3. Navigate to **Settings** → **API Keys**
4. Generate a new API key or copy your existing one

### Step 3: Configure the Plugin

1. In Unity, go to **Menu Bar** → **Ludo AI** → **Ludo AI Plugin**
2. Click the **Settings** tab
3. Paste your API key in the text field
4. Click **Save API Key**
5. You should see "✓ API Key is set"

### Step 4: Verify Setup

1. Go back to the **Sprites & Images** tab
2. Try generating a simple sprite (e.g., "red apple")
3. If successful, you're ready to go!

---

## Quick Start

### Opening the Plugin

**Menu Bar** → **Ludo AI** → **Ludo AI Plugin**

The plugin window has four main tabs:
- **3D Models**: Create meshes from images, then **Rig** and **Animate** (BETA)
- **Sprites & Images**: Generate and animate sprites
- **Audio**: Create sound effects, music, and voice
- **Settings**: Manage your API key

### Your First Asset

Let's generate a simple sprite:

1. Open the plugin window
2. Go to **Sprites & Images** tab
3. In the prompt field, enter: `"pixel art treasure chest"`
4. Select **Image Type**: "sprite"
5. Select **Art Style**: "16-Bit Pixel"
6. Select **Perspective**: "Top-Down"
7. Click **Generate Image(s)**
8. Wait for generation (usually 10-60 seconds; the status line shows progress)
9. Preview the sprite
10. Click **Save to File** to save it as a PNG

### Your First 3D Model

1. Open the plugin → **3D Models** → **Create 3D**
2. Click **Select from Project** and choose a **PNG with transparency** (RGBA)
3. Set texture size to **1024** or **2048**
4. Click **Create 3D Model** (can take several minutes)
5. Preview snapshots, then **Download 3D Model** or **Use for Rigging**
6. Optional (BETA): **Rig Model** → **Animate 3D** for skeletal animation clips → **Directional Sprites** for 2D spritesheets in eight directions

---

## Sprites & Images

### Generate Sprite

Create sprites, icons, UI assets, backgrounds, textures and more from a description.

**Workflow:**

1. **Enter Description**: Describe what you want clearly
   - Good: "pixel art sword with blue blade"
   - Bad: "weapon"

2. **Image Type**: sprite, sprite-vfx, icon, item-icon, logo, ui_asset, portrait, card-art, screenshot, splash, backgrounds (fixed, side-scrolling, vertical-scrolling, parallax layer), tile, texture, 3d, and more

3. **Art Style**: e.g. Micro Pixel, 8-Bit Pixel, 16-Bit Pixel, 32-Bit Pixel, Free Pixel, Low Poly, Anime, Chibi, Watercolor, Flat Design, or "Any style". The pixel-art styles run from the largest pixels (Micro Pixel) to the most detail (32-Bit Pixel)

4. **Perspective**: e.g. Top-Down, Isometric, Side-Scroll, High Angle, 2.5D, or "Any perspective"

5. **Aspect Ratio**: Default, 1:1, 4:3, 16:9, 19:9, 3:4, 9:16, 9:19

6. **Number of Images**: Generate 1-8 at once

7. **Augment Prompt**: Enable to let AI enhance your description
   **Normal Map** (free): also makes a normal map of each image, for 2D lighting. Saving an image saves its map next to it as `<name>_normal.png` (OpenGL convention, which Unity reads; set its Texture Type to Normal map)

8. **Generate**: Click "Generate Image(s)". The status line shows the job's progress.

9. **Save / Select**: "Save to File" saves a PNG; "Select" makes the image the input for **Animate Sprite**

### Animate Sprite to Spritesheet

Turn static sprites into animated spritesheets.

**Workflow:**

1. **Select Image**: Choose from previously generated images or enter URL

2. **Animation**: **Text Description** (the default), an **Animation Clip** or **My Animation**
   - **Text Description**: describe the animation, e.g. "walking animation cycle", "idle breathing animation"
   - **Animation Clip** or **My Animation**: the move is played on your sprite. Pick the **Camera Height** and **Camera Direction** your sprite is drawn from, add **Extra Instructions** if you like ("keep the cape still") and turn on **Mirror** to swap left and right. Models here are Hydra (3 credits/s), Ignis and Ignis Pixel (1.5 credits/s); there is no Auto margin, AI upscale or Match input frame. See **My Animations** below

3. **Configure Frames**:
   - **Frame Count**: 4, 9, 16, 25, 36, 49, or 64 frames
   - **Frame Size**: 32x32 up to 384x384, Max, or Match input frame
   - **Loop**: Enable for seamless looping animations

4. **Crop & Margins**:
   - **Crop to Content**: Remove empty space
   - **Use Pixel Grid** (on by default): packs the sheet on a detected pixel grid. Turn it off when the detected grid is wrong for your sprite (a smooth sprite coming back as coarse blocks). Ignis Pixel always uses its grid
   - **Snap Colors** (pixel-art sheets only): **Adaptive** (default) keeps the input frames' colours plus the few new ones an effect needs; **Strict** keeps only the input frames' colours, so fire or a glow takes the nearest of them; **Off** keeps the colours as the video model drew them
   - **Margin Mode**: Auto, Manual, or None. In Manual, set the horizontal and vertical margins separately (e.g. more horizontal room for a sword slash, more vertical room for a jump)

5. **Animation Model**:
   - **Hydra 2** (default): Best motion and prompt adherence, with improved resolution and details; also generates a sound effect. 3 credits/s, 3-5 s
   - **Griffin**: Best for highly detailed sprites with fast motion. 10 credits per animation, always 5 s
   - **Ignis**: Cheapest alternative, for simple body shapes and simple actions. 1.5 credits/s, 1-5 s
   - **Ignis Pixel**: Best for low-res pixel art. 1.5 credits/s, 1-5 s

6. **Duration**: The options offered depend on the model

7. **Image Type**: sprite, sprite-vfx, item-icon, ui_asset, logo, tiling sprites, parallax layer, tile, texture, portrait, card-art

8. **Also create a GIF**: Enable to get an animated GIF as well
   **Normal Map** (0.5 credits on top): a normal map of the sheet, frame for frame, saved next to it as `<name>_normal.png`

9. **Generate**: Click "Animate Sprite". The status line shows the job's progress.

10. **Save**: "Save Spritesheet" (PNG), "Save GIF Preview" (when a GIF was requested), "Save Sound Effect" (Hydra 2 and Ignis)

**Using Spritesheets in Unity:**

After saving:
1. Select the spritesheet in Project window
2. In Inspector, change **Texture Type** to "Sprite (2D and UI)"
3. Set **Sprite Mode** to "Multiple"
4. Click **Sprite Editor** and use **Slice** → **Grid By Cell Count**
5. Apply changes and use in Animator

### Edit Spritesheet

Change a spritesheet you generated in the last 7 days. Click **Edit This Spritesheet** under an Animate Sprite result, or open the **Edit Spritesheet** subtab and paste the sheet's URL (a spritesheet from elsewhere is refused). Pick the **Edit**:

- **Edit with a Prompt**: one short change per edit ("make the sword glow", under about 50 words), with up to 5 optional **Reference Images** (two, at most three, work best). **Model**: Hydra 2 (3 credits/s, best motion and prompt adherence), Griffin (15 credits, 5 s, for highly detailed sprites with fast motion) or Ignis (1.5 credits/s, keeps the original motion: for appearance edits). **Duration** keeps the source's length unless you pick one
- **Outpaint**: extends the frame beyond its borders, for a sprite cut off at the edge; Ludo picks the extra margin. A prompt is optional
- **Fix Loop**: regenerates only the seam of a loop that jumps; the other frames look the same. No prompt
- **Improve**: re-renders the animation with finer detail (the pass Hydra+ runs). Only a sheet generated with the legacy Hydra, and not one improved already. No prompt

Outpaint, Fix Loop and Improve cost 1 credit per second of the source's video. **Frames**, **Frame Size**, **Crop to Content**, **Use Pixel Grid** and **Snap Colors** keep the source's settings unless you change them; **GIF** and **Normal Map** (0.5 credits) are optional. Edit the original rather than an edit's result: apart from Fix Loop every edit re-renders the whole animation, so colours and detail drift with each pass. **Save Spritesheet** saves the result; the original is kept.

### Upscale Image

The same picture at a higher resolution: up to 4x, to at most about 3.1 megapixels (0.5 credits).

1. Click **Upscale** on a generated image, or open the **Upscale Image** subtab and paste a URL or **Select from Project** (the file is sent as it is, not resized)
2. The source must be at most 3 megapixels (e.g. 1700x1700 or 2000x1500) and under 2048px on its longest side; larger images can't be upscaled
3. Click **Upscale Image**, then **Save Upscaled Image** (PNG). The upscaled image is a new image; the original is kept

### Edit Image

Ludo's image edit modes, on one image. Click **Edit** on a generated image, or open the **Edit Image** subtab and paste a URL or **Select from Project** (sent as it is, at its own size). Pick the **Mode**:

- **Edit Image** (0.5 credits per result): describe the changes ("give the character a hat", "make it darker"). The whole image is redrawn, so colours and details outside the change can shift
- **Edit with Mask** (1 credit per result): only the white part of the mask changes, filled from your description
- **Erase with Mask** (1 credit per result): what is under the white part of the mask is removed. No description
- **Convert to Pixel Art** (free): turns any image, broken AI pixel art included, into pixel art at about its own size. Set the **Pixel Size** (one art pixel, in the image's pixels; larger is coarser) or **Detect Pixel Size** for an image already on a pixel grid, and **Keep All Colors** or a number of **Colors** (2-256). **Save Pixel Art** saves a PNG; the result lists its size in art pixels (columns x rows). Limited to 20 conversions per 5 minutes
- **Convert to SVG** (1 credit): the same picture as vector shapes, at the image's own size. It works best on clean graphic styles such as UI elements, icons and flat illustrations; an image the converter can't handle is refused with the reason, and nothing is charged. **Save SVG** writes the `.svg` (the preview shown is a small raster of it). Unity imports SVG files with the **Vector Graphics** package (`com.unity.vectorgraphics`)
- **Generate Normal Map** (free): the normal map of an existing image, for 2D lighting, the same size and transparency (one normal per art pixel for pixel art; a seamless tile's map tiles too). **Save Normal Map** saves it as `<name>_normal.png`; **Save Image and Normal Map** saves both side by side. Set its Texture Type to Normal map in Unity. For new images and spritesheets, turn on **Normal Map** when you generate them instead. Limited to 20 maps per 5 minutes

A **mask** is a black-and-white image exactly the same size as the image: white marks the part to change, black the part to keep. Paint it in any image editor and pick it with **Select Mask** (it is sent as a PNG); the plugin has no mask painter. When both sizes are known, a mask of another size is refused before anything is sent.

Options: an optional **Reference Image** (not with Erase), **Image Type** (a Ludo image keeps its own; set one for an image from elsewhere so a sprite is edited as a sprite), 1 to 4 **Variations** and a free **Normal Map**. Describe only the change, and never ask for a transparent background: a sprite keeps its transparency on its own. **Save Edited Image** saves a PNG; **Edit This Result** edits it again. The original is kept.

### Tileset

A 16-tile set for a 2D map: every arrangement a map needs, so edges and corners fall into place when you paint with it.

1. Pick the **Map Grid**: **Square** (top-down, 1024x1024 tiles), **Diamond (2:1 isometric)** (1472x736) or **Diamond (true isometric)** (1376x774). A diamond tile is transparent outside its shape, and every tile of a set must be made for its grid
2. **Make a Base Tile** (0.5 credits each, 1 to 4 candidates): a **Ground** that repeats with no seams (grass, sand, water...), or for a line (road, river, fence, wall) a **Line strip** or **Scattered elements**. The look comes from the **Art Style**, or from a **Style Reference** image, which replaces it. A new tile fills an empty slot below; **Use as Terrain A / Ground**, **Use as Terrain B** or **Use as the Line** puts a candidate where you want it, and **Save Tile** keeps it
3. **Build the Tileset** (1 credit):
   - **Terrain**: terrain A blending into terrain B, matched by corners. Leave terrain B empty and the tiles are cut out there, transparent (floors over a void, islands). Describe the **Boundary** ("white sea foam", "a low stone curb")
   - **Lines**: the line over the ground in every dead end, straight, turn, T and crossing, matched by sides. Without a ground the set is a transparent overlay
   - Tiles can also be images of your own (**Select Tile A / B**, sent unchanged so they stay seamless; an image that does not repeat seamlessly is refused). **Outline** sets the boundary's shape (natural, smooth, jagged, rounded, sharp) and **Normal Map** adds a free normal map of the whole atlas
4. **Save Tileset** writes the 4 x 4 atlas as PNG, its normal map as `<name>_normal.png`, and `<name>.tiles.json` with each tile's row and column and its corner terrains (terrain) or the sides its line leaves by (lines), which is what an autotile or Rule Tile setup is built from. In the Sprite Editor, slice the atlas with **Grid By Cell Count**, 4 x 4. Paint a map with one terrain's full tile first, then the other: a set has no tile for a terrain next to an empty cell
5. **Edit Tileset** (1 credit) changes the whole set with one sentence ("cover the ground in snow", "replace the curb with a hedge"). The new set fits together the same way, so it drops into a map painted with the old one; save the old one first to keep it

---

## 3D Models

Convert 2D concept art or sprites into 3D models, then rig and animate them for use in Unity.

The **3D Models** tab has five subtabs: **Create 3D**, **Rig Model**, **Animate 3D**, **Directional Sprites** and **Export 3D**. Flow works best as Create → Rig → Animate → Directional Sprites or Export (or Create with **Also Rig the Model**, skipping the Rig step).

### Create 3D from Image

**Generate Starting Image (optional, 0.5 credits)**: turn it on to get a character image ready to become a 3D model. Describe the character ("A knight in green armor, full body, standing"), or **Pick Starting Model Image** to have one of your own redrawn as a 3D render, with optional changes ("add a red cape and a sword"). The result goes into the image field for **Create 3D Model**; a redraw is a new picture each time, so generate again for another try. **Save Starting Image** keeps it.

1. **Provide Image**: 
   - Enter image URL, or
   - Click "Select from Project" to use existing image
   - Or paste base64 encoded image

   **Model**: **Prop** (4 credits, default) is low-cost and suits simple characters, props, and environment pieces; **Hero** (15 credits) is far more detailed and accurate, for close-up assets, but slower; **Low Poly** (10 credits) makes clean, game-ready quad meshes with artist-style topology, up to 10,000 faces. A GLB stores triangles, so use **Export 3D** (FBX or OBJ) to get a Low Poly model's quads.

   **Back View (optional, every model)**: an image of the *same* subject seen from behind (rotated 180°), at the same scale, pose and style. Paste a URL or click "Select Back View". The model's back then follows it instead of being invented from the front. Only a back view works - a side or three-quarter view distorts the model. No extra cost.

   **Also Rig the Model (optional)**: rigs it in the same call (+1 credit, charged only if it comes back rigged), with the general rig, which suits any shape, and the same **Joint Naming** as the Rig tab. There is no rig type to pick here: for another one, rig the model from the Rig tab.

2. **Target Face Count** (a target, not a cap: the mesh can come out a few percent over):
   - **1,000-10,000**: Low poly, mobile-friendly (Low Poly stops at 10,000)
   - **10,000-50,000**: Medium detail
   - **50,000-200,000**: High detail

3. **Texture Size**:
   - **1024x1024**: Low resolution, smaller file
   - **2048x2048**: Medium/high resolution (recommended; API max)

4. **Texture Type**:
   - **PBR**: Physically Based Rendering (albedo, normal, roughness, metallic)
   - **Simple**: Basic color texture
   - **None**: No texture

5. **Generate**: Click "Create 3D Model" (can take several minutes)

6. **Preview**: View snapshot renders from different angles

7. **Download** or continue:
   - Click **Download 3D Model** to save a GLB under `Assets/3DModels/`
   - Or click **Use for Rigging** to send the model into the Rig tab (**Use for Animation** when it was rigged on create)
   - Or click **Use for Directional Sprites**, or **Export (FBX, OBJ, ...)**

**Note:** Texture size must be 1024 or 2048 — other values are rejected by the API.

**Not animatable:** a rig can fail Ludo's humanoid check. The model still has a working rig, but Animation Clips, My Animations and Directional Sprites refuse it; the plugin says so under the model. Animate 3D from a text description can still give it idle motions.

### Rig Model (BETA)

Add a skeleton and skin weights so the mesh can be animated.

> **BETA:** Rigging is an early preview. Results can vary by mesh shape, and quality is still being improved.

1. Open the **Rig Model** subtab
2. Provide a GLB via:
   - **Use Created Model** (after Create), or
   - **Select from Project** (`.glb`), or
   - Paste a model URL / base64 GLB
3. Choose **Rig Type**:
   - `general` — any asset (default)
   - `humanoid` — anime-style characters
   - `game` — classic game-character rigs
   - `humanoid_template` / `humanoid_template_hands` — pinned templates with named joints, for two-armed, two-legged characters only

   Animation Clips retarget onto any rig type, though not onto every model.
4. Choose **Joint Naming** (default **`mixamo`** — works well with Unity Humanoid auto-mapping)
5. Click **Rig Model** (can take several minutes)
6. **Download Rigged Model**, or click **Use for Animation**, **Use for Directional Sprites** or **Export (FBX, OBJ, ...)** to continue

### My Animations

Your own animations, made from a short description and kept on your Ludo account (they do not expire, and the ones you make in the Ludo web app are listed too). They are humanoid moves: any rigged two-armed, two-legged character can play them, from any view. **Directional Sprites**, **Animate 3D** and **Animate Sprite** all offer them next to the **Animation Clips**: choose **My Animation** as the animation.

1. Choose **My Animation**; your animations load, newest first. **Watch Animation Preview** opens the move on a mannequin; **Refresh My Animations** reloads the list
2. To make a new one, describe the move under **Generate Animation** (e.g. "overhead sword slash", "zombie walk"), pick 1 to 4 **Variations** and click **Generate Animation** (0.5 credits each). It is saved to My Animations and picked for you
3. **Mirror** plays the move on the other side, left and right swapped. Use it when the animation's weapon hand is not your character's

### Animate 3D (BETA)

Animate a **rigged** GLB: retarget an Animation Clip or one of My Animations onto it, or make idle motions from a text description.

> **BETA:** 3D animation is an early preview. Motion quality can be hit-or-miss (multiple candidates are returned so you can pick the best).

1. Open the **Animate 3D** subtab
2. Provide a rigged GLB via **Use Rigged Model**, project select, or URL
3. Pick the **Animation**: **Text Description**, an **Animation Clip** or **My Animation**
   - **Text Description** (experimental, 0.5 credits): idle motions only (`breathing gently`, `swaying in the wind`) on a model that is not a humanoid: a creature, a prop, a plant. Walks, attacks and other actions do not come out right; for a humanoid character use an Animation Clip or My Animation. Check each candidate's preview before using it
   - **Animation Clip** or **My Animation**: retargets that animation onto the model, with **Mirror** to swap left and right. One animation GLB comes back (0.5 credits); one that loops is trimmed to its loop and plays on the spot
4. Options (Text Description):
   - **Mode**: Rotation + Translation (default) or Rotation Only (retargeting)
   - **Variants**: 1–8 candidates (default 4)
   - **Loop Animation** / **Augment Prompt**
5. Click **Animate 3D Model**
6. For each candidate:
   - **Open Preview** — opens the MP4 preview in your browser
   - **Download Animation GLB** — saves that clip
   - **Use for Directional Sprites** — renders the model with that clip as 2D spritesheets
   - Or use **Download All Animation GLBs**, or **Export Model with These Animations (FBX)**

**Important:** Animation results are **animation-only GLBs** (skeleton + clip, no mesh). Download the rigged mesh and the clips you want and use them together, or let **Export 3D** write the model and its clips into one FBX, which Unity imports as one model with all its clips.

### Export 3D

Turn a GLB into another format, or write a rigged model's animation clips into one file. Free (limited to 20 exports per 5 minutes).

1. Open the **Export 3D** subtab, or click **Export (FBX, OBJ, ...)** in Create or Rig, or **Export Model with These Animations (FBX)** in Animate 3D
2. Provide the GLB (URL, base64, **Select from Project**, or **Use Created / Rigged Model**)
3. Pick the **Format**:
   - **FBX**: a zip with the FBX and its color, normal, roughness and metallic maps. A rigged model keeps its skeleton and skin, and the **Animations** listed are written into it
   - **OBJ**: a zip with the static OBJ, its MTL and the maps
   - **GLB**: the rigged model with the listed animations in it (needs at least one)
   - **STL**, **PLY**, **OFF**: the geometry alone
   FBX and OBJ keep the quads of a Low Poly model
4. **Animations** (FBX and GLB, up to 30): clips made for this model by Animate 3D, each with its name in the file. **Add the Animate 3D Candidates** adds the ones made for this model; **Add Animation** takes a clip's GLB URL. A clip made for another model, or for this one before it was rigged again, is refused
5. Click **Export 3D Model (free)**, then **Save Exported File**. Unzip an FBX or OBJ zip into your Assets folder and Unity imports it

### Directional Sprites (BETA)

Render a 3D model into one spritesheet per direction, in a 2D style. Every direction is rendered together on the same frame size, scale and floor, so the sheets line up - a ready set for an isometric or top-down character.

1. Open the **Directional Sprites** subtab (or click **Use for Directional Sprites** in Create, Rig or Animate)
2. Provide the GLB (URL, base64, or **Select GLB from Project**). To animate it, it must be rigged
   **Add Weapons & Accessories (optional, free)**: give the rigged model a sword, a shield, a helmet, a backpack... Add the item as a GLB (**Select Item GLB**, a URL, or **Use Created Model** for a model made in Create 3D without rigging), optionally with a **Name** ("rusty sword"), **What it is** and **Held by** (or **Any bone** by name). **Fit the Item** places it automatically for what it is and shows the model walking with it from SW and SE, with checks (how far it sinks into the body, how far the grip is from the palm). Adjust it relative to that fit with **Size**, **Move** (% of the character's height, forward / up / out), **Turn** (degrees), **End for End** and **Close the Hand**, and fit again until it looks right. **Add to the List** keeps it (up to 8 items); **Put Accessories on the Model** builds one GLB holding them all, which replaces the model in the field (kept 7 days) so previews and renders draw the items in every view; **Back to the Model Without Them** undoes that. When the model is one of your Ludo 3D models the items are saved on it too, so the web app shows them; each pass puts on exactly the items in the list, replacing what an earlier pass saved. Changing the model clears the list, since the items were fitted to the old one. There is no 3D view to drag the item in: placement is by the numbers and the previews
3. Pick the **Animation**:
   - **None** - the rest pose, one frame per direction
   - **Animation GLB** - a clip from **Animate 3D**, made for this model's skeleton
   - **Animation Clip** - one of 600+ Animation Clips (walks, runs, attacks, idles, dances...), by category; any rig type can take one, though retargeting does not succeed on every model (when it does not, the render returns an error). Ludo trims a clip by its own loop flag
   - **My Animation** - one of your own animations (see **My Animations** below)
   - **Mirror** (Animation Clip or My Animation) plays the move on the other side, left and right swapped
   - **Animation inside the GLB** - the name of a clip the file already carries
   - **Keep Ground Travel** (off by default keeps the character in place) and **Keep Vertical Motion** (jumps, bobbing)
4. Pick the **Perspective** (camera height, from Horizon to Top) and the **Directions** (where the camera stands around a character facing S; **All 8** or any subset)
5. Pick the **Style**. The list and each style's settings come from Ludo, so new styles appear without a plugin update. Some settings take a **custom colour** (`#rrggbb`); more are under **Advanced Style Settings**
6. Click **Preview (free)** to see small animated frames for each direction. Nothing is saved
7. Then:
   - **Render Spritesheets** (1 credit per direction): **Frame Size** up to 640px, **Frames per Sheet** (4-100), **Seamless Loop**, optional GIFs, optional **Normal Maps** (0.5 credits more per sheet, free with stills, saved next to each file as `<name>_normal.png`). Each sheet lists its grid (columns x rows) and fps; slice it in Unity's Sprite Editor with **Grid By Cell Count**
   - **Render Stills** (0.5 credits per direction): the model as it is, one large transparent image per direction. **Animate This Still** sends one to **Animate Sprite**
8. **Save Spritesheet** / **Save Still** (PNG), **Save GIF**, or **Save All** into a folder

**Importing GLB Models:**

Unity supports GLB import natively:
1. Model appears in Project window after download
2. Drag into Scene or Hierarchy
3. Configure materials in Inspector if needed
4. For Mixamo-named rigs, try setting the Avatar to Humanoid in the importer
5. PBR textures work with Standard shader or URP/HDRP

---

## Audio Generation

Generate AI-powered audio assets for your game.

### Sound Effects

**Perfect for**: Button clicks, footsteps, explosions, pickups, etc.

**Workflow:**

1. Enter description (e.g., "sword swing whoosh", "coin pickup sound")
2. Set duration:
   - **0 seconds**: Auto-duration (recommended)
   - **1-20 seconds**: Specific length
   - 0.2 credits per second generated, at least 1 credit
3. Enable **Prompt Augmentation** for enhanced descriptions; **Loop** makes a sound effect that loops seamlessly
4. Click **Generate Sound Effect**
5. Preview the audio
6. Click **Save** to save to `Assets/Audio/SoundEffects/`

**Tips:**
- Be specific: "metallic sword slash" vs "sword sound"
- Include material: "wooden door creak"
- Describe intensity: "soft footstep", "loud explosion"

### Music

**Perfect for**: Background music, main themes, menu music

**Workflow:**

1. Enter music description (e.g., "upbeat electronic game music", "fantasy adventure theme")
2. Optionally add lyrics
3. Pick a **Duration**: Auto, or 10 seconds to 5 minutes. 1 credit per minute generated, at least 1 credit
4. Enable **Prompt Augmentation** for better results; **Loop** makes music that loops seamlessly
5. Click **Generate Music**
6. Preview and save to `Assets/Audio/Music/`

**Tips:**
- Specify genre: "8-bit chiptune", "orchestral epic"
- Include mood: "relaxing", "intense", "mysterious"
- Mention instruments: "piano and strings"

### Ambiance

**Perfect for**: Continuous background atmosphere: forests, caves, taverns, city streets, rain

**Workflow:**

1. Describe the soundscape (e.g., "windy forest at dusk", "busy tavern interior")
2. Set the duration: 0 for auto, or up to 20 seconds. 0.2 credits per second generated, at least 1 credit
3. **Loop** (on by default) makes it loop seamlessly
4. Click **Generate Ambiance**, then **Save Ambiance**, or **Use as Sample** to remix or extend it

Use Sound Effect for short discrete sounds and Music for musical pieces.

### Voice

**Perfect for**: Character voices, narration

**Workflow:**

1. Enter voice description (e.g., "deep male warrior voice", "cheerful female child"), and/or
   pick a **Character Image** (optional; the voice is designed from the character, and the description
   then becomes optional hints). One of the two is required
2. Enter text to speak (max 100 characters)
3. Select voice type: **Human** or **Non-human**
4. Enable **Prompt Augmentation**
5. Generate (2 credits) and save to `Assets/Audio/Voice/`

### Speech (Clone)

Clone a specific voice from a sample.

**Workflow:**

1. Enter text to speak (max 1,000 characters)
2. Provide voice sample:
   - Enter URL to audio file, or
   - **Select from Project** (MP3, WAV, OGG, M4A or FLAC, up to 15MB), or
   - Paste base64 audio
3. Optionally add a **Delivery** note for how the line is said (e.g. "angry, shouting"; max 50 characters)
4. Click **Generate Speech** (10 credits per 1,000 characters, at least 0.5; the price for your text is shown next to it)
5. Save to `Assets/Audio/Speech/`

**Requirements:**
- Voice sample should be clear
- 5-10 seconds of speech recommended
- Minimal background noise

### Speech (Preset)

Use pre-configured voices with emotion or delivery control (5 credits per 1,000 characters, at least 0.5).

**Workflow:**

1. Enter text to speak (max 1,000 characters)
2. Select **Voice Preset** (35 options in two families):
   - First-name voices (21, listed first; Rachel by default): Rachel, Aria, Roger, Sarah, Laura, Charlie, and more
   - Descriptive voices (14): Serious woman, Calm woman, Fast-paced woman, Patient man, Deep voice man, Teen boy, Sweet girl, and more
3. The next control depends on the family:
   - Descriptive voices: select **Emotion** (8 options: Default, Happy, Sad, Angry, Fearful, Disgusted, Surprised, Neutral)
   - First-name voices: type an optional **Delivery** note (e.g. "whispering, out of breath"; max 50 characters). These voices have no emotion setting
4. Select **Language** (80+ languages, or "auto" for detection). Each voice family supports its own subset; the API rejects a language the chosen voice does not speak
5. Generate and save to `Assets/Audio/SpeechPreset/`

**When to Use:**
- **Preset**: Consistent voice across multiple lines, quick setup
- **Clone**: Specific voice match, custom voice actor

### From a Sample

Start from audio you already have. **Use as Sample** on any generated audio hands it over (audio made on Ludo in the last 30 days brings its type and lyrics along), or paste a URL, or **Select from Project** (up to 15MB). **The Sample Is** tells Ludo what kind of audio it is; left on detect, Ludo works it out.

- **Remix**: a variation that keeps the sample's length and shape ("turn this into a metal version"). A description is optional for music (a plain variation) and required for a sound effect or ambiance. For a song, new **Lyrics** replace its own ("instrumental" removes the vocals). **Change Strength** (0-1) sets how far it departs; **Loop** makes it loop. A voice cannot be remixed
- **Extend**: continues the sample seamlessly. **Total Length** is the result's length, the sample included (0 adds about 30 s), up to 300 s; only the added part is charged. An optional description says how it continues, and lyrics are sung in the new part. A voice cannot be extended
- **Same Style**: a new piece in the sample's style ("tense boss fight"; required), up to 300 s. A voice as the sample gives a song sung in that voice

All three cost 1 credit per minute generated, at least 1 credit. **Save Audio** saves the result; **Use as Sample** feeds it back in.

---

## Video

The **Video** tab has three subtabs. Each result shows its length and whether it has sound. **Save Video** saves it, and **Extend This Video** / **Remove Its Background** hand it to the next tool.

### Video from Audio

A clip from a first frame that follows a sound: a character says a voice line in sync (talking heads), the scene reacts on cue to a sound effect, or moves to music. The sound becomes the clip's soundtrack. Runs on Ignis; a render takes about 40-90 seconds.

1. **First Frame**: paste a URL, **Select Image** from the project, or click **Video from Audio** on a generated image
2. **Sound**: up to 10 seconds; silent audio is refused. Paste a URL, **Select from Project** (MP3, WAV, OGG, M4A or FLAC), or click **Make a Video from This Sound** on a sound effect, voice or speech result. The spoken words are transcribed from the sound, so you don't type them
3. Optionally add **Directions** (acting, gestures, camera moves, what happens before or after the line) and an **End Frame**
4. **Length**: Auto gives the sound's length plus 0.5 seconds; a set length must be at least the sound's
5. Click **Make Video**, then **Save Video** (MP4)

1 credit per second of the clip, rounded to the second, never more than the length you set. A sound that is not one of your Ludo results holds 10 credits until the clip's length is known, and the rest is refunded.

### Extend Video

Continues a video you generated on Ludo in the last 7 days (in the web app, through the API, or here) by 1 to 8 seconds, on Ignis. The source must be about 0.7 to 60 seconds long; files from disk, pixel-art and tiling clips are refused.

1. Paste the video's URL, or click **Extend This Video** on a result
2. Optionally say **What happens next** (left empty, the scene continues naturally) and pick an **End Frame** (best as a small change within the same shot)
3. Set **Seconds to Add** and click **Extend Video**; the price is on the button

The result is the whole clip, the source with the new part attached, so **Extend Again** keeps going. Sound continues if the source has any. 1 credit per second added, whatever the source's length.

### Remove Background

The clip with a transparent background, as a **WebM with an alpha channel** (VP9), not an MP4. Made for sprite animations and other clips of a subject on a plain background.

1. Paste the URL of a video you generated in the last 7 days, click **Remove Its Background** on a result, or **Select from Project** (MP4, WebM or MOV, up to 15MB)
2. Click **Remove Background**, then **Save Video (.webm)**

Takes up to 480 frames (20 seconds at 24 fps); a source larger than 768p comes back at 768p. 0.5 credits per second, each started second counted; a file holds 10 credits until the result's length is known. Keep the source: a transparent video cannot be extended, upscaled, edited or have its background removed again, and Ludo refuses it with a message saying so.

---

## Settings

### Managing API Keys

**Save API Key:**
1. Open Settings tab
2. Paste your API key
3. Click "Save API Key"

**Verification:**
- Green checkmark: "✓ API Key is set"
- Red X: "✗ API Key is NOT set"
- Shows key length for verification

**Clear API Key:**
- Click "Clear API Key" to remove stored key
- Useful when switching accounts

**Storage:**
- API keys are stored in Unity EditorPrefs
- Project-specific (each Unity project needs its own key setup)
- Never committed to version control
- Persists between Unity sessions

**Security:**
- Never share your API key
- Don't commit API keys to repositories
- Regenerate if compromised

---

## Best Practices

### Writing Effective Prompts

**For Sprites & Images:**

✅ **Good Prompts:**
- "pixel art health potion, red liquid, cork top, side view"
- "low poly tree, autumn colors, isometric view"
- "cartoonish treasure chest, open lid, gold coins inside"

❌ **Bad Prompts:**
- "potion" (too vague)
- "make me a sprite" (no description)
- "asdfghjkl" (nonsense)

**Tips:**
- Be specific about style, colors, and details
- Include perspective if important
- Mention materials and textures
- Use descriptive adjectives

**For Audio:**

✅ **Good Prompts:**
- "short metallic sword slash with whoosh sound"
- "soft footsteps on wooden floor"
- "bright cheerful 8-bit victory jingle"

❌ **Bad Prompts:**
- "sound" (too vague)
- "music" (no style or mood)

**Tips:**
- Describe the action or event
- Include material sounds
- Mention intensity (loud, soft, subtle)
- Specify duration expectations

### Asset Organization

**Recommended Folder Structure:**

```
Assets/
├── Sprites/
│   ├── Characters/
│   ├── Items/
│   ├── UI/
│   └── Environment/
├── Spritesheets/
│   └── Animations/
├── Images/
│   ├── Icons/
│   ├── Screenshots/
│   └── Backgrounds/
├── 3DModels/
│   ├── Characters/
│   ├── Props/
│   └── Environment/
└── Audio/
    ├── SoundEffects/
    ├── Music/
    ├── Voice/
    └── Speech/
```

**Naming Conventions:**
- Use descriptive names: `Sprite_HealthPotion_Red.png`
- Include date if versioning: `Sprite_Character_20260209.png`
- Avoid spaces: Use underscores or PascalCase
- Be consistent across your project

### Performance Tips

**Texture Sizes:**
- Mobile games: Use 1024x1024 or 2048x2048
- Desktop games: 2048x2048
- Consider texture compression in Unity

**3D Model Face Counts:**
- Mobile: 1,000-10,000 faces
- Desktop: 10,000-50,000 faces
- Only use 50,000+ for hero assets or close-ups

**Batch Generation:**
- Generate multiple image variations at once (1-8 images)
- Compare results and pick the best
- Saves time over individual generations

**API Considerations:**
- Generations run as queued jobs; the plugin waits up to 30 minutes for one
- Preview assets before saving to avoid clutter
- Delete unwanted assets to keep project clean

### Workflow Optimization

**Rapid Prototyping:**
1. Generate low-quality assets first for speed
2. Test gameplay with placeholder assets
3. Regenerate high-quality versions later
4. Iterate based on what works

**Iterative Approach:**
1. Start with broad prompts
2. Review results
3. Refine prompts with more specific details
4. Generate variations
5. Pick the best fit

**Preview Before Saving:**
- Always preview generated assets
- Check quality and suitability
- Only save assets you'll actually use
- Reduces project bloat

---

## Troubleshooting

### API Connection Issues

#### "Invalid API key" (401/403)

**Cause:** Invalid, expired, or missing API key

**Solutions:**
1. Verify API key is set in Settings tab
2. Check for typos or extra spaces
3. Regenerate API key from Ludo AI dashboard
4. Ensure key hasn't expired
5. Confirm account has necessary permissions

#### Network Connectivity

**Symptoms:** Timeout errors, "Unable to connect"

**Solutions:**
1. Check internet connection
2. Verify `https://api.ludo.ai` is accessible
3. Check firewall settings
4. Disable VPN temporarily
5. Check proxy settings

### Generation Failures

#### Long-Running Generations

Generations run as jobs on Ludo's queue. While one runs, the status line shows "queued" or "running" and the elapsed time; the plugin waits up to 30 minutes.

**If it gives up:** the message names the job. It may still finish - its result appears among your API generations. Try again, or reduce complexity (lower face count, smaller texture size, simpler prompt).

**"Your generation queue is full":** up to 50 generations can be queued or running at once through the API. Wait for some to finish, then try again.

#### Invalid Parameters

**Problem:** Error about invalid parameters

**Solutions:**
- Verify all required fields are filled
- Check character limits (speech: 1,000 chars, voice: 100 chars, delivery: 50 chars)
- Ensure values are within valid ranges
- Use supported formats (GLB for models, etc.)

#### 3D Create: Schema / Image Errors

**Problem:** Validation failed, or "Image must be in RGBA mode and have transparency"

**Solutions:**
- Use texture size **1024** or **2048** only (4096 is not supported)
- Provide a **PNG with a transparent background** (RGBA). JPEG / opaque images are rejected
- Prefer character/concept art cut out on transparency, not flattened onto black

#### 3D Create: HTTP 0 / Unknown Error / Failed to transmit

**Problem:** Upload fails before the API responds

**Solutions:**
- Retry Create — large images can take a moment to upload
- Use a reasonably sized source image (the plugin auto-prepares RGBA PNGs)
- Check firewall/VPN settings; confirm `https://api.ludo.ai` is reachable
- Watch the Console for `body_bytes=` / HttpClient status lines

#### 3D Rig / Animate (BETA)

**Notes:**
- Rig and Animate are **BETA** — quality can vary; animation returns multiple candidates
- Animate clips are **animation-only GLBs** (no mesh) — download the rigged model separately
- Default joint naming is **mixamo** for Unity Humanoid mapping

### Asset Import Issues

#### WebP Images

The API delivers images as WebP, which Unity does not import. When you save an image or spritesheet, the plugin converts it to PNG with the bundled WebP decoder. If a conversion ever fails, the file is kept as `.webp` (with a Console warning) - convert it before use.

#### GLB Import Problems

**Problem:** 3D model doesn't import correctly

**Solutions:**
1. Ensure UnityGLTF package is installed (usually automatic)
2. Check console for specific errors
3. Try reimporting: Right-click → Reimport
4. Verify GLB file isn't corrupted (check file size)

#### Audio Format Issues

**Problem:** Audio file won't import

**Solutions:**
- Generated audio is saved as MP3, which Unity imports directly
- Verify file isn't corrupted
- Check file size isn't too large
- Reimport asset

### UI/Interface Problems

#### Plugin Window Won't Open

**Solutions:**
1. Check console for errors
2. Reimport plugin: Right-click folder → Reimport
3. Verify dependencies are installed
4. Restart Unity Editor

### Console Errors

**Finding Error Details:**

All plugin operations log to Unity Console:
1. Open **Window** → **General** → **Console**
2. Look for messages starting with `[LudoAIPlugin]`
3. Errors show HTTP status codes and details

**Common Error Codes:**
- **400**: Invalid parameters → the message says which one
- **401/403**: Invalid API key → Check Settings
- **404**: Endpoint not found → Update plugin
- **429**: Generation queue full, or too many requests → Wait and retry
- **500**: Server error → Try again later

---

## API & MCP Integration

The Ludo AI Plugin uses the Ludo AI REST API under the hood to communicate with AI services. If you're interested in building custom integrations, automating workflows, or using MCP (Model Context Protocol) with AI assistants like Claude or Cursor, visit the official API documentation.

### Official Documentation

**[Ludo AI API & MCP Integration Documentation](https://ludo.ai/api-mcp-integration)**

The official documentation includes:

- **REST API Reference**: Complete endpoint documentation with request/response examples
- **MCP Integration**: Connect Ludo AI to Claude, Cursor, and other AI assistants
- **Authentication**: API key setup and usage
- **Credit System**: Understand credit costs for different operations
- **Rate Limits**: API quotas and timeout information
- **Code Examples**: Sample implementations and integrations

### Quick Links

- **Base URL**: `https://api.ludo.ai/api/`
- **MCP Server**: `https://mcp.ludo.ai/mcp`
- **Authentication**: `Authentication: ApiKey YOUR_API_KEY`

### Available Features via API

The API provides programmatic access to all plugin features:

- **Images & Animation**: Sprites, icons, UI assets, textures, SVG conversion, spritesheet animations and edits
- **Video & 3D**: Motion videos, 2D-to-3D model conversion, rigging, 3D animation, Directional Sprites, 3D export
- **Tilesets**: base tiles, terrain and lines tilesets, tileset edits
- **Audio**: Sound effects, music, ambiance, voice generation, speech cloning, remix, extend, same style

### Integration Use Cases

**Custom Pipelines**: Automate asset generation in your build pipeline

**Batch Processing**: Generate hundreds of assets via scripts

**AI Assistant Integration**: Use natural language to generate assets in Claude or Cursor

**Game Engine Integration**: Build custom plugins for other engines (Godot, Unreal, etc.)

**Web Applications**: Create web-based asset generation tools

For complete technical details, endpoint specifications, and integration guides, visit:

**[https://ludo.ai/api-mcp-integration](https://ludo.ai/api-mcp-integration)**

---

## FAQ

### General Questions

**Q: How much does the Ludo AI API cost?**  
A: Check the [Ludo AI pricing page](https://ludo.ai/pricing) for current pricing. API usage is typically credit-based.

**Q: Can I use generated assets commercially?**  
A: Review Ludo AI's terms of service regarding commercial use rights. Typically, assets generated with a paid account can be used commercially, but verify with Ludo AI.

**Q: What Unity versions are supported?**  
A: Unity 2019.4 or later. WebP image support requires Unity 2021.2+. The plugin uses EditorWindow features available in all modern Unity versions.

**Q: Can I use the plugin offline?**  
A: No, the plugin requires internet connection to communicate with Ludo AI's API servers.

**Q: Is my API key secure?**  
A: The API key is stored locally in Unity EditorPrefs and never transmitted except in API requests. Never share your key or commit it to public repositories.

### Feature Questions

**Q: How long does generation take?**  
A: Typically 10-60 seconds for sprites/images, 1-3 minutes for 3D models, and 10-30 seconds for audio. Complex requests may take longer; the plugin waits up to 30 minutes.

**Q: Can I generate multiple assets at once?**  
A: Yes! Image generation supports batch generation (1-8 images). Other asset types generate one at a time.

**Q: What file formats are supported?**  
A: 
- Images: PNG, WebP, JPEG
- 3D Models: GLB
- Audio: WAV, MP3, OGG (varies by endpoint)
- Animations: Spritesheet (PNG), GIF, MP4

### Quality & Results

**Q: How do I get better quality results?**  
A:
1. Write specific, detailed prompts
2. Use "High" quality setting for sprites
3. Enable prompt augmentation
4. Try multiple generations and pick the best
5. Provide reference images for 3D model generation

**Q: Why are my results not what I expected?**  
A: AI generation can vary. Tips:
- Make prompts more specific
- Try different art styles or perspectives
- Generate multiple variations (batch generation)
- Iterate: generate → review → refine prompt → regenerate

**Q: Can I edit generated assets?**  
A: Yes! Generated assets are standard image/model/audio files. Edit them with any appropriate tool (Photoshop, Blender, Audacity, etc.) or Unity's built-in tools.

### Technical Questions

**Q: Why do I get WebP format errors?**  
A: Unity 2021.1 and earlier don't natively support WebP. The plugin includes a fallback decoder, but updating to Unity 2021.2+ is recommended for best compatibility.

**Q: How do I update the plugin?**  
A: 
1. Backup your project
2. Delete the old `Assets/LudoAIPlugin` folder
3. Import the new plugin version
4. Reconfigure API key in Settings

**Q: Can I use this in builds?**  
A: No, this is an Editor-only plugin for generating assets during development. Generated assets are regular Unity assets that work in builds.

**Q: Where are my assets stored?**  
A:
- Sprites: `Assets/Sprites/`
- Spritesheets: `Assets/Spritesheets/`
- Images: `Assets/Images/`
- 3D Models: `Assets/3DModels/`
- Audio: `Assets/Audio/{SoundEffects|Music|Voice|Speech}/`

**Q: Does this work with Unity packages/UPM?**  
A: The plugin is currently distributed as an asset folder. Dependencies (Editor Coroutines, Newtonsoft.Json) are included.

---

## Advanced Topics

### Prompt Augmentation

**What is it?**  
Prompt augmentation lets the AI enhance your description with additional relevant details.

**When to use:**
- ✅ Simple prompts: "sword" → "medieval steel sword with ornate hilt"
- ✅ When exploring: Let AI surprise you with enhancements
- ❌ Precise requirements: When you need exact specifications
- ❌ Specific references: When recreating a particular style

**Toggle it:** Available in most generation interfaces

### WebP Format

**What is WebP?**  
WebP is a modern image format with better compression than PNG/JPEG.

**Support:**
- Unity 2021.2+: Native support
- Unity 2021.1 and earlier: Plugin uses fallback decoder

**Benefits:**
- Smaller file sizes
- Faster downloads
- Good quality

**Compatibility:**
The plugin automatically handles WebP decoding with fallbacks.

### Custom Asset Post-Processing

**After generation, you can:**

1. **Batch Process**: Use Unity Editor scripts to process multiple generated assets
2. **Auto-Import**: Hook into `AssetPostprocessor` to automatically configure imported assets
3. **Texture Settings**: Automatically set compression, mipmaps, etc.
4. **Material Creation**: Auto-create materials for 3D models

**Example Hook:**

```csharp
using UnityEditor;
using UnityEngine;

public class LudoAssetPostprocessor : AssetPostprocessor
{
    void OnPostprocessTexture(Texture2D texture)
    {
        // Auto-configure sprites from Ludo AI
        if (assetPath.Contains("Sprites/"))
        {
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 100;
        }
    }
}
```

### Asset Database Integration

All generated assets use Unity's `AssetDatabase` for proper import:

```csharp
// Assets are imported with
AssetDatabase.ImportAsset(path);
AssetDatabase.Refresh();
```

This ensures:
- Proper metadata generation
- Version control integration
- Inspector availability
- Scene usage readiness

---

## Resources & Support

### Official Links

- **Ludo AI Website**: [https://ludo.ai](https://ludo.ai)
- **API & MCP Documentation**: [https://ludo.ai/api-mcp-integration](https://ludo.ai/api-mcp-integration)
- **Pricing**: [https://ludo.ai/pricing](https://ludo.ai/pricing)

### Getting Help

**Plugin Issues:**
1. Check Unity Console for detailed error messages
2. Review this guide's [Troubleshooting](#troubleshooting) section
3. Verify API key is valid and set correctly
4. Try regenerating your API key

**API/Account Issues:**
- Contact Ludo AI support through their website
- Check Ludo AI dashboard for account status
- Review API usage and limits

**Feature Requests:**
- Submit feedback through Ludo AI's official channels
- Check if updates are available

### Community

- Share your generated assets (following Ludo AI's terms)
- Join game development communities
- Provide feedback to improve the plugin

---

## Quick Reference

### Keyboard Shortcuts

- Open Plugin: `Menu Bar → Ludo AI → Ludo AI Plugin`

### File Locations

| Asset Type | Default Location |
|------------|------------------|
| Sprites | `Assets/Sprites/` |
| Spritesheets | `Assets/Spritesheets/` |
| Images | `Assets/Images/` |
| 3D Models | `Assets/3DModels/` |
| Sound Effects | `Assets/Audio/SoundEffects/` |
| Music | `Assets/Audio/Music/` |
| Voice | `Assets/Audio/Voice/` |
| Speech | `Assets/Audio/Speech/` |

### Asset Limits

| Feature | Limit |
|---------|-------|
| Voice Text | 100 characters |
| Speech Text | 1,000 characters |
| Delivery note | 50 characters |
| Sound Effect Duration | 0-20 seconds |
| Ambiance Duration | 0-20 seconds |
| Edit Spritesheet reference images | 5 |
| Music / Extend / Same Style Duration | up to 300 seconds |
| Batch Image Generation | 1-8 images |
| 3D Model Face Count | 1,000-200,000 (Low Poly: up to 10,000) |
| Export 3D animations | 30 per file |
| 3D Texture Size | 1024 or 2048 |
| Generation wait (any job) | Up to 30 minutes |

---

## Appendix: Complete Option Lists

### Art Styles (33 Options)

Any style, Cel-Shaded, Inked Painterly, Illustration, Western Cartoon, Anime, Chibi, Micro Pixel, 8-Bit Pixel, 16-Bit Pixel, 32-Bit Pixel, Free Pixel, Hand-Painted, Digital Painting, Comic Book, Block Print, Sketch, Watercolor, Stylized 3D, Pixar Style, Low Poly, Photorealistic 3D, Voxel Art, Retro 3D, Flat Design, Minimalist, Silhouette, Noir, Neon, Glitch Art, Claymation, Paper Craft, Textile

### Perspectives (10 Options)

Any perspective, Side-Scroll, Isometric, High Angle, Top-Down, 2.5D, First-Person, Third-Person, Over-the-Shoulder, Free Camera

### Sprite Animation Models

| Model | Best for | Durations |
|-------|----------|-----------|
| Hydra 2 (default) | Most animations; also generates a sound effect | 3, 3.5, 4, 4.5, 5 s |
| Griffin | Highly detailed sprites with fast motion (10 credits per animation) | 5 s |
| Ignis | Simple body shapes and simple actions, lowest cost | 1 - 5 s (0.5 s steps) |
| Ignis Pixel | Low-res pixel art | 1 - 5 s (0.5 s steps) |

### Voice Presets (35 Options)

**Descriptive voices (14)**, take an emotion:

1. Serious woman
2. Wise woman
3. Calm woman
4. Fast-paced woman
5. Calm young girl
6. Expressive teen girl
7. Calm teen girl
8. Sweet girl
9. Patient man
10. Determined man
11. Young elegant man
12. Teen boy
13. Friendly man
14. Deep voice man

**First-name voices (21)**, take a delivery note and no emotion:

Rachel, Aria, Roger, Sarah, Laura, Charlie, George, Callum, River, Liam, Charlotte, Alice, Matilda, Will, Jessica, Eric, Chris, Brian, Daniel, Lily, Bill

### Emotions (8 Options, descriptive voices only)

Default, Happy, Sad, Angry, Fearful, Disgusted, Surprised, Neutral

### Languages (80+ Supported)

auto, English, Afrikaans, Arabic, Bulgarian, Catalan, Chinese, Chinese (Yue), Croatian, Czech, Danish, Filipino, Finnish, French, German, Greek, Hebrew, Hindi, Hungarian, Indonesian, Italian, Japanese, Korean, Malay, Norwegian, Nynorsk, Persian, Polish, Portuguese, Romanian, Russian, Slovak, Slovenian, Spanish, Swedish, Tamil, Thai, Turkish, Ukrainian, Vietnamese, Armenian, Assamese, Asturian, Azerbaijani, Belarusian, Bengali, Bosnian, Burmese, Cebuano, Dutch, Estonian, Galician, Georgian, Gujarati, Hausa, Icelandic, Irish, Javanese, Kannada, Kazakh, Kyrgyz, Latvian, Lingala, Lithuanian, Luxembourgish, Macedonian, Malayalam, Maltese, Maori, Marathi, Mongolian, Nepali, Occitan, Odia, Pashto, Punjabi, Serbian, Sindhi, Somali, Swahili, Tajik, Telugu, Urdu, Uzbek, Welsh, Yoruba

Each voice family supports its own subset of these.

### Aspect Ratios (8 Options)

| Label | Value |
|-------|-------|
| Default | default |
| 1:1 | ar_1_1 |
| 4:3 | ar_4_3 |
| 16:9 | ar_16_9 |
| 19:9 | ar_19_9 |
| 3:4 | ar_3_4 |
| 9:16 | ar_9_16 |
| 9:19 | ar_9_19 |

---

## Version Information

**Plugin Version**: 1.0.10  
**Last Updated**: December 2026  
**Unity Compatibility**: 2020.2+  
**API Version**: Ludo AI API v1

---

## License & Legal

**Plugin License**: Check included LICENSE file or repository

**Generated Assets**: Review Ludo AI's terms of service for usage rights

**Disclaimer**: This plugin connects to Ludo AI's external API service. Functionality depends on API availability and your Ludo AI account status.

---

## Changelog

### Version 1.0 (February 2026)
- Initial release
- Sprite and image generation
- Sprite animation to spritesheets
- 3D model generation from images
- Audio generation (sound effects, music, voice, speech)
- Multiple voice preset options
- Batch image generation (1-8 images)
- WebP format support with fallbacks
- Comprehensive error handling
- API key management
- Settings persistence

---

**Made with ❤️ for Unity Developers**

*Generate amazing game assets with AI - right inside Unity!*

---

For more information, visit [Ludo AI](https://ludo.ai) or check the plugin's GitHub repository.
