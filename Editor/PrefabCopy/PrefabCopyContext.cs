using System.Collections.Generic;
using UnityEngine;

namespace WorkFlowTool.PrefabCopy
{
    public sealed class PrefabCopyContext
    {
        public GameObject SourcePrefab;
        public GameObject WorkingPrefabInstance;
        public GameObject CopiedPrefabAsset;
        public string CopiedPrefabPath;

        public string OutputRootPath;
        public string PrefabsPath;
        public string MaterialsPath;
        public string FxMaterialsPath;
        public string MeshesPath;
        public string ImageTextPath;
        public string TexturesPath;
        public string TextureMaterialSourcePath;
        public string AnimationsPath;

        public List<string> ExcludeFolderPaths = new List<string>();

        public bool EnableVerboseLog;
        public bool EnableStepTimingLog = true;

        internal PrefabCopyLegacyService LegacyService;

        internal PrefabCopyLegacyService GetLegacyService()
        {
            return LegacyService ?? (LegacyService = new PrefabCopyLegacyService());
        }
    }
}
