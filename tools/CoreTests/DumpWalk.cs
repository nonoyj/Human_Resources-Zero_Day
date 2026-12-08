// HR//0D -- RENDER THE WALK TO A PNG, THROUGH THE GAME'S OWN PAINTERS (v130.72).
//
// WHY: he has sent two screenshots of a walk he could not believe, and both times the argument was settled by a
// picture I made in Python -- which is a drawing of what I THINK the game draws. This tool does not think: it
// calls SweepPageComposer, SweepPeople and SweepScript, the same three things SweepView calls at runtime, and
// writes the buffer they produce. If this image is wrong, the game is wrong.
//
//   dotnet run --project tools/CoreTests -c Release -- --dump-walk <out.png> [floorKey] [camX] [walkerScalePercent] [walkerWorldX]
//
// It is a gate-adjacent tool, not a gate: it prints what it did and exits non-zero if it could not draw.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;
using HRZeroDay.Tests;
using UnityEngine;

internal static class DumpWalk
{
    public static int Run(string[] args)
    {
        string outPath = args.Length > 1 ? args[1] : "walk.png";
        string floorKey = args.Length > 2 ? args[2] : "corridor";

        // the glyph atlas the game draws copy with
        var glyphs = HRZeroDay.Tests.HelpPageTests.RealAtlas();
        if (glyphs == null) { Console.Error.WriteLine("no glyph atlas: the strip cannot be drawn"); return 2; }

        int W = SweepScript.PageW, H = SweepScript.PageH;
        var voidCol = new Color32(11, 14, 19, 255);
        var lineCol = new Color32(43, 58, 77, 255);

        // ---- the place, the same building prefix and two-axis camera the live view uses
        var allKeys = new List<string> { "desk", "corridor", "database", "server", "lift" };
        int targetFloor = allKeys.IndexOf(floorKey);
        if (targetFloor < 0) { Console.Error.WriteLine("unknown floor '" + floorKey + "'"); return 2; }
        var keys = allKeys.GetRange(0, targetFloor + 1);
        var walk = new WalkState();
        var names = new List<string> { "JOSEFINA TAN", "MARLON REYES", "A. CRUZ", "D. LIM", "R. SANTOS", "K. UY" };
        var machines = new List<bool> { false, true, false, false, true, false };
        walk.Build(keys, targetFloor == 0 ? null : names, targetFloor == 0 ? null : machines);
        for (int i = 0; i < targetFloor; i++) walk.Climb(1);
        int requestedCamX = args.Length > 3 ? int.Parse(args[3]) : 0;
        if (floorKey == "desk") walk.X = walk.Here.StartX;
        else
        {
            int wantedX = requestedCamX + W / 2;
            if (wantedX < walk.Here.MinX) wantedX = walk.Here.MinX;
            if (wantedX > walk.Here.MaxX) wantedX = walk.Here.MaxX;
            walk.X = wantedX;
            // Optional staging override for a silhouette review: keep the player near the NPC but not on top of it.
            if (args.Length > 5)
            {
                int actorX = int.Parse(args[5]);
                if (actorX < walk.Here.MinX) actorX = walk.Here.MinX;
                if (actorX > walk.Here.MaxX) actorX = walk.Here.MaxX;
                walk.X = actorX;
            }
        }
        int camX = walk.CameraX, camY = walk.CameraY;
        string artName = floorKey == "lift" ? "sweep_lift_480x540.png" : "sweep_" + floorKey + "_960x540.png";
        string artPath = Path.Combine("art", "kit", "sweep", artName);
        if (!File.Exists(artPath)) { Console.Error.WriteLine("no side-view art at " + artPath); return 2; }
        var art = ReadPng(artPath);
        var room = new Color32[W * H];
        for (int i = 0; i < room.Length; i++) room[i] = voidCol;
        int maxCam = Math.Max(0, art.w - W);
        if (camX > maxCam) camX = maxCam;
        int maxCamY = Math.Max(0, art.h - H);
        if (camY > maxCamY) camY = maxCamY;
        for (int y = 0; y < Math.Min(art.h - camY, H); y++)
            for (int x = 0; x < Math.Min(art.w - camX, W); x++)
                room[y * W + x] = art.px[((y + camY) * art.w) + x + camX];

        // Mirror the live fixed-source CPU pass over the sampled room. Exact emissive tubes/glows and warning
        // pixels remain sources; the walker blocks only the rays that cross its body, not every room light.
        var palette = HelpPageTests.RealPalette();
        var emissive = new HashSet<int>();
        foreach (var key in new[] { "ultraviolet_2", "mold_2", "glow_amber", "glow_red", "glow_teal",
                                    "danger", "dangerdim", "red_1", "red_2", "cyan_2", "cyan_3" })
            if (palette.ContainsKey(key))
            {
                var c = palette[key];
                emissive.Add((c.r << 16) | (c.g << 8) | c.b);
            }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                var c = room[i];
                int rgb = (c.r << 16) | (c.g << 8) | c.b;
                if (c.a == 0 || emissive.Contains(rgb)) continue;
                int wx = camX + x, wy = camY + y;
                int blocked = SweepLighting.ShadowMaskAt(wx, wy, walk.X, walk.FeetRow);
                int lit = SweepLighting.ShadeRgb(rgb, wx, wy, blocked);
                room[i] = new Color32((byte)(lit >> 16), (byte)(lit >> 8), (byte)lit, c.a);
            }
        Console.WriteLine("lighting: three fixed ceiling sources in world coordinates; camera=" + camX +
                          "; walker shadow retains all unblocked source contributions");

        // Match the live contextual cue pass: the verb is tinted glow-text, not an opaque panel.
        SweepTargetCuePainter.Draw(room, W, H, walk.Here, camX, camY, walk.InReach, glyphs,
                                   new Color32(169, 199, 228, 255), new Color32(255, 209, 102, 255));

        // ---- the people layer contains only roster members; architecture lives in the side-view room art
        int drawn = SweepPeople.DrawLit(room, W, H, walk.Here, camX, camY,
                                     new Color32(54, 87, 143, 255), new Color32(25, 24, 74, 255),
                                     new Color32(255, 209, 102, 255), new Color32(43, 58, 77, 255));

        // ---- the page: caption band + strip, through the shipped composer
        // THE CAPTION THE VIEW WOULD ACTUALLY HAND THE BAND (v130.73): page.Lines are already wrapped at
        // SweepScript.Cols by SweepScript.Build, so this wraps the same way and then takes the five rows the view
        // allows. A render that skips the wrapping shows copy bleeding past the band and blames the game for it.
        var raw = new List<string>
        {
            "ONE OR TWO FIGURES.",
            "THEY KEEP TO THEIR TASKS.",
            "THE LIGHTS HUM.",
            "NO ONE LOOKS BACK.",
        };
        var body = new List<string>();
        for (int i = 0; i < raw.Count && body.Count < SweepScript.MaxRows - 1; i++)
            body.AddRange(SweepScript.Wrap(raw[i], SweepScript.Cols));
        var bandLines = new List<string> { SweepScript.HeadingFor(floorKey) };
        var bandColours = new List<string> { "warn" };
        for (int i = 0; i < body.Count && bandLines.Count < SweepScript.MaxRows; i++)
        { bandLines.Add(body[i]); bandColours.Add(i == 0 ? "text" : "textdim"); }
        var page = SweepPageComposer.Compose(room, W, H, bandLines, bandColours, null,
                                             SweepScript.StripTop, glyphs, voidCol, lineCol);
        string verb = walk.InReach != null ? walk.InReach.Verb : null;
        // WalkState.Floor is zero-based already; KeyLine adds one for the displayed ordinal, like the live view.
        var rows = SweepScript.StripRows(string.Empty, string.Empty);
        SweepPageComposer.ComposeStrip(page, W, H, rows, glyphs, voidCol, lineCol, SweepScript.StripTop);

        // The SpriteRenderer sits over the composed room page. Read frame 0 from the exact Resources path the
        // runtime requests; the optional percent only reproduces the earlier size comparison. Keep feet planted.
        string walkerPath = Path.Combine("unity", "Assets", "Resources",
                                         SweepView.WalkerFrameResourcePath(0) + ".png");
        if (!File.Exists(walkerPath)) { Console.Error.WriteLine("no extracted runtime walker frame at " + walkerPath); return 2; }
        var player = ReadPng(walkerPath);
        if (player.w != WalkState.WalkerW || player.h != WalkState.WalkerH)
        { Console.Error.WriteLine("runtime walker frame is " + player.w + "x" + player.h + ", expected " + WalkState.WalkerW + "x" + WalkState.WalkerH); return 2; }
        int walkerScale = args.Length > 4 ? int.Parse(args[4]) : (int)(WalkState.WalkerScale * 100);
        if (walkerScale < 25 || walkerScale > 200) { Console.Error.WriteLine("walker scale must be 25..200 percent"); return 2; }
        int renderW = Math.Max(1, WalkState.WalkerW * walkerScale / 100);
        // Preview the peak of the idle breath while keeping the same shoe row as the live feet-anchored transform.
        int renderH = Math.Max(1, (int)Math.Round(WalkState.WalkerH * walkerScale / 100.0 * 1.035));
        int playerLeft = walk.ScreenX - renderW / 2;
        int playerTop = walk.ScreenFeetRow - renderH;
        var alphaMask = new byte[player.w * player.h];
        for (int i = 0; i < alphaMask.Length; i++) alphaMask[i] = player.px[i].a;
        for (int sy = 0; sy < renderH; sy++)
            for (int sx = 0; sx < renderW; sx++)
            {
                int dx = playerLeft + sx, dy = playerTop + sy;
                if (dx < 0 || dx >= W || dy < 0 || dy >= H) continue;
                int px = sx * player.w / renderW, py = sy * player.h / renderH;
                var c = player.px[py * player.w + px];
                if (c.a == 0) continue;
                int wx = walk.X + (int)Math.Round((px - player.w * 0.5) * WalkState.WalkerScale * (int)walk.Face);
                int wy = walk.FeetRow - (int)Math.Round((player.h - py) * WalkState.WalkerScale);
                int packed = (c.r << 16) | (c.g << 8) | c.b;
                float nx, ny;
                int rgb = SweepLighting.SilhouetteNormal(alphaMask, player.w, player.h, px, py, out nx, out ny)
                    ? SweepLighting.ShadeRgbWithEdge(packed, wx, wy, 0, nx * (int)walk.Face, ny)
                    : SweepLighting.ShadeRgb(packed, wx, wy, 0);
                page[dy * W + dx] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, c.a);
            }

        // Add the actual runtime touch-control painters (not the Python mockup) to this deterministic raster.
        // This keeps the walk capture useful for checking both labels and the unchanged 48px hit geometry.
        var view = new SweepView();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(SweepView).GetField("_glyphs", flags).SetValue(view, glyphs);
        typeof(SweepView).GetField("_place", flags).SetValue(view, walk);
        typeof(SweepView).GetMethod("PaintTouchControls", flags).Invoke(view,
            new object[] { page, W, H, 0f });
        typeof(SweepView).GetMethod("PaintControlStrip", flags).Invoke(view,
            new object[] { page, W, H, verb });

        WritePng(outPath, page, W, H);
        Console.WriteLine("wrote " + outPath + "  floor=" + floorKey + "  camera=" + camX + "," + camY +
                          "  people drawn=" + drawn + "  walker=" + renderW + "x" + renderH + " (" + walkerScale + "%, idle inhale; feet anchored)" +
                          "  verb=" + (verb ?? "(nothing in reach)"));
        return 0;
    }

    // ------------------------------------------------------------------ minimal PNG in/out (no Unity, no SixLabors)
    private sealed class Img { public int w, h; public Color32[] px; }

    private static Img ReadPng(string path)
    {
        using (var fs = File.OpenRead(path))
        using (var br = new BinaryReader(fs))
        {
            br.ReadBytes(8);
            int w = 0, h = 0; var idat = new MemoryStream();
            while (fs.Position < fs.Length)
            {
                int len = ReadBe(br, 4); string type = System.Text.Encoding.ASCII.GetString(br.ReadBytes(4));
                var data = br.ReadBytes(len); br.ReadBytes(4);
                if (type == "IHDR")
                {
                    var hr = new BinaryReader(new MemoryStream(data));
                    w = ReadBe(hr, 4); h = ReadBe(hr, 4);
                }
                else if (type == "IDAT") idat.Write(data, 0, data.Length);
                else if (type == "IEND") break;
            }
            var raw = Inflate(idat.ToArray(), (w * 4 + 1) * h);
            var img = new Img { w = w, h = h, px = new Color32[w * h] };
            int stride = w * 4 + 1;
            var prev = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                int filter = raw[y * stride];
                var line = new byte[w * 4];
                Array.Copy(raw, y * stride + 1, line, 0, w * 4);
                Unfilter(filter, line, prev, 4);
                for (int x = 0; x < w; x++)
                    img.px[y * w + x] = new Color32(line[x * 4], line[x * 4 + 1], line[x * 4 + 2], line[x * 4 + 3]);
                prev = line;
            }
            return img;
        }
    }

    private static void Unfilter(int f, byte[] line, byte[] prev, int bpp)
    {
        for (int i = 0; i < line.Length; i++)
        {
            int a = i >= bpp ? line[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
            switch (f)
            {
                case 1: line[i] = (byte)(line[i] + a); break;
                case 2: line[i] = (byte)(line[i] + b); break;
                case 3: line[i] = (byte)(line[i] + ((a + b) >> 1)); break;
                case 4:
                    int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                    line[i] = (byte)(line[i] + (pa <= pb && pa <= pc ? a : (pb <= pc ? b : c)));
                    break;
            }
        }
    }

    private static int ReadBe(BinaryReader br, int n) { int v = 0; for (int i = 0; i < n; i++) v = (v << 8) | br.ReadByte(); return v; }
    private static byte[] Rev(byte[] d) { Array.Reverse(d); return d; }

    private static byte[] Inflate(byte[] data, int expected)
    {
        using (var input = new MemoryStream(data))
        using (var z = new System.IO.Compression.ZLibStream(input, System.IO.Compression.CompressionMode.Decompress))
        using (var outMs = new MemoryStream())
        {
            z.CopyTo(outMs);
            return outMs.ToArray();
        }
    }

    private static void WritePng(string path, Color32[] px, int w, int h)
    {
        using (var fs = File.Create(path))
        {
            fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            var ihdr = new List<byte>();
            ihdr.AddRange(Be(w)); ihdr.AddRange(Be(h));
            ihdr.AddRange(new byte[] { 8, 6, 0, 0, 0 });
            Chunk(fs, "IHDR", ihdr.ToArray());
            var raw = new byte[(w * 4 + 1) * h];
            for (int y = 0; y < h; y++)
            {
                raw[y * (w * 4 + 1)] = 0;
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    int o = y * (w * 4 + 1) + 1 + x * 4;
                    raw[o] = c.r; raw[o + 1] = c.g; raw[o + 2] = c.b; raw[o + 3] = c.a;
                }
            }
            using (var ms = new MemoryStream())
            {
                using (var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionLevel.Optimal, true))
                    z.Write(raw, 0, raw.Length);
                Chunk(fs, "IDAT", ms.ToArray());
            }
            Chunk(fs, "IEND", new byte[0]);
        }
    }

    private static byte[] Be(int v) { var b = BitConverter.GetBytes(v); Array.Reverse(b); return b; }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        s.Write(Be(data.Length), 0, 4);
        var t = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(t, 0, 4);
        s.Write(data, 0, data.Length);
        var crc = Crc(t, data);
        s.Write(Be((int)crc), 0, 4);
    }

    private static uint Crc(byte[] a, byte[] b)
    {
        uint c = 0xFFFFFFFF;
        foreach (var x in a) c = Table[(c ^ x) & 0xFF] ^ (c >> 8);
        foreach (var x in b) c = Table[(c ^ x) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFF;
    }

    private static readonly uint[] Table = BuildTable();
    private static uint[] BuildTable()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }
}
