using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace com.Modules.AtlasModules.Edit
{
    [CustomEditor(typeof(UIAtlasSprite))]
    public class UIAtlasSpriteEditor : AtlasBase
    {
        private UIAtlasSprite Target
        {
            get { return target as UIAtlasSprite; }
        }

        private void OnDisable()
        {
            SaveChanges(Target);
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Atlas", GUILayout.MaxWidth(100));
            Target.Atlas = (SpriteAtlas)EditorGUILayout.ObjectField(Target.Atlas, typeof(SpriteAtlas), true);
            EditorGUILayout.EndHorizontal();

            if (null == Target.Atlas) return;

            GUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Name Sprite", GUILayout.MaxWidth(100));
            Target.SpriteName = EditorGUILayout.TextField(Target.SpriteName);
            
            if (GUILayout.Button("Add Sprite"))
                AtlasWindow.DoIt(Target.Atlas, SetName);

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(5);

            if (!string.IsNullOrEmpty(Target.SpriteName))
            {
                GUI.backgroundColor = new Color32(170, 240, 209, 255);
                if (GUILayout.Button("Approve Sprite") && null != Target.Atlas && !string.IsNullOrEmpty(Target.SpriteName))
                    Target.InitSprite();

                GUI.backgroundColor = Color.white;
            }
        }

        private void SetName(string name)
        {
            name = name.Replace("(Clone)", "");
            Target.SpriteName = name;
            Target.InitSprite();
        }
    }
}
