// Constants of the ProximityVoice module shared by Setup and Export. Raise Version (and CHANGELOG.md) before each export.
namespace ProximityVoice.EditorTools
{
    public static class ModuleInfo
    {
        public const string Version = "1.0.0";

        public const string Root = "Assets/ProximityVoice";
        public const string FileList = Root + "/Editor/FileList.txt";
        public const string RuntimeAsmdef = Root + "/Runtime/ProximityVoice.asmdef";

        /// <summary>Define symbol that says "FMOD is in this project". Required only by the packaged asmdefs.</summary>
        public const string FmodSymbol = "PROXIMITYVOICE_FMOD";
    }
}
