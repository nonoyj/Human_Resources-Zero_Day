// HR//0D -- put named rects into a Multiple-mode texture, from the editor, WITHOUT a package dependency.
// Assembly: HRZeroDay.Editor  (Editor-only)
//
// ---------------------------------------------------------------------------------------------------
// READ THIS BEFORE CHANGING IT: this file may never be able to stop the project compiling.
// ---------------------------------------------------------------------------------------------------
//
// v130.40 shipped a version of this file with `using UnityEditor.U2D.Sprites;` and an asmdef reference to
// Unity.2D.Sprite.Editor. The player's editor then refused to enter Play mode:
//
//     All compiler errors have to be fixed before you can enter playmode!
//
// The local compile gate was green, because it compiles against stubs -- the exact failure mode
// tools/UnityStubs/ASSEMBLY-RULES.md exists to prevent, made again. A REPAIR PATH THAT CAN STOP THE GAME
// COMPILING IS WORSE THAN NO REPAIR PATH: the slices already ship inside the .meta files, written by
// tools/art/write_unity_metas.py, so Unity imports them correctly with no code running at all. Everything
// here is a convenience for the case where a .meta was lost or an asset needs re-slicing in place.
//
// So the package is reached by REFLECTION and there is no `using` and no asmdef reference. If the types are
// not there, this logs one line and returns 0 -- it cannot break a build, a Play mode or a fresh clone.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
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

        private const string ProviderNamespace = "UnityEditor.U2D.Sprites";

        /// <summary>
        /// Writes `slices` into `assetPath` as a Multiple sprite sheet. Returns the number of rects actually
        /// written; 0 means the provider could not be reached, which every caller must REPORT rather than
        /// swallow -- a silent zero is how BUG-151 became a three-round bug.
        ///
        /// The mode is set and reimported FIRST: the data provider only offers a sprite rect list for an asset
        /// that is already a Multiple sprite.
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

            object provider;
            if (!TryMakeProvider(importer, out provider)) return 0;

            try
            {
                // THE MANIFEST IS TOP-LEFT, UNITY IS BOTTOM-LEFT. The manifest says "this frame is the 192x216
                // block starting 192 px from the left", measured from the TOP; Unity measures from the bottom.
                // For a single-row strip the two agree, which is exactly why getting this wrong would survive
                // every applicant strip and break the first 2-row sheet.
                var texture = Invoke(provider, "GetTextureData");
                int texHeight = texture == null ? 0 : Convert.ToInt32(GetMember(texture, "height"));

                var rectArray = Array.CreateInstance(TypeOf(ProviderNamespace, "SpriteRect"), slices.Count);
                var rectType = rectArray.GetType().GetElementType();
                for (int i = 0; i < slices.Count; i++)
                {
                    var s = slices[i];
                    float y = texHeight - s.y - s.height;
                    var rect = rectArray.GetValue(i) ?? Activator.CreateInstance(rectType);
                    SetMember(rect, "name", s.name);
                    SetMember(rect, "rect", new Rect(s.x, y, s.width, s.height));
                    SetMember(rect, "alignment", (int)SpriteAlignment.Center);
                    SetMember(rect, "pivot", new Vector2(0.5f, 0.5f));
                    SetMember(rect, "border", Vector4.zero);
                    var guidType = TypeOf("UnityEditor", "GUID");
                    if (guidType != null)
                    {
                        var gen = guidType.GetMethod("Generate", BindingFlags.Public | BindingFlags.Static);
                        if (gen != null) SetMember(rect, "spriteID", gen.Invoke(null, null));
                    }
                    rectArray.SetValue(rect, i);
                }

                var setRects = provider.GetType().GetMethod("SetSpriteRects");
                if (setRects == null) { ReportMissing("SetSpriteRects"); return 0; }
                setRects.Invoke(provider, new object[] { rectArray });

                // The name<->id table, when this Unity build exposes one. Optional by design: the rects are
                // what the game loads, and a missing name table is a warning inside Unity, not a broken sheet.
                try
                {
                    var nameTable = Invoke(provider, "GetDataProvider", new object[] { null });
                    if (nameTable == null)
                    {
                        var generic = provider.GetType().GetMethod("GetDataProvider");
                        if (generic != null)
                        {
                            var nameType = TypeOf(ProviderNamespace, "ISpriteNameFileIdDataProvider");
                            if (nameType != null) nameTable = generic.MakeGenericMethod(nameType)
                                                               .Invoke(provider, null);
                        }
                    }
                    if (nameTable != null)
                    {
                        var pairType = TypeOf(ProviderNamespace, "SpriteNameFileIdPair");
                        var setPairs = nameTable.GetType().GetMethod("SetNameFileIdPairs");
                        if (pairType != null && setPairs != null)
                        {
                            var pairs = Array.CreateInstance(pairType, slices.Count);
                            for (int i = 0; i < slices.Count; i++)
                                pairs.SetValue(Activator.CreateInstance(pairType,
                                    new[] { (object)slices[i].name, GetMember(rectArray.GetValue(i), "spriteID") }), i);
                            setPairs.Invoke(nameTable, new object[] { pairs });
                        }
                    }
                }
                catch (Exception) { /* optional: the rects above are what the game loads */ }

                Invoke(provider, "Apply");
                importer.SaveAndReimport();
                return slices.Count;
            }
            catch (Exception ex)
            {
                Debug.LogError("[HR//0D] could not slice " + assetPath + " (" + ex.GetType().Name + ": " +
                               ex.Message + "). The strip keeps the slices its .meta already declares; if it " +
                               "has none, run: python tools/art/write_unity_metas.py");
                return 0;
            }
        }

        /// <summary>The rects currently in the asset, for a gate that asks "did it take?" without trusting the write.</summary>
        public static int CountSlices(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null || importer.spriteImportMode != SpriteImportMode.Multiple) return 0;
            object provider;
            if (!TryMakeProvider(importer, out provider)) return 0;
            try
            {
                var rects = Invoke(provider, "GetSpriteRects") as Array;
                return rects == null ? 0 : rects.Length;
            }
            catch (Exception) { return 0; }
        }

        /// <summary>True when this editor has the sprite data provider at all (2022.2+ and Unity 6).</summary>
        public static bool Available { get { return TypeOf(ProviderNamespace, "SpriteDataProviderFactories") != null; } }

        // ------------------------------------------------------------------ reflection plumbing

        private static object MakeProvider(TextureImporter importer)
        {
            var factoriesType = TypeOf(ProviderNamespace, "SpriteDataProviderFactories");
            if (factoriesType == null) return null;
            var factories = Activator.CreateInstance(factoriesType);
            var init = factoriesType.GetMethod("Init");
            if (init != null) init.Invoke(factories, null);
            var get = factoriesType.GetMethod("GetSpriteEditorDataProviderFromObject");
            if (get == null) return null;
            var provider = get.Invoke(factories, new object[] { importer });
            if (provider == null) return null;
            var initProvider = provider.GetType().GetMethod("InitSpriteEditorDataProvider");
            if (initProvider != null) initProvider.Invoke(provider, null);
            return provider;
        }

        private static bool TryMakeProvider(TextureImporter importer, out object provider)
        {
            provider = null;
            try { provider = MakeProvider(importer); }
            catch (Exception) { provider = null; }
            if (provider == null) ReportMissing("SpriteDataProviderFactories");
            return provider != null;
        }

        private static void ReportMissing(string what)
        {
            Debug.LogError("[HR//0D] this editor does not expose " + ProviderNamespace + "." + what + ", so the " +
                           "in-editor slicer is unavailable. That is NOT a problem: every strip's slices are " +
                           "declared in its .meta file, which is what Unity imports. To rewrite them: " +
                           "python tools/art/write_unity_metas.py");
        }

        private static Type TypeOf(string ns, string name)
        {
            var t = Type.GetType(ns + "." + name + ", UnityEditor");
            if (t != null) return t;
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                t = asms[i].GetType(ns + "." + name);
                if (t != null) return t;
            }
            return null;
        }

        private static object Invoke(object target, string method, object[] args = null)
        {
            if (target == null) return null;
            var m = target.GetType().GetMethod(method,
                args == null ? Type.EmptyTypes : new[] { args[0] == null ? typeof(object) : args[0].GetType() });
            if (m == null) m = target.GetType().GetMethod(method);
            return m == null ? null : m.Invoke(target, args);
        }

        private static object GetMember(object target, string name)
        {
            if (target == null) return null;
            var t = target.GetType();
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f != null) return f.GetValue(target);
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            return p == null ? null : p.GetValue(target, null);
        }

        private static void SetMember(object target, string name, object value)
        {
            if (target == null) return;
            var t = target.GetType();
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f != null) { f.SetValue(target, value); return; }
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite) p.SetValue(target, value, null);
        }
    }
}
