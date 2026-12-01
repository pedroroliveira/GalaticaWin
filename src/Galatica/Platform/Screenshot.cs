using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Platform;

/// <summary>
/// Captura do back buffer (F12) gravada como BMP 32 bits em Imagens\Galatica.
/// Escrita manual do BMP: não há limite de tamanho de textura e nenhuma dependência externa.
/// </summary>
internal static class Screenshot
{
    public static string? Capture(GraphicsDevice device)
    {
        try
        {
            var pp = device.PresentationParameters;
            int w = pp.BackBufferWidth, h = pp.BackBufferHeight;
            var data = new Color[w * h];
            device.GetBackBufferData(data);

            string root = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(root)) root = AppContext.BaseDirectory;
            string dir = Path.Combine(root, "Galatica");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, $"galatica_{DateTime.Now:yyyyMMdd_HHmmss_fff}.bmp");

            using var fs = File.Create(path);
            using var bw = new BinaryWriter(fs);
            int imageSize = w * h * 4;
            bw.Write((byte)'B'); bw.Write((byte)'M');
            bw.Write(14 + 40 + imageSize); bw.Write(0); bw.Write(14 + 40);
            bw.Write(40); bw.Write(w); bw.Write(-h); // altura negativa = linhas de cima para baixo
            bw.Write((short)1); bw.Write((short)32); bw.Write(0); bw.Write(imageSize);
            bw.Write(2835); bw.Write(2835); bw.Write(0); bw.Write(0);
            var row = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = data[y * w + x];
                    int i = x * 4;
                    row[i] = c.B; row[i + 1] = c.G; row[i + 2] = c.R; row[i + 3] = 255;
                }
                bw.Write(row);
            }
            return path;
        }
        catch (Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Galatica");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "screenshot.log"), $"{DateTime.Now:O} {ex}{Environment.NewLine}");
            }
            catch (Exception) { }
            return null;
        }
    }
}
