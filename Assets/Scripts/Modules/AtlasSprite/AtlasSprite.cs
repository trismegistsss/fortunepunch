using System;
using UnityEngine;
using UnityEngine.U2D;

namespace com.Modules.AtlasModules
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AtlasSprite : MonoBehaviour
    {
        [SerializeField] public SpriteAtlas Atlas;
        [SerializeField] public string SpriteName;
       
       private SpriteRenderer _currentSprite;
        private Color _defaultColor;

        public void InitSprite()
        {
            try
            {
                if (null == _currentSprite) _currentSprite = GetComponent<SpriteRenderer>();
                if (null == Atlas || string.IsNullOrEmpty(SpriteName)) return;
                var sp = Atlas.GetSprite(SpriteName);
                _currentSprite.sprite = sp;
                _currentSprite.sprite.name = SpriteName.Replace("(Clone)", "");

                _defaultColor = _currentSprite.color;
            }
            catch(Exception e)
            {
                Debug.LogError(e);
                Debug.LogError("Error atlas" + Atlas+ this+ "Atlas Sprite");
            }
        }

        public SpriteAtlas GetAtlas
        {
            get { return Atlas; }
        }

        public SpriteRenderer GetSprite
        {
            get {
                var im = GetComponent<SpriteRenderer>();
                if (null == im.sprite) InitSprite();
                return im; }
        }

        public string GetSpriteName
        {
            get{return SpriteName;}
        }

        private void Awake()
        {
            InitSprite();
        }

        public void Show(bool enable)
        {
            gameObject.SetActive(enable);
        }

        public void SetColor(Color color)
        {
            var spr = GetSprite;
            spr.color = color;
        }

        public void ResetColor()
        {
            _currentSprite.color = _defaultColor;
        }

        public void SetSprite(string spritename)
        {
            if (string.IsNullOrEmpty(spritename)) return;
            SpriteName = spritename;
            InitSprite();
        }

        public void SetOrder(int order)
        {
            var spr = GetSprite;
            spr.sortingOrder = order;
        }
    }
}
