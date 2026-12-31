using UnityEngine;
using UnityEditor;
using System.Linq;

namespace com.Modules.AtlasModules.Edit
{
    public class ViewAtlasReplace : Editor
    {
        [MenuItem("Tools/Atlases/Rplace all views")]
        private static void Init()
        {
            GameObject objList = null;

            var inv_o_found = Resources.FindObjectsOfTypeAll<GameObject>().Where(o => null!=o).ToArray();

            foreach (var o in inv_o_found)
            {
                if (!o.activeSelf)
                {
                    o.SetActive(true);
                    objList = o;
                }

                var uiatlas = o.GetComponent<UIAtlasSprite>();
                if (null != uiatlas)
                    uiatlas.InitSprite();

                var atlas = o.GetComponent<AtlasSprite>();
                if (null != atlas)
                    atlas.InitSprite();

                if(null!=objList)
                {
                    objList.SetActive(false);
                    objList = null;
                }
            }
        }
    }
}