using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace First180.Practice.Editor
{
    /// <summary>Read-only preflight of cached imports. This command never changes import settings.</summary>
    public static class VenueCellVerification
    {
#if PULSE_VENUE_CELLS
        public const bool Enabled = true;
#else
        public const bool Enabled = false;
#endif
        const string Menu = "PULSE/Diagnostics/Check venue import layout";

        [MenuItem(Menu, true)]
        static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        public static void Verify()
        {
            if (!ValidatePack(out string problem))
                throw new InvalidDataException("PULSE venue import check failed. " + problem);
            string status = Enabled ? "spatial cells installed" : "originals installed, cell dry run passed";
            Debug.Log("PULSE checked four venue imports and their renderer bounds. " + status + ".");
        }

        public static bool ValidatePack(out string problem)
        {
            if (!Available())
            {
                problem = "Stop Play Mode before reading non-readable mesh channels.";
                return false;
            }
            foreach (string file in VenueCellCatalog.Files)
            {
                try
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(file);
                    var importer = AssetImporter.GetAtPath(file) as ModelImporter;
                    var plan = VenueCellCatalog.Lookup(file);
                    if (!model || !importer || plan == null) throw new InvalidDataException("Missing model or plan.");
                    Check(model, importer, plan, Enabled);
                }
                catch (Exception error)
                {
                    problem = file + ". " + error.Message;
                    return false;
                }
            }
            problem = null;
            return true;
        }

        static void Check(GameObject model, ModelImporter importer, VenueCellPlan plan, bool installed)
        {
            if (installed)
            {
                VenueCellImport.CheckSource(plan, importer);
                VenueCellImport.FindSlots(model, plan, true);
            }
            else VenueCellImport.Apply(model, importer, plan, preview: true);
        }
    }
}
