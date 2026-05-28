using UnityEngine;

namespace WorkFlowTool.PrefabCopy
{
    internal sealed class PrefabCopyLegacyService
    {
        private readonly PrefabCopyService service = new PrefabCopyService();

        public void SetupCategorizedOutputPaths(PrefabCopyContext context)
        {
            service.SetupCategorizedOutputPaths(context);
        }

        public GameObject CopyRootPrefab(PrefabCopyContext context)
        {
            return service.CopyRootPrefab(context);
        }

        public void CopyMeshRendererMaterials(PrefabCopyContext context)
        {
            service.CopyMeshRendererMaterials(context);
        }

        public void CopyParticleMaterials(PrefabCopyContext context)
        {
            service.CopyParticleMaterials(context);
        }

        public void CopyParticleMeshes(PrefabCopyContext context)
        {
            service.CopyParticleMeshes(context);
        }

        public string CopyImageTextResources(PrefabCopyContext context)
        {
            return service.CopyImageTextResources(context);
        }

        public string CopyMaterialTextures(PrefabCopyContext context)
        {
            return service.CopyMaterialTextures(context);
        }

        public void CopyMeshFilterMeshes(PrefabCopyContext context)
        {
            service.CopyMeshFilterMeshes(context);
        }

        public void CopyAnimationTimeline(PrefabCopyContext context)
        {
            service.CopyAnimationTimeline(context);
        }

        public bool SaveCurrentPrefab(PrefabCopyContext context)
        {
            return service.SaveCurrentPrefab(context);
        }
    }
}
