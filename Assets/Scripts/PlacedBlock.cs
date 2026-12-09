using UnityEngine;

namespace BlockPathRunner
{
    public class PlacedBlock : MonoBehaviour
    {
        public Vector2Int GridPosition { get; private set; }
        public BaseShape Shape { get; private set; }
        public BlockEffect Effects { get; private set; }

        private SpriteRenderer _baseRenderer;
        private readonly SpriteRenderer[] _effectRenderers = new SpriteRenderer[4];

        public void Initialize(Vector2Int gridPosition, BaseShape shape, BlockEffect effects)
        {
            GridPosition = gridPosition;
            Shape = shape;
            Effects = effects;
            name = "Block_" + gridPosition.x + "_" + gridPosition.y;

            BuildBase();
            BuildEffectStripes();
            RefreshVisuals();
        }

        public bool TrySetShape(BaseShape shape)
        {
            if (Shape != BaseShape.Flat || shape == BaseShape.Flat)
            {
                return false;
            }

            Shape = shape;
            transform.rotation = RotationForShape(shape);
            RefreshVisuals();
            return true;
        }

        public bool AddEffect(BlockEffect effect)
        {
            if (effect == BlockEffect.None || (Effects & effect) != 0)
            {
                return false;
            }

            Effects |= effect;
            RefreshVisuals();
            return true;
        }

        public ComboProfile GetComboProfile()
        {
            var profile = new ComboProfile
            {
                JumpForce = 12f,
                SpeedBoost = 5.5f,
                BoostDuration = 0.8f,
                TargetScale = 1f,
                GravityScale = 3.2f
            };

            bool jump = Effects.HasFlag(BlockEffect.Jump);
            bool speed = Effects.HasFlag(BlockEffect.Speed);
            bool grow = Effects.HasFlag(BlockEffect.Grow);
            bool shrink = Effects.HasFlag(BlockEffect.Shrink);

            if (jump && speed)
            {
                profile.JumpForce += 4.5f;
                profile.SpeedBoost += 3.5f;
                profile.BoostDuration += 0.25f;
            }

            if (jump && grow)
            {
                profile.JumpForce += 2.2f;
                profile.GravityScale += 0.4f;
            }

            if (speed && shrink)
            {
                profile.SpeedBoost += 2f;
                profile.BoostDuration += 0.35f;
            }

            if (grow && !shrink)
            {
                profile.TargetScale = 1.45f;
                profile.GravityScale = 3.7f;
            }
            else if (shrink && !grow)
            {
                profile.TargetScale = 0.72f;
                profile.GravityScale = 2.65f;
            }

            return profile;
        }

        private void BuildBase()
        {
            _baseRenderer = gameObject.AddComponent<SpriteRenderer>();
            _baseRenderer.sprite = SpriteFactory.Pixel;
            _baseRenderer.sortingOrder = 0;
            transform.rotation = RotationForShape(Shape);

            var collider = gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1f, 0.35f);
        }

        private void BuildEffectStripes()
        {
            for (int i = 0; i < _effectRenderers.Length; i++)
            {
                var child = new GameObject("EffectStripe_" + i);
                child.transform.SetParent(transform, false);
                child.transform.localPosition = new Vector3(-0.36f + i * 0.24f, 0.22f, -0.01f);
                child.transform.localScale = new Vector3(0.16f, 0.14f, 1f);

                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = SpriteFactory.Pixel;
                renderer.sortingOrder = 2;
                _effectRenderers[i] = renderer;
            }
        }

        private void RefreshVisuals()
        {
            _baseRenderer.color = ColorForShape();
            transform.localScale = new Vector3(1f, 0.35f, 1f);

            SetStripe(0, BlockEffect.Jump, BlockType.Jump);
            SetStripe(1, BlockEffect.Speed, BlockType.Speed);
            SetStripe(2, BlockEffect.Grow, BlockType.Grow);
            SetStripe(3, BlockEffect.Shrink, BlockType.Shrink);
        }

        private void SetStripe(int index, BlockEffect effect, BlockType type)
        {
            bool active = Effects.HasFlag(effect);
            _effectRenderers[index].enabled = active;
            _effectRenderers[index].color = BlockRules.ColorFor(type);
        }

        private Color ColorForShape()
        {
            switch (Shape)
            {
                case BaseShape.Uphill:
                    return BlockRules.ColorFor(BlockType.Uphill);
                case BaseShape.Downhill:
                    return BlockRules.ColorFor(BlockType.Downhill);
                default:
                    return BlockRules.ColorFor(BlockType.Normal);
            }
        }

        private static Quaternion RotationForShape(BaseShape shape)
        {
            if (shape == BaseShape.Uphill)
            {
                return Quaternion.Euler(0f, 0f, 18f);
            }

            if (shape == BaseShape.Downhill)
            {
                return Quaternion.Euler(0f, 0f, -18f);
            }

            return Quaternion.identity;
        }
    }

    public struct ComboProfile
    {
        public float JumpForce;
        public float SpeedBoost;
        public float BoostDuration;
        public float TargetScale;
        public float GravityScale;
    }
}
