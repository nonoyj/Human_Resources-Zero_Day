// HR//0D -- the ONLY supported way to put named rects into a Multiple-mode texture in Unity 6.
// Assembly: HRZeroDay.Editor  (Editor-only)
//
// WHY THIS FILE EXISTS (v130.40, BUG-153).
//
// v130.39 fixed BUG-151 by writing sprite slices through `TextureImporter.spritesheet`. The player's editor
// answered with four warnings on two lines:
//
//   Assets\Scripts\Editor\HRZeroDayMenu.cs(230,26): warning CS0618: 'TextureImporter.spritesheet' is obsolete:
//   'Support for accessing sprite meta data through spritesheet has been removed. Please use the
//   UnityEditor.U2D.Sprites.ISpriteEditorDataProvider interface instead.'
//
// "Obsolete" in Unity 6 is not a quieter way of saying "still works": the property is a no-op facade. Writing
// it changes nothing and the slices never land -- the same class of lie as the `Single` import in BUG-151,
// except this one would have looked fixed because the code compiled.
//
// The supported path is ISpriteEditorDataProvider, and it needs `com.unity.2d.sprite` -- which is ALREADY a
// dependency of this project (Unity/Packages/manifest.json). It was simply never referenced by this
// assembly, so `using UnityEditor.U2D.Sprites;` failed with CS0234 on the player's machine. The answer is an
// asmdef reference, not a DllNotFound surprise and not a hand-written .meta.
//
// WHAT A .meta CAN AND CANNOT DO: the python side (tools/art/write_unity_metas.py) still ships the slices
// inside the .meta, because that means Unity imports the right thing with NO code running at all. This file
// is the in-editor half: it is what the repair items call, and what re-slices an asset whose Library was
// rebuilt from a stale import.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace HRZeroDay.EditorTools
{
    public static class SpriteSlicer
    {
        /// <summary>One named rect, in the manifest's own terms (top-left origin, y down).</summary>
        public struct Slice
        {
            public string name;
            public int x, y, width, height;

            public Slice(string name, int x, int y, int width, int height)
            {
                this.name = name; this.x = x; this.y = y; this.width = width; this.height = height;
            }
        }

        /// <summary>
        /// Writes `slices` into `assetPath` as a Multiple sprite sheet, then reimports. Returns the number of
        /// rects actually written -- 0 means the provider could not be reached, which the caller must report
        /// rather than swallow: a silent zero is how BUG-151 became a three-round bug.
        ///
        /// The mode is set FIRST and reimported, because the data provider only offers a sprite rect list for
        /// an asset that is already a Multiple sprite. (Same two-step rule ArtKitImporter learned in v130.10.)
        /// </summary>
        public static int Write(string assetPath, IList<Slice> slices, int pixelsPerUnit)
        {
            if (slices == null || slices.Count == 0) return 0;

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return 0;

            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.SaveAndReimport();
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) return 0;
            }
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) return 0;
            provider.InitSpriteEditorDataProvider();

            // THE MANIFEST IS TOP-LEFT, UNITY IS BOTTOM-LEFT. The manifest's rects say "this frame is the
            // 192x216 block starting 192 px from the left" measured from the TOP; Unity measures from the
            // bottom. For a single-row strip the two agree (y = 0 from either end), which is exactly why
            // getting this wrong would survive every applicant strip and break the first 2-row sheet.
            var texture = provider.GetTextureData();
            var rects = new SpriteRect[slices.Count];
            for (int i = 0; i < slices.Count; i++)
            {
                var s = slices[i];
                float y = texture.height - s.y - s.height;
                rects[i] = new SpriteRect
                {
                    name = s.name,
                    rect = new Rect(s.x, y, s.width, s.height),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = GUID.Generate()
                };
            }
            provider.SetSpriteRects(rects);

            var nameTable = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameTable != null)
            {
                var pairs = new List<SpriteNameFileIdPair>();
                for (int i = 0; i < rects.Length; i++)
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                nameTable.SetNameFileIdPairs(pairs);
            }

            provider.Apply();
            importer.SaveAndReimport();
            return rects.Length;
        }

        /// <summary>
        /// The rects currently in the asset, for a gate that asks "did it take?" without trusting the write.
        /// 0 means the asset is not a Multiple sprite (or the provider refused it).
        /// </summary>
        public static int CountSlices(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null || importer.spriteImportMode != SpriteImportMode.Multiple) return 0;
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) return 0;
            provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects();
            return rects == null ? 0 : rects.Length;
        }
    }
}
