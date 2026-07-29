using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MinimalGame.Rendering;

public static class Textures
{
    private const float EdgeSoftness = 1.5f;

    public static Texture2D CreatePixel(GraphicsDevice device)
    {
        Texture2D texture = new(device, 1, 1);
        texture.SetData([Color.White]);
        return texture;
    }

    public static Texture2D CreateCircle(GraphicsDevice device, int diameter)
    {
        Texture2D texture = new(device, diameter, diameter);
        Color[] pixels = new Color[diameter * diameter];
        float radius = diameter * 0.5f;

        for (int y = 0; y < diameter; y++)
        {
            float dy = y + 0.5f - radius;
            int row = y * diameter;

            for (int x = 0; x < diameter; x++)
            {
                float dx = x + 0.5f - radius;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                float coverage = Math.Clamp((radius - distance) / EdgeSoftness, 0f, 1f);
                pixels[row + x] = Color.White * coverage;
            }
        }

        texture.SetData(pixels);
        return texture;
    }

    public static Texture2D CreateRing(GraphicsDevice device, int diameter, float thickness)
    {
        Texture2D texture = new(device, diameter, diameter);
        Color[] pixels = new Color[diameter * diameter];
        float radius = diameter * 0.5f;
        float innerRadius = radius - thickness;

        for (int y = 0; y < diameter; y++)
        {
            float dy = y + 0.5f - radius;
            int row = y * diameter;

            for (int x = 0; x < diameter; x++)
            {
                float dx = x + 0.5f - radius;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                float outer = Math.Clamp((radius - distance) / EdgeSoftness, 0f, 1f);
                float inner = Math.Clamp((distance - innerRadius) / EdgeSoftness, 0f, 1f);
                pixels[row + x] = Color.White * (outer * inner);
            }
        }

        texture.SetData(pixels);
        return texture;
    }
}
