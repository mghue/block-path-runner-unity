using UnityEngine;

namespace BlockPathRunner
{
    public static class SpriteFactory
    {
        private static Sprite _pixel;

        public static Sprite Pixel
        {
            get
            {
                if (_pixel == null)
                {
                    var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply();
                    texture.filterMode = FilterMode.Point;
                    _pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                    _pixel.name = "GeneratedPixelSprite";
                }

                return _pixel;
            }
        }
    }
}
