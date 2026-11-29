using UnityEngine;

namespace GridSystem
{
    public static class CellTypeColors
    {
        public static Color GetColor(CellType type)
        {
            switch (type)
            {
                case CellType.NONE:
                    return Color.magenta;
                case CellType.WATER:
                    return new Color(0.15f, 0.4f, 0.85f);
                case CellType.SAND:
                    return new Color(0.93f, 0.85f, 0.55f);
                case CellType.CLIFF:
                    return new Color(0.25f, 0.25f, 0.28f);
                case CellType.MOUNTAIN:
                    return new Color(0.65f, 0.65f, 0.68f);
                case CellType.GRAVEL:
                    return new Color(0.55f, 0.5f, 0.45f);
                case CellType.CLAY:
                    return new Color(0.75f, 0.4f, 0.25f);
                case CellType.GRASS:
                    return Color.forestGreen;
                case CellType.DIRT:
                    return new Color(0.45f, 0.3f, 0.15f);
                default:
                    return Color.white;
            }
        }
    }

}
