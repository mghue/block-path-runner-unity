using System;
using UnityEngine;

namespace BlockPathRunner
{
    [Flags]
    public enum BlockEffect
    {
        None = 0,
        Jump = 1 << 0,
        Speed = 1 << 1,
        Grow = 1 << 2,
        Shrink = 1 << 3
    }

    public enum BlockType
    {
        Normal,
        Uphill,
        Downhill,
        Jump,
        Speed,
        Grow,
        Shrink
    }

    public enum BaseShape
    {
        Flat,
        Uphill,
        Downhill
    }

    public static class BlockRules
    {
        public static readonly BlockType[] AllTypes =
        {
            BlockType.Normal,
            BlockType.Uphill,
            BlockType.Downhill,
            BlockType.Jump,
            BlockType.Speed,
            BlockType.Grow,
            BlockType.Shrink
        };

        public static bool IsBaseShape(BlockType type)
        {
            return type == BlockType.Normal || type == BlockType.Uphill || type == BlockType.Downhill;
        }

        public static BaseShape ToBaseShape(BlockType type)
        {
            if (type == BlockType.Uphill)
            {
                return BaseShape.Uphill;
            }

            if (type == BlockType.Downhill)
            {
                return BaseShape.Downhill;
            }

            return BaseShape.Flat;
        }

        public static BlockEffect ToEffect(BlockType type)
        {
            switch (type)
            {
                case BlockType.Jump:
                    return BlockEffect.Jump;
                case BlockType.Speed:
                    return BlockEffect.Speed;
                case BlockType.Grow:
                    return BlockEffect.Grow;
                case BlockType.Shrink:
                    return BlockEffect.Shrink;
                default:
                    return BlockEffect.None;
            }
        }

        public static Color ColorFor(BlockType type)
        {
            switch (type)
            {
                case BlockType.Normal:
                    return new Color(0.54f, 0.58f, 0.62f);
                case BlockType.Uphill:
                    return new Color(0.38f, 0.68f, 0.55f);
                case BlockType.Downhill:
                    return new Color(0.42f, 0.58f, 0.76f);
                case BlockType.Jump:
                    return new Color(0.98f, 0.76f, 0.20f);
                case BlockType.Speed:
                    return new Color(0.96f, 0.35f, 0.24f);
                case BlockType.Grow:
                    return new Color(0.56f, 0.39f, 0.80f);
                case BlockType.Shrink:
                    return new Color(0.22f, 0.74f, 0.78f);
                default:
                    return Color.white;
            }
        }
    }
}
