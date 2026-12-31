using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace com.Modules.AtlasModules
{
    [RequireComponent(typeof(Image))]
    public class UIAtlasSprite : MonoBehaviour
    {
        [SerializeField] public SpriteAtlas Atlas;
        [SerializeField] public string SpriteName;

        public void InitSprite()
        {
            if (null == Atlas || string.IsNullOrEmpty(SpriteName)) return;
            var im = GetComponent<Image>();
            var sp = Atlas.GetSprite(SpriteName);
            im.sprite = sp;
            if (null!= im.sprite)
                im.sprite.name = SpriteName.Replace("(Clone)", "");
        }

        public Image GetImage
        {
            get
            {
                var im = GetComponent<Image>();
                if (null == im.sprite) InitSprite();
                return im;
            }
        }

        public Sprite GetSprite
        {
            get
            {
                var sp = GetImage.sprite;
                return sp;
            }
        }

        private void Awake()
        {
            InitSprite();
        }

        public void Select(bool enable)
        {
            gameObject.SetActive(enable);
        }

        public void SetSprite(string spritename)
        {
            if (string.IsNullOrEmpty(spritename)) return;
            SpriteName = spritename;
            InitSprite();
        }

        public void AutoSize()
        {
            GetImage.SetNativeSize();
        }

        public void SetColor(Color color)
        {
            GetComponent<Image>().color = color;
        }
    }
}