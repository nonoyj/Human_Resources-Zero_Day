// HR//0D -- compile stubs for Unity's separate EDITOR ASSEMBLIES (UnityEditor.Compilation).
// Compiled ONLY into the compile check and the test project. NEVER compiled by Unity: the gate keys on that
// word, so this file must not contain it.
//
// WHY THIS FILE EXISTS (v130.42, BUG-161)
//
// The player's editor said:
//
//     Assets\Scripts\Editor\Diagnostics.cs(44,19): error CS0103: The name 'CompilationPipeline' does not exist
//
// The cause was not the type -- it exists, in UnityEditor.Compilation, which is its own assembly. The cause was
// that the compile gate could not see the file AT ALL: Diagnostics.cs was wrapped in `#if UNITY_EDITOR`, that
// symbol is not defined in this build, so the whole body compiled to nothing and the gate reported
// "Game + Editor compile: 0 Error(s)" about an empty file. Two separate lessons, kept separate:
//
//   1. never wrap a file in Assets/Scripts/Editor in `#if UNITY_EDITOR` -- the asmdef already scopes it, and
//      the guard makes the local gate blind (enforced by check_asmdefs.py and RepoShapeTests);
//   2. every Unity assembly the code names has to be present in the stub universe, or the gate goes green by
//      NOT COMPILING the code. CompilationPipeline is such an assembly: it is not in UnityEditor.dll.
//
// The members below are exactly the ones the code calls. If the real assembly disagrees, the gate fails here
// first -- which is the point of compiling rather than reflecting.
namespace UnityEditor.Compilation
{
    public static class CompilationPipeline
    {
        public delegate void CompilationFinishedDelegate(object context);

        public static event CompilationFinishedDelegate compilationFinished;

        /// <summary>Only ever used by the test harness to raise the event. Unity raises it itself.</summary>
        public static void Raise(object context)
        {
            if (compilationFinished != null) compilationFinished(context);
        }
    }
}
