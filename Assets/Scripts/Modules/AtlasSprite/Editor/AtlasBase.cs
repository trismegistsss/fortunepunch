using UnityEditor;
using UnityEngine;

namespace com.Modules.AtlasModules.Edit
{
    public class AtlasBase : Editor
    {
        public void SaveChanges(Object targ)
        {
            if (targ != null)
            {
                AssetDatabase.Refresh();
                EditorUtility.SetDirty(targ);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
