// HR//0D -- stubs for the ONE package namespace this repo deliberately references.
// Compiled ONLY into the compile check (tools/UnityStubs/CompileCheck.csproj + CoreTests.csproj).
// NEVER compiled by Unity: the gate keys on that word, so this file must not contain it.
//
// WHY THIS FILE IS ALLOWED (tools/UnityStubs/ASSEMBLY-RULES.md, rule 2):
//   `UnityEditor.U2D.Sprites` lives in com.unity.2d.sprite, which unity/Packages/manifest.json ALREADY
//   declares. v130.40 added the asmdef reference ("Unity.2D.Sprite.Editor") in the SAME commit as the code
//   that uses it, which is the rule. Unity 6 removed TextureImporter.spritesheet and points at this
//   interface; slicing a sheet any other way is a no-op that compiles (BUG-153).
//
// WHY IT IS A SEPARATE FILE: the engine stub file must stay package-free, and the gate that enforces that
// reads UnityStubs.cs only. Keeping the package types here means the guard keeps working AND this code is
// type-checked instead of #if'd out -- a gate that skips a file reports "0 Error(s)" about code it never read.
//
// The members below are exactly the ones unity/Assets/Scripts/Editor/SpriteSlicer.cs calls. If the real
// package disagrees, the player's editor says so in one compile error naming this call -- that is the
// intended failure mode, and it is far better than a silent no-op.
namespace UnityEditor.U2D.Sprites
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEngine;

    public class SpriteRect
    {
        public string name;
        public Rect rect;
        public SpriteAlignment alignment;
        public Vector2 pivot;
        public Vector4 border;
        public GUID spriteID;
    }

    public class SpriteNameFileIdPair
    {
        public SpriteNameFileIdPair(string name, GUID id) { this.name = name; this.guid = id; }
        public string name;
        public GUID guid;
    }

    public interface ISpriteEditorDataProvider
    {
        void InitSpriteEditorDataProvider();
        TextureImporter GetTextureImporter();
        TextureDataProvider GetTextureData();
        SpriteRect[] GetSpriteRects();
        void SetSpriteRects(SpriteRect[] spriteRects);
        void Apply();
        T GetDataProvider<T>() where T : class, ISpriteEditorDataProvider;
    }

    public class TextureDataProvider : ISpriteEditorDataProvider
    {
        public int width, height;
        public void InitSpriteEditorDataProvider() { }
        public TextureImporter GetTextureImporter() { return null; }
        public TextureDataProvider GetTextureData() { return this; }
        public SpriteRect[] GetSpriteRects() { return null; }
        public void SetSpriteRects(SpriteRect[] r) { }
        public void Apply() { }
        public T GetDataProvider<T>() where T : class, ISpriteEditorDataProvider { return null; }
    }

    public interface ISpriteNameFileIdDataProvider : ISpriteEditorDataProvider
    {
        void SetNameFileIdPairs(IEnumerable<SpriteNameFileIdPair> pairs);
        IEnumerable<SpriteNameFileIdPair> GetNameFileIdPairs();
    }

    /// <summary>Unity's 128-bit asset id. SpriteRect.spriteID is one of these, not a string.</summary>
    public struct GUID
    {
        public static GUID Generate() { return default(GUID); }
    }

    public class SpriteDataProviderFactories
    {
        public void Init() { }
        public ISpriteEditorDataProvider GetSpriteEditorDataProviderFromObject(object obj) { return null; }
    }
}
