using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace com.Modules.AtlasModules.Edit
{
    public class AtlasWindow : EditorWindow
    {
        private static AtlasWindow _window;
        private Vector2 scrollPos;
        public SpriteAtlas Atlas;

        public Action<string> SelectSprite;

        public static bool IsVisible
        {
            get { return _window != null; }
        }

        string _find;

        public static void DoIt(SpriteAtlas atlas, Action<string> back)
        {
            _window = (AtlasWindow)GetWindow(typeof(AtlasWindow));
            _window.titleContent = new GUIContent("Atlas Window");
            _window.Atlas = atlas;
            _window.SelectSprite = back;
            _window.Show();
        }

        private void OnGUI()
        {
            if (null == Atlas) return;

            var aspts = new Sprite[Atlas.spriteCount];
            Atlas.GetSprites(aspts);

            EditorGUILayout.BeginVertical();

            EditorGUILayout.BeginHorizontal();

            _find = EditorGUILayout.TextField("Find: ",_find);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.MinHeight(200), GUILayout.MaxHeight(900));

            List<Sprite> asprcontent = new List<Sprite>(aspts);
            if (!String.IsNullOrEmpty(_find) || !String.IsNullOrWhiteSpace(_find))
            {
                asprcontent.RemoveAll(pr => {

                    if (pr.name.Contains(_find))
                        return false;
                    return true;
                });
            }

            for (var j = 0; j < asprcontent.Count; j += 8)
            {
                EditorGUILayout.BeginHorizontal();

                for (var k = j; k < asprcontent.Count && k < j + 8; ++k)
                {
                    var view = asprcontent[k];
                    if (null == view) continue;

                    EditorGUILayout.BeginVertical();
                    var pressed = GUILayout.Button(view.texture, GUILayout.MaxWidth(128), GUILayout.MaxHeight(100));

                    if (pressed)
                    {
                        SelectSprite?.Invoke(view.name);
                        _window.Close();
                    }

                    var nm = view.name.Replace("(Clone)", "");
                    GUILayout.Label(nm, GUILayout.MaxWidth(128), GUILayout.MaxHeight(20));
                    EditorGUILayout.EndVertical();
                }

                EditorGUILayout.EndHorizontal();
                GUILayout.Space(10);
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
        }

        private void OnDisable()
        {
            SelectSprite = null;
            _window = null;
        }
    }
}