public static class AeroRenderer
{
    // Pre-allocated scratch buffer to avoid 'new' inside the render loop
    private static int[]? _blurScratch;

    /// <summary>
    /// Draws a Windows Vista/7 style Aero Glass window directly onto an ARGB int[] frame buffer.
    /// </summary>
    public static void DrawAeroWindow(
        int[] screenBuffer, 
        int screenWidth, 
        int screenHeight,
        int x, int y, int width, int height,
        int tintColor = 0x55A0D8, // Classic icy blue tint (RGB)
        int tintAlpha = 85,       // Transparency (0-255)
        int titleBarHeight = 28)
    {
        // 1. Clamp bounds so we never crash with IndexOutOfRangeException
        int startX = Math.Max(0, x);
        int startY = Math.Max(0, y);
        int endX = Math.Min(screenWidth, x + width);
        int endY = Math.Min(screenHeight, y + height);
        int drawW = endX - startX;
        int drawH = endY - startY;

        if (drawW <= 0 || drawH <= 0) return;

        // Ensure scratch buffer is big enough (only allocates if window grows)
        if (_blurScratch == null || _blurScratch.Length < drawW * drawH)
        {
            _blurScratch = new int[drawW * drawH];
        }

        // 2. Fast 2-Step Separable Box Blur (Radius = 3)
        int radius = 3;
        
        // Horizontal pass -> writes to _blurScratch
        for (int row = 0; row < drawH; row++)
        {
            int sy = startY + row;
            for (int col = 0; col < drawW; col++)
            {
                int sx = startX + col;
                int r = 0, g = 0, b = 0, count = 0;

                for (int dx = -radius; dx <= radius; dx++)
                {
                    int sampleX = sx + dx;
                    if (sampleX >= 0 && sampleX < screenWidth)
                    {
                        int px = screenBuffer[sy * screenWidth + sampleX];
                        r += (px >> 16) & 0xFF;
                        g += (px >> 8) & 0xFF;
                        b += px & 0xFF;
                        count++;
                    }
                }
                _blurScratch[row * drawW + col] = ((r / count) << 16) | ((g / count) << 8) | (b / count);
            }
        }

        // Vertical pass + Tint + Specular Glass Sheen -> writes back to screenBuffer
        int tintR = (tintColor >> 16) & 0xFF;
        int tintG = (tintColor >> 8) & 0xFF;
        int tintB = tintColor & 0xFF;
        int invAlpha = 255 - tintAlpha;

        for (int row = 0; row < drawH; row++)
        {
            int sy = startY + row;
            int actualY = sy - y; // Y position relative to window top

            for (int col = 0; col < drawW; col++)
            {
                int sx = startX + col;
                int actualX = sx - x; // X position relative to window left

                int r = 0, g = 0, b = 0, count = 0;
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int sampleRow = row + dy;
                    if (sampleRow >= 0 && sampleRow < drawH)
                    {
                        int px = _blurScratch[sampleRow * drawW + col];
                        r += (px >> 16) & 0xFF;
                        g += (px >> 8) & 0xFF;
                        b += px & 0xFF;
                        count++;
                    }
                }

                r /= count;
                g /= count;
                b /= count;

                // Blend Aero colour tint
                r = (tintR * tintAlpha + r * invAlpha) >> 8;
                g = (tintG * tintAlpha + g * invAlpha) >> 8;
                b = (tintB * tintAlpha + b * invAlpha) >> 8;

                // Add diagonal glass reflection streak across the top/titlebar
                if (actualY < titleBarHeight && ((actualX + actualY * 2) % 90 < 25))
                {
                    r = Math.Min(255, r + 35);
                    g = Math.Min(255, g + 35);
                    b = Math.Min(255, b + 40);
                }

                // Draw classic Aero borders (1px dark outer, 1px bright inner highlight)
                if (actualX == 0 || actualX == width - 1 || actualY == 0 || actualY == height - 1)
                {
                    // Dark translucent outer rim
                    r >>= 1; g >>= 1; b >>= 1;
                }
                else if (actualX == 1 || actualX == width - 2 || actualY == 1 || actualY == height - 2)
                {
                    // Crisp white/cyan inner glass bevel
                    r = Math.Min(255, r + 90);
                    g = Math.Min(255, g + 95);
                    b = Math.Min(255, b + 100);
                }

                screenBuffer[sy * screenWidth + sx] = unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
            }
        }
    }
}